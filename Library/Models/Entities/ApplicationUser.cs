using Library.Interfaces;
using Library.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace Library.Models.Entities;

/// <summary>
/// Represents a user in the library system, extending ASP.NET Core Identity.
/// </summary>
public class ApplicationUser : IdentityUser, IAuditableEntity
{
    /// <summary>
    /// The type/role of the user (User, Librarian, or Admin).
    /// </summary>
    public UserType UserType { get; set; } = UserType.User;

    /// <summary>
    /// The date and time when the user account was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The date and time when the user account was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Navigation property: Collection of borrow records for this user.
    /// </summary>
    public virtual ICollection<BorrowRecord> BorrowRecords { get; set; } = new List<BorrowRecord>();

    /// <summary>
    /// Indicates if the user has been soft deleted.
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// The date and time when the user was deleted (null if not deleted).
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// The reason for deleting the user account.
    /// </summary>
    public string? DeletionReason { get; set; }
}
