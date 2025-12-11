using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Library.Tests.Helpers;
using Microsoft.IdentityModel.Tokens;

namespace Library.Tests.Integration.TestFixtures;

/// <summary>
/// Helper class for creating authentication tokens and headers for testing.
/// </summary>
public static class TestAuthHelper
{
    /// <summary>
    /// Generates a JWT token for testing with specified user claims.
    /// </summary>
    public static string GenerateJwtToken(string userId, string email, string role)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTestSettings.SecretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim("UserType", role)
        };

        var token = new JwtSecurityToken(
            issuer: JwtTestSettings.Issuer,
            audience: JwtTestSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Creates an Authorization header with a Bearer token.
    /// </summary>
    public static AuthenticationHeaderValue CreateAuthHeader(string userId, string email, string role)
    {
        var token = GenerateJwtToken(userId, email, role);
        return new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Adds authentication header to HttpClient for specified role.
    /// </summary>
    public static void AuthenticateAs(this HttpClient client, string userId, string email, string role)
    {
        client.DefaultRequestHeaders.Authorization = CreateAuthHeader(userId, email, role);
    }
}
