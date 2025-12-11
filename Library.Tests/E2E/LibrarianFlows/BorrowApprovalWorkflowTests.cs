using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Library.DTOs;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;

namespace Library.Tests.E2E.LibrarianFlows;

/// <summary>
/// E2E tests for the librarian borrow approval workflow (Task 17).
/// Tests the complete user journey from requesting books to librarian approval/denial.
/// </summary>
[Collection("BorrowApprovalWorkflow")]
public class BorrowApprovalWorkflowTests : IAsyncLifetime
{
    private readonly LibraryWebApplicationFactory _factory;
    private readonly HttpClient _userClient;
    private readonly HttpClient _librarianClient;
    private string _userId = string.Empty;
    private string _librarianId = string.Empty;
    private int _bookId;

    public BorrowApprovalWorkflowTests()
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
        // Register and authenticate a regular user
        var userRegisterDto = TestDataBuilder.CreateRegisterDto("borrower", "borrower@test.com");
        var userRegResponse = await _userClient.PostAsJsonAsync(ApiRoutes.Auth.Register, userRegisterDto);
        var userAuthResponse = await userRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _userId = userAuthResponse!.UserId;
        _userClient.AuthenticateAs(_userId, userAuthResponse.Email, nameof(UserType.User));

        // Register and authenticate a librarian
        var librarianRegisterDto = TestDataBuilder.CreateRegisterDto("approver", "approver@test.com");
        var libRegResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Auth.Register, librarianRegisterDto);
        var libAuthResponse = await libRegResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        _librarianId = libAuthResponse!.UserId;
        _librarianClient.AuthenticateAs(_librarianId, libAuthResponse.Email, nameof(UserType.Librarian));
        
        // Librarian creates a book
        var bookDto = new CreateBookDto
        {
            Name = "Test Author",
            Title = "Test Book for Approval",
            Genre = "Fiction",
            TotalCopies = 3
        };
        
        var createBookResponse = await _librarianClient.PostAsJsonAsync(ApiRoutes.Books.Base, bookDto);
        var createdBook = await createBookResponse.Content.ReadFromJsonAsync<BookDto>();
        _bookId = createdBook!.Id;
    }

    /// <summary>
    /// Test complete happy path: User requests -> Librarian approves -> Book is borrowed
    /// </summary>
    [Fact]
    public async Task UserRequestsBorrow_LibrarianApproves_UserCanBorrowBook()
    {
        // User requests to borrow the book
        var requestDto = new { requestNotes = "Need this book for research" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        requestResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        borrowRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);
        borrowRequest.Status.Should().Be(BorrowStatus.WaitingForApproval);

        // Librarian views pending requests
        var pendingResponse = await _librarianClient.GetAsync(ApiRoutes.Librarian.PendingRequests);
        pendingResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var requests = await pendingResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        requests.Should().NotBeEmpty();
        var userRequest = requests!.FirstOrDefault(r => r.Id == borrowRequest.Id);
        userRequest.Should().NotBeNull();
        userRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);

        // Librarian approves the request with a due date
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved for borrowing" };
        var approveResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest.Id), approveDto);
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var approvedRequest = await approveResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        approvedRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Approved);
        approvedRequest.Status.Should().Be(BorrowStatus.Active);
        approvedRequest.DueDate.Should().NotBe(DateTime.MinValue);

        // User views their active borrows
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        myRequestsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        userRequests.Should().NotBeEmpty();
        var activeBorrow = userRequests!.FirstOrDefault(r => r.Id == borrowRequest.Id && r.Status == BorrowStatus.Active);
        activeBorrow.Should().NotBeNull();
    }

    /// <summary>
    /// Test denial path: User requests -> Librarian denies -> Request is marked as denied
    /// </summary>
    [Fact]
    public async Task UserRequestsBorrow_LibrarianDenies_RequestDenied()
    {
        // User requests to borrow the book
        var requestDto = new { requestNotes = "Can you please lend me this?" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian denies the request
        var denyDto = new DenyBorrowRequestDto { ApprovalNotes = "Book currently unavailable" };
        var denyResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.DenyBorrow(borrowRequest!.Id), denyDto);
        denyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var deniedRequest = await denyResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        deniedRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Denied);

        // User views their requests and sees the denial
        var myRequestsResponse = await _userClient.GetAsync(ApiRoutes.Borrow.MyRequests);
        var userRequests = await myRequestsResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        var deniedInHistory = userRequests!.FirstOrDefault(r => r.Id == borrowRequest.Id && r.RequestStatus == BorrowRequestStatus.Denied);
        deniedInHistory.Should().NotBeNull();
    }

    /// <summary>
    /// Test that user can cancel their pending request before librarian approves
    /// </summary>
    [Fact]
    public async Task UserRequestsBorrow_ThenCancels_RequestCancelled()
    {
        // User requests to borrow the book
        var requestDto = new { requestNotes = "Testing cancellation" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        borrowRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);

        // User cancels their request
        var cancelResponse = await _userClient.PostAsync(
            ApiRoutes.Borrow.CancelRequest(borrowRequest.Id),
            null
        );
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var cancelledRequest = await cancelResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        cancelledRequest!.RequestStatus.Should().Be(BorrowRequestStatus.Cancelled);

        // Verify the request no longer appears in pending for librarian
        var pendingResponse = await _librarianClient.GetAsync(ApiRoutes.Librarian.PendingRequests);
        var requests = await pendingResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        requests!.FirstOrDefault(r => r.Id == borrowRequest.Id && r.RequestStatus == BorrowRequestStatus.Pending)
            .Should().BeNull();
    }

    /// <summary>
    /// Test that librarian cannot approve request with past due date (security validation)
    /// </summary>
    [Fact]
    public async Task LibrarianApprovesWithPastDate_RequestFails()
    {
        // User requests to borrow the book
        var requestDto = new { requestNotes = "Testing past date validation" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian attempts to approve with past due date (2 days ago)
        var pastDate = DateTime.Now.AddDays(-2);
        var approveDto = new ApproveBorrowRequestDto { DueDate = pastDate, ApprovalNotes = "Trying invalid date" };
        var approveResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest!.Id), approveDto);

        // Should fail
        approveResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Test that multiple users can have pending requests for the same book
    /// </summary>
    [Fact]
    public async Task MultipleUsersRequestSameBook_AllPendingRequests()
    {
        // Register additional users
        var user2Client = _factory.CreateClient();
        var user2Dto = TestDataBuilder.CreateRegisterDto("borrower2", "borrower2@test.com");
        var user2Response = await user2Client.PostAsJsonAsync(ApiRoutes.Auth.Register, user2Dto);
        var user2Auth = await user2Response.Content.ReadFromJsonAsync<AuthResponseDto>();
        user2Client.AuthenticateAs(user2Auth!.UserId, user2Auth.Email, nameof(UserType.User));

        var user3Client = _factory.CreateClient();
        var user3Dto = TestDataBuilder.CreateRegisterDto("borrower3", "borrower3@test.com");
        var user3Response = await user3Client.PostAsJsonAsync(ApiRoutes.Auth.Register, user3Dto);
        var user3Auth = await user3Response.Content.ReadFromJsonAsync<AuthResponseDto>();
        user3Client.AuthenticateAs(user3Auth!.UserId, user3Auth.Email, nameof(UserType.User));

        // All three users request the same book
        var req1Dto = new { requestNotes = "User 1" };
        var req1 = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), req1Dto);
        var request1 = await req1.Content.ReadFromJsonAsync<BorrowRecordDto>();

        var req2Dto = new { requestNotes = "User 2" };
        var req2 = await PostAsJsonWithDto(user2Client, ApiRoutes.Borrow.RequestBorrow(_bookId), req2Dto);
        var request2 = await req2.Content.ReadFromJsonAsync<BorrowRecordDto>();

        var req3Dto = new { requestNotes = "User 3" };
        var req3 = await PostAsJsonWithDto(user3Client, ApiRoutes.Borrow.RequestBorrow(_bookId), req3Dto);
        var request3 = await req3.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Verify all requests are pending
        request1!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);
        request2!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);
        request3!.RequestStatus.Should().Be(BorrowRequestStatus.Pending);

        // Librarian sees all pending requests
        var pendingResponse = await _librarianClient.GetAsync(ApiRoutes.Librarian.PendingRequests);
        var requests = await pendingResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();
        var bookRequests = requests!.Where(r => r.BookId == _bookId && r.RequestStatus == BorrowRequestStatus.Pending).ToList();
        bookRequests.Should().HaveCount(3);
    }

    /// <summary>
    /// Test that user cannot request the same book twice (conflict detection)
    /// </summary>
    [Fact]
    public async Task UserRequestsSameBookTwice_SecondRequestFails()
    {
        // User requests to borrow the book
        var request1Dto = new { requestNotes = "First request" };
        var request1Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), request1Dto);
        request1Response.StatusCode.Should().Be(HttpStatusCode.OK);

        // User attempts to request the same book again
        var request2Dto = new { requestNotes = "Second request - should fail" };
        var request2Response = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), request2Dto);

        // Should fail due to existing pending request
        request2Response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Test the complete workflow: Request -> Approve -> Borrow -> Return -> Librarian confirms
    /// </summary>
    [Fact]
    public async Task CompleteWorkflow_RequestApproveReturnConfirm()
    {
        // Step 1: User requests to borrow
        var requestDto = new { requestNotes = "Complete workflow test" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        borrowRequest!.Status.Should().Be(BorrowStatus.WaitingForApproval);

        // Step 2: Librarian approves
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = "Approved" };
        var approveResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest.Id), approveDto);
        var approvedRequest = await approveResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        approvedRequest!.Status.Should().Be(BorrowStatus.Active);

        // Step 3: User returns the book
        var returnResponse = await _userClient.PostAsync(
            ApiRoutes.Borrow.ReturnBook(borrowRequest.Id),
            null
        );
        var returnedRequest = await returnResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        returnedRequest!.Status.Should().Be(BorrowStatus.Returned);

        // Step 4: Librarian confirms the return
        var confirmDto = new ConfirmReturnDto { ReturnNotes = "Book is in good condition" };
        var confirmResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ConfirmReturn(borrowRequest.Id), confirmDto);
        var confirmedRequest = await confirmResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        confirmedRequest!.Status.Should().Be(BorrowStatus.Confirmed);
    }

    /// <summary>
    /// Test that librarian can view all pending requests with correct status information
    /// </summary>
    [Fact]
    public async Task LibrarianViewsPendingRequests_AllDataCorrect()
    {
        // User requests to borrow with notes
        var requestDto = new { requestNotes = "Please reserve this for me" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian retrieves pending requests
        var pendingResponse = await _librarianClient.GetAsync(ApiRoutes.Librarian.PendingRequests);
        pendingResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var requests = await pendingResponse.Content.ReadFromJsonAsync<List<BorrowRecordDto>>();

        // Verify request details
        var request = requests!.FirstOrDefault(r => r.Id == borrowRequest!.Id);
        request.Should().NotBeNull();
        request!.BookTitle.Should().NotBeNullOrEmpty();
        request.UserName.Should().NotBeNullOrEmpty();
        request.RequestNotes.Should().Be("Please reserve this for me");
        request.Status.Should().Be(BorrowStatus.WaitingForApproval);
        request.RequestedAt.Should().BeAfter(DateTime.UtcNow.AddSeconds(-5));
    }

    /// <summary>
    /// Test that approval notes are properly recorded and returned
    /// </summary>
    [Fact]
    public async Task LibrarianApprovesWithNotes_NotesAreStored()
    {
        // User requests
        var requestDto = new { requestNotes = "User notes" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian approves with notes
        var approvalNotes = "Please pick up by Friday. Book is in the reserve section.";
        var dueDate = DateTime.Now.AddDays(14);
        var approveDto = new ApproveBorrowRequestDto { DueDate = dueDate, ApprovalNotes = approvalNotes };
        var approveResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.ApproveBorrow(borrowRequest!.Id), approveDto);
        var approvedRequest = await approveResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        approvedRequest!.ApprovalNotes.Should().Be(approvalNotes);
    }

    /// <summary>
    /// Test that denial notes are properly recorded
    /// </summary>
    [Fact]
    public async Task LibrarianDeniesWithNotes_NotesAreStored()
    {
        // User requests
        var requestDto = new { requestNotes = "User request" };
        var requestResponse = await PostAsJsonWithDto(_userClient, ApiRoutes.Borrow.RequestBorrow(_bookId), requestDto);
        var borrowRequest = await requestResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();

        // Librarian denies with reason
        var denialReason = "All copies are currently on loan. Please try again next week.";
        var denyDto = new DenyBorrowRequestDto { ApprovalNotes = denialReason };
        var denyResponse = await PostAsJsonWithDto(_librarianClient, ApiRoutes.Librarian.DenyBorrow(borrowRequest!.Id), denyDto);
        var deniedRequest = await denyResponse.Content.ReadFromJsonAsync<BorrowRecordDto>();
        deniedRequest!.ApprovalNotes.Should().Be(denialReason);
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
