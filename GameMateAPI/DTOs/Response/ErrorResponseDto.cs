using System.Collections.ObjectModel;
namespace GameMateAPI.DTOs.Response;

public class ErrorResponseDto
{
    public ErrorResponseDto(string message)
    {
        Message = message;
    }

    public ErrorResponseDto(string message, IEnumerable<string> errors)
    {
        Message = message;
        Errors = new ReadOnlyCollection<string>(errors.ToList());
    }

    public bool Success => false;

    public string Message { get; }

    public ReadOnlyCollection<string>? Errors { get; }
}
