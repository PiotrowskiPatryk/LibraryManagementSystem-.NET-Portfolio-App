using System.Security.Claims;

namespace Library.Extensions;

/// <summary>
/// Extension methods for ClaimsPrincipal used in authorization and controllers.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Retrieves the user ID from the NameIdentifier claim.
    /// </summary>
    /// <param name="user">The claims principal.</param>
    /// <returns>The user ID, or null if not found.</returns>
    public static string? GetUserIdFromClaims(this ClaimsPrincipal user)
        => user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
