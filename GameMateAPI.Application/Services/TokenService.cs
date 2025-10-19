using GameMateAPI.Infrastructure.Service;
using GameMateAPI.Shared.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Data;


namespace GameMateAPI.Application.Services;


public class TokenService(
    IdentityService identityService,
    IOptions<JwtSettings> jwtOptions,
    ILogger<TokenService> logger)
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<string> GenerateJwtTokenAsync(Guid userId)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(userId, nameof(userId));

            var user = await identityService.GetByIdAsync(userId).ConfigureAwait(false) ?? throw new InvalidOperationException($"User with ID {userId} not found");
            ArgumentNullException.ThrowIfNull(user, nameof(user));

            var roles = await identityService.GetUserRolesAsync(userId).ConfigureAwait(false);
            var claims = CreateBaseClaims(user, roles);

            return GenerateToken(claims);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating JWT token for user {UserId}", userId);
            throw;
        }
    }

    private List<Claim> CreateBaseClaims(Domain.Entities.ApplicationUser user, IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return claims;
    }

    private string GenerateToken(List<Claim> claims)
    {
        var secretKey = _jwtSettings.Secret;
        var issuer = _jwtSettings.Issuer;
        var audience = _jwtSettings.Audience;
        var expiryDays = _jwtSettings.ExpiryInDays;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddDays(expiryDays);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiry,
            signingCredentials: credentials);

        var tokenHandler = new JwtSecurityTokenHandler();
        return tokenHandler.WriteToken(token);
    }
}
