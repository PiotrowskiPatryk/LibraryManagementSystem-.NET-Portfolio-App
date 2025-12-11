using Library.Interfaces;
using Library.Models.Enums;

namespace Library.Models.Entities;

/// <summary>
/// Represents a physical instance (copy) of a book in the library.
/// Each book can have multiple physical copies, and each copy is tracked individually.
/// </summary>
public class BookInstance : IAuditableEntity, ISoftDeletable
{
    /// <summary>
    /// Unique identifier for this book instance.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the book this instance belongs to.
    /// </summary>
    public int BookId { get; set; }

    /// <summary>
    /// Unique instance code for this physical copy (e.g., "1-001", "1-002").
    /// Acts like a barcode identifier in a real library.
    /// </summary>
    public string InstanceCode { get; set; } = string.Empty;

    /// <summary>
    /// Current status of this book instance.
    /// </summary>
    public BookInstanceStatus Status { get; set; } = BookInstanceStatus.Available;

    /// <summary>
    /// Optional notes about the condition or status of this instance.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Date and time when this instance was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Date and time when this instance was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Indicates if the book instance has been soft deleted.
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// The date and time when the instance was deleted (null if not deleted).
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// The reason for deleting the instance.
    /// </summary>
    [System.ComponentModel.DataAnnotations.MaxLength(1000)]
    public string? DeletionReason { get; set; }

    // Navigation properties

    /// <summary>
    /// Navigation property to the book this instance belongs to.
    /// </summary>
    public virtual Book Book { get; set; } = null!;

    /// <summary>
    /// Navigation property to all borrow records for this specific instance.
    /// </summary>
    public virtual ICollection<BorrowRecord> BorrowRecords { get; set; } = new List<BorrowRecord>();
}
