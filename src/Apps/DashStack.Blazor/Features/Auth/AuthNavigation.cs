namespace DashStack.Blazor.Features.Auth;

internal static class AuthNavigation
{
    public const string DefaultRedirectRoute = "/";

    public static string ResolveLocalRedirect(string? redirectRoute)
    {
        if (string.IsNullOrWhiteSpace(redirectRoute))
        {
            return DefaultRedirectRoute;
        }

        if (redirectRoute.StartsWith('/', StringComparison.Ordinal)
            && !redirectRoute.StartsWith("//", StringComparison.Ordinal)
            && !redirectRoute.StartsWith("/\\", StringComparison.Ordinal))
        {
            return redirectRoute;
        }

        return DefaultRedirectRoute;
    }
}
