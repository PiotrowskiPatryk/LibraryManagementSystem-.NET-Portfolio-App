namespace Library.Tests.Helpers;

/// <summary>
/// Centralized JWT settings for tests.
/// Used by both TestAuthHelper and WebApplicationFactory to ensure consistency.
/// </summary>
public static class JwtTestSettings
{
    public const string SecretKey = "ThisIsATestSecretKeyForJWTTokenGenerationWithMinimum256Bits";
    public const string Issuer = "LibraryTestIssuer";
    public const string Audience = "LibraryTestAudience";
    public const int ExpirationMinutes = 60;
}
