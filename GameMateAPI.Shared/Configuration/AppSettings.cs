namespace IaescProcureAPI.Shared.Configuration;

public record AppSettings
{
    public Uri? FrontendBaseUrl { get; init; }

    public Uri? ApiBaseUrl { get; init; }

    public string HelpEmail { get; init; } = string.Empty;
}
