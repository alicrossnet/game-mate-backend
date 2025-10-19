namespace GameMateAPI.DTOs.Request.Auth;

public class VerifyTwoFactorRequestDto
{
    public string Code { get; set; } = string.Empty;
}

