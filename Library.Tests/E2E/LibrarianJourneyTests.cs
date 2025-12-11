using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E;

public class LibrarianJourneyTests : IClassFixture<LibraryWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly LibraryWebApplicationFactory _factory;
    private string _librarianId = string.Empty;

    public LibrarianJourneyTests(LibraryWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        var registerDto = TestDataBuilder.CreateRegisterDto("librarian", "librarian@test.com");
        var registerResponse = await _client.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);
        var authResponse = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();

        _librarianId = authResponse!.UserId;
        _client.AuthenticateAs(_librarianId, authResponse.Email, UserType.Librarian.ToString());
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CompleteLibrarianJourney_CreateBookManageLending()
    {
        var createBookDto = new CreateBookDto
        {
            Name = "Librarian Test Author",
            Title = "Librarian Test Book",
            Genre = "Fiction",
            TotalCopies = 10
        };

        var createResponse = await _client.PostAsJsonAsync(ApiRoutes.Books.Base, createBookDto);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdBook = await createResponse.Content.ReadFromJsonAsync<BookDto>();

        var updateDto = new UpdateBookDto { TotalCopies = 15 };
        var updateResponse = await _client.PutAsJsonAsync(ApiRoutes.Books.ById(createdBook!.Id), updateDto);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var lentBooksResponse = await _client.GetAsync(ApiRoutes.Borrow.LentBooks);
        lentBooksResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LibrarianJourney_CreateMultipleBooksAndManageCatalog()
    {
        var books = new[]
        {
            new CreateBookDto { Name = "Author1", Title = "Book1", Genre = "Fiction", TotalCopies = 5 },
            new CreateBookDto { Name = "Author2", Title = "Book2", Genre = "Science", TotalCopies = 3 }
        };

        foreach (var bookDto in books)
        {
            var response = await _client.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
            response.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var catalogResponse = await _client.GetAsync(ApiRoutes.Books.Base);
        catalogResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LibrarianJourney_ViewOverdueBooks()
    {
        var overdueResponse = await _client.GetAsync(ApiRoutes.Borrow.Overdue);
        overdueResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
