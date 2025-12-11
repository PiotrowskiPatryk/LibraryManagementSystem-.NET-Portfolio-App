using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Library.Extensions;

/// <summary>
/// Extension methods for ControllerBase
/// </summary>
public static class ControllerBaseExtensions
{
    /// <summary>
    /// Gets the authenticated user's ID from claims.
    /// Should only be called from endpoints with [Authorize] attribute.
    /// </summary>
    /// <param name="controller">The controller instance</param>
    /// <returns>The user ID from claims</returns>
    /// <exception cref="InvalidOperationException">Thrown when user ID is not found in claims (should never happen with [Authorize])</exception>
    public static string GetUserId(this ControllerBase controller)
    {
        return controller.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User ID not found in claims");
    }
}
