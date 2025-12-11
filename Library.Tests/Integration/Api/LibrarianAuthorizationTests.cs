using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.Integration.Api;

public class LibrarianAuthorizationTests : AuthorizedTestBase, IAsyncLifetime
{
    public LibrarianAuthorizationTests(LibraryWebApplicationFactory factory)
        : base(factory, UserType.Librarian) { }

    public async Task InitializeAsync()
    {
        await CreateAndAuthenticateUserAsync("librarian", "librarian@test.com", UserType.Librarian);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Librarian_GetMyActiveBorrows_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.MyBooks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_CreateBook_ReturnsSuccess()
    {
        var createBookDto = new CreateBookDto
        {
            Name = "Librarian Author",
            Title = "Librarian Book",
            Genre = "Fiction",
            TotalCopies = 10
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Books.Base, createBookDto);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Librarian_UpdateBook_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync("Original Title");
        var updateBookDto = new UpdateBookDto { Title = "Updated Title" };

        var response = await Client.PutAsJsonAsync(ApiRoutes.Books.ById(book.Id), updateBookDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_DeleteBook_WithoutActiveBorrows_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync("Book to Delete");

        var response = await Client.DeleteAsync(ApiRoutes.Books.ById(book.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_GetAllLentBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.LentBooks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_GetOverdueBooks_ReturnsSuccess()
    {
        var response = await Client.GetAsync(ApiRoutes.Borrow.Overdue);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_RequestBorrow_ReturnsSuccess()
    {
        var book = await CreateTestBookAsync();

        var response = await Client.PostAsync(ApiRoutes.Borrow.RequestBorrow(book.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Librarian_GetAllUsers_ReturnsForbidden()
    {
        var response = await Client.GetAsync(ApiRoutes.Admin.Users);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Librarian_CreateLibrarian_ReturnsForbidden()
    {
        var createDto = new CreateLibrarianDto
        {
            UserName = "newlib",
            Email = "newlib@test.com",
            Password = "Pass123!@#"
        };

        var response = await Client.PostAsJsonAsync(ApiRoutes.Admin.Librarians, createDto);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
