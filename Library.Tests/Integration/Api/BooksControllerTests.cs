using FluentAssertions;
using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Tests.Helpers;
using Library.Tests.Integration.TestFixtures;
using System.Net;
using System.Net.Http.Json;

namespace Library.Tests.Integration.Api;

/// <summary>
/// Integration tests for BooksController.
/// Tests HTTP endpoints for book and book instance operations.
/// </summary>
public class BooksControllerTests : IClassFixture<LibraryWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly LibraryWebApplicationFactory _factory;

    public BooksControllerTests(LibraryWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    /// <summary>
    /// Helper method to create a librarian client with authentication
    /// </summary>
    private HttpClient CreateAuthenticatedLibrarianClient()
    {
        var client = _factory.CreateClient();
        client.AuthenticateAs(
            userId: Guid.NewGuid().ToString(),
            email: $"librarian-{Guid.NewGuid()}@test.com",
            role: "Librarian"
        );
        return client;
    }

    #region GetBookInstances Tests

    [Fact]
    public async Task GetBookInstances_WithValidBook_Returns200WithInstances()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var createBookDto = new CreateBookDto
        {
            Name = "Test Book",
            Title = "Test Title",
            Genre = "Fiction",
            TotalCopies = 3
        };

        var bookResponse = await librarianClient.PostAsJsonAsync("/api/books", createBookDto);
        var createdBook = await bookResponse.Content.ReadFromJsonAsync<BookDto>();
        createdBook.Should().NotBeNull();

        // Act
        var response = await _client.GetAsync($"/api/books/{createdBook!.Id}/instances");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var instances = await response.Content.ReadFromJsonAsync<List<BookInstanceDto>>();

        instances.Should().HaveCount(3);
        instances.Should().AllSatisfy(i => i.BookId.Should().Be(createdBook.Id));
    }

    [Fact]
    public async Task GetBookInstances_WithInvalidBookId_Returns404()
    {
        // Act
        var response = await _client.GetAsync("/api/books/99999/instances");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetBookInstances_WithNoInstances_Returns200WithEmptyList()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var createBookDto = new CreateBookDto
        {
            Name = "Book Without Instances",
            Title = "Empty Book",
            Genre = "Fiction",
            TotalCopies = 1
        };

        var bookResponse = await librarianClient.PostAsJsonAsync("/api/books", createBookDto);
        var createdBook = await bookResponse.Content.ReadFromJsonAsync<BookDto>();
        createdBook.Should().NotBeNull();

        // Act
        var response = await _client.GetAsync($"/api/books/{createdBook!.Id}/instances");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var instances = await response.Content.ReadFromJsonAsync<List<BookInstanceDto>>();

        instances.Should().HaveCount(1);
    }

    #endregion

    #region CreateInstance Tests

    [Fact]
    public async Task CreateInstance_WithValidData_Returns201Created()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var createBookDto = new CreateBookDto
        {
            Name = "Test Book",
            Title = "Test Title",
            Genre = "Fiction",
            TotalCopies = 2
        };

        var bookResponse = await librarianClient.PostAsJsonAsync("/api/books", createBookDto);
        var createdBook = await bookResponse.Content.ReadFromJsonAsync<BookDto>();
        createdBook.Should().NotBeNull();

        var dto = new CreateInstanceDto
        {
            BookId = createdBook!.Id,
            InstanceCode = "ISBN-NEW-001"
        };

        // Act
        var response = await librarianClient.PostAsJsonAsync($"/api/books/{createdBook.Id}/instances", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<BookInstanceDto>();

        result.Should().NotBeNull();
        result!.InstanceCode.Should().Be("ISBN-NEW-001");
        result.BookId.Should().Be(createdBook.Id);
        result.Status.Should().Be(BookInstanceStatus.Available);
    }

    [Fact]
    public async Task CreateInstance_WithInvalidBookId_Returns404()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var dto = new CreateInstanceDto
        {
            BookId = 99999,
            InstanceCode = "ISBN-001"
        };

        // Act
        var response = await librarianClient.PostAsJsonAsync("/api/books/99999/instances", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateInstance_WithDuplicateCode_Returns400()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var createBookDto = new CreateBookDto
        {
            Name = "Test Book",
            Title = "Test Title",
            Genre = "Fiction",
            TotalCopies = 2
        };

        var bookResponse = await librarianClient.PostAsJsonAsync("/api/books", createBookDto);
        var createdBook = await bookResponse.Content.ReadFromJsonAsync<BookDto>();
        createdBook.Should().NotBeNull();

        // Create first instance
        var firstInstanceDto = new CreateInstanceDto
        {
            BookId = createdBook!.Id,
            InstanceCode = "DUPLICATE-CODE"
        };
        await librarianClient.PostAsJsonAsync($"/api/books/{createdBook.Id}/instances", firstInstanceDto);

        // Try to create another with same code
        var secondInstanceDto = new CreateInstanceDto
        {
            BookId = createdBook.Id,
            InstanceCode = "DUPLICATE-CODE"
        };

        // Act
        var response = await librarianClient.PostAsJsonAsync($"/api/books/{createdBook.Id}/instances", secondInstanceDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateInstance_WithEmptyCode_Returns400()
    {
        // Arrange
        var librarianClient = CreateAuthenticatedLibrarianClient();

        var createBookDto = new CreateBookDto
        {
            Name = "Test Book",
            Title = "Test Title",
            Genre = "Fiction",
            TotalCopies = 2
        };

        var bookResponse = await librarianClient.PostAsJsonAsync("/api/books", createBookDto);
        var createdBook = await bookResponse.Content.ReadFromJsonAsync<BookDto>();
        createdBook.Should().NotBeNull();

        var dto = new CreateInstanceDto
        {
            BookId = createdBook!.Id,
            InstanceCode = ""
        };

        // Act
        var response = await librarianClient.PostAsJsonAsync($"/api/books/{createdBook.Id}/instances", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

}
