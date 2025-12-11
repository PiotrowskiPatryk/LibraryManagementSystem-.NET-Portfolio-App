using System.Net.Http.Json;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Helpers;

namespace Library.Tests.Integration.TestFixtures;

/// <summary>
/// Base class for authorization tests.
/// Handles user creation and authentication setup.
/// </summary>
public abstract class AuthorizedTestBase : IClassFixture<LibraryWebApplicationFactory>
{
    protected readonly HttpClient Client;
    protected readonly LibraryWebApplicationFactory Factory;
    protected string UserId { get; private set; } = string.Empty;
    protected string Email { get; private set; } = string.Empty;
    protected UserType UserType { get; private set; }

    protected AuthorizedTestBase(LibraryWebApplicationFactory factory, UserType userType)
    {
        Factory = factory;
        Client = factory.CreateClient();
        UserType = userType;
    }

    /// <summary>
    /// Creates and authenticates a user for the test.
    /// Uses unique username/email to avoid conflicts in shared database.
    /// </summary>
    protected async Task<(string UserId, string Email)> CreateAndAuthenticateUserAsync(
        string userName,
        string email,
        UserType userType,
        string? password = null)
    {
        var uniqueEmail = $"{Guid.NewGuid()}@test.com";
        var uniqueUserName = $"{userName}_{Guid.NewGuid().ToString()[..8]}";

        var registerDto = TestDataBuilder.CreateRegisterDto(uniqueUserName, uniqueEmail, password ?? "TestPassword123!@#");
        var response = await Client.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Failed to register user {uniqueEmail}: {response.StatusCode}. Error: {errorContent}");
        }

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        if (authResponse == null)
        {
            throw new InvalidOperationException("Failed to deserialize auth response");
        }

        // Update user role if not User (requires admin privileges)
        if (userType != UserType.User)
        {
            await PromoteUserAsync(authResponse.UserId, userType);
        }

        // Re-authenticate with correct role
        Client.DefaultRequestHeaders.Clear();
        Client.AuthenticateAs(authResponse.UserId, uniqueEmail, userType.ToString());

        UserId = authResponse.UserId;
        Email = uniqueEmail;

        return (authResponse.UserId, uniqueEmail);
    }

    /// <summary>
    /// Creates a user WITHOUT changing the current Client's authentication.
    /// Useful when tests need to create other users while maintaining their own auth.
    /// </summary>
    protected async Task<(string UserId, string Email)> CreateUserAsync(
        string userName,
        string email,
        UserType userType,
        string? password = null)
    {
        var tempClient = Factory.CreateClient();
        var uniqueEmail = $"{Guid.NewGuid()}@test.com";
        var uniqueUserName = $"{userName}_{Guid.NewGuid().ToString()[..8]}";

        var registerDto = TestDataBuilder.CreateRegisterDto(uniqueUserName, uniqueEmail, password ?? "TestPassword123!@#");
        var response = await tempClient.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Failed to register user {uniqueEmail}: {response.StatusCode}. Error: {errorContent}");
        }

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        if (authResponse == null)
        {
            throw new InvalidOperationException("Failed to deserialize auth response");
        }

        // Promote to higher role if needed
        if (userType != UserType.User)
        {
            await PromoteUserAsync(authResponse.UserId, userType);
        }

        return (authResponse.UserId, uniqueEmail);
    }

    /// <summary>
    /// Promotes a user to a higher role (requires admin client).
    /// </summary>
    private async Task PromoteUserAsync(string userId, UserType targetType)
    {
        var adminClient = Factory.CreateClient();
        adminClient.AuthenticateAs("system-admin", "admin@system.com", "Admin");

        var updateDto = new UpdateUserRoleDto { UserType = targetType };
        await adminClient.PutAsJsonAsync(ApiRoutes.Admin.UpdateUserRole(userId), updateDto);
    }

    /// <summary>
    /// Creates a test book using a librarian client.
    /// </summary>
    protected async Task<BookDto> CreateTestBookAsync(
        string name = "Test Author",
        string title = "Test Book",
        string genre = "Fiction",
        int totalCopies = 5)
    {
        var librarianClient = Factory.CreateClient();
        librarianClient.AuthenticateAs("test-librarian", "librarian@test.com", "Librarian");

        var createDto = new CreateBookDto
        {
            Name = name,
            Title = title,
            Genre = genre,
            Description = "Test book description",
            TotalCopies = totalCopies
        };

        var response = await librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, createDto);
        response.EnsureSuccessStatusCode();

        var book = await response.Content.ReadFromJsonAsync<BookDto>();
        return book ?? throw new InvalidOperationException("Failed to create test book");
    }
}
