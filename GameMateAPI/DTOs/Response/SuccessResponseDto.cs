namespace GameMateAPI.DTOs.Response;

public class SuccessResponseDto(string message)
{
    public bool Success { get; set; } = true;

    public string Message { get; set; } = message;
}
