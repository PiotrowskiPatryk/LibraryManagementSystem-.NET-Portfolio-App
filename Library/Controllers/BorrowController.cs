using System.Security.Claims;
using Library.Authorization;
using Library.DTOs;
using Library.Extensions;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // All endpoints require authentication
public sealed class BorrowController : ControllerBase
{
    private readonly IBorrowService _borrowService;
    private readonly ILogger<BorrowController> _logger;

    public BorrowController(IBorrowService borrowService, ILogger<BorrowController> logger)
    {
        _borrowService = borrowService;
        _logger = logger;
    }

    /// <summary>
    /// Request to borrow a book - creates a pending request for librarian approval (User, Librarian, Admin)
    /// </summary>
    [HttpPost("request/{bookId}")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<BorrowRecordDto>> RequestBorrow(int bookId, [FromBody] RequestBorrowDto? dto = null, CancellationToken cancellationToken = default)
    {
        var userId = this.GetUserId();

        try
        {
            var borrowRecord = await _borrowService.RequestBorrowAsync(userId, bookId, dto?.RequestNotes, cancellationToken);
            _logger.LogInformation("User {UserId} requested to borrow book {BookId}", userId, bookId);
            return Ok(borrowRecord);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get borrow requests for authenticated user (User, Librarian, Admin)
    /// </summary>
    [HttpGet("my-requests")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetMyRequests(CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = this.GetUserId();

            var borrowRecords = await _borrowService.GetUserBorrowHistoryAsync(userId, cancellationToken);
            var requests = borrowRecords.Where(br => br.IsUserRequest());

            return Ok(requests);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Cancel a pending borrow request (User, Librarian, Admin)
    /// </summary>
    [HttpPost("requests/{requestId}/cancel")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<BorrowRecordDto>> CancelRequest(int requestId, CancellationToken cancellationToken = default)
    {
        var userId = this.GetUserId();

        try
        {
            var result = await _borrowService.CancelBorrowRequestAsync(requestId, userId, cancellationToken);
            _logger.LogInformation("User {UserId} cancelled borrow request {RequestId}", userId, requestId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Return a borrowed book (User, Librarian, Admin)
    /// </summary>
    [HttpPost("{borrowId}/return")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<BorrowRecordDto>> ReturnBook(int borrowId, CancellationToken cancellationToken = default)
    {
        var userId = this.GetUserId();

        try
        {
            var borrowRecord = await _borrowService.ReturnBookAsync(userId, borrowId, cancellationToken);
            return Ok(borrowRecord);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get current borrowed books for authenticated user (User, Librarian, Admin)
    /// </summary>
    [HttpGet("my-books")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetMyActiveBorrows(CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = this.GetUserId();

            var borrowRecords = await _borrowService.GetUserActiveBorrowsAsync(userId, cancellationToken);
            return Ok(borrowRecords);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get borrowing history for authenticated user (User, Librarian, Admin)
    /// </summary>
    [HttpGet("history")]
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetMyBorrowHistory(CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = this.GetUserId();

            var borrowRecords = await _borrowService.GetUserBorrowHistoryAsync(userId, cancellationToken);
            return Ok(borrowRecords);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get all lent books (Librarian/Admin only)
    /// </summary>
    [HttpGet("lent-books")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetAllLentBooks([FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var borrowRecords = await _borrowService.GetAllLentBooksAsync(status, cancellationToken);
            return Ok(borrowRecords);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get overdue books (Librarian/Admin only)
    /// </summary>
    [HttpGet("overdue")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetOverdueBooks(CancellationToken cancellationToken = default)
    {
        try
        {
            var borrowRecords = await _borrowService.GetOverdueBooksAsync(cancellationToken);
            return Ok(borrowRecords);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }
}
