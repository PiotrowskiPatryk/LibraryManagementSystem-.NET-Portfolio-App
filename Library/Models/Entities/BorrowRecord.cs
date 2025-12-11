using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Library.Interfaces;
using Library.Models.Enums;

namespace Library.Models.Entities;

/// <summary>
/// Represents a record of a book being borrowed by a user.
/// </summary>
public class BorrowRecord : IAuditableEntity
{
    /// <summary>
    /// Unique identifier for the borrow record.
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// The ID of the user who borrowed the book.
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation property: The user who borrowed the book.
    /// </summary>
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;

    /// <summary>
    /// The ID of the borrowed book instance (specific physical copy).
    /// </summary>
    [Required]
    public int BookInstanceId { get; set; }

    /// <summary>
    /// Navigation property: The specific book instance that was borrowed.
    /// </summary>
    [ForeignKey(nameof(BookInstanceId))]
    public virtual BookInstance BookInstance { get; set; } = null!;

    /// <summary>
    /// The date and time when the book was borrowed (null until request is approved).
    /// </summary>
    public DateTime? BorrowedDate { get; set; }

    /// <summary>
    /// The date and time by which the book should be returned (null until request is approved).
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// The date and time when the book was actually returned (null if not yet returned).
    /// </summary>
    public DateTime? ReturnedDate { get; set; }

    /// <summary>
    /// The current status of the borrow record.
    /// </summary>
    public BorrowStatus Status { get; set; } = BorrowStatus.Active;

    // Request phase fields
    /// <summary>
    /// The status of the borrow request in the approval workflow.
    /// </summary>
    public BorrowRequestStatus RequestStatus { get; set; } = BorrowRequestStatus.Pending;

    /// <summary>
    /// The date and time when the borrow request was made.
    /// </summary>
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optional notes from the user when requesting to borrow.
    /// </summary>
    public string? RequestNotes { get; set; }

    // Approval phase fields
    /// <summary>
    /// The ID of the librarian who approved or denied the request.
    /// </summary>
    public string? ApprovedByLibrarianId { get; set; }

    /// <summary>
    /// Navigation property: The librarian who approved or denied the request.
    /// </summary>
    [ForeignKey(nameof(ApprovedByLibrarianId))]
    public virtual ApplicationUser? ApprovedByLibrarian { get; set; }

    /// <summary>
    /// The date and time when the request was approved or denied.
    /// </summary>
    public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Librarian's justification for approving or denying the request.
    /// </summary>
    public string? ApprovalNotes { get; set; }

    // Return phase fields
    /// <summary>
    /// The date and time when the user requested to return the book.
    /// </summary>
    public DateTime? ReturnRequestedAt { get; set; }

    /// <summary>
    /// The ID of the librarian who confirmed the return.
    /// </summary>
    public string? ReturnConfirmedByLibrarianId { get; set; }

    /// <summary>
    /// Navigation property: The librarian who confirmed the return.
    /// </summary>
    [ForeignKey(nameof(ReturnConfirmedByLibrarianId))]
    public virtual ApplicationUser? ReturnConfirmedByLibrarian { get; set; }

    /// <summary>
    /// The date and time when the librarian confirmed the return.
    /// </summary>
    public DateTime? ReturnConfirmedAt { get; set; }

    /// <summary>
    /// Librarian's notes on the book condition after return.
    /// </summary>
    public string? ReturnNotes { get; set; }

    /// <summary>
    /// The date and time when the record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The date and time when the record was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Checks if the borrow record is overdue.
    /// </summary>
    public bool IsOverdue => Status == BorrowStatus.Active && DueDate.HasValue && DateTime.UtcNow > DueDate.Value;

    /// <summary>
    /// Gets the number of days overdue (0 if not overdue).
    /// </summary>
    public int DaysOverdue => IsOverdue ? (DateTime.UtcNow - DueDate!.Value).Days : 0;
}
