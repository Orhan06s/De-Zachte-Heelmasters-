namespace De_zachte_heelmeester.Services;

/// <summary>Builds links to frontend pages using the origin the application already serves.
/// During local development Vite runs on its own origin; in production the built Vue app
/// is served by this ASP.NET application from wwwroot.
/// </summary>
public static class FrontendUrls
{
    public const string DevelopmentOrigin = "http://localhost:5173";

    public static string CreatePasswordResetUrl(HttpRequest request, string userId, string token)
    {
        var apiOrigin = $"{request.Scheme}://{request.Host}";
        var requestOrigin = request.Headers["Origin"].ToString().TrimEnd('/');

        // Only use the separate Vite origin in local development. Otherwise use the
        // API origin, which also serves the built frontend in production.
        var frontendOrigin = string.Equals(requestOrigin, DevelopmentOrigin, StringComparison.OrdinalIgnoreCase)
            ? DevelopmentOrigin
            : apiOrigin;

        return $"{frontendOrigin}/reset-password?userId={Uri.EscapeDataString(userId)}&token={Uri.EscapeDataString(token)}";
    }
}
