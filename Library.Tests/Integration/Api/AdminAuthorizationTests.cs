using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.Integration.Api;

public class AdminAuthorizationTests : AuthorizedTestBase, IAsyncLifetime
{
    public AdminAuthorizationTests(LibraryWebApplicationFactory factory)
        : base(factory, UserType.Admin) { }

    public async Task InitializeAsync()
    {
        await CreateAndAuthenticateUserAsync("admin", "admin@test.com", UserType.Admin);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Admin_GetMyActiveBorrows_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.MyBooks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_CreateBook_ReturnsSuccess()
    {
        var createBookDto = new CreateBookDto
        {
            Name = "Admin Author",
            Title = "Admin Book",
            Genre = "Biography",
            TotalCopies = 15
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Books.Base, createBookDto);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_UpdateBook_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync("Original");
        var updateBookDto = new UpdateBookDto { Title = "Admin Updated Title" };

        var response = await Client.PutAsJsonAsync(ApiRoutes.Books.ById(book.Id), updateBookDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_DeleteBook_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync("Admin Delete Book");

        var response = await Client.DeleteAsync(ApiRoutes.Books.ById(book.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_GetAllLentBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.LentBooks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_GetOverdueBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.Overdue);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_GetAllUsers_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.Users);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_GetUserById_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.UserById(UserId));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_GetUsersByType_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.UsersByType("User"));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_UpdateUserRole_ReturnsSuccess()
    {
        var newUser = await CreateUserAsync("changeuser", "change@test.com", UserType.User);
        var updateRoleDto = new UpdateUserRoleDto { UserType = UserType.Librarian };

        var response = await Client.PutAsJsonAsync(ApiRoutes.Admin.UpdateUserRole(newUser.UserId), updateRoleDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_CreateLibrarian_ReturnsSuccess()
    {
        var createLibrarianDto = new CreateLibrarianDto
        {
            UserName = "newlibrarian",
            Email = "newlibrarian@admin.com",
            Password = "Librarian123!@#"
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Admin.Librarians, createLibrarianDto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_DeleteUser_ReturnsSuccess()
    {
        var newUser = await CreateUserAsync("deleteuser", "deleteuser@test.com", UserType.User);

        var response = await Client.DeleteAsync(ApiRoutes.Admin.UserById(newUser.UserId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
