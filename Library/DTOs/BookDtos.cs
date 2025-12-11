using System.ComponentModel.DataAnnotations;
using Library.Models.Enums;

namespace Library.DTOs;

// ==========================================
// REQUEST DTOs
// ==========================================

/// <summary>
/// DTO for creating a new book
/// </summary>
public class CreateBookDto
{
    [Required(ErrorMessage = "Book name is required")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Book title is required")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Genre is required")]
    [StringLength(100, ErrorMessage = "Genre cannot exceed 100 characters")]
    public string Genre { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    public string? Description { get; set; }

    [Url(ErrorMessage = "Invalid URL format")]
    [StringLength(500, ErrorMessage = "Image URL cannot exceed 500 characters")]
    public string? ImageUrl { get; set; }

    [Required(ErrorMessage = "Total copies is required")]
    [Range(1, 10000, ErrorMessage = "Total copies must be between 1 and 10000")]
    public int TotalCopies { get; set; }
}

/// <summary>
/// DTO for updating an existing book
/// </summary>
public class UpdateBookDto
{
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters")]
    public string? Name { get; set; }

    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string? Title { get; set; }

    [StringLength(100, ErrorMessage = "Genre cannot exceed 100 characters")]
    public string? Genre { get; set; }

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    public string? Description { get; set; }

    [Url(ErrorMessage = "Invalid URL format")]
    [StringLength(500, ErrorMessage = "Image URL cannot exceed 500 characters")]
    public string? ImageUrl { get; set; }

    [Range(1, 10000, ErrorMessage = "Total copies must be between 1 and 10000")]
    public int? TotalCopies { get; set; }
}

/// <summary>
/// DTO for borrowing a book (legacy)
/// </summary>
public class BorrowBookDto
{
    [Required(ErrorMessage = "Book ID is required")]
    public int BookId { get; set; }
}

// ==========================================
// RESPONSE DTOs
// ==========================================

/// <summary>
/// DTO for book information
/// </summary>
public class BookDto
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Genre { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Url]
    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [Range(1, 10000)]
    public int TotalCopies { get; set; }

    [Range(0, 10000)]
    public int AvailableCopies { get; set; }

    public bool IsAvailable { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

// ==========================================
// BOOK INSTANCE DTOs
// ==========================================

/// <summary>
/// DTO for creating a new book instance
/// </summary>
public class CreateInstanceDto
{
    [Required(ErrorMessage = "Book ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Book ID must be a positive number")]
    public int BookId { get; set; }

    [Required(ErrorMessage = "Instance code is required")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Instance code must be between 1 and 100 characters")]
    public string InstanceCode { get; set; } = string.Empty;
}

/// <summary>
/// DTO for updating a book instance status
/// </summary>
public class UpdateInstanceStatusDto
{
    [Required(ErrorMessage = "Status is required")]
    [EnumDataType(typeof(BookInstanceStatus), ErrorMessage = "Invalid status value")]
    public BookInstanceStatus Status { get; set; }

    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for book instance information
/// </summary>
public class BookInstanceDto
{
    public int Id { get; set; }

    [Required]
    public int BookId { get; set; }

    [Required]
    [StringLength(100)]
    public string InstanceCode { get; set; } = string.Empty;

    [Required]
    public BookInstanceStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

// ==========================================
// SOFT DELETE DTOs
// ==========================================

/// <summary>
/// DTO for soft deleting a book
/// </summary>
public class SoftDeleteBookDto
{
    [StringLength(1000, ErrorMessage = "Deletion reason must not exceed 1000 characters")]
    public string? DeletionReason { get; set; }
}

/// <summary>
/// DTO for soft deleting a book instance
/// </summary>
public class SoftDeleteInstanceDto
{
    [StringLength(1000, ErrorMessage = "Deletion reason must not exceed 1000 characters")]
    public string? DeletionReason { get; set; }
}

/// <summary>
/// DTO for deleted book information (includes deletion metadata)
/// </summary>
public class DeletedBookDto : BookDto
{
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletionReason { get; set; }
}

/// <summary>
/// DTO for deleted instance information
/// </summary>
public class DeletedBookInstanceDto : BookInstanceDto
{
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletionReason { get; set; }
}
