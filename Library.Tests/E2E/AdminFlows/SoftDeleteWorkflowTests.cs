using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E.AdminFlows;

/// <summary>
/// E2E tests for soft delete workflows (Task 19).
/// Tests complete soft delete scenarios from user and librarian perspectives.
/// </summary>
[Collection("SoftDeleteWorkflow")]
public class SoftDeleteWorkflowTests : IAsyncLifetime
{
    private readonly LibraryWebApplicationFactory _factory;
    private readonly HttpClient _userClient;
    private readonly HttpClient _librarianClient;
    private readonly HttpClient _adminClient;
    private string _userId = string.Empty;
    private string _librarianId = string.Empty;
    private string _adminId = string.Empty;

    public SoftDeleteWorkflowTests()
    {
        _factory = new LibraryWebApplicationFactory();
        _userClient = _factory.CreateClient();
        _librarianClient = _factory.CreateClient();
        _adminClient = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _userClient?.Dispose();
        _librarianClient?.Dispose();
        _adminClient?.Dispose();
        await _factory.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        // Register and authenticate a regular user
        var userRegisterDto = TestDataBuilder.CreateRegisterDto("softdeleteuser", "softdeleteuser@test.com");
        var userRegResponse = await _userClient.PostAsJsonAsync(ApiRoutes.Auth.Register, userRegisterDto);
        var userAuthResponse = await userRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _userId = userAuthResponse!.UserId;
        _userClient.AuthenticateAs(_userId, userAuthResponse.Email, nameof(UserType.User));

        // Register and authenticate a librarian
        var librarianRegisterDto = TestDataBuilder.CreateRegisterDto("softdeletelibrarian", "softdeletelibrarian@test.com");
        var libRegResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Auth.Register, librarianRegisterDto);
        var libAuthResponse = await libRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _librarianId = libAuthResponse!.UserId;
        _librarianClient.AuthenticateAs(_librarianId, libAuthResponse.Email, nameof(UserType.Librarian));

        // Register and authenticate an admin
        var adminRegisterDto = TestDataBuilder.CreateRegisterDto("softdeleteadmin", "softdeleteadmin@test.com");
        var adminRegResponse = await _adminClient.PostAsJsonAsync(ApiRoutes.Auth.Register, adminRegisterDto);
        var adminAuthResponse = await adminRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _adminId = adminAuthResponse!.UserId;
        _adminClient.AuthenticateAs(_adminId, adminAuthResponse.Email, nameof(UserType.Admin));
    }

    /// <summary>
    /// Test: Librarian deletes a book, admin views deleted books, and restores it.
    /// Verifies that deleted books are hidden from users but visible to admins.
    /// </summary>
    [Fact]
    public async Task SoftDeleteWorkflow_LibrarianDeletesBook_AdminRestores_Success()
    {
        // Step 1: Librarian creates a book
        var bookDto = new CreateBookDto
        {
            Name = "Author for Deletion",
            Title = "Book to be Deleted",
            Genre = "Fiction",
            TotalCopies = 3
        };

        var createResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var book = await createResponse.Content.ReadFromJsonAsync<BookDto>();
        book.Should().NotBeNull();
        var bookId = book!.Id;

        // Verify book is in catalog
        var catalogResponse = await _userClient.GetAsync(ApiRoutes.Books.Search);
        catalogResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var catalogBooks = await catalogResponse.Content.ReadFromJsonAsync<List<BookDto>>();
        catalogBooks.Should().Contain(b => b.Id == bookId);

        // Step 2: Librarian soft deletes the book
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Book is out of print" };
        var request = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteBook(bookId))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse = await _librarianClient.SendAsync(request);
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBook = await deleteResponse.Content.ReadFromJsonAsync<DeletedBookDto>();
        deletedBook.Should().NotBeNull();
        deletedBook!.IsDeleted.Should().BeTrue();

        // Step 3: Verify book is no longer in user's catalog
        var catalogAfterDelete = await _userClient.GetAsync(ApiRoutes.Books.Search);
        catalogAfterDelete.StatusCode.Should().Be(HttpStatusCode.OK);
        var booksAfterDelete = await catalogAfterDelete.Content.ReadFromJsonAsync<List<BookDto>>();
        booksAfterDelete.Should().NotContain(b => b.Id == bookId);

        // Step 4: Admin views deleted books
        var deletedBooksResponse = await _adminClient.GetAsync(ApiRoutes.Books.Deleted);
        deletedBooksResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBooks = await deletedBooksResponse.Content.ReadFromJsonAsync<List<DeletedBookDto>>();
        deletedBooks.Should().Contain(b => b.Id == bookId && b.IsDeleted);

        // Step 5: Admin restores the book
        var restoreResponse = await _adminClient.PostAsync(ApiRoutes.Books.RestoreBook(bookId), null);
        restoreResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var restoredBook = await restoreResponse.Content.ReadFromJsonAsync<DeletedBookDto>();
        restoredBook.Should().NotBeNull();
        restoredBook!.IsDeleted.Should().BeFalse();

        // Step 6: Verify book is back in user's catalog
        var catalogAfterRestore = await _userClient.GetAsync(ApiRoutes.Books.Search);
        catalogAfterRestore.StatusCode.Should().Be(HttpStatusCode.OK);
        var booksAfterRestore = await catalogAfterRestore.Content.ReadFromJsonAsync<List<BookDto>>();
        booksAfterRestore.Should().Contain(b => b.Id == bookId);
    }

    /// <summary>
    /// Test: Cannot delete a book with active borrows, but can delete after return and confirmation.
    /// </summary>
    [Fact]
    public async Task SoftDeleteWorkflow_CannotDeleteBookWithActiveBorrow_SucceedsAfterReturn()
    {
        // Step 1: Librarian creates a book
        var bookDto = new CreateBookDto
        {
            Name = "Author for Borrow",
            Title = "Book with Active Borrow",
            Genre = "Fiction",
            TotalCopies = 1
        };

        var createResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var book = await createResponse.Content.ReadFromJsonAsync<BookDto>();
        var bookId = book!.Id;

        // Step 2: User requests to borrow the book
        var borrowResponse = await _userClient.PostAsync(ApiRoutes.Borrow.RequestBorrow(bookId), null);
        borrowResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var borrowRecord = await borrowResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        borrowRecord.Should().NotBeNull();

        // Step 3: Librarian approves the borrow
        var approveDto = new ApproveBorrowRequestDto { ApprovalNotes = "Approved" };
        var approveResponse = await _librarianClient.PostAsJsonAsync(
            ApiRoutes.Librarian.ApproveBorrow(borrowRecord!.Id),
            approveDto
        );
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 4: Try to soft delete (should fail - active borrow)
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Out of stock" };
        var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteBook(bookId))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse = await _librarianClient.SendAsync(deleteRequest);
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Step 5: User returns the book
        var returnResponse = await _userClient.PostAsync(ApiRoutes.Borrow.ReturnBook(borrowRecord.Id), null);
        returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 6: Librarian confirms return
        var confirmDto = new ConfirmReturnDto { ReturnNotes = "Book returned in good condition" };
        var confirmResponse = await _librarianClient.PostAsJsonAsync(
            ApiRoutes.Librarian.ConfirmReturn(borrowRecord.Id),
            confirmDto
        );
        confirmResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 7: Now soft delete should succeed
        var deleteRequest2 = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteBook(bookId))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse2 = await _librarianClient.SendAsync(deleteRequest2);
        deleteResponse2.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBook = await deleteResponse2.Content.ReadFromJsonAsync<DeletedBookDto>();
        deletedBook.Should().NotBeNull();
        deletedBook!.IsDeleted.Should().BeTrue();
    }

    /// <summary>
    /// Test: Deleted books are not visible to users, but admins can see all deleted books.
    /// </summary>
    [Fact]
    public async Task SoftDeleteWorkflow_DeletedBookNotVisibleToUsers_OnlyAdminSees()
    {
        // Step 1: Librarian creates a book
        var bookDto = new CreateBookDto
        {
            Name = "Hidden Book Author",
            Title = "Hidden Book",
            Genre = "Mystery",
            TotalCopies = 2
        };

        var createResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var book = await createResponse.Content.ReadFromJsonAsync<BookDto>();
        var bookId = book!.Id;

        // Step 2: User can see it
        var userSearchBefore = await _userClient.GetAsync(ApiRoutes.Books.Search);
        var booksBefore = await userSearchBefore.Content.ReadFromJsonAsync<List<BookDto>>();
        booksBefore.Should().Contain(b => b.Id == bookId);

        // Step 3: Librarian deletes it
        var deleteDto = new SoftDeleteBookDto { DeletionReason = "Copyright issue" };
        var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteBook(bookId))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse = await _librarianClient.SendAsync(deleteRequest);
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 4: User cannot find it in search
        var userSearchAfter = await _userClient.GetAsync(ApiRoutes.Books.Search);
        var booksAfter = await userSearchAfter.Content.ReadFromJsonAsync<List<BookDto>>();
        booksAfter.Should().NotContain(b => b.Id == bookId);

        // Step 5: Admin can find it in deleted books list
        var adminDeletedResponse = await _adminClient.GetAsync(ApiRoutes.Books.Deleted);
        adminDeletedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedBooks = await adminDeletedResponse.Content.ReadFromJsonAsync<List<DeletedBookDto>>();
        deletedBooks.Should().Contain(b => b.Id == bookId && b.IsDeleted);
    }

    /// <summary>
    /// Test: Soft deleting book instance with active borrow fails, but succeeds for available instances.
    /// </summary>
    [Fact]
    public async Task SoftDeleteInstance_CannotDeleteInstanceWithActiveBorrow_SucceedsForAvailable()
    {
        // Step 1: Librarian creates a book with 2 copies
        var bookDto = new CreateBookDto
        {
            Name = "Multi-Copy Author",
            Title = "Book with Multiple Instances",
            Genre = "Fiction",
            TotalCopies = 2
        };

        var createResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var book = await createResponse.Content.ReadFromJsonAsync<BookDto>();
        var bookId = book!.Id;

        // Step 2: Get instances
        var instancesResponse = await _librarianClient.GetAsync($"/api/books/{bookId}/instances");
        var instances = await instancesResponse.Content.ReadFromJsonAsync<List<BookInstanceDto>>();
        instances.Should().HaveCount(2);
        var instance1 = instances![0];
        var instance2 = instances[1];

        // Step 3: User borrows instance 1
        var borrowResponse = await _userClient.PostAsync(ApiRoutes.Borrow.RequestBorrow(bookId), null);
        var borrowRecord = await borrowResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        var approveDto = new ApproveBorrowRequestDto { ApprovalNotes = "Approved" };
        await _librarianClient.PostAsJsonAsync(
            ApiRoutes.Librarian.ApproveBorrow(borrowRecord!.Id),
            approveDto
        );

        // Step 4: Try to soft delete instance1 (borrowed) - should fail
        var deleteDto = new SoftDeleteInstanceDto { DeletionReason = "Damaged" };
        var deleteRequest1 = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteInstance(bookId, instance1.Id))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse1 = await _librarianClient.SendAsync(deleteRequest1);
        deleteResponse1.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Step 5: Soft delete instance2 (available) - should succeed
        var deleteRequest2 = new HttpRequestMessage(HttpMethod.Delete, ApiRoutes.Books.SoftDeleteInstance(bookId, instance2.Id))
        {
            Content = JsonContent.Create(deleteDto)
        };
        var deleteResponse2 = await _librarianClient.SendAsync(deleteRequest2);
        deleteResponse2.StatusCode.Should().Be(HttpStatusCode.OK);
        var deletedInstance = await deleteResponse2.Content.ReadFromJsonAsync<DeletedBookInstanceDto>();
        deletedInstance.Should().NotBeNull();
        deletedInstance!.IsDeleted.Should().BeTrue();
    }

    /// <summary>
    /// Helper to post with DTO when extension methods aren't available
    /// </summary>
    private static async Task<HttpResponseMessage> PostAsJsonWithDto<T>(HttpClient client, string url, T dto)
    {
        return await client.PostAsJsonAsync(url, dto);
    }
}
