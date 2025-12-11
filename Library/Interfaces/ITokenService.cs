using Library.Models.Entities;

namespace Library.Interfaces;

/// <summary>
/// Service interface for JWT token generation and management.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generates a JWT token for the specified user.
    /// </summary>
    /// <param name="user">The user for whom to generate the token.</param>
    /// <returns>A JWT token string.</returns>
    string GenerateToken(ApplicationUser user);

    /// <summary>
    /// Gets the token expiration date and time.
    /// </summary>
    /// <returns>Token expiration DateTime.</returns>
    DateTime GetTokenExpiration();
}
