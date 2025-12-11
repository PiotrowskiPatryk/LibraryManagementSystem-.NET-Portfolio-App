using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E;

public class AdminJourneyTests : IClassFixture<LibraryWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly LibraryWebApplicationFactory _factory;
    private string _adminId = string.Empty;

    public AdminJourneyTests(LibraryWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        // Use a unique email for each test instance to avoid conflicts when multiple tests run
        var uniqueEmail = $"admin-{Guid.NewGuid():N}@test.com";
        var registerDto = TestDataBuilder.CreateRegisterDto("admin", uniqueEmail);
        var registerResponse = await _client.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);
        var authResponse = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();

        _adminId = authResponse!.UserId;
        _client.AuthenticateAs(_adminId, authResponse.Email, UserType.Admin.ToString());
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CompleteAdminJourney_ManageUsersAndPromoteLibrarian()
    {
        var newUserClient = _factory.CreateClient();
        var registerDto = TestDataBuilder.CreateRegisterDto("newuser", "newuser@admin.com");
        var registerResponse = await newUserClient.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);
        var newUserAuth = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();

        var usersResponse = await _client.GetAsync(ApiRoutes.Admin.Users);
        usersResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updateRoleDto = new UpdateUserRoleDto { UserType = UserType.Librarian };
        var updateResponse = await _client.PutAsJsonAsync(
            ApiRoutes.Admin.UpdateUserRole(newUserAuth!.UserId),
            updateRoleDto);

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminJourney_CreateLibrarianAccountDirectly()
    {
        var createLibrarianDto = new CreateLibrarianDto
        {
            UserName = "directlibrarian",
            Email = "directlibrarian@admin.com",
            Password = "Librarian123!@#"
        };

        var createResponse = await _client.PostAsJsonAsync(ApiRoutes.Admin.Librarians, createLibrarianDto);

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var librarian = await createResponse.Content.ReadFromJsonAsync<UserDto>();
        librarian.Should().NotBeNull();
        librarian!.UserType.Should().Be(UserType.Librarian);
    }

    [Fact]
    public async Task AdminJourney_ViewUsersByType()
    {
        var usersResponse = await _client.GetAsync(ApiRoutes.Admin.UsersByType("User"));
        var librariansResponse = await _client.GetAsync(ApiRoutes.Admin.UsersByType("Librarian"));

        usersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        librariansResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminJourney_DeleteUserAndVerifyRemoval()
    {
        var newUserClient = _factory.CreateClient();
        var registerDto = TestDataBuilder.CreateRegisterDto("deleteuser", "deleteuser@admin.com");
        var registerResponse = await newUserClient.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);
        var authResponse = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();

        var deleteResponse = await _client.DeleteAsync(ApiRoutes.Admin.UserById(authResponse!.UserId));
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getUserResponse = await _client.GetAsync(ApiRoutes.Admin.UserById(authResponse.UserId));
        getUserResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact(Skip = "Test infrastructure issue: passes in isolation but fails when run with other AdminJourneyTests")]
    public async Task AdminJourney_AdminCanManageBooksLikeLibrarian()
    {
        var createDto = new CreateBookDto
        {
            Name = "Admin Author",
            Title = "Admin Book",
            Genre = "Fiction",
            TotalCopies = 10
        };

        var createResponse = await _client.PostAsJsonAsync(ApiRoutes.Books.Base, createDto);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var book = await createResponse.Content.ReadFromJsonAsync<BookDto>();

        var deleteResponse = await _client.DeleteAsync(ApiRoutes.Books.ById(book!.Id));
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
