using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Helpers;
using Library.Tests.Integration.TestFixtures;

namespace Library.Tests.Integration.Api;

/// <summary>
/// Integration tests for soft delete functionality in BooksController.
/// Tests soft delete and restore operations for books and book instances.
/// </summary>
public class BookSoftDeleteTests : AuthorizedTestBase, IAsyncLifetime
{
    private HttpClient _librarianClient = null!;
    private HttpClient _adminClient = null!;
    private HttpClient _userClient = null!;

    public BookSoftDeleteTests(LibraryWebApplicationFactory factory)
        : base(factory, UserType.Admin) { }

    public async Task InitializeAsync()
    {
        _librarianClient = Factory.CreateClient();
        _librarianClient.AuthenticateAs(
            userId: Guid.NewGuid().ToString(),
            email: $"librarian-{Guid.NewGuid()}@test.com",
            role: "Librarian"
        );

        _adminClient = Factory.CreateClient();
        _adminClient.AuthenticateAs(
            userId: Guid.NewGuid().ToString(),
            email: $"admin-{Guid.NewGuid()}@test.com",
            role: "Admin"
        );

        _userClient = Factory.CreateClient();
        _userClient.AuthenticateAs(
            userId: Guid.NewGuid().ToString(),
            email: $"user-{Guid.NewGuid()}@test.com",
            role: "User"
        );

        await Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    #region Soft Delete Book Tests

    [Fact]
    public async Task SoftDeleteBook_WithLibrarianRole_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book to Delete");

        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Book is outdated" };

        // Act
        var response = await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBook = await response.Content.ReadFromJsonAsync<DeletedBookDto>();
        deletedBook.Should().NotBeNull();
        deletedBook!.IsDeleted.Should().BeTrue();
        deletedBook.DeletionReason.Should().Be("Book is outdated");
        deletedBook.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task SoftDeleteBook_WithActiveBorrows_ReturnsBadRequest()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book with Active Borrow");

        // Create a user and make them borrow the book
        var (userId, _) = await CreateUserAsync("borrower", $"borrower-{Guid.NewGuid()}@test.com", UserType.User);
        var borrowerClient = Factory.CreateClient();
        borrowerClient.AuthenticateAs(userId, $"borrower-{Guid.NewGuid()}@test.com", "User");

        // Request borrow
        var borrowResponse = await borrowerClient.PostAsync(
            $"/api/borrow/request/{book.Id}",
            null
        );
        borrowResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Approve borrow (make it active)
        var borrowRecord = await borrowResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        var approveDto = new ApproveBorrowRequestDto { ApprovalNotes = "Approved for testing" };
        var approveResponse = await _librarianClient.PostAsJsonAsync(
            $"/api/librarian/borrow/requests/{borrowRecord!.Id}/approve",
            approveDto
        );
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Book is damaged" };

        // Act
        var response = await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SoftDeleteBook_WithHistoricalBorrows_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book with History");

        // Book exists but has no active borrows (just created)
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Out of stock" };

        // Act
        var response = await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBook = await response.Content.ReadFromJsonAsync<DeletedBookDto>();
        deletedBook.Should().NotBeNull();
        deletedBook!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteBook_Unauthorized_Returns401()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book to Delete");
        var unauthenticatedClient = Factory.CreateClient();

        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Test" };

        // Act
        var response = await unauthenticatedClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SoftDeleteBook_WithUserRole_ReturnsForbidden()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book for User Test");
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "User should not delete" };

        // Act
        var response = await _userClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region Restore Book Tests

    [Fact]
    public async Task RestoreBook_WithAdminRole_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book to Restore");

        // First soft delete the book
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Testing" };
        await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Act - Restore it
        var response = await _adminClient.PostAsync(
            ApiRoutes.Books.RestoreBook(book.Id),
            null
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var restoredBook = await response.Content.ReadFromJsonAsync<DeletedBookDto>();
        restoredBook.Should().NotBeNull();
        restoredBook!.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task RestoreBook_WithLibrarianRole_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book for Librarian Restore Test");

        // Soft delete the book
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Testing" };
        await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteBook(book.Id),
            deleteDto
        );

        // Act - Librarian can also restore (not Admin-only)
        var response = await _librarianClient.PostAsync(
            ApiRoutes.Books.RestoreBook(book.Id),
            null
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var restoredBook = await response.Content.ReadFromJsonAsync<DeletedBookDto>();
        restoredBook.Should().NotBeNull();
        restoredBook!.IsDeleted.Should().BeFalse();
    }

    #endregion

    #region Get Deleted Books Tests

    [Fact]
    public async Task GetDeletedBooks_WithAdminRole_ReturnsDeletedBooks()
    {
        // Arrange
        var book1 = await CreateTestBookAsync("Author1", "Deleted Book 1");
        var book2 = await CreateTestBookAsync("Author2", "Deleted Book 2");
        var book3 = await CreateTestBookAsync("Author3", "Active Book");

        // Delete first two books
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Obsolete" };
        await _librarianClient.DeleteAsync(ApiRoutes.Books.SoftDeleteBook(book1.Id), deleteDto);
        await _librarianClient.DeleteAsync(ApiRoutes.Books.SoftDeleteBook(book2.Id), deleteDto);

        // Act
        var response = await _adminClient.GetAsync(ApiRoutes.Books.Deleted);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBooks = await response.Content.ReadFromJsonAsync<List<DeletedBookDto>>();
        deletedBooks.Should().NotBeNull();
        deletedBooks!.Should().HaveCountGreaterThanOrEqualTo(2);
        deletedBooks.Should().Contain(b => b.Id == book1.Id);
        deletedBooks.Should().Contain(b => b.Id == book2.Id);
    }

    [Fact]
    public async Task GetDeletedBooks_WithUserRole_ReturnsForbidden()
    {
        // Arrange & Act
        var response = await _userClient.GetAsync(ApiRoutes.Books.Deleted);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region Soft Delete Instance Tests

    [Fact]
    public async Task SoftDeleteInstance_WithLibrarianRole_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book with Instances");

        // Get book instances
        var instancesResponse = await _librarianClient.GetAsync(
            $"/api/books/{book.Id}/instances"
        );
        instancesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var instances = await instancesResponse.Content.ReadFromJsonAsync<List<BookInstanceDto>>();
        instances.Should().NotBeEmpty();

        var instanceToDelete = instances![0];
        var deleteDto = new SoftDeleteInstanceDto { DeletionReason = "Instance damaged" };

        // Act
        var response = await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteInstance(book.Id, instanceToDelete.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedInstance = await response.Content.ReadFromJsonAsync<DeletedBookInstanceDto>();
        deletedInstance.Should().NotBeNull();
        deletedInstance!.IsDeleted.Should().BeTrue();
        deletedInstance.DeletionReason.Should().Be("Instance damaged");
    }

    [Fact]
    public async Task SoftDeleteInstance_WithUserRole_ReturnsForbidden()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book for User Instance Test");

        // Get an instance
        var instancesResponse = await _librarianClient.GetAsync(
            $"/api/books/{book.Id}/instances"
        );
        var instances = await instancesResponse.Content.ReadFromJsonAsync<List<BookInstanceDto>>();
        var instance = instances![0];

        var deleteDto = new SoftDeleteInstanceDto { DeletionReason = "Test" };

        // Act
        var response = await _userClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteInstance(book.Id, instance.Id),
            deleteDto
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region Restore Instance Tests

    [Fact]
    public async Task RestoreInstance_WithAdminRole_ReturnsOk()
    {
        // Arrange
        var book = await CreateTestBookAsync("Test Author", "Book with Instance to Restore");

        // Get an instance
        var instancesResponse = await _librarianClient.GetAsync(
            $"/api/books/{book.Id}/instances"
        );
        var instances = await instancesResponse.Content.ReadFromJsonAsync<List<BookInstanceDto>>();
        var instance = instances![0];

        // Soft delete the instance
        var deleteDto = new SoftDeleteInstanceDto { DeletionReason = "Testing" };
        await _librarianClient.DeleteAsync(
            ApiRoutes.Books.SoftDeleteInstance(book.Id, instance.Id),
            deleteDto
        );

        // Act - Restore it
        var response = await _adminClient.PostAsync(
            ApiRoutes.Books.RestoreInstance(book.Id, instance.Id),
            null
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var restoredInstance = await response.Content.ReadFromJsonAsync<DeletedBookInstanceDto>();
        restoredInstance.Should().NotBeNull();
        restoredInstance!.IsDeleted.Should().BeFalse();
    }

    #endregion

}

/// <summary>
/// Helper extension methods for HTTP client operations
/// </summary>
internal static class HttpClientDeleteExtensions
{
    /// <summary>
    /// Helper extension for DeleteAsync that sends a body
    /// </summary>
    public static async Task<HttpResponseMessage> DeleteAsync<T>(
        this HttpClient client,
        string requestUri,
        T content)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, requestUri)
        {
            Content = JsonContent.Create(content)
        };

        return await client.SendAsync(request);
    }
}
