namespace GameMateAPI.DTOs.Response.Auth;

public class SetupTwoFactorResponseDto
{
    public string? SharedKey { get; set; } = string.Empty;

    public IEnumerable<string> RecoveryCodes { get; set; } = Array.Empty<string>();

    public string Message { get; set; } = string.Empty;
}
