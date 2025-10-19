using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace GameMateAPI.Controllers;

[ApiController]
public abstract class GameMateAPIController : ControllerBase
{
    protected Guid GetLoginUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // Try to parse safely
        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        // If parsing fails, return Guid.Empty
        return Guid.Empty;
    }

    protected string GetUserName()
    {
        var username = User.FindFirst(ClaimTypes.Name)?.Value;
        return username ?? string.Empty;
    }

    protected string GetAccessToken()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        return authHeader.StartsWith("Bearer ", StringComparison.InvariantCultureIgnoreCase) ? authHeader.Substring(7) : string.Empty;
    }
}
