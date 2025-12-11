using Library.Data;
using Library.DTOs;
using Library.Exceptions;
using Library.Extensions;
using Library.Factories;
using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Services;

public class BookService(ApplicationDbContext context, ILogger<BookService> logger) : IBookService
{
    public async Task<IEnumerable<BookDto>> GetAllBooksAsync(CancellationToken cancellationToken = default)
    {
        var books = await context.Books
            .Include(b => b.Instances)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

        return BookFactory.CreateBookDtos(books);
    }

    public async Task<BookDto?> GetBookByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await context.Books
            .Include(b => b.Instances)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        return book == null ? null : BookFactory.CreateBookDto(book);
    }

    public async Task<IEnumerable<BookDto>> SearchBooksAsync(string? name = null, string? genre = null, bool? availableOnly = null, CancellationToken cancellationToken = default)
    {
        var query = context.Books.AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(b => b.Name.Contains(name) || b.Title.Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            query = query.Where(b => b.Genre.Contains(genre));
        }

        // Include instances for availability calculation
        query = query.Include(b => b.Instances);

        if (availableOnly == true)
        {
            query = query.Where(b => b.Instances.Any(i => i.Status == BookInstanceStatus.Available));
        }

        var books = await query
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

        return BookFactory.CreateBookDtos(books);
    }

    public async Task<BookDto> CreateBookAsync(CreateBookDto createBookDto, CancellationToken cancellationToken = default)
    {
        var book = new Book
        {
            Name = createBookDto.Name,
            Title = createBookDto.Title,
            Genre = createBookDto.Genre,
            Description = createBookDto.Description,
            ImageUrl = createBookDto.ImageUrl,
            TotalCopies = createBookDto.TotalCopies,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Books.Add(book);
        await context.SaveChangesAsync(cancellationToken);

        // Auto-generate instances for initial book creation
        // Uses format: {BookId}-{SequentialNumber} (e.g., "1-0001", "1-0002", etc.)
        for (int i = 1; i <= createBookDto.TotalCopies; i++)
        {
            var instance = new BookInstance
            {
                BookId = book.Id,
                InstanceCode = $"{book.Id}-{i:D4}",
                Status = BookInstanceStatus.Available,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            context.BookInstances.Add(instance);
        }
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book created with {InstanceCount} instances: {BookId} - {BookName}",
            createBookDto.TotalCopies, book.Id, book.Name);

        // Reload book to return with instances
        book = await context.Books
            .Include(b => b.Instances)
            .FirstAsync(b => b.Id == book.Id, cancellationToken);

        return BookFactory.CreateBookDto(book);
    }

    public async Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto, CancellationToken cancellationToken = default)
    {
        var book = await context.Books
            .Include(b => b.Instances)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book == null)
        {
            return null;
        }

        // Update only provided fields
        if (!string.IsNullOrWhiteSpace(updateBookDto.Name))
        {
            book.Name = updateBookDto.Name;
        }

        if (!string.IsNullOrWhiteSpace(updateBookDto.Title))
        {
            book.Title = updateBookDto.Title;
        }

        if (!string.IsNullOrWhiteSpace(updateBookDto.Genre))
        {
            book.Genre = updateBookDto.Genre;
        }

        if (updateBookDto.Description != null)
        {
            book.Description = updateBookDto.Description;
        }

        if (updateBookDto.ImageUrl != null)
        {
            book.ImageUrl = updateBookDto.ImageUrl;
        }

        if (updateBookDto.TotalCopies.HasValue)
        {
            var currentInstanceCount = book.Instances.Count;
            var difference = updateBookDto.TotalCopies.Value - currentInstanceCount;

            if (difference > 0)
            {
                // Add new instances using auto-generated codes
                for (int i = 1; i <= difference; i++)
                {
                    var instance = new BookInstance
                    {
                        BookId = book.Id,
                        InstanceCode = $"{book.Id}-{currentInstanceCount + i:D4}",
                        Status = BookInstanceStatus.Available,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    context.BookInstances.Add(instance);
                }
            }
            else if (difference < 0)
            {
                // Remove excess available instances (only remove available ones)
                var instancesToRemove = book.Instances
                    .Where(i => i.IsAvailable())
                    .OrderByDescending(i => i.CreatedAt)
                    .Take(Math.Abs(difference))
                    .ToList();

                if (instancesToRemove.Count < Math.Abs(difference))
                {
                    logger.LogWarning("Cannot reduce copies - not enough available instances");
                    throw new InvalidOperationException("Cannot reduce total copies below borrowed count");
                }

                context.BookInstances.RemoveRange(instancesToRemove);
            }

            book.TotalCopies = updateBookDto.TotalCopies.Value;
            logger.LogInformation("Book total copies updated: {BookId} - {BookName} (TotalCopies: {TotalCopies})",
                book.Id, book.Name, updateBookDto.TotalCopies.Value);
        }

        book.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book updated: {BookId} - {BookName}", book.Id, book.Name);

        return BookFactory.CreateBookDto(book);
    }

    // ==========================================
    // SOFT DELETE METHODS
    // ==========================================

    public async Task<DeletedBookDto> SoftDeleteBookAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        var book = await context.Books
            .IgnoreQueryFilters()
            .Include(b => b.Instances)
            .ThenInclude(i => i.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book == null)
        {
            throw new InvalidOperationException("Book not found");
        }

        if (book.IsDeleted)
        {
            throw new InvalidOperationException("Book is already deleted");
        }

        // Enhanced status check: prevent deletion if any instance has active/pending borrows
        var hasActiveBorrows = book.Instances
            .Any(i => i.BorrowRecords.Any(br => br.PreventsInstanceDeletion()));

        if (hasActiveBorrows)
        {
            logger.LogWarning("Cannot soft delete book {BookId} - has active or pending borrows", id);
            throw new InvalidOperationException(
                "Cannot delete book with active or pending borrows. Please wait for all instances to be returned and confirmed.");
        }

        // Soft delete the book
        book.IsDeleted = true;
        book.DeletedAt = DateTime.UtcNow;
        book.DeletionReason = reason;

        // Cascade soft delete to all instances
        foreach (var instance in book.Instances)
        {
            instance.IsDeleted = true;
            instance.DeletedAt = DateTime.UtcNow;
            instance.DeletionReason = $"Parent book deleted: {reason}";
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book soft deleted: {BookId} - {BookName}, Instances: {InstanceCount}, Reason: {Reason}",
            id, book.Name, book.Instances.Count, reason);

        return CreateDeletedBookDto(book);
    }

    public async Task<BookDto?> RestoreBookAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await context.Books
            .IgnoreQueryFilters()
            .Include(b => b.Instances)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book == null)
        {
            return null;
        }

        if (!book.IsDeleted)
        {
            throw new InvalidOperationException("Book is not deleted");
        }

        // Restore the book
        book.RestoreSoftDeleted();

        // Restore all instances
        foreach (var instance in book.Instances.Where(i => i.IsDeleted))
        {
            instance.RestoreSoftDeleted();
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book restored: {BookId} - {BookName}", id, book.Name);

        return BookFactory.CreateBookDto(book);
    }

    public async Task<IEnumerable<DeletedBookDto>> GetDeletedBooksAsync(CancellationToken cancellationToken = default)
    {
        var deletedBooks = await context.Books
            .IgnoreQueryFilters()
            .Where(b => b.IsDeleted)
            .Include(b => b.Instances)
            .OrderByDescending(b => b.DeletedAt)
            .ToListAsync(cancellationToken);

        return deletedBooks.Select(CreateDeletedBookDto);
    }

    public async Task<DeletedBookInstanceDto> SoftDeleteInstanceAsync(int instanceId, string reason, CancellationToken cancellationToken = default)
    {
        var instance = await context.BookInstances
            .IgnoreQueryFilters()
            .Include(i => i.BorrowRecords)
            .Include(i => i.Book)
            .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);

        if (instance == null)
        {
            throw new InvalidOperationException("Book instance not found");
        }

        if (instance.IsDeleted)
        {
            throw new InvalidOperationException("Book instance is already deleted");
        }

        // Check for active/pending borrows
        var hasActiveBorrows = instance.BorrowRecords
            .Any(br => br.PreventsInstanceDeletion());

        if (hasActiveBorrows)
        {
            logger.LogWarning("Cannot soft delete instance {InstanceId} - has active or pending borrows", instanceId);
            throw new InvalidOperationException(
                "Cannot delete book instance with active or pending borrows.");
        }

        // Soft delete the instance
        instance.IsDeleted = true;
        instance.DeletedAt = DateTime.UtcNow;
        instance.DeletionReason = reason;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book instance soft deleted: {InstanceId} - {InstanceCode}, Reason: {Reason}",
            instanceId, instance.InstanceCode, reason);

        return CreateDeletedInstanceDto(instance);
    }

    public async Task<BookInstanceDto?> RestoreInstanceAsync(int instanceId, CancellationToken cancellationToken = default)
    {
        var instance = await context.BookInstances
            .IgnoreQueryFilters()
            .Include(i => i.Book)
            .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);

        if (instance == null)
        {
            return null;
        }

        if (!instance.IsDeleted)
        {
            throw new InvalidOperationException("Book instance is not deleted");
        }

        // Check if parent book is deleted
        if (instance.Book.IsDeleted)
        {
            throw new InvalidOperationException(
                "Cannot restore instance - parent book is deleted. Restore the book first.");
        }

        // Restore the instance
        instance.RestoreSoftDeleted();

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book instance restored: {InstanceId} - {InstanceCode}", instanceId, instance.InstanceCode);

        return BookFactory.CreateInstanceDto(instance);
    }

    public async Task<IEnumerable<DeletedBookInstanceDto>> GetDeletedInstancesAsync(int bookId, CancellationToken cancellationToken = default)
    {
        var deletedInstances = await context.BookInstances
            .IgnoreQueryFilters()
            .Where(i => i.BookId == bookId && i.IsDeleted)
            .Include(i => i.Book)
            .OrderByDescending(i => i.DeletedAt)
            .ToListAsync(cancellationToken);

        return deletedInstances.Select(CreateDeletedInstanceDto);
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    private DeletedBookDto CreateDeletedBookDto(Book book)
    {
        var baseDto = BookFactory.CreateBookDto(book);
        return new DeletedBookDto
        {
            Id = baseDto.Id,
            Name = baseDto.Name,
            Title = baseDto.Title,
            Genre = baseDto.Genre,
            Description = baseDto.Description,
            ImageUrl = baseDto.ImageUrl,
            TotalCopies = baseDto.TotalCopies,
            AvailableCopies = baseDto.AvailableCopies,
            IsAvailable = baseDto.IsAvailable,
            CreatedAt = baseDto.CreatedAt,
            UpdatedAt = baseDto.UpdatedAt,
            IsDeleted = book.IsDeleted,
            DeletedAt = book.DeletedAt,
            DeletionReason = book.DeletionReason
        };
    }

    private DeletedBookInstanceDto CreateDeletedInstanceDto(BookInstance instance)
    {
        var baseDto = BookFactory.CreateInstanceDto(instance);
        return new DeletedBookInstanceDto
        {
            Id = baseDto.Id,
            BookId = baseDto.BookId,
            InstanceCode = baseDto.InstanceCode,
            Status = baseDto.Status,
            Notes = baseDto.Notes,
            CreatedAt = baseDto.CreatedAt,
            UpdatedAt = baseDto.UpdatedAt,
            IsDeleted = instance.IsDeleted,
            DeletedAt = instance.DeletedAt,
            DeletionReason = instance.DeletionReason
        };
    }

    // ==========================================
    // BOOK INSTANCE METHODS
    // ==========================================

    public async Task<BookInstance> CreateInstanceAsync(int bookId, string? instanceCode = null, CancellationToken cancellationToken = default)
    {
        // Verify book exists
        var book = await context.Books.FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);
        if (book == null)
        {
            throw new ResourceNotFoundException("Book", bookId);
        }

        // Validate instanceCode is provided
        if (string.IsNullOrWhiteSpace(instanceCode))
        {
            throw new ValidationException("Instance code is required and cannot be empty");
        }

        // Check for duplicate instance code
        var existingCode = await context.BookInstances
            .FirstOrDefaultAsync(bi => bi.InstanceCode == instanceCode, cancellationToken);

        if (existingCode != null)
        {
            throw new ValidationException($"Instance code '{instanceCode}' already exists");
        }

        var instance = new BookInstance
        {
            BookId = bookId,
            InstanceCode = instanceCode,
            Status = BookInstanceStatus.Available,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.BookInstances.Add(instance);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book instance created: BookId={BookId}, InstanceCode={InstanceCode}, InstanceId={InstanceId}",
            bookId, instanceCode, instance.Id);

        return instance;
    }

    public async Task<IEnumerable<BookInstance>> GetInstancesByBookIdAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .Where(bi => bi.BookId == bookId)
            .OrderBy(bi => bi.InstanceCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<BookInstance?> GetAvailableInstanceAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .FirstOrDefaultAsync(bi => bi.BookId == bookId && bi.Status == BookInstanceStatus.Available, cancellationToken);
    }

    public async Task<BookInstance?> GetInstanceByCodeAsync(string instanceCode, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .Include(bi => bi.Book)
            .FirstOrDefaultAsync(bi => bi.InstanceCode == instanceCode, cancellationToken);
    }

    public async Task<BookInstance?> GetInstanceByIdAsync(int instanceId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .Include(bi => bi.Book)
            .FirstOrDefaultAsync(bi => bi.Id == instanceId, cancellationToken);
    }

    public async Task<BookInstance> UpdateInstanceStatusAsync(int instanceId, BookInstanceStatus status, string? notes = null, CancellationToken cancellationToken = default)
    {
        var instance = await context.BookInstances.FirstOrDefaultAsync(bi => bi.Id == instanceId, cancellationToken);
        if (instance == null)
        {
            throw new InvalidOperationException($"Book instance with ID {instanceId} not found");
        }

        var oldStatus = instance.Status;
        instance.Status = status;
        instance.Notes = notes;
        instance.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Book instance status updated: InstanceId={InstanceId}, OldStatus={OldStatus}, NewStatus={NewStatus}",
            instanceId, oldStatus, status);

        return instance;
    }

    public async Task<int> GetAvailableCountAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .WhereAvailable()
            .CountAsync(cancellationToken);
    }

    public async Task<int> GetBorrowedCountAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .Where(bi => bi.BookId == bookId)
            .CountBorrowedAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await context.BookInstances
            .Where(bi => bi.BookId == bookId)
            .CountAsync(cancellationToken);
    }

}
