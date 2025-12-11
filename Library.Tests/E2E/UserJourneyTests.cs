using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E;

public class UserJourneyTests : IClassFixture<LibraryWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly LibraryWebApplicationFactory _factory;

    public UserJourneyTests(LibraryWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CompleteUserJourney_RegisterBrowseBorrowReturnBook()
    {
        var registerDto = TestDataBuilder.CreateRegisterDto("journeyuser", "journey@test.com");
        var registerResponse = await _client.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);
        var authResponse = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();

        _client.AuthenticateAs(authResponse!.UserId, authResponse.Email, "User");

        var booksResponse = await _client.GetAsync(ApiRoutes.Books.Base);
        booksResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var librarianClient = _factory.CreateClient();
        librarianClient.AuthenticateAs("lib-id", "lib@test.com", "Librarian");
        var bookDto = new CreateBookDto
        {
            Name = "Journey Author",
            Title = "Journey Book",
            Genre = "Fiction",
            TotalCopies = 5
        };
        var createBookResponse = await librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var createdBook = await createBookResponse.Content.ReadFromJsonAsync<BookDto>();

        // User requests to borrow the book
        var requestResponse = await _client.PostAsync(ApiRoutes.Borrow.RequestBorrow(createdBook!.Id), null);
        requestResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var requestRecord = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian approves the request
        var approveResponse = await librarianClient.PostAsJsonAsync(ApiRoutes.Librarian.ApproveBorrow(requestRecord!.Id), new { });
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var borrowRecord = await approveResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        var returnResponse = await _client.PostAsync(ApiRoutes.Borrow.ReturnBook(borrowRecord!.Id), null);
        returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var historyResponse = await _client.GetAsync(ApiRoutes.Borrow.History);
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UserJourney_RegisterAndBrowseBooks()
    {
        var registerDto = TestDataBuilder.CreateRegisterDto("browseuser", "browse@test.com");
        var registerResponse = await _client.PostAsJsonAsync(ApiRoutes.Auth.Register, registerDto);

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var booksResponse = await _client.GetAsync(ApiRoutes.Books.Base);
        booksResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UserJourney_SearchForSpecificGenre()
    {
        var response = await _client.GetAsync($"{ApiRoutes.Books.Search}?genre=Fiction");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
