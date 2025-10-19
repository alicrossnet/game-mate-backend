using IaescProcureAPI.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace GameMateAPI.Shared.Utilities;

public static class Common
{
    private static IOptions<AppSettings>? appSettingOptions;

    public static void Configure(
        IOptions<AppSettings> options)
    {
        appSettingOptions = options;
    }

    public static Uri GetFrontEndUrl()
    {
        var baseUrl = appSettingOptions?.Value?.FrontendBaseUrl?.ToString()?.TrimEnd('/') ?? string.Empty;

        return new Uri(baseUrl);
    }
}
