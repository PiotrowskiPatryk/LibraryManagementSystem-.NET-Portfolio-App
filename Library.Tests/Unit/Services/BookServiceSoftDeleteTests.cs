using FluentAssertions;
using Library.Data;
using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Services;
using Library.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Tests.Unit.Services;

public class BookServiceSoftDeleteTests : IAsyncLifetime
{
    private ApplicationDbContext _context = null!;
    private BookService _bookService = null!;
    private ILogger<BookService> _mockLogger = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _mockLogger = LoggerFactory.Create(builder => builder.AddConsole())
            .CreateLogger<BookService>();
        _bookService = new BookService(_context, _mockLogger);

        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
    }

    #region SoftDeleteBookAsync Tests

    [Fact]
    public async Task SoftDeleteBookAsync_WithValidBook_SoftDeletesBook()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available },
            new BookInstance { BookId = book.Id, InstanceCode = "1-002", Status = BookInstanceStatus.Available }
        };

        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        var reason = "Damaged books";

        // Act
        var result = await _bookService.SoftDeleteBookAsync(book.Id, reason);

        // Assert
        result.Should().NotBeNull();
        result.IsDeleted.Should().BeTrue();
        result.DeletedAt.Should().NotBeNull();
        result.DeletionReason.Should().Be(reason);

        // Verify in database
        var dbBook = await _context.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == book.Id);
        dbBook!.IsDeleted.Should().BeTrue();
        dbBook.DeletedAt.Should().NotBeNull();
        dbBook.DeletionReason.Should().Be(reason);
    }

    [Fact]
    public async Task SoftDeleteBookAsync_CascadesToInstances_AllInstancesSoftDeleted()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available },
            new BookInstance { BookId = book.Id, InstanceCode = "1-002", Status = BookInstanceStatus.Available },
            new BookInstance { BookId = book.Id, InstanceCode = "1-003", Status = BookInstanceStatus.Available }
        };

        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        await _bookService.SoftDeleteBookAsync(book.Id, "Reason");

        // Assert
        var dbInstances = await _context.BookInstances
            .IgnoreQueryFilters()
            .Where(i => i.BookId == book.Id)
            .ToListAsync();

        dbInstances.Should().HaveCount(3);
        dbInstances.Should().AllSatisfy(i => i.IsDeleted.Should().BeTrue());
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WithActiveBorrows_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var user = new ApplicationUser { UserName = $"user-{Guid.NewGuid()}", Email = $"user-{Guid.NewGuid()}@test.com" };
        var borrowRecord = new BorrowRecord
        {
            BookInstanceId = instance.Id,
            UserId = user.Id,
            Status = BorrowStatus.Active,
            RequestStatus = BorrowRequestStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteBookAsync(book.Id, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*active or pending borrows*");
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WithOverdueBorrows_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var user = new ApplicationUser { UserName = $"user-{Guid.NewGuid()}", Email = $"user-{Guid.NewGuid()}@test.com" };
        var borrowRecord = new BorrowRecord
        {
            BookInstanceId = instance.Id,
            UserId = user.Id,
            Status = BorrowStatus.Overdue,
            RequestStatus = BorrowRequestStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteBookAsync(book.Id, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*active or pending borrows*");
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WithWaitingForApprovalBorrows_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var user = new ApplicationUser { UserName = $"user-{Guid.NewGuid()}", Email = $"user-{Guid.NewGuid()}@test.com" };
        var borrowRecord = new BorrowRecord
        {
            BookInstanceId = instance.Id,
            UserId = user.Id,
            Status = BorrowStatus.WaitingForApproval,
            RequestStatus = BorrowRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteBookAsync(book.Id, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*active or pending borrows*");
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WithReturnedBorrows_Succeeds()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var user = new ApplicationUser { UserName = $"user-{Guid.NewGuid()}", Email = $"user-{Guid.NewGuid()}@test.com" };
        var borrowRecord = new BorrowRecord
        {
            BookInstanceId = instance.Id,
            UserId = user.Id,
            Status = BorrowStatus.Returned,
            RequestStatus = BorrowRequestStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.SoftDeleteBookAsync(book.Id, "Reason");

        // Assert
        result.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WhenBookNotFound_ThrowsException()
    {
        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteBookAsync(999, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Book not found");
    }

    [Fact]
    public async Task SoftDeleteBookAsync_WhenAlreadyDeleted_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        book.IsDeleted = true;
        book.DeletedAt = DateTime.UtcNow;

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteBookAsync(book.Id, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Book is already deleted");
    }

    #endregion

    #region RestoreBookAsync Tests

    [Fact]
    public async Task RestoreBookAsync_WithDeletedBook_RestoresBook()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        book.IsDeleted = true;
        book.DeletedAt = DateTime.UtcNow;
        book.DeletionReason = "Test deletion";

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available },
            new BookInstance { BookId = book.Id, InstanceCode = "1-002", Status = BookInstanceStatus.Available }
        };
        instances.ForEach(i => { i.IsDeleted = true; i.DeletedAt = DateTime.UtcNow; });

        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.RestoreBookAsync(book.Id);

        // Assert
        result.Should().NotBeNull();

        var dbBook = await _context.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == book.Id);
        dbBook!.IsDeleted.Should().BeFalse();
        dbBook.DeletedAt.Should().BeNull();
        dbBook.DeletionReason.Should().BeNull();

        var dbInstances = await _context.BookInstances
            .IgnoreQueryFilters()
            .Where(i => i.BookId == book.Id)
            .ToListAsync();
        dbInstances.Should().AllSatisfy(i => i.IsDeleted.Should().BeFalse());
    }

    [Fact]
    public async Task RestoreBookAsync_WhenNotDeleted_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.RestoreBookAsync(book.Id))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Book is not deleted");
    }

    #endregion

    #region GetDeletedBooksAsync Tests

    [Fact]
    public async Task GetDeletedBooksAsync_ReturnsOnlyDeletedBooks()
    {
        // Arrange
        var activeBook1 = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var activeBook2 = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var deletedBook1 = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var deletedBook2 = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var deletedBook3 = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };

        deletedBook1.IsDeleted = true;
        deletedBook1.DeletedAt = DateTime.UtcNow;
        deletedBook2.IsDeleted = true;
        deletedBook2.DeletedAt = DateTime.UtcNow.AddDays(-1);
        deletedBook3.IsDeleted = true;
        deletedBook3.DeletedAt = DateTime.UtcNow.AddDays(-2);

        _context.Books.AddRange(activeBook1, activeBook2, deletedBook1, deletedBook2, deletedBook3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.GetDeletedBooksAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().AllSatisfy(b => b.IsDeleted.Should().BeTrue());
    }

    #endregion

    #region SoftDeleteInstanceAsync Tests

    [Fact]
    public async Task SoftDeleteInstanceAsync_WithValidInstance_SoftDeletesInstance()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var reason = "Damaged copy";

        // Act
        var result = await _bookService.SoftDeleteInstanceAsync(instance.Id, reason);

        // Assert
        result.IsDeleted.Should().BeTrue();
        result.DeletedAt.Should().NotBeNull();
        result.DeletionReason.Should().Be(reason);
    }

    [Fact]
    public async Task SoftDeleteInstanceAsync_WithActiveBorrows_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var user = new ApplicationUser { UserName = $"user-{Guid.NewGuid()}", Email = $"user-{Guid.NewGuid()}@test.com" };
        var borrowRecord = new BorrowRecord
        {
            BookInstanceId = instance.Id,
            UserId = user.Id,
            Status = BorrowStatus.Active,
            RequestStatus = BorrowRequestStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.SoftDeleteInstanceAsync(instance.Id, "Reason"))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*active or pending borrows*");
    }

    #endregion

    #region RestoreInstanceAsync Tests

    [Fact]
    public async Task RestoreInstanceAsync_WhenParentBookDeleted_ThrowsException()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        book.IsDeleted = true;
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        instance.IsDeleted = true;
        instance.DeletedAt = DateTime.UtcNow;
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Act & Assert
        await FluentActions
            .Invoking(async () => await _bookService.RestoreInstanceAsync(instance.Id))
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*parent book is deleted*");
    }

    #endregion

    #region Query Filter Tests

    [Fact]
    public async Task GlobalQueryFilter_ExcludesDeletedBooks_FromNormalQueries()
    {
        // Arrange
        var activeBook = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var deletedBook = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        deletedBook.IsDeleted = true;
        deletedBook.DeletedAt = DateTime.UtcNow;

        _context.Books.AddRange(activeBook, deletedBook);
        await _context.SaveChangesAsync();

        // Act
        var books = await _bookService.GetAllBooksAsync();

        // Assert
        books.Should().HaveCount(1);
        books.First().Id.Should().Be(activeBook.Id);
    }

    [Fact]
    public async Task IgnoreQueryFilters_IncludesDeletedBooks()
    {
        // Arrange
        var activeBook = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        var deletedBook = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        deletedBook.IsDeleted = true;
        deletedBook.DeletedAt = DateTime.UtcNow;

        _context.Books.AddRange(activeBook, deletedBook);
        await _context.SaveChangesAsync();

        // Act
        var allBooks = await _context.Books
            .IgnoreQueryFilters()
            .ToListAsync();

        // Assert
        allBooks.Should().HaveCount(2);
    }

    #endregion

    #region GetDeletedInstancesAsync Tests

    [Fact]
    public async Task GetDeletedInstancesAsync_ReturnsDeletedInstancesForBook()
    {
        // Arrange
        var book = new Book { Name = "Test Book", Title = "Test", Genre = "Fiction" };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var deletedInstance1 = new BookInstance { BookId = book.Id, InstanceCode = "1-001", Status = BookInstanceStatus.Available };
        var deletedInstance2 = new BookInstance { BookId = book.Id, InstanceCode = "1-002", Status = BookInstanceStatus.Available };
        var activeInstance = new BookInstance { BookId = book.Id, InstanceCode = "1-003", Status = BookInstanceStatus.Available };

        deletedInstance1.IsDeleted = true;
        deletedInstance1.DeletedAt = DateTime.UtcNow;
        deletedInstance2.IsDeleted = true;
        deletedInstance2.DeletedAt = DateTime.UtcNow.AddDays(-1);

        _context.BookInstances.AddRange(deletedInstance1, deletedInstance2, activeInstance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.GetDeletedInstancesAsync(book.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().AllSatisfy(i => i.IsDeleted.Should().BeTrue());
    }

    #endregion

    #region Additional Edge Case Tests

    [Fact]
    public async Task SoftDeleteBookAsync_BookDeletedWhilePendingRequestExists_PreventsDelete()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 1);
        var user = TestDataBuilder.CreateUser();
        _context.Books.Add(book);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create a pending borrow request
        var borrowRequest = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance.Id,
            status: BorrowStatus.WaitingForApproval);
        _context.BorrowRecords.Add(borrowRequest);
        await _context.SaveChangesAsync();

        // Act & Assert - Try to soft delete book with pending request
        await _bookService.Invoking(s => s.SoftDeleteBookAsync(book.Id, "Testing deletion"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*active or pending borrows*");
    }

    [Fact]
    public async Task RestoreBookAsync_InstancesAlsoRestored_AllInstancesAvailableAgain()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 3);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001"),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002"),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003")
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Soft delete the book (which cascades to instances)
        await _bookService.SoftDeleteBookAsync(book.Id, "Deleting");

        // Verify all instances are deleted
        var deletedInstances = await _context.BookInstances
            .IgnoreQueryFilters()
            .Where(i => i.BookId == book.Id)
            .Where(i => i.IsDeleted)
            .ToListAsync();
        deletedInstances.Should().HaveCount(3);

        // Act - Restore the book
        var restoredBookDto = await _bookService.RestoreBookAsync(book.Id);

        // Assert - Book should be restored
        restoredBookDto.Should().NotBeNull();

        // Check in database that book and all instances are restored
        var restoredBook = await _context.Books
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == book.Id);
        restoredBook.Should().NotBeNull();
        restoredBook!.IsDeleted.Should().BeFalse();

        // All instances should be restored
        var restoredInstances = await _context.BookInstances
            .IgnoreQueryFilters()
            .Where(i => i.BookId == book.Id)
            .ToListAsync();
        restoredInstances.Should().HaveCount(3);
        restoredInstances.Should().AllSatisfy(i => i.IsDeleted.Should().BeFalse());
    }

    #endregion
}
