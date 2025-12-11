using Library.Data;
using Library.DTOs;
using Library.Extensions;
using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Services;

public class BorrowService(ApplicationDbContext context, ILogger<BorrowService> logger)
    : IBorrowService
{
    private const int BorrowDurationDays = 14;

    public async Task<BorrowRecordDto> RequestBorrowAsync(string userId, int bookId, string? requestNotes = null, CancellationToken cancellationToken = default)
    {
        // Find the book and its instances
        var book = await context.Books
            .Include(b => b.Instances)
            .FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);

        if (book == null)
        {
            throw new InvalidOperationException("Book not found");
        }

        // Check if at least one instance is available
        var hasAvailableInstance = book.Instances.Any(i => i.IsAvailable());

        if (!hasAvailableInstance)
        {
            throw new InvalidOperationException("No available copies of this book");
        }

        // Check if user already has an active borrow or pending request for this book
        var existingRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
            .Where(br => br.UserId == userId && br.BookInstance.BookId == bookId)
            .ToListAsync(cancellationToken);

        var hasConflict = existingRecord.Any(br => br.IsActiveBorrowOrPendingRequest());

        if (hasConflict)
        {
            throw new InvalidOperationException("You already have an active borrow or pending request for this book");
        }

        var now = DateTime.UtcNow;

        // Create borrow request (no book instance assigned yet)
        var borrowRecord = new BorrowRecord
        {
            UserId = userId,
            BookInstanceId = 0, // Will be assigned when approved
            RequestStatus = BorrowRequestStatus.Pending,
            RequestedAt = now,
            RequestNotes = requestNotes,
            Status = BorrowStatus.WaitingForApproval, // Waiting for librarian approval
            BorrowedDate = null, // Not yet borrowed
            DueDate = null, // Not yet set
            CreatedAt = now,
            UpdatedAt = now
        };

        // Temporarily assign the first available instance ID for the request
        var firstAvailableInstance = book.Instances.First(i => i.IsAvailable());
        borrowRecord.BookInstanceId = firstAvailableInstance.Id;

        context.BorrowRecords.Add(borrowRecord);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Borrow request created: UserId={UserId}, BookId={BookId}, RequestId={RequestId}",
            userId, bookId, borrowRecord.Id);

        // Load related data for DTO
        await context.Entry(borrowRecord).Reference(br => br.User).LoadAsync(cancellationToken);
        await context.Entry(borrowRecord).Reference(br => br.BookInstance).LoadAsync(cancellationToken);
        await context.Entry(borrowRecord.BookInstance).Reference(bi => bi.Book).LoadAsync(cancellationToken);

        return MapToDto(borrowRecord);
    }

    public async Task<BorrowRecordDto> ApproveBorrowRequestAsync(int borrowRequestId, string librarianId, string? approvalNotes = null, DateTime? dueDate = null, CancellationToken cancellationToken = default)
    {
        var borrowRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .FirstOrDefaultAsync(br => br.Id == borrowRequestId, cancellationToken);

        if (borrowRecord == null)
        {
            throw new InvalidOperationException("Borrow request not found");
        }

        if (borrowRecord.RequestStatus != BorrowRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot approve request with status: {borrowRecord.RequestStatus}");
        }

        var now = DateTime.UtcNow;

        // Convert and validate due date
        DateTime dueDateUtc;
        if (dueDate.HasValue)
        {
            // Convert to UTC
            dueDateUtc = dueDate.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dueDate.Value, DateTimeKind.Utc)
                : dueDate.Value.ToUniversalTime();

            // Validate not in the past
            var today = DateTime.UtcNow.Date;
            if (dueDateUtc.Date < today)
            {
                throw new InvalidOperationException("Due date cannot be in the past. Please select today or a future date.");
            }
        }
        else
        {
            dueDateUtc = now.AddDays(BorrowDurationDays);
        }

        // Find an available instance of the book
        var bookId = borrowRecord.BookInstance.BookId;
        var availableInstance = await context.BookInstances
            .FirstOrDefaultAsync(bi => bi.BookId == bookId && bi.Status == BookInstanceStatus.Available, cancellationToken);

        if (availableInstance == null)
        {
            throw new InvalidOperationException("No available copies of this book");
        }

        // Approve the request
        borrowRecord.RequestStatus = BorrowRequestStatus.Approved;
        borrowRecord.ApprovedByLibrarianId = librarianId;
        borrowRecord.ApprovedAt = now;
        borrowRecord.ApprovalNotes = approvalNotes;

        // Assign the actual book instance and set borrow dates
        borrowRecord.BookInstanceId = availableInstance.Id;
        borrowRecord.BorrowedDate = now;
        borrowRecord.DueDate = dueDateUtc;
        borrowRecord.Status = BorrowStatus.Active;
        // Note: UpdatedAt will be automatically set by ApplicationDbContext.UpdateTimestamps()

        // Update instance status
        availableInstance.Status = BookInstanceStatus.Borrowed;
        // Note: UpdatedAt will be automatically set by ApplicationDbContext.UpdateTimestamps()

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Borrow request approved: RequestId={RequestId}, LibrarianId={LibrarianId}, InstanceId={InstanceId}",
            borrowRequestId, librarianId, availableInstance.Id);

        // Reload navigation properties
        await context.Entry(borrowRecord).Reference(br => br.ApprovedByLibrarian).LoadAsync(cancellationToken);
        await context.Entry(borrowRecord).Reference(br => br.BookInstance).LoadAsync(cancellationToken);
        await context.Entry(borrowRecord.BookInstance).Reference(bi => bi.Book).LoadAsync(cancellationToken);

        return MapToDto(borrowRecord);
    }

    public async Task<BorrowRecordDto> DenyBorrowRequestAsync(int borrowRequestId, string librarianId, string approvalNotes, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(approvalNotes))
        {
            throw new InvalidOperationException("Approval notes are required when denying a request");
        }

        var borrowRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .FirstOrDefaultAsync(br => br.Id == borrowRequestId, cancellationToken);

        if (borrowRecord == null)
        {
            throw new InvalidOperationException("Borrow request not found");
        }

        if (borrowRecord.RequestStatus != BorrowRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot deny request with status: {borrowRecord.RequestStatus}");
        }

        var now = DateTime.UtcNow;

        // Log before update for diagnostics
        logger.LogInformation("BEFORE DENY: RequestId={RequestId}, CurrentRequestStatus={CurrentStatus}",
            borrowRequestId, borrowRecord.RequestStatus);

        // Deny the request
        borrowRecord.RequestStatus = BorrowRequestStatus.Denied;
        borrowRecord.Status = BorrowStatus.Denied;  // Mark borrow status as denied
        borrowRecord.ApprovedByLibrarianId = librarianId;
        borrowRecord.ApprovedAt = now;
        borrowRecord.ApprovalNotes = approvalNotes;
        // Note: UpdatedAt will be automatically set by ApplicationDbContext.UpdateTimestamps()

        // Log entity state for diagnostics
        var entityState = context.Entry(borrowRecord).State;
        logger.LogInformation("Entity state before SaveChanges: {State}, RequestStatus={RequestStatus}, Status={Status}",
            entityState, borrowRecord.RequestStatus, borrowRecord.Status);

        // Explicitly mark entity as modified to ensure EF Core tracks the change
        context.Entry(borrowRecord).State = Microsoft.EntityFrameworkCore.EntityState.Modified;

        // Note: BookInstance status is NOT changed as the book was never actually borrowed

        await context.SaveChangesAsync(cancellationToken);

        // Log after save for diagnostics
        logger.LogInformation("AFTER SAVE: RequestId={RequestId}, SavedRequestStatus={SavedStatus}",
            borrowRequestId, borrowRecord.RequestStatus);

        logger.LogInformation("Borrow request denied: RequestId={RequestId}, LibrarianId={LibrarianId}",
            borrowRequestId, librarianId);

        // Reload navigation properties
        await context.Entry(borrowRecord).Reference(br => br.ApprovedByLibrarian).LoadAsync(cancellationToken);

        return MapToDto(borrowRecord);
    }

    public async Task<BorrowRecordDto> CancelBorrowRequestAsync(int borrowRequestId, string userId, CancellationToken cancellationToken = default)
    {
        var borrowRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .FirstOrDefaultAsync(br => br.Id == borrowRequestId, cancellationToken);

        if (borrowRecord == null)
        {
            throw new InvalidOperationException("Borrow request not found");
        }

        if (borrowRecord.UserId != userId)
        {
            throw new InvalidOperationException("You can only cancel your own requests");
        }

        if (borrowRecord.RequestStatus != BorrowRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot cancel request with status: {borrowRecord.RequestStatus}");
        }

        borrowRecord.RequestStatus = BorrowRequestStatus.Cancelled;
        borrowRecord.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Borrow request cancelled: RequestId={RequestId}, UserId={UserId}",
            borrowRequestId, userId);

        return MapToDto(borrowRecord);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetPendingBorrowRequestsAsync(CancellationToken cancellationToken = default)
    {
        var pendingRequests = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .Where(br => br.RequestStatus == BorrowRequestStatus.Pending)
            .OrderBy(br => br.RequestedAt)
            .ToListAsync(cancellationToken);

        return pendingRequests.Select(MapToDto);
    }

    public async Task<BorrowRecordDto> ReturnBookAsync(string userId, int borrowId, CancellationToken cancellationToken = default)
    {
        var borrowRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .FirstOrDefaultAsync(br => br.Id == borrowId && br.UserId == userId, cancellationToken);

        if (borrowRecord == null)
        {
            throw new InvalidOperationException("Borrow record not found or does not belong to you");
        }

        if (borrowRecord.Status == BorrowStatus.Returned || borrowRecord.Status == BorrowStatus.Confirmed)
        {
            throw new InvalidOperationException("Book has already been returned");
        }

        if (borrowRecord.RequestStatus != BorrowRequestStatus.Approved)
        {
            throw new InvalidOperationException("Cannot return a book that was not approved for borrowing");
        }

        var now = DateTime.UtcNow;

        // User marks the book as returned (awaiting librarian confirmation)
        borrowRecord.ReturnedDate = now;
        borrowRecord.ReturnRequestedAt = now;
        borrowRecord.Status = BorrowStatus.Returned;
        borrowRecord.UpdatedAt = now;

        // Note: BookInstance status is NOT changed yet - librarian will confirm and update

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book return requested: UserId={UserId}, InstanceId={InstanceId}, BorrowId={BorrowId}",
            userId, borrowRecord.BookInstanceId, borrowId);

        return MapToDto(borrowRecord);
    }

    public async Task<BorrowRecordDto> ConfirmReturnAsync(int borrowId, string librarianId, string? returnNotes = null, BookInstanceStatus? newInstanceStatus = null, CancellationToken cancellationToken = default)
    {
        var borrowRecord = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .FirstOrDefaultAsync(br => br.Id == borrowId, cancellationToken);

        if (borrowRecord == null)
        {
            throw new InvalidOperationException("Borrow record not found");
        }

        if (borrowRecord.Status != BorrowStatus.Returned)
        {
            throw new InvalidOperationException("Cannot confirm return - book has not been marked as returned by user");
        }

        if (borrowRecord.ReturnConfirmedAt.HasValue)
        {
            throw new InvalidOperationException("Book return has already been confirmed");
        }

        var now = DateTime.UtcNow;

        // Librarian confirms the return
        borrowRecord.ReturnConfirmedByLibrarianId = librarianId;
        borrowRecord.ReturnConfirmedAt = now;
        borrowRecord.ReturnNotes = returnNotes;
        borrowRecord.Status = BorrowStatus.Confirmed; // Mark as confirmed by librarian
        borrowRecord.UpdatedAt = now;

        // Update book instance status based on condition
        if (borrowRecord.BookInstance != null)
        {
            borrowRecord.BookInstance.Status = newInstanceStatus ?? BookInstanceStatus.Available;
            borrowRecord.BookInstance.UpdatedAt = now;
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book return confirmed: BorrowId={BorrowId}, LibrarianId={LibrarianId}, InstanceId={InstanceId}, NewStatus={NewStatus}",
            borrowId, librarianId, borrowRecord.BookInstanceId, newInstanceStatus ?? BookInstanceStatus.Available);

        // Reload navigation properties
        await context.Entry(borrowRecord).Reference(br => br.ReturnConfirmedByLibrarian).LoadAsync(cancellationToken);

        return MapToDto(borrowRecord);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetUserActiveBorrowsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var borrowRecords = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .Where(br => br.UserId == userId)
            .OrderByDescending(br => br.BorrowedDate)
            .ToListAsync(cancellationToken);

        return borrowRecords
            .Where(br => br.IsReturnable())
            .Select(MapToDto);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetUserBorrowHistoryAsync(string userId, CancellationToken cancellationToken = default)
    {
        var borrowRecords = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .Where(br => br.UserId == userId)
            .OrderByDescending(br => br.BorrowedDate)
            .ToListAsync(cancellationToken);

        return borrowRecords.Select(MapToDto);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetAllLentBooksAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var query = context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BorrowStatus>(status, true, out var borrowStatus))
        {
            query = query.Where(br => br.Status == borrowStatus);
        }

        var borrowRecords = await query
            .OrderByDescending(br => br.BorrowedDate)
            .ToListAsync(cancellationToken);

        return borrowRecords.Select(MapToDto);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetOverdueBooksAsync(CancellationToken cancellationToken = default)
    {
        await UpdateOverdueStatusAsync(cancellationToken);

        var borrowRecords = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .Where(br => br.Status == BorrowStatus.Overdue)
            .OrderBy(br => br.DueDate)
            .ToListAsync(cancellationToken);

        return borrowRecords.Select(MapToDto);
    }

    public async Task<IEnumerable<BorrowRecordDto>> GetReturnedBooksAwaitingConfirmationAsync(CancellationToken cancellationToken = default)
    {
        var borrowRecords = await context.BorrowRecords
            .Include(br => br.BookInstance)
                .ThenInclude(bi => bi.Book)
            .Include(br => br.User)
            .Where(br => br.Status == BorrowStatus.Returned)
            .OrderByDescending(br => br.ReturnedDate)
            .ToListAsync(cancellationToken);

        return borrowRecords.Select(MapToDto);
    }

    public async Task UpdateOverdueStatusAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var overdueRecords = await context.BorrowRecords
            .Where(br => br.Status == BorrowStatus.Active && br.DueDate < now)
            .ToListAsync(cancellationToken);

        if (overdueRecords.Any())
        {
            foreach (var record in overdueRecords)
            {
                record.Status = BorrowStatus.Overdue;
                record.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Updated {Count} borrow records to overdue status", overdueRecords.Count);
        }
    }

    private static BorrowRecordDto MapToDto(BorrowRecord borrowRecord)
    {
        var now = DateTime.UtcNow;
        var daysUntilDue = borrowRecord.DueDate.HasValue ? (borrowRecord.DueDate.Value - now).Days : 0;

        return new BorrowRecordDto
        {
            Id = borrowRecord.Id,
            UserId = borrowRecord.UserId,
            UserName = borrowRecord.User?.UserName ?? "Unknown",
            UserEmail = borrowRecord.User?.Email ?? "Unknown",
            BookId = borrowRecord.BookInstance?.Book?.Id ?? 0,
            BookName = borrowRecord.BookInstance?.Book?.Name ?? "Unknown",
            BookTitle = borrowRecord.BookInstance?.Book?.Title ?? "Unknown",
            BorrowedDate = borrowRecord.BorrowedDate,
            DueDate = borrowRecord.DueDate,
            ReturnedDate = borrowRecord.ReturnedDate,
            Status = borrowRecord.Status,
            IsOverdue = borrowRecord.Status == BorrowStatus.Overdue ||
                       (borrowRecord.Status == BorrowStatus.Active &&
                        borrowRecord.RequestStatus == BorrowRequestStatus.Approved &&
                        borrowRecord.DueDate.HasValue &&
                        borrowRecord.DueDate.Value < now),
            DaysUntilDue = daysUntilDue,

            // Request phase fields
            RequestStatus = borrowRecord.RequestStatus,
            RequestedAt = borrowRecord.RequestedAt,
            RequestNotes = borrowRecord.RequestNotes,

            // Approval phase fields
            ApprovedByLibrarianId = borrowRecord.ApprovedByLibrarianId,
            ApprovedByLibrarianName = borrowRecord.ApprovedByLibrarian?.UserName,
            ApprovedAt = borrowRecord.ApprovedAt,
            ApprovalNotes = borrowRecord.ApprovalNotes,

            // Return phase fields
            ReturnRequestedAt = borrowRecord.ReturnRequestedAt,
            ReturnConfirmedByLibrarianId = borrowRecord.ReturnConfirmedByLibrarianId,
            ReturnConfirmedByLibrarianName = borrowRecord.ReturnConfirmedByLibrarian?.UserName,
            ReturnConfirmedAt = borrowRecord.ReturnConfirmedAt,
            ReturnNotes = borrowRecord.ReturnNotes
        };
    }
}
