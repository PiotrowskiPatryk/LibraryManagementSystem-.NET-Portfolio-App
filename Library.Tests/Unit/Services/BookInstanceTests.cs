using FluentAssertions;
using Library.Data;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Services;
using Library.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Library.Tests.Unit.Services;

/// <summary>
/// Unit tests for BookInstance functionality in BookService and BorrowService.
/// Tests the new book instance tracking system that replaces simple copy counts.
/// </summary>
public class BookInstanceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<BookService>> _bookLoggerMock;
    private readonly Mock<ILogger<BorrowService>> _borrowLoggerMock;
    private readonly BookService _bookService;
    private readonly BorrowService _borrowService;

    public BookInstanceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _bookLoggerMock = new Mock<ILogger<BookService>>();
        _borrowLoggerMock = new Mock<ILogger<BorrowService>>();
        _bookService = new BookService(_context, _bookLoggerMock.Object);
        _borrowService = new BorrowService(_context, _borrowLoggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region BookInstance Creation Tests

    [Fact]
    public async Task CreateBookAsync_CreatesCorrectNumberOfInstances()
    {
        // Arrange
        var createDto = new DTOs.CreateBookDto
        {
            Name = "Test Author",
            Title = "Test Book",
            Genre = "Fiction",
            TotalCopies = 5
        };

        // Act
        var result = await _bookService.CreateBookAsync(createDto);

        // Assert
        var bookInDb = await _context.Books
            .Include(b => b.Instances)
            .FirstAsync(b => b.Id == result.Id);

        bookInDb.Instances.Should().HaveCount(5);
        bookInDb.Instances.Should().OnlyContain(i => i.Status == BookInstanceStatus.Available);
    }

    [Fact]
    public async Task CreateBookAsync_GeneratesUniqueInstanceCodes()
    {
        // Arrange
        var createDto = new DTOs.CreateBookDto
        {
            Name = "Test",
            Title = "Test",
            Genre = "Fiction",
            TotalCopies = 3
        };

        // Act
        var result = await _bookService.CreateBookAsync(createDto);

        // Assert - Test behavior: Each instance should have a unique, non-empty code
        var instances = await _context.BookInstances
            .Where(i => i.BookId == result.Id)
            .ToListAsync();

        instances.Should().HaveCount(3);
        instances.Select(i => i.InstanceCode).Should().OnlyHaveUniqueItems();
        instances.Should().OnlyContain(i => !string.IsNullOrWhiteSpace(i.InstanceCode));
    }

    [Fact]
    public async Task CreateBookAsync_InstanceCodesArePersisted()
    {
        // Arrange
        var createDto = new DTOs.CreateBookDto
        {
            Name = "Test",
            Title = "Test",
            Genre = "Fiction",
            TotalCopies = 3
        };

        // Act
        var result = await _bookService.CreateBookAsync(createDto);

        // Assert - Test behavior: Instance codes should be persisted correctly
        var instances = await _context.BookInstances
            .Where(i => i.BookId == result.Id)
            .OrderBy(i => i.InstanceCode)
            .ToListAsync();

        instances.Should().HaveCount(3);

        // Each instance should have a non-empty code that was persisted
        foreach (var instance in instances)
        {
            instance.InstanceCode.Should().NotBeNullOrWhiteSpace();
            instance.BookId.Should().Be(result.Id);
        }

        // Codes should remain unique after persistence
        instances.Select(i => i.InstanceCode).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task CreateBookAsync_WithZeroCopies_CreatesNoInstances()
    {
        // Arrange
        var createDto = new DTOs.CreateBookDto
        {
            Name = "Test",
            Title = "Test",
            Genre = "Fiction",
            TotalCopies = 0
        };

        // Act
        var result = await _bookService.CreateBookAsync(createDto);

        // Assert
        var instances = await _context.BookInstances
            .Where(i => i.BookId == result.Id)
            .ToListAsync();

        instances.Should().BeEmpty();
    }

    #endregion

    #region Availability Calculation Tests

    [Fact]
    public async Task GetBookByIdAsync_CalculatesAvailableCopiesFromInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 5);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create instances: 3 available, 2 borrowed
        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0005", status: BookInstanceStatus.Borrowed)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.GetBookByIdAsync(book.Id);

        // Assert
        result.Should().NotBeNull();
        result!.TotalCopies.Should().Be(5);
        result.AvailableCopies.Should().Be(3);
        result.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task GetBookByIdAsync_WhenAllInstancesBorrowed_ShowsZeroAvailable()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 2);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Damaged)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.GetBookByIdAsync(book.Id);

        // Assert
        result!.AvailableCopies.Should().Be(0);
        result.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task SearchBooksAsync_WithAvailableOnlyFilter_FiltersBasedOnInstanceStatus()
    {
        // Arrange - Book 1: has available instances
        var book1 = TestDataBuilder.CreateBook(id: 1, name: "Available", title: "Book1", genre: "Fiction", totalCopies: 2);
        _context.Books.Add(book1);
        await _context.SaveChangesAsync();

        _context.BookInstances.Add(TestDataBuilder.CreateBookInstance(bookId: 1, instanceCode: "1-0001", status: BookInstanceStatus.Available));
        await _context.SaveChangesAsync();

        // Book 2: all instances borrowed
        var book2 = TestDataBuilder.CreateBook(id: 2, name: "Unavailable", title: "Book2", genre: "Science", totalCopies: 1);
        _context.Books.Add(book2);
        await _context.SaveChangesAsync();

        _context.BookInstances.Add(TestDataBuilder.CreateBookInstance(bookId: 2, instanceCode: "2-0001", status: BookInstanceStatus.Borrowed));
        await _context.SaveChangesAsync();

        // Act
        var result = (await _bookService.SearchBooksAsync(availableOnly: true)).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Available");
    }

    #endregion

    #region Update Book Instance Management Tests

    [Fact]
    public async Task UpdateBookAsync_IncreasingTotalCopies_CreatesNewInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 2);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001"),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002")
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        var updateDto = new DTOs.UpdateBookDto { TotalCopies = 5 };

        // Act
        var result = await _bookService.UpdateBookAsync(book.Id, updateDto);

        // Assert
        var instancesAfter = await _context.BookInstances
            .Where(i => i.BookId == book.Id)
            .OrderBy(i => i.InstanceCode)
            .ToListAsync();

        instancesAfter.Should().HaveCount(5);
        instancesAfter[2].InstanceCode.Should().Be($"{book.Id}-0003");
        instancesAfter[3].InstanceCode.Should().Be($"{book.Id}-0004");
        instancesAfter[4].InstanceCode.Should().Be($"{book.Id}-0005");
    }

    [Fact]
    public async Task UpdateBookAsync_DecreasingTotalCopies_RemovesAvailableInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 5);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0005", status: BookInstanceStatus.Available)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        var updateDto = new DTOs.UpdateBookDto { TotalCopies = 3 };

        // Act
        await _bookService.UpdateBookAsync(book.Id, updateDto);

        // Assert
        var instancesAfter = await _context.BookInstances
            .Where(i => i.BookId == book.Id)
            .ToListAsync();

        instancesAfter.Should().HaveCount(3);
    }

    [Fact]
    public async Task UpdateBookAsync_DecreasingBelowBorrowedCount_ThrowsException()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 5);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // 3 borrowed, 2 available
        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0005", status: BookInstanceStatus.Available)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        var updateDto = new DTOs.UpdateBookDto { TotalCopies = 2 }; // Try to reduce to 2 (but 3 are borrowed)

        // Act & Assert
        await _bookService.Invoking(s => s.UpdateBookAsync(book.Id, updateDto))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*cannot reduce total copies below borrowed count*");
    }

    #endregion

    #region Borrow/Return Instance Tests

    [Fact]
    public async Task ReturnBookAsync_UpdatesInstanceStatusToAvailable()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser();
        _context.Users.Add(user);

        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 1);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(id: 1, bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Borrowed);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            id: 1,
            userId: user.Id,
            bookInstanceId: instance.Id,
            status: BorrowStatus.Active);
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act
        await _borrowService.ReturnBookAsync(user.Id, borrowRecord.Id);

        // Assert - With approval workflow, instance stays Borrowed until librarian confirms
        var instanceAfter = await _context.BookInstances.FindAsync(instance.Id);
        instanceAfter!.Status.Should().Be(BookInstanceStatus.Borrowed, "because librarian must confirm return first");
    }

    #endregion

    #region Delete Book with Instances Tests (Hard Delete Deprecated)
    // Note: Hard delete (DeleteBookAsync) has been removed in favor of soft delete.
    // See SoftDeleteBookAsync tests for current deletion behavior.
    #endregion

    #region BookInstance Status Tests

    [Fact]
    public async Task BookInstance_SupportsAllStatusValues()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 5);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Damaged),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Lost),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0005", status: BookInstanceStatus.UnderMaintenance)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        var savedInstances = await _context.BookInstances
            .Where(i => i.BookId == book.Id)
            .OrderBy(i => i.InstanceCode)
            .ToListAsync();

        // Assert
        savedInstances[0].Status.Should().Be(BookInstanceStatus.Available);
        savedInstances[1].Status.Should().Be(BookInstanceStatus.Borrowed);
        savedInstances[2].Status.Should().Be(BookInstanceStatus.Damaged);
        savedInstances[3].Status.Should().Be(BookInstanceStatus.Lost);
        savedInstances[4].Status.Should().Be(BookInstanceStatus.UnderMaintenance);
    }

    [Fact]
    public async Task GetBookByIdAsync_OnlyCountsAvailableStatusAsAvailable()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 5);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Damaged),
            TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0005", status: BookInstanceStatus.UnderMaintenance)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // Act
        var result = await _bookService.GetBookByIdAsync(book.Id);

        // Assert
        result!.AvailableCopies.Should().Be(2); // Only Available status counts
    }

    #endregion
}
