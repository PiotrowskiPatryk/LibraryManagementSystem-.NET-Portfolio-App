using System.ComponentModel.DataAnnotations;
using Library.Interfaces;

namespace Library.Models.Entities;

/// <summary>
/// Represents a book in the library catalog.
/// </summary>
public class Book : IAuditableEntity, ISoftDeletable
{
    /// <summary>
    /// Unique identifier for the book.
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// The name/title of the book.
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The author or title information.
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The genre/category of the book.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Genre { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the book.
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>
    /// URL to the book's cover image.
    /// </summary>
    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Total number of copies available in the library.
    /// This is a reference value; actual instances are tracked individually.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int TotalCopies { get; set; }

    /// <summary>
    /// The date and time when the book was added to the catalog.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The date and time when the book information was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Indicates if the book has been soft deleted.
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// The date and time when the book was deleted (null if not deleted).
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// The reason for deleting the book.
    /// </summary>
    [MaxLength(1000)]
    public string? DeletionReason { get; set; }

    // Navigation properties

    /// <summary>
    /// Navigation property: Collection of physical book instances for this book.
    /// </summary>
    public virtual ICollection<BookInstance> Instances { get; set; } = new List<BookInstance>();
}
