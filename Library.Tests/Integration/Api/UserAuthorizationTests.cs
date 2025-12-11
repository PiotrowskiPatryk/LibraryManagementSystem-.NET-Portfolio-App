using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.Integration.Api;

/// <summary>
/// Authorization tests for User role.
/// Tests that Users can access appropriate endpoints and are denied access to higher-privilege endpoints.
/// </summary>
public class UserAuthorizationTests : AuthorizedTestBase, IAsyncLifetime
{
    public UserAuthorizationTests(LibraryWebApplicationFactory factory)
        : base(factory, UserType.User)
    {
    }

    public async Task InitializeAsync()
    {
        await CreateAndAuthenticateUserAsync("testuser", "testuser@test.com", UserType.User);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    #region User Allowed - Book Browsing (Public Endpoints)

    [Fact]
    public async Task User_GetAllBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Books.Base);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task User_SearchBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync($"{ApiRoutes.Books.Search}?genre=Fiction");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region User Allowed - Borrowing Operations

    [Fact]
    public async Task User_RequestBorrow_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync();

        var response = await Client.PostAsync(ApiRoutes.Borrow.RequestBorrow(book.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task User_GetMyActiveBorrows_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.MyBooks);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task User_GetMyBorrowHistory_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.History);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region User Denied - Book Management (Librarian Only)

    [Fact]
    public async Task User_CreateBook_ReturnsForbidden()
    {
        var createBookDto = new CreateBookDto
        {
            Name = "Test Author",
            Title = "Unauthorized Book",
            Genre = "Fiction",
            TotalCopies = 5
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Books.Base, createBookDto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_UpdateBook_ReturnsForbidden()
    {
        var updateBookDto = new UpdateBookDto { Title = "Updated Title" };

        var response = await Client.PutAsJsonAsync(ApiRoutes.Books.ById(1), updateBookDto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_DeleteBook_ReturnsForbidden()
    {
        var response = await Client.DeleteAsync(ApiRoutes.Books.ById(1));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region User Denied - Lending Oversight (Librarian Only)

    [Fact]
    public async Task User_GetAllLentBooks_ReturnsForbidden()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.LentBooks);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_GetOverdueBooks_ReturnsForbidden()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.Overdue);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region User Denied - User Management (Admin Only)

    [Fact]
    public async Task User_GetAllUsers_ReturnsForbidden()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.Users);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_GetUserById_ReturnsForbidden()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.UserById("some-user-id"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_UpdateUserRole_ReturnsForbidden()
    {
        var updateRoleDto = new UpdateUserRoleDto { UserType = UserType.Librarian };

        var response = await Client.PutAsJsonAsync(
            ApiRoutes.Admin.UpdateUserRole("some-user-id"),
            updateRoleDto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_CreateLibrarian_ReturnsForbidden()
    {
        var createLibrarianDto = new CreateLibrarianDto
        {
            UserName = "newlibrarian",
            Email = "newlibrarian@test.com",
            Password = "Librarian123!@#"
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Admin.Librarians, createLibrarianDto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task User_DeleteUser_ReturnsForbidden()
    {
        var response = await Client.DeleteAsync(ApiRoutes.Admin.UserById("some-user-id"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion
}
