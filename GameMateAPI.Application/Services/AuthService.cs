using GameMateAPI.Domain.Entities;
using GameMateAPI.Infrastructure.Service;
using GameMateAPI.Shared.Constants;
using IaescProcureAPI.Shared.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace GameMateAPI.Application.Services;
public class AuthService(
    IdentityService identityService,
    TokenService tokenService,
    SendGridEmailService emailService,
    IOptions<AppSettings> appSettings,
    ILogger<AuthService> logger)
{
    public async Task<(bool Success, string Token, string Message, ApplicationUser? User)> LoginAsync(string username, string password)
    {
        try
        {
            // First check if the user exists
            var user = await identityService.GetByUsernameAsync(username).ConfigureAwait(false);
            if (user == null)
            {
                logger.LogWarning("Login attempt with invalid username: {Username}", username);
                return (false, string.Empty, "Invalid username or password", null);
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                logger.LogWarning("Login attempt with user {Username} who has no email address", username);
                return (false, string.Empty, $"Login attempt with user {username} who has no email address", null);
            }

            // Validate credentials
            var validationResult = await identityService.ValidateUserAsync(username, password).ConfigureAwait(false);
            if (!validationResult.Success)
            {
                return (false, string.Empty, validationResult.Errors.FirstOrDefault() ?? "Authentication failed", null);
            }

            var token = await tokenService.GenerateJwtTokenAsync(validationResult.UserId).ConfigureAwait(false);

            return (true, token, "Login successful", user);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during login for user {Username}", username);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ConfirmEmailAsync(string email, string token)
    {
        try
        {
            var result = await identityService.ConfirmEmailAsync(email, token).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, result.Errors.FirstOrDefault() ?? "Failed to confirm email");
            }

            return (true, "Email confirmed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error confirming email for {Email}", email);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        try
        {
            var result = await identityService.ChangePasswordAsync(userId, currentPassword, newPassword).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, result.Errors.FirstOrDefault() ?? "Failed to change password");
            }

            return (true, "Password changed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error changing password for user {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ForgotPasswordAsync(string email)
    {
        try
        {
            var user = await identityService.GetByEmailAsync(email).ConfigureAwait(false);
            if(user == null)
            {
				// Return success anyway to prevent user enumeration
				return (true, "If your email is registered in our system, you will receive password reset instructions");
			}
            
            var result = await identityService.GeneratePasswordResetTokenAsync(email).ConfigureAwait(false);
            if (!result.Success)
            {
                // Return success anyway to prevent user enumeration
                return (true, "If your email is registered in our system, you will receive password reset instructions");
            }


            var resetLink = GeneratePasswordResetUrl(result.Token, email);

			// Send email with reset link
			string emailTemplate = File.ReadAllText(EmailConstants.TemplatePath.ForgetPassword);
			string emailBody = emailTemplate
						.Replace("${name}", $"{user.FirstName} {user.LastName}")
						.Replace("${resetUrl}", resetLink);

			await emailService.SendEmailAsync(email, EmailConstants.Subjects.ForgetPassword, emailBody);

			return (true, "Password reset email sent");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during forgot password for email {Email}", email);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ResetPasswordAsync(string email, string token, string newPassword)
    {
        try
        {
            var result = await identityService.ResetPasswordAsync(email, token, newPassword).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, result.Errors.FirstOrDefault() ?? "Failed to reset password");
            }

            return (true, "Password reset successful");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resetting password for email {Email}", email);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ResendConfirmationEmailAsync(string email)
    {
        try
        {
            // Check if user exists and email is not confirmed
            var user = await identityService.GetByEmailAsync(email).ConfigureAwait(false);
            if (user == null || user.EmailConfirmed)
            {
                // Return success anyway to prevent user enumeration
                return (true, "If your email is registered and not confirmed, you will receive a confirmation email");
            }

            // Generate email confirmation token
            var token = await identityService.GenerateEmailConfirmationTokenAsync(email).ConfigureAwait(false);

            var confirmationLink = GenerateEmailConfirmationUrl(token, email);

            // Send confirmation email

            return (true, "Confirmation email sent");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resending confirmation email for {Email}", email);
            throw;
        }
    }

    public async Task<(bool Success, string? SharedKey, string RecoveryCodes, string Message)> SetupTwoFactorAsync(Guid userId)
    {
        try
        {
            var result = await identityService.SetupTwoFactorAsync(userId).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, string.Empty, string.Empty, result.Errors.FirstOrDefault() ?? "Failed to setup two-factor authentication");
            }

            return (true, result.SharedKey, result.RecoveryCodes, "Two-factor authentication setup successful");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error setting up two-factor authentication for user {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> VerifyTwoFactorAsync(Guid userId, string code)
    {
        try
        {
            var result = await identityService.VerifyTwoFactorAsync(userId, code).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, result.Errors.FirstOrDefault() ?? "Failed to verify two-factor authentication");
            }

            return (true, "Two-factor authentication verified successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error verifying two-factor authentication for user {UserId}", userId);
            throw;
        }
    }

    public async Task<(bool Success, string Message)> DisableTwoFactorAsync(Guid userId, string password)
    {
        try
        {
            var result = await identityService.DisableTwoFactorAsync(userId, password).ConfigureAwait(false);
            if (!result.Success)
            {
                return (false, result.Errors.FirstOrDefault() ?? "Failed to disable two-factor authentication");
            }

            return (true, "Two-factor authentication disabled successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error disabling two-factor authentication for user {UserId}", userId);
            throw;
        }
    }

    private string GeneratePasswordResetUrl(string token, string email)
    {
        if (appSettings.Value.FrontendBaseUrl == null)
        {
            throw new InvalidOperationException("Frontend base URL is not configured.");
        }

        var encodedToken = HttpUtility.UrlEncode(token);
        var encodedEmail = HttpUtility.UrlEncode(email);

        var baseUri = appSettings.Value.FrontendBaseUrl.ToString().TrimEnd('/');
        var fullUrl = $"{baseUri}/reset-password?token={encodedToken}&email={encodedEmail}";

        return fullUrl;
    }

    private string GenerateEmailConfirmationUrl(string token, string email)
    {
        if (appSettings.Value.FrontendBaseUrl == null)
        {
            throw new InvalidOperationException("Frontend base URL is not configured");
        }

        var encodedToken = HttpUtility.UrlEncode(token);
        var encodedEmail = HttpUtility.UrlEncode(email);
        var baseUrl = appSettings?.Value?.FrontendBaseUrl?.ToString().TrimEnd('/') ?? string.Empty;
        return $"{baseUrl}/confirm-email?token={encodedToken}&email={encodedEmail}";
    }
}
