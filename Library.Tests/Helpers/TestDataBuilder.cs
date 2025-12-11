using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;

namespace Library.Tests.Helpers;

/// <summary>
/// Builder pattern for creating test data objects.
/// Provides fluent API for constructing test entities with sensible defaults.
/// </summary>
public static class TestDataBuilder
{
    /// <summary>
    /// Creates a test Book entity with default values.
    /// </summary>
    public static Book CreateBook(
        int? id = null,
        string name = "Test Author",
        string title = "Test Book",
        string genre = "Fiction",
        string description = "A test book",
        int totalCopies = 5,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        bool createInstances = false)
    {
        var now = DateTime.UtcNow;
        var book = new Book
        {
            Id = id ?? 0,
            Name = name,
            Title = title,
            Genre = genre,
            Description = description,
            ImageUrl = "https://example.com/book.jpg",
            TotalCopies = totalCopies,
            CreatedAt = createdAt ?? now,
            UpdatedAt = updatedAt ?? now
        };

        // Create instances if requested
        if (createInstances && id.HasValue && id.Value > 0)
        {
            for (int i = 1; i <= totalCopies; i++)
            {
                book.Instances.Add(CreateBookInstance(
                    bookId: id.Value,
                    instanceCode: $"{id.Value}-{i:D4}",
                    status: BookInstanceStatus.Available));
            }
        }

        return book;
    }

    /// <summary>
    /// Creates a test BookInstance entity with default values.
    /// </summary>
    public static BookInstance CreateBookInstance(
        int? id = null,
        int bookId = 1,
        string? instanceCode = null,
        BookInstanceStatus status = BookInstanceStatus.Available,
        string? notes = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
    {
        var now = DateTime.UtcNow;
        return new BookInstance
        {
            Id = id ?? 0,
            BookId = bookId,
            InstanceCode = instanceCode ?? $"{bookId}-0001",
            Status = status,
            Notes = notes,
            CreatedAt = createdAt ?? now,
            UpdatedAt = updatedAt ?? now
        };
    }

    /// <summary>
    /// Creates a test ApplicationUser entity with default values.
    /// </summary>
    public static ApplicationUser CreateUser(
        string? id = null,
        string userName = "testuser",
        string email = "test@example.com",
        UserType userType = UserType.User)
    {
        return new ApplicationUser
        {
            Id = id ?? Guid.NewGuid().ToString(),
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            UserType = userType,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test BorrowRecord entity with default values.
    /// </summary>
    public static BorrowRecord CreateBorrowRecord(
        int? id = null,
        string? userId = null,
        int? bookInstanceId = null,
        DateTime? borrowedDate = null,
        DateTime? dueDate = null,
        DateTime? returnedDate = null,
        BorrowStatus status = BorrowStatus.Active)
    {
        var borrowed = borrowedDate ?? DateTime.UtcNow;
        return new BorrowRecord
        {
            Id = id ?? 0,
            UserId = userId ?? Guid.NewGuid().ToString(),
            BookInstanceId = bookInstanceId ?? 1,
            BorrowedDate = borrowed,
            DueDate = dueDate ?? borrowed.AddDays(14),
            ReturnedDate = returnedDate,
            Status = status,
            RequestStatus = BorrowRequestStatus.Approved, // Default to approved for test compatibility
            RequestedAt = borrowed,
            ApprovedAt = borrowed,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test RegisterDto with default values.
    /// </summary>
    public static RegisterDto CreateRegisterDto(
        string userName = "testuser",
        string email = "test@example.com",
        string password = "Password123!",
        string? confirmPassword = null)
    {
        return new RegisterDto
        {
            UserName = userName,
            Email = email,
            Password = password,
            ConfirmPassword = confirmPassword ?? password
        };
    }

    /// <summary>
    /// Creates a test LoginDto with default values.
    /// </summary>
    public static LoginDto CreateLoginDto(
        string email = "test@example.com",
        string password = "Password123!")
    {
        return new LoginDto
        {
            Email = email,
            Password = password
        };
    }

    /// <summary>
    /// Creates a test BookDto with default values.
    /// </summary>
    public static BookDto CreateBookDto(
        string name = "Test Author",
        string title = "Test Book",
        string genre = "Fiction",
        string description = "A test book",
        int totalCopies = 5)
    {
        return new BookDto
        {
            Name = name,
            Title = title,
            Genre = genre,
            Description = description,
            ImageUrl = "https://example.com/book.jpg",
            TotalCopies = totalCopies
        };
    }
}
