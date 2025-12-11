using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;

namespace Library.Services;

public interface IBookService
{
    // ==========================================
    // BOOK OPERATIONS
    // ==========================================

    /// <summary>
    /// Retrieves all books ordered by creation date (newest first).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of all BookDto objects</returns>
    Task<IEnumerable<BookDto>> GetAllBooksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a specific book by ID.
    /// </summary>
    /// <param name="id">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The BookDto or null if not found</returns>
    Task<BookDto?> GetBookByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for books by name, genre, or availability status.
    /// </summary>
    /// <param name="name">Optional book name or title to search for</param>
    /// <param name="genre">Optional genre to filter by</param>
    /// <param name="availableOnly">If true, returns only books with available instances; if null or false, returns all matching books</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of BookDto objects matching the search criteria</returns>
    Task<IEnumerable<BookDto>> SearchBooksAsync(string? name = null, string? genre = null, bool? availableOnly = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new book with auto-generated book instances.
    /// </summary>
    /// <param name="createBookDto">The book data to create</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The created BookDto with generated instances</returns>
    /// <exception cref="InvalidOperationException">If validation fails</exception>
    Task<BookDto> CreateBookAsync(CreateBookDto createBookDto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing book and its instance count.
    /// </summary>
    /// <param name="id">The ID of the book to update</param>
    /// <param name="updateBookDto">The book data to update</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The updated BookDto or null if book not found</returns>
    /// <exception cref="InvalidOperationException">If cannot reduce copies below borrowed count</exception>
    Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto, CancellationToken cancellationToken = default);

    // ==========================================
    // SOFT DELETE OPERATIONS
    // ==========================================

    /// <summary>
    /// Soft deletes a book and all its instances if no active/pending borrows exist.
    /// </summary>
    /// <param name="id">The ID of the book to soft delete</param>
    /// <param name="reason">The reason for deletion</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The soft-deleted book DTO</returns>
    /// <exception cref="InvalidOperationException">If book has active/pending borrows</exception>
    Task<DeletedBookDto> SoftDeleteBookAsync(int id, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores a soft-deleted book and all its instances.
    /// </summary>
    /// <param name="id">The ID of the book to restore</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The restored book DTO or null if not found</returns>
    Task<BookDto?> RestoreBookAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all soft-deleted books.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of deleted book DTOs</returns>
    Task<IEnumerable<DeletedBookDto>> GetDeletedBooksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft deletes a specific book instance.
    /// </summary>
    /// <param name="instanceId">The ID of the instance to soft delete</param>
    /// <param name="reason">The reason for deletion</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The soft-deleted instance DTO</returns>
    /// <exception cref="InvalidOperationException">If instance has active/pending borrows</exception>
    Task<DeletedBookInstanceDto> SoftDeleteInstanceAsync(int instanceId, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores a soft-deleted book instance.
    /// </summary>
    /// <param name="instanceId">The ID of the instance to restore</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The restored instance DTO or null if not found</returns>
    Task<BookInstanceDto?> RestoreInstanceAsync(int instanceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all soft-deleted instances for a book.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of deleted instance DTOs</returns>
    Task<IEnumerable<DeletedBookInstanceDto>> GetDeletedInstancesAsync(int bookId, CancellationToken cancellationToken = default);

    // ==========================================
    // BOOK INSTANCE OPERATIONS
    // ==========================================

    /// <summary>
    /// Creates a new book instance for a given book.
    /// Instance code must be provided manually (e.g., barcode, ISBN, or custom code).
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="instanceCode">The unique instance code (required). Can be barcode, ISBN, or any unique identifier.</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The created BookInstance</returns>
    /// <exception cref="InvalidOperationException">If book not found, instance code is empty, or code already exists</exception>
    Task<BookInstance> CreateInstanceAsync(int bookId, string? instanceCode = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all instances for a given book.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of BookInstance entities</returns>
    Task<IEnumerable<BookInstance>> GetInstancesByBookIdAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the first available instance of a book for borrowing.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>An available BookInstance or null if none available</returns>
    Task<BookInstance?> GetAvailableInstanceAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a book instance by its unique code.
    /// </summary>
    /// <param name="instanceCode">The unique instance code (e.g., "1-0001")</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The BookInstance or null if not found</returns>
    Task<BookInstance?> GetInstanceByCodeAsync(string instanceCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a specific book instance by ID.
    /// </summary>
    /// <param name="instanceId">The ID of the book instance</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The BookInstance or null if not found</returns>
    Task<BookInstance?> GetInstanceByIdAsync(int instanceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the status of a book instance.
    /// </summary>
    /// <param name="instanceId">The ID of the instance to update</param>
    /// <param name="status">The new status</param>
    /// <param name="notes">Optional notes explaining the status change</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The updated BookInstance</returns>
    Task<BookInstance> UpdateInstanceStatusAsync(int instanceId, BookInstanceStatus status, string? notes = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of available instances for a book.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of available instances</returns>
    Task<int> GetAvailableCountAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of borrowed instances for a book.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of borrowed instances</returns>
    Task<int> GetBorrowedCountAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the total count of instances for a book.
    /// </summary>
    /// <param name="bookId">The ID of the book</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Total number of instances</returns>
    Task<int> GetTotalCountAsync(int bookId, CancellationToken cancellationToken = default);
}
