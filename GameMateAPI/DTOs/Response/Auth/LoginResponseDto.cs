using GameMateAPI.Domain.Entities;
namespace GameMateAPI.DTOs.Response.Auth;

public class LoginResponseDto
{
    public bool Success { get; set; }

    public string Token { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; } = new ApplicationUser();
}
