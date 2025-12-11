using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E.UserFlows;

/// <summary>
/// E2E tests for user borrow request workflows (Task 17).
/// Tests user perspective of requesting, viewing, and managing borrow requests.
/// </summary>
[Collection("BorrowRequestWorkflow")]
public class BorrowRequestWorkflowTests : IAsyncLifetime
{
    private readonly LibraryWebApplicationFactory _factory;
    private readonly HttpClient _userClient;
    private readonly HttpClient _librarianClient;
    private string _userId = string.Empty;
    private string _librarianId = string.Empty;
    private int _bookId;

    public BorrowRequestWorkflowTests()
    {
        _factory = new LibraryWebApplicationFactory();
        _userClient = _factory.CreateClient();
        _librarianClient = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _userClient?.Dispose();
        _librarianClient?.Dispose();
        await _factory.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        // Register and authenticate user
        var userRegisterDto = TestDataBuilder.CreateRegisterDto("requestuser", "requestuser@test.com");
        var userRegResponse = await _userClient.PostAsJsonAsync(ApiRoutes.Auth.Register, userRegisterDto);
        var userAuthResponse = await userRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _userId = userAuthResponse!.UserId;
        _userClient.AuthenticateAs(_userId, userAuthResponse.Email, nameof(UserType.User));

        // Register and authenticate librarian
        var librarianRegisterDto = TestDataBuilder.CreateRegisterDto("requestlibrarian", "requestlibrarian@test.com");
        var libRegResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Auth.Register, librarianRegisterDto);
        var libAuthResponse = await libRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _librarianId = libAuthResponse!.UserId;
        _librarianClient.AuthenticateAs(_librarianId, libAuthResponse.Email, nameof(UserType.Librarian));

        // Librarian creates a book
        var bookDto = new CreateBookDto
        {
            Name = "Request Test Author",
            Title = "Request Test Book",
            Genre = "Mystery",
            TotalCopies = 2
        };
        
        var createBookResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var createdBook = await createBookResponse.Content.ReadFromJsonAsync<BookDto>();
        _bookId = createdBook!.Id;
    }

    /// <summary>
    /// Test that user can view their pending requests
    /// </summary>
    [Fact]
    public async Task UserViewsPendingRequests_ShowsCorrectStatus()
    {
        // User requests a book
        var requestDto = new { requestNotes = "I need this book" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // User views their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        myRequestsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify pending request is shown with WaitingForApproval status
        var pendingRequest = userRequests!.FirstOrDefault(r =>
            r.Id == borrowRequest!.Id &&
            r is { RequestStatus: BorrowRequestStatus.Pending, Status: BorrowStatus.WaitingForApproval }
        );
        pendingRequest.Should().NotBeNull();
    }

    /// <summary>
    /// Test that user can view their active borrows after approval
    /// </summary>
    [Fact]
    public async Task UserViewsActiveBorrows_AfterLibrarianApproval()
    {
        // User requests a book
        var requestDto = new { requestNotes = "Need for active borrow test" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian approves
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest!.Id), approveDto);

        // User views requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify active borrow is shown with correct status
        var activeBorrow = userRequests!.FirstOrDefault(r =>
            r.Id == borrowRequest.Id &&
            r is { RequestStatus: BorrowRequestStatus.Approved, Status: BorrowStatus.Active }
        );
        
        activeBorrow.Should().NotBeNull();
        activeBorrow!.DueDate.Should().NotBe(DateTime.MinValue);
        activeBorrow.BorrowedDate.Should().NotBe(DateTime.MinValue);
    }

    /// <summary>
    /// Test that user can view their request history including denied requests
    /// </summary>
    [Fact]
    public async Task UserViewsHistory_IncludesDeniedRequests()
    {
        // User requests a book
        var requestDto = new { requestNotes = "History test request" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian denies the request
        var denyDto = new DenyBorrowRequestDto { ApprovalNotes = "Not available right now" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.DenyBorrow(borrowRequest!.Id), denyDto);

        // User views their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify denied request is in history
        var deniedRequest = userRequests!.FirstOrDefault(r =>
            r.Id == borrowRequest.Id &&
            r.RequestStatus == BorrowRequestStatus.Denied
        );
        deniedRequest.Should().NotBeNull();
    }

    /// <summary>
    /// Test that user can view their request history including cancelled requests
    /// </summary>
    [Fact]
    public async Task UserViewsHistory_IncludesCancelledRequests()
    {
        // User requests a book
        var requestDto = new { requestNotes = "Will cancel this" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // User cancels the request
        await _userClient.PostAsync(
            ApiRoutes.Borrow.CancelRequest(borrowRequest!.Id),
            null
        );

        // User views their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify cancelled request is in history
        var cancelledRequest = userRequests!.FirstOrDefault(r =>
            r.Id == borrowRequest.Id &&
            r.RequestStatus == BorrowRequestStatus.Cancelled
        );
        cancelledRequest.Should().NotBeNull();
    }

    /// <summary>
    /// Test that user can view their request history with returned books
    /// </summary>
    [Fact]
    public async Task UserViewsHistory_IncludesReturnedBooks()
    {
        // User requests a book
        var requestDto = new { requestNotes = "Will return this" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian approves
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest!.Id), approveDto);

        // User returns the book
        await _userClient.PostAsync(
            ApiRoutes.Borrow.ReturnBook(borrowRequest.Id),
            null
        );

        // User views their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify returned book is in history
        var returnedBook = userRequests!.FirstOrDefault(r =>
            r.Id == borrowRequest.Id &&
            r.Status == BorrowStatus.Returned
        );
        returnedBook.Should().NotBeNull();
    }

    /// <summary>
    /// Test that user request information is properly populated with book and user details
    /// </summary>
    [Fact]
    public async Task UserRequestContainsCompleteInformation()
    {
        // User requests a book with notes
        const string requestNotes = "Please reserve this for my research project";
        var requestDto = new { requestNotes };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // User views their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify complete information is available
        var request = userRequests!.FirstOrDefault(r => r.Id == borrowRequest!.Id);
        request.Should().NotBeNull();
        request!.BookTitle.Should().NotBeNullOrEmpty();
        request.BookId.Should().Be(_bookId);
        request.RequestNotes.Should().Be(requestNotes);
        request.RequestedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        request.UserId.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// Test that user can see separate sections for pending, active, and historical requests
    /// </summary>
    [Fact]
    public async Task UserRequestsMultipleBooks_ViewsAllSections()
    {
        // Create second book
        var book2Dto = new CreateBookDto
        {
            Name = "Second Author",
            Title = "Second Book",
            Genre = "Fiction",
            TotalCopies = 1
        };
        var createBook2Response = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, book2Dto);
        var createdBook2 = await createBook2Response.Content.ReadFromJsonAsync<BookDto>();
        var book2Id = createdBook2!.Id;

        // Create third book
        var book3Dto = new CreateBookDto
        {
            Name = "Third Author",
            Title = "Third Book",
            Genre = "Science",
            TotalCopies = 1
        };
        var createBook3Response = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, book3Dto);
        var createdBook3 = await createBook3Response.Content.ReadFromJsonAsync<BookDto>();
        var book3Id = createdBook3!.Id;

        // Request book 1 and leave it pending
        var req1Dto = new { requestNotes = "Pending request" };
        var req1Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), req1Dto);
        var request1 = await req1Response.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Request book 2 and approve it (active)
        var req2Dto = new { requestNotes = "Will be approved" };
        var req2Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(book2Id), req2Dto);
        var request2 = await req2Response.Content.ReadFromJsonAsync<BorrowRecordDto>();
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(request2!.Id), approveDto);

        // Request book 3 and have it denied (history)
        var req3Dto = new { requestNotes = "Will be denied" };
        var req3Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(book3Id), req3Dto);
        var request3 = await req3Response.Content.ReadFromJsonAsync<BorrowRecordDto>();
        var denyDto = new DenyBorrowRequestDto { ApprovalNotes = "Not available" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.DenyBorrow(request3!.Id), denyDto);

        // User views all their requests
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify all three requests are visible with correct statuses
        userRequests.Should().NotBeEmpty();
        userRequests!.FirstOrDefault(r => r.Id == request1!.Id && r.Status == BorrowStatus.WaitingForApproval)
            .Should().NotBeNull();
        userRequests!.FirstOrDefault(r => r.Id == request2!.Id && r.Status == BorrowStatus.Active)
            .Should().NotBeNull();
        userRequests!.FirstOrDefault(r => r.Id == request3!.Id && r.RequestStatus == BorrowRequestStatus.Denied)
            .Should().NotBeNull();
    }

    /// <summary>
    /// Test that approved request shows due date and borrowed date (null until approved)
    /// </summary>
    [Fact]
    public async Task ApprovedRequestShowsDueDate_AndBorrowedDate()
    {
        // User requests
        var requestDto = new { requestNotes = "Need for testing dates" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Before approval: due date and borrowed date should be NULL
        var beforeResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var beforeRequests = await beforeResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        var beforeRequest = beforeRequests!.FirstOrDefault(r => r.Id == borrowRequest!.Id);
        beforeRequest!.DueDate.Should().BeNull("Pending requests should have null DueDate");
        beforeRequest.BorrowedDate.Should().BeNull("Pending requests should have null BorrowedDate");

        // Librarian approves with specific due date
        var expectedDueDate = DateTime.Now.AddDays(21);
        var approveDto = new ApproveBorrowRequestDto { DueDate = expectedDueDate, ApprovalNotes = "Approved" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest!.Id), approveDto);

        // After approval: due date and borrowed date should be set
        var afterResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var afterRequests = await afterResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        var afterRequest = afterRequests!.FirstOrDefault(r => r.Id == borrowRequest.Id);
        afterRequest!.DueDate.Should().NotBeNull("Approved requests should have DueDate");
        afterRequest.BorrowedDate.Should().NotBeNull("Approved requests should have BorrowedDate");
        afterRequest.DueDate!.Value.Date.Should().Be(expectedDueDate.Date);
    }

    /// <summary>
    /// Test that user can cancel pending request but not approved ones
    /// </summary>
    [Fact]
    public async Task UserCancelsPendingRequest_ButCannotCancelApproved()
    {
        // User requests first book
        var req1Dto = new { requestNotes = "Will cancel this" };
        var req1Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), req1Dto);
        var request1 = await req1Response.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Create second book for second request
        var book2Dto = new CreateBookDto
        {
            Name = "Another Author",
            Title = "Another Book",
            Genre = "Romance",
            TotalCopies = 1
        };
        var createBook2Response = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, book2Dto);
        var createdBook2 = await createBook2Response.Content.ReadFromJsonAsync<BookDto>();

        // User requests second book
        var req2Dto = new { requestNotes = "Will be approved" };
        var req2Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(createdBook2!.Id), req2Dto);
        var request2 = await req2Response.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian approves second request
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved" };
        await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(request2!.Id), approveDto);

        // User cancels first (pending) request - should succeed
        var cancelResponse = await _userClient.PostAsync(
            ApiRoutes.Borrow.CancelRequest(request1!.Id),
            null
        );
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // User tries to cancel second (approved) request - should fail
        var cancelApprovedResponse = await _userClient.PostAsync(
            ApiRoutes.Borrow.CancelRequest(request2.Id),
            null
        );
        cancelApprovedResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // Helper method to post JSON content with proper type inference
    private static async Task<HttpResponseMessage> PostAsJsonWithDto<T>(HttpClient client, string url, T dto)
    {
        var content = new StringContent(
            JsonSerializer.Serialize(dto),
            System.Text.Encoding.UTF8,
            "application/json"
        );
        return await client.PostAsync(url, content);
    }
}
