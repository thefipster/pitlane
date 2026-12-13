using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Pitlane.Application.Access;

namespace Pitlane.Web.Auth;

/// <summary>
/// Optional single-password protection (<c>PITLANE_PASSWORD</c>).
/// When a password is set, a fallback authorization policy requires a logged-in user on every endpoint
/// that doesn't opt out with <c>[AllowAnonymous]</c>/<c>.AllowAnonymous()</c>: pages, the Blazor hub and any
/// minimal-API endpoint mapped later (attachment downloads, CSV export) are covered without extra code.
/// </summary>
public static class PasswordAuthentication
{
    public const string CookieName = ".Pitlane.Auth";
    public const string LoginPath = "/login";

    /// <summary>How long a login lasts; renewed while the app is in use.</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(365);

    public static IServiceCollection AddPitlanePasswordAuthentication(this IServiceCollection services, string? configuredPassword)
    {
        var password = AccessPassword.FromConfiguration(configuredPassword);
        services.AddSingleton(password);

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.LoginPath = LoginPath;
                options.ExpireTimeSpan = SessionLifetime;
                options.SlidingExpiration = true;
            });

        services.AddAuthorization(options =>
        {
            if (password.IsRequired)
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            }
        });
        services.AddCascadingAuthenticationState();

        return services;
    }

    /// <summary>
    /// Only local paths are allowed as a post-login target, so the login page can't be used as an open redirect.
    /// </summary>
    public static string SafeReturnUrl(string? returnUrl) =>
        returnUrl is { Length: > 0 } && returnUrl[0] == '/'
            && (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'))
            ? returnUrl
            : "/";
}
