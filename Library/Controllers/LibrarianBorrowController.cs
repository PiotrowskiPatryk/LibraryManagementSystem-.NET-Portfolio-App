using System.Security.Claims;
using Library.Authorization;
using Library.DTOs;
using Library.Extensions;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

[ApiController]
[Route("api/librarian/borrow")]
[Authorize(Policy = AuthorizationPolicies.RequireLibrarian)] // All endpoints require Librarian or Admin
public sealed class LibrarianBorrowController : ControllerBase
{
    private readonly IBorrowService _borrowService;
    private readonly ILogger<LibrarianBorrowController> _logger;

    public LibrarianBorrowController(IBorrowService borrowService, ILogger<LibrarianBorrowController> logger)
    {
        _borrowService = borrowService;
        _logger = logger;
    }

    /// <summary>
    /// Get all pending borrow requests (Librarian, Admin)
    /// </summary>
    [HttpGet("requests")]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetPendingRequests(CancellationToken cancellationToken = default)
    {
        try
        {
            var requests = await _borrowService.GetPendingBorrowRequestsAsync(cancellationToken);
            return Ok(requests);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pending borrow requests");
            return StatusCode(500, new { message = "An error occurred while retrieving requests" });
        }
    }

    /// <summary>
    /// Approve a borrow request (Librarian, Admin)
    /// </summary>
    [HttpPost("requests/{requestId}/approve")]
    public async Task<ActionResult<BorrowRecordDto>> ApproveRequest(
        int requestId,
        [FromBody] ApproveBorrowRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        var librarianId = this.GetUserId();

        try
        {
            var borrowRecord = await _borrowService.ApproveBorrowRequestAsync(
                requestId,
                librarianId,
                dto.ApprovalNotes,
                dto.DueDate,
                cancellationToken);

            _logger.LogInformation("Borrow request {RequestId} approved by librarian {LibrarianId}",
                requestId, librarianId);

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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving borrow request {RequestId}", requestId);
            return StatusCode(500, new { message = "An error occurred while approving the request" });
        }
    }

    /// <summary>
    /// Deny a borrow request (Librarian, Admin)
    /// </summary>
    [HttpPost("requests/{requestId}/deny")]
    public async Task<ActionResult<BorrowRecordDto>> DenyRequest(
        int requestId,
        [FromBody] DenyBorrowRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        var librarianId = this.GetUserId();

        if (string.IsNullOrWhiteSpace(dto.ApprovalNotes))
        {
            return BadRequest(new { message = "Approval notes are required when denying a request" });
        }

        try
        {
            var borrowRecord = await _borrowService.DenyBorrowRequestAsync(
                requestId,
                librarianId,
                dto.ApprovalNotes,
                cancellationToken);

            _logger.LogInformation("Borrow request {RequestId} denied by librarian {LibrarianId}",
                requestId, librarianId);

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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error denying borrow request {RequestId}", requestId);
            return StatusCode(500, new { message = "An error occurred while denying the request" });
        }
    }

    /// <summary>
    /// Get all books awaiting return confirmation (Librarian, Admin)
    /// </summary>
    [HttpGet("returned-books")]
    public async Task<ActionResult<IEnumerable<BorrowRecordDto>>> GetReturnedBooksAwaitingConfirmation(CancellationToken cancellationToken = default)
    {
        try
        {
            var books = await _borrowService.GetReturnedBooksAwaitingConfirmationAsync(cancellationToken);
            return Ok(books);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving returned books awaiting confirmation");
            return StatusCode(500, new { message = "An error occurred while retrieving returned books" });
        }
    }

    /// <summary>
    /// Confirm book return (Librarian, Admin)
    /// </summary>
    [HttpPost("{borrowId}/confirm-return")]
    public async Task<ActionResult<BorrowRecordDto>> ConfirmReturn(
        int borrowId,
        [FromBody] ConfirmReturnDto dto,
        CancellationToken cancellationToken = default)
    {
        var librarianId = this.GetUserId();

        try
        {
            var borrowRecord = await _borrowService.ConfirmReturnAsync(
                borrowId,
                librarianId,
                dto.ReturnNotes,
                dto.InstanceStatus,
                cancellationToken);

            _logger.LogInformation("Book return {BorrowId} confirmed by librarian {LibrarianId}",
                borrowId, librarianId);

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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming return {BorrowId}", borrowId);
            return StatusCode(500, new { message = "An error occurred while confirming the return" });
        }
    }
}
