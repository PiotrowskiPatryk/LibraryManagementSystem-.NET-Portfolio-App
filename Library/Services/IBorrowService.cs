using Library.DTOs;
using Library.Models.Enums;

namespace Library.Services;

public interface IBorrowService
{
    // Approval workflow methods
    Task<BorrowRecordDto> RequestBorrowAsync(string userId, int bookId, string? requestNotes = null, CancellationToken cancellationToken = default);
    Task<BorrowRecordDto> ApproveBorrowRequestAsync(int borrowRequestId, string librarianId, string? approvalNotes = null, DateTime? dueDate = null, CancellationToken cancellationToken = default);
    Task<BorrowRecordDto> DenyBorrowRequestAsync(int borrowRequestId, string librarianId, string approvalNotes, CancellationToken cancellationToken = default);
    Task<BorrowRecordDto> CancelBorrowRequestAsync(int borrowRequestId, string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<BorrowRecordDto>> GetPendingBorrowRequestsAsync(CancellationToken cancellationToken = default);

    // Return workflow methods
    Task<BorrowRecordDto> ReturnBookAsync(string userId, int borrowId, CancellationToken cancellationToken = default);
    Task<BorrowRecordDto> ConfirmReturnAsync(int borrowId, string librarianId, string? returnNotes = null, BookInstanceStatus? newInstanceStatus = null, CancellationToken cancellationToken = default);

    // Query methods
    Task<IEnumerable<BorrowRecordDto>> GetUserActiveBorrowsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<BorrowRecordDto>> GetUserBorrowHistoryAsync(string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<BorrowRecordDto>> GetAllLentBooksAsync(string? status = null, CancellationToken cancellationToken = default);
    Task<IEnumerable<BorrowRecordDto>> GetOverdueBooksAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<BorrowRecordDto>> GetReturnedBooksAwaitingConfirmationAsync(CancellationToken cancellationToken = default);
    Task UpdateOverdueStatusAsync(CancellationToken cancellationToken = default);
}
