using System.Security.Claims;

namespace FlixFind.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The Cognito <c>sub</c>: the stable user key for every sign-in method.</summary>
    public static string GetSub(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirst("sub")?.Value;
        return string.IsNullOrWhiteSpace(sub)
            ? throw new InvalidOperationException("The authenticated token has no 'sub' claim.")
            : sub;
    }
}
