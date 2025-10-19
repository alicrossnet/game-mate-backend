using GameMateAPI.Domain.Entities;
using GameMateAPI.Domain.Enums;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GameMateAPI.Infrastructure.Service;

public class IdentityService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<ApplicationRole> roleManager,
    IMapper mapper,
    ILogger<IdentityService> logger)
{
    public async Task<IEnumerable<ApplicationUser>> GetAllAsync()
    {
        try
        {
            var users = await userManager.Users.ToListAsync().ConfigureAwait(false);
            return users;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving users");
            throw;
        }
    }

    //public async Task<PagedResponse<ApplicationUser>> GetPagedListAsync(int pageNumber, int pageSize, string? sortBy = null, bool descending = false)
    //{
    //    try
    //    {
    //        var users = userManager.Users;
    //        var totalCount = users.Count();
    //        var pagedUsers = await users.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync().ConfigureAwait(false);
    //        var result = new PagedResponse<ApplicationUser>(pagedUsers, pageNumber, pageSize, totalCount);
    //        return result;
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, Error retrieving paged users. Page: {PageNumber}, Size: {PageSize}", pageNumber, pageSize);
    //        throw;
    //    }
    //}

    public async Task<ApplicationUser?> GetByIdAsync(Guid userId)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            return user;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user by ID: {UserId}", userId);
            throw;
        }
    }

    public async Task<ApplicationUser?> GetByUsernameAsync(string username)
    {
        try
        {
            var user = await userManager.FindByNameAsync(username).ConfigureAwait(false);
            return user;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user by username: {Username}", username);
            throw;
        }
    }

    public async Task<(bool Success, string? UserId, string[] Errors)> CreateUserAsync(ApplicationUser userEntity, string password, IEnumerable<string> roleIds)
    {
        ArgumentNullException.ThrowIfNull(userEntity, nameof(userEntity));

        try
        {
            if (string.IsNullOrWhiteSpace(userEntity.UserName))
            {
                logger.LogError("Username cannot be null or empty");
                throw new ArgumentException("Username cannot be null or empty");
            }

            var existingUser = await userManager.FindByNameAsync(userEntity.UserName).ConfigureAwait(false);
            if (existingUser != null)
            {
                throw new InvalidOperationException($"Username '{userEntity.UserName}' is already taken");
            }

            List<string> roleNames = new();

            if (roleIds?.Any() == true)
            {
                foreach (var roleId in roleIds)
                {
                    var role = await roleManager.FindByIdAsync(roleId).ConfigureAwait(false);
                    if (role == null)
                    {
                        logger.LogWarning("Role ID {RoleId} does not exist", roleId);
                        throw new InvalidOperationException($"Role ID {roleId} does not exist.");
                    }

                    if (!string.IsNullOrWhiteSpace(role.Name))
                    {
                        roleNames.Add(role.Name);
                    }
                }
            }

            userEntity.CreatedDate = DateTime.UtcNow;
            userEntity.IsActive = true;
            userEntity.Id = Guid.NewGuid();
            userEntity.EmailConfirmed = true;

            var result = await userManager.CreateAsync(userEntity, password).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToArray();
                logger.LogError("Failed to create user: {Errors}", string.Join(", ", errors));
                return (false, null, errors);
            }

            if (roleNames.Count > 0)
            {
                var roleResult = await userManager.AddToRolesAsync(userEntity, roleNames).ConfigureAwait(false);
                if (!roleResult.Succeeded)
                {
                    var roleErrors = roleResult.Errors.Select(e => e.Description).ToArray();
                    logger.LogError("User created but failed to assign roles {Roles}: {Errors}", string.Join(", ", roleNames), string.Join(", ", roleErrors));
                    return (false, userEntity.Id.ToString(), roleErrors);
                }
            }

            return (true, userEntity.Id.ToString(), Array.Empty<string>());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating user with username: {Username}", userEntity.UserName);
            throw;
        }
    }

    public async Task<ApplicationUser> UpdateAsync(Guid userId, ApplicationUser userEntity)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false) ?? throw new InvalidOperationException($"User with ID '{userId}' not found.");

            ArgumentNullException.ThrowIfNull(userEntity, nameof(userEntity));
            ArgumentNullException.ThrowIfNull(userEntity.Email, nameof(userEntity.Email));

            // Check if email is already taken by another user
            var existingUserWithEmail = await userManager.FindByEmailAsync(userEntity.Email).ConfigureAwait(false);
            if (existingUserWithEmail != null  && existingUserWithEmail.IsActive && !existingUserWithEmail.Id.Equals(userId))
            {
                throw new InvalidOperationException($"Email '{userEntity.Email}' is already taken.");
            }

            // Map changes from userEntity to the existing user using AutoMapper
            mapper.Map(userEntity, user);
            user.UpdatedDate = DateTime.UtcNow;
            var result = await userManager.UpdateAsync(user).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Failed to update user: {Errors}", errors);
                throw new InvalidOperationException(errors);
            }

            return user;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating user with ID: {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> SoftDeleteAsync(Guid userId)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogError("User {User} doesn't exists", userId);
                return (false, $"User {userId} doesn't exists");
            }

            user.UpdatedDate = DateTime.UtcNow;
            user.IsActive = false;

            var result = await userManager.UpdateAsync(user).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Failed to soft delete user: {Errors}", errors);
                throw new InvalidOperationException(errors);
            }

            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error soft deleting user with ID: {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> DeleteAsync(Guid userId)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogError("User {User} doesn't exists", userId);
                return (false, $"User {userId} doesn't exists");
            }

            var result = await userManager.DeleteAsync(user).ConfigureAwait(false);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting user with ID: {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string[] Errors)> AssignRolesAsync(Guid userId, string[] roles)
    {
        ArgumentNullException.ThrowIfNull(roles, nameof(roles));

        var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Cannot assign roles - user {UserId} not found", userId);
            return (false, new[] { "User not found" });
        }

        foreach (var role in roles)
        {
            var roleExists = await roleManager.RoleExistsAsync(role).ConfigureAwait(false);
            if (!roleExists)
            {
                logger.LogWarning("Role {Role} does not exist", role);
                return (false, new[] { $"Role '{role}' does not exist" });
            }
        }

        var currentRoles = await userManager.GetRolesAsync(user).ConfigureAwait(false);
        if (currentRoles.Any())
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles).ConfigureAwait(false);
            if (!removeResult.Succeeded)
            {
                logger.LogError("Failed to remove existing roles for user {UserId}", userId);
                return (false, removeResult.Errors.Select(e => e.Description).ToArray());
            }
        }

        if (roles.Length != 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, roles).ConfigureAwait(false);
            if (!addResult.Succeeded)
            {
                logger.LogError("Failed to add roles for user {UserId}", userId);
                return (false, addResult.Errors.Select(e => e.Description).ToArray());
            }
        }

        return (true, Array.Empty<string>());
    }

    public async Task<List<ApplicationRole>> GetRolesFromPrivilegesAsync(IEnumerable<Roles> privileges)
    {
        var roleNames = privileges.Select(p => p.ToString());
        var roles = new List<ApplicationRole>();

        foreach (var roleName in roleNames)
        {
            var role = await roleManager.FindByNameAsync(roleName).ConfigureAwait(false);
            if (role != null)
            {
                roles.Add(role);
            }
        }

        return roles;
    }

    public async Task<bool> UpdateUserRolesAsync(ApplicationUser user, IEnumerable<Roles> privileges)
    {
        try
        {
            var roles = await GetRolesFromPrivilegesAsync(privileges).ConfigureAwait(false);
            if (roles.Count == 0)
            {
                return false;
            }

            var newRoleIds = roles.Select(r => r.Name!);

            // Remove existing roles
            var currentRoles = await userManager.GetRolesAsync(user).ConfigureAwait(false);
            currentRoles.Remove(nameof(Roles.SuperAdmin)); // Prevent removing SuperAdmin role if present

            await userManager.RemoveFromRolesAsync(user, currentRoles).ConfigureAwait(false);

            // Add new roles based on enum values
            await userManager.AddToRolesAsync(user, newRoleIds).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while updatign User {UserId} Roles", user?.Id);
            throw;
        }
    }

    public async Task<(bool Success, Guid UserId, string[] Errors)> ValidateUserAsync(string username, string password)
    {
        var user = await userManager.FindByNameAsync(username).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Invalid login attempt for username {Username}", username);
            return (false, Guid.Empty, new[] { "Invalid username or password" });
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Inactive user attempted login: {Username}", username);
            return (false, Guid.Empty, new[] { "User is inactive" });
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password, false).ConfigureAwait(false);
        if (result.Succeeded)
        {
            return (true, user.Id, Array.Empty<string>());
        }

        logger.LogWarning("Failed password login attempt for user {Username}", username);
        return (false, Guid.Empty, new[] { "Invalid username or password" });
    }

    public async Task<string[]> GetUserRolesAsync(Guid userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Invalid login attempt for username {Username}", userId);
            return Array.Empty<string>();
        }

        var roles = await userManager.GetRolesAsync(user).ConfigureAwait(false);
        return roles.ToArray();
    }

    public async Task<IEnumerable<ApplicationRole>> GetAllRoleAsync(bool activeOnly = false)
    {
        var querableRoles = roleManager.Roles;
        if (activeOnly)
        {
            querableRoles = querableRoles.Where(r => r.IsActive);
        }

        return await querableRoles.ToListAsync().ConfigureAwait(false);
    }

    public async Task<(bool Success, string[] Errors)> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Cannot change password - user {UserId} not found", userId);
            return (false, new[] { "User not found" });
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            logger.LogError("Failed to change password for user {UserId}: {Errors}", userId, string.Join(", ", result.Errors.Select(e => e.Description)));
            return (false, result.Errors.Select(e => e.Description).ToArray());
        }

        return (true, Array.Empty<string>());
    }

    public async Task<(bool Success, string Token, string[] Errors)> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Password reset requested for non-existent email: {Email}", email);
            return (false, string.Empty, Array.Empty<string>());
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Password reset requested for inactive user: {Email}", email);
            return (false, string.Empty, new[] { "User is inactive" });
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
        return (true, token, Array.Empty<string>());
    }

    public async Task<(bool Success, string[] Errors)> ResetPasswordAsync(string email, string token, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Password reset attempted for non-existent email: {Email}", email);
            return (false, new[] { "Invalid email or token" });
        }

        var result = await userManager.ResetPasswordAsync(user, token, newPassword).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            logger.LogError("Failed to reset password for user {Email}: {Errors}", email, string.Join(", ", result.Errors.Select(e => e.Description)));
            return (false, result.Errors.Select(e => e.Description).ToArray());
        }

        return (true, Array.Empty<string>());
    }

    public async Task<ApplicationUser?> GetByEmailAsync(string email)
    {
        try
        {
            var user = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
            return user;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user by email: {Email}", email);
            throw;
        }
    }

    public async Task<string> GenerateEmailConfirmationTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (user == null)
        {
            logger.LogWarning("Email confirmation token requested for non-existent email: {Email}", email);
            throw new InvalidOperationException($"User with email {email} not found");
        }

        if (user.EmailConfirmed)
        {
            logger.LogWarning("Email confirmation token requested for already confirmed email: {Email}", email);
            throw new InvalidOperationException($"Email {email} is already confirmed");
        }

        return await userManager.GenerateEmailConfirmationTokenAsync(user).ConfigureAwait(false);
    }

    public async Task<(bool Success, string[] Errors)> ConfirmEmailAsync(string email, string token)
    {
        try
        {
            var user = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogWarning("Cannot confirm email - user with email {Email} not found", email);
                return (false, new[] { "User not found" });
            }

            var result = await userManager.ConfirmEmailAsync(user, token).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                logger.LogError("Failed to confirm email for user {Email}", email);
                return (false, result.Errors.Select(e => e.Description).ToArray());
            }

            return (true, Array.Empty<string>());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error confirming email for email: {Email}", email);
            throw;
        }
    }

    public async Task<(bool Success, string? SharedKey, string RecoveryCodes, string[] Errors)> SetupTwoFactorAsync(Guid userId)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogWarning("Cannot setup 2FA - user {UserId} not found", userId);
                return (false, string.Empty, string.Empty, new[] { "User not found" });
            }

            // Generate the authenticator key
            var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user).ConfigureAwait(false);
            if (string.IsNullOrEmpty(unformattedKey))
            {
                await userManager.ResetAuthenticatorKeyAsync(user).ConfigureAwait(false);
                unformattedKey = await userManager.GetAuthenticatorKeyAsync(user).ConfigureAwait(false);
            }

            // Generate recovery codes
            var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10).ConfigureAwait(false);

            if (recoveryCodes?.Any() != true)
            {
                logger.LogError("Failed to generate recovery codes for user {UserId}", userId);
                return (false, unformattedKey, string.Empty, new[] { "Failed to generate recovery codes" });
            }

            var recoveryCodesString = string.Join(";", recoveryCodes);

            return (true, unformattedKey, recoveryCodesString, Array.Empty<string>());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error setting up 2FA for user {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string[] Errors)> VerifyTwoFactorAsync(Guid userId, string code)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogWarning("Cannot verify 2FA - user {UserId} not found", userId);
                return (false, new[] { "User not found" });
            }

            var isValid = await userManager.VerifyTwoFactorTokenAsync(
                user,
                userManager.Options.Tokens.AuthenticatorTokenProvider,
                code).ConfigureAwait(false);

            if (!isValid)
            {
                logger.LogWarning("Invalid 2FA code for user {UserId}", userId);
                return (false, new[] { "Invalid verification code" });
            }

            await userManager.SetTwoFactorEnabledAsync(user, true).ConfigureAwait(false);
            return (true, Array.Empty<string>());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error verifying 2FA for user {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string[] Errors)> DisableTwoFactorAsync(Guid userId, string password)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogWarning("Cannot disable 2FA - user {UserId} not found", userId);
                return (false, new[] { "User not found" });
            }

            // Verify password first for security
            var isPasswordValid = await userManager.CheckPasswordAsync(user, password).ConfigureAwait(false);
            if (!isPasswordValid)
            {
                logger.LogWarning("Invalid password when disabling 2FA for user {UserId}", userId);
                return (false, new[] { "Invalid password" });
            }

            var result = await userManager.SetTwoFactorEnabledAsync(user, false).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                logger.LogError("Failed to disable 2FA for user {UserId}", userId);
                return (false, result.Errors.Select(e => e.Description).ToArray());
            }

            return (true, Array.Empty<string>());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error disabling 2FA for user {UserId}", userId);
            throw;
        }
    }
}
