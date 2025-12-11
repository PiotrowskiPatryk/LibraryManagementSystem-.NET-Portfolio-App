using System.ComponentModel.DataAnnotations;
using Library.Models.Enums;

namespace Library.DTOs;

// ==========================================
// REQUEST DTOs
// ==========================================

/// <summary>
/// DTO for updating a user's role
/// </summary>
public class UpdateUserRoleDto
{
    [Required(ErrorMessage = "User type is required")]
    public UserType UserType { get; set; }
}

/// <summary>
/// DTO for creating a new librarian account
/// </summary>
public class CreateLibrarianDto
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// DTO for soft deleting a user
/// </summary>
public class SoftDeleteUserDto
{
    [StringLength(1000, ErrorMessage = "Deletion reason must not exceed 1000 characters")]
    public string? DeletionReason { get; set; }
}

// ==========================================
// RESPONSE DTOs
// ==========================================

/// <summary>
/// DTO for user information
/// </summary>
public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserType UserType { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsLockedOut { get; set; }
    public int ActiveBorrowCount { get; set; }
}
