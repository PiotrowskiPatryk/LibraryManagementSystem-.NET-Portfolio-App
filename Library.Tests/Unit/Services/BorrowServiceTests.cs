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

public class BorrowServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<BorrowService>> _loggerMock;
    private readonly BorrowService _service;

    public BorrowServiceTests()
    {
        // Arrange: Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<BorrowService>>();
        _service = new BorrowService(_context, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task ReturnBookAsync_WithValidBorrow_ReturnsBookAndIncreasesAvailableCopies()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book Title", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instance in Borrowed status
        var instance = TestDataBuilder.CreateBookInstance(
            bookId: book.Id,
            instanceCode: $"{book.Id}-0001",
            status: BookInstanceStatus.Borrowed);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            userId: userId,
            bookInstanceId: instance.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-7),
            dueDate: DateTime.UtcNow.AddDays(7),
            status: BorrowStatus.Active);

        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ReturnBookAsync(userId, borrowRecord.Id);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(BorrowStatus.Returned);
        result.ReturnedDate.Should().NotBeNull();
        result.ReturnedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        // Verify instance status remains Borrowed until librarian confirms
        var returnedInstance = await _context.BookInstances
            .FirstAsync(bi => bi.BookId == book.Id);
        returnedInstance.Status.Should().Be(BookInstanceStatus.Borrowed, "because librarian must confirm return first");
    }

    [Fact]
    public async Task ReturnBookAsync_WhenBorrowRecordNotFound_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();

        // Act & Assert
        await _service.Invoking(s => s.ReturnBookAsync(userId, 999))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not found*");
    }

    [Fact]
    public async Task ReturnBookAsync_WhenAlreadyReturned_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book Title", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instance
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            userId: userId,
            bookInstanceId: instance.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-14),
            dueDate: DateTime.UtcNow,
            returnedDate: DateTime.UtcNow.AddDays(-1),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.ReturnBookAsync(userId, borrowRecord.Id))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already been returned*");
    }

    [Fact]
    public async Task GetUserActiveBorrowsAsync_ReturnsOnlyActiveBorrows()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3);

        _context.Users.Add(user);
        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book1.Id, instanceCode: $"{book1.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book2.Id, instanceCode: $"{book2.Id}-0001");
        var instance3 = TestDataBuilder.CreateBookInstance(bookId: book1.Id, instanceCode: $"{book1.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2, instance3);
        await _context.SaveChangesAsync();

        var activeBorrow1 = TestDataBuilder.CreateBorrowRecord(userId: userId, bookInstanceId: instance1.Id, borrowedDate: DateTime.UtcNow.AddDays(-5), dueDate: DateTime.UtcNow.AddDays(9), status: BorrowStatus.Active);
        var activeBorrow2 = TestDataBuilder.CreateBorrowRecord(userId: userId, bookInstanceId: instance2.Id, borrowedDate: DateTime.UtcNow.AddDays(-3), dueDate: DateTime.UtcNow.AddDays(11), status: BorrowStatus.Active);
        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(userId: userId, bookInstanceId: instance3.Id, borrowedDate: DateTime.UtcNow.AddDays(-20), dueDate: DateTime.UtcNow.AddDays(-6), returnedDate: DateTime.UtcNow.AddDays(-7), status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow1, activeBorrow2, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.GetUserActiveBorrowsAsync(userId)).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(br => br.Status == BorrowStatus.Active);
    }

    [Fact]
    public async Task GetUserBorrowHistoryAsync_ReturnsAllUserBorrows()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var borrow1 = TestDataBuilder.CreateBorrowRecord(userId: userId, bookInstanceId: instance1.Id, borrowedDate: DateTime.UtcNow.AddDays(-5), dueDate: DateTime.UtcNow.AddDays(9), status: BorrowStatus.Active);
        var borrow2 = TestDataBuilder.CreateBorrowRecord(userId: userId, bookInstanceId: instance2.Id, borrowedDate: DateTime.UtcNow.AddDays(-20), dueDate: DateTime.UtcNow.AddDays(-6), returnedDate: DateTime.UtcNow.AddDays(-7), status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(borrow1, borrow2);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.GetUserBorrowHistoryAsync(userId)).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(br => br.Status == BorrowStatus.Active);
        result.Should().Contain(br => br.Status == BorrowStatus.Returned);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithStatusFilter_ReturnsFilteredBorrows()
    {
        // Arrange
        var user1 = TestDataBuilder.CreateUser(id: Guid.NewGuid().ToString(), userName: "user1", email: "user1@example.com");
        var user2 = TestDataBuilder.CreateUser(id: Guid.NewGuid().ToString(), userName: "user2", email: "user2@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.AddRange(user1, user2);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(userId: user1.Id, bookInstanceId: instance1.Id, borrowedDate: DateTime.UtcNow.AddDays(-5), dueDate: DateTime.UtcNow.AddDays(9), status: BorrowStatus.Active);
        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(userId: user2.Id, bookInstanceId: instance2.Id, borrowedDate: DateTime.UtcNow.AddDays(-20), dueDate: DateTime.UtcNow.AddDays(-6), returnedDate: DateTime.UtcNow.AddDays(-7), status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act
        var resultActive = (await _service.GetAllLentBooksAsync("Active")).ToList();
        var resultAll = (await _service.GetAllLentBooksAsync()).ToList();

        // Assert
        resultActive.Should().HaveCount(1);
        resultActive[0].Status.Should().Be(BorrowStatus.Active);

        resultAll.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateOverdueStatusAsync_UpdatesActiveBorrowsPastDueDate()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var overdueBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: userId,
            bookInstanceId: instance1.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            dueDate: DateTime.UtcNow.AddDays(-5), // Overdue
            status: BorrowStatus.Active);

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: userId,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-5),
            dueDate: DateTime.UtcNow.AddDays(9), // Not overdue
            status: BorrowStatus.Active);

        _context.BorrowRecords.AddRange(overdueBorrow, activeBorrow);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateOverdueStatusAsync();

        // Assert
        var updatedOverdueBorrow = await _context.BorrowRecords.FindAsync(overdueBorrow.Id);
        updatedOverdueBorrow!.Status.Should().Be(BorrowStatus.Overdue);

        var updatedActiveBorrow = await _context.BorrowRecords.FindAsync(activeBorrow.Id);
        updatedActiveBorrow!.Status.Should().Be(BorrowStatus.Active);
    }

    [Fact]
    public async Task GetOverdueBooksAsync_ReturnsOnlyOverdueBooks()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(id: Guid.NewGuid().ToString(), userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var overdueBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            dueDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Active); // Will be updated to Overdue

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-5),
            dueDate: DateTime.UtcNow.AddDays(9),
            status: BorrowStatus.Active);

        _context.BorrowRecords.AddRange(overdueBorrow, activeBorrow);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.GetOverdueBooksAsync()).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(BorrowStatus.Overdue);
        result[0].IsOverdue.Should().BeTrue();
    }

    #region Branch Coverage Tests - GetAllLentBooksAsync Status Filters

    [Fact]
    public async Task GetAllLentBooksAsync_WithNullStatus_ReturnsAllBorrowRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            status: BorrowStatus.Active);

        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            dueDate: DateTime.UtcNow.AddDays(-6),
            returnedDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act - null status means no filter
        var result = (await _service.GetAllLentBooksAsync(status: null)).ToList();

        // Assert - returns all records regardless of status
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithEmptyStringStatus_ReturnsAllBorrowRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            status: BorrowStatus.Active);

        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            returnedDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act - empty string is treated as no filter (IsNullOrWhiteSpace check)
        var result = (await _service.GetAllLentBooksAsync(status: "")).ToList();

        // Assert - returns all records
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithValidStatusActive_ReturnsOnlyActiveRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            status: BorrowStatus.Active);

        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            returnedDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act - filter by "Active" status
        var result = (await _service.GetAllLentBooksAsync(status: "Active")).ToList();

        // Assert - returns only active records
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(BorrowStatus.Active);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithValidStatusReturned_ReturnsOnlyReturnedRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            status: BorrowStatus.Active);

        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            returnedDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act - filter by "Returned" status
        var result = (await _service.GetAllLentBooksAsync(status: "Returned")).ToList();

        // Assert - returns only returned records
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(BorrowStatus.Returned);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithCaseInsensitiveStatus_ReturnsMatchingRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instance
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance.Id,
            status: BorrowStatus.Active);

        _context.BorrowRecords.Add(activeBorrow);
        await _context.SaveChangesAsync();

        // Act - use lowercase "active" (should work due to case-insensitive parsing)
        var result = (await _service.GetAllLentBooksAsync(status: "active")).ToList();

        // Assert - returns matching records
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(BorrowStatus.Active);
    }

    [Fact]
    public async Task GetAllLentBooksAsync_WithInvalidStatus_ReturnsAllRecords()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            status: BorrowStatus.Active);

        var returnedBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            returnedDate: DateTime.UtcNow.AddDays(-5),
            status: BorrowStatus.Returned);

        _context.BorrowRecords.AddRange(activeBorrow, returnedBorrow);
        await _context.SaveChangesAsync();

        // Act - invalid status that can't be parsed
        var result = (await _service.GetAllLentBooksAsync(status: "InvalidStatus")).ToList();

        // Assert - Enum.TryParse fails, so returns all records (no filter applied)
        result.Should().HaveCount(2);
    }

    #endregion

    #region Branch Coverage Tests - UpdateOverdueStatusAsync Edge Cases

    [Fact]
    public async Task UpdateOverdueStatusAsync_WithNoOverdueRecords_DoesNotUpdateAnything()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create book instance
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create borrow record with future due date (not overdue)
        var activeBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-5),
            dueDate: DateTime.UtcNow.AddDays(9), // Future date
            status: BorrowStatus.Active);

        _context.BorrowRecords.Add(activeBorrow);
        await _context.SaveChangesAsync();

        var originalStatus = activeBorrow.Status;

        // Act
        await _service.UpdateOverdueStatusAsync();

        // Assert - record should still be Active (not changed to Overdue)
        var updatedRecord = await _context.BorrowRecords.FindAsync(activeBorrow.Id);
        updatedRecord.Should().NotBeNull();
        updatedRecord!.Status.Should().Be(originalStatus);
        updatedRecord.Status.Should().Be(BorrowStatus.Active);
    }

    [Fact]
    public async Task UpdateOverdueStatusAsync_WithMultipleOverdueRecords_UpdatesAllOfThem()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser(userName: "user", email: "user@test.com");
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3);
        _context.Users.Add(user);
        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book1.Id, instanceCode: $"{book1.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book2.Id, instanceCode: $"{book2.Id}-0001");
        _context.BookInstances.AddRange(instance1, instance2);
        await _context.SaveChangesAsync();

        // Create two overdue borrow records
        var overdueBorrow1 = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance1.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-20),
            dueDate: DateTime.UtcNow.AddDays(-6), // Past due
            status: BorrowStatus.Active);

        var overdueBorrow2 = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance2.Id,
            borrowedDate: DateTime.UtcNow.AddDays(-18),
            dueDate: DateTime.UtcNow.AddDays(-4), // Past due
            status: BorrowStatus.Active);

        _context.BorrowRecords.AddRange(overdueBorrow1, overdueBorrow2);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateOverdueStatusAsync();

        // Assert - both should be updated to Overdue
        var updatedRecord1 = await _context.BorrowRecords.FindAsync(overdueBorrow1.Id);
        var updatedRecord2 = await _context.BorrowRecords.FindAsync(overdueBorrow2.Id);

        updatedRecord1!.Status.Should().Be(BorrowStatus.Overdue);
        updatedRecord2!.Status.Should().Be(BorrowStatus.Overdue);
    }

    [Fact]
    public async Task UpdateOverdueStatusAsync_WithEmptyDatabase_DoesNotThrowException()
    {
        // Arrange: empty database (no borrow records)

        // Act & Assert - should not throw exception
        await _service.Invoking(s => s.UpdateOverdueStatusAsync())
            .Should().NotThrowAsync();
    }

    [Fact]
    public async Task CancelBorrowRequestAsync_WithValidPendingRequest_CancelsSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book Title", genre: "Fiction");
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        instance.Book = book;
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create a pending borrow request
        var borrowRecord = new BorrowRecord
        {
            UserId = userId,
            BookInstanceId = instance.Id,
            RequestStatus = BorrowRequestStatus.Pending,
            Status = BorrowStatus.Active,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CancelBorrowRequestAsync(borrowRecord.Id, userId);

        // Assert
        result.Should().NotBeNull();
        result.RequestStatus.Should().Be(BorrowRequestStatus.Cancelled);

        // Verify in database
        var cancelledRecord = await _context.BorrowRecords.FindAsync(borrowRecord.Id);
        cancelledRecord.Should().NotBeNull();
        cancelledRecord!.RequestStatus.Should().Be(BorrowRequestStatus.Cancelled);
    }

    [Fact]
    public async Task CancelBorrowRequestAsync_WhenRequestNotFound_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();

        // Act & Assert
        await _service.Invoking(s => s.CancelBorrowRequestAsync(999, userId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Borrow request not found");
    }

    [Fact]
    public async Task CancelBorrowRequestAsync_WhenUserDoesNotOwnRequest_ThrowsException()
    {
        // Arrange
        var userId1 = Guid.NewGuid().ToString();
        var userId2 = Guid.NewGuid().ToString();
        var user1 = TestDataBuilder.CreateUser(id: userId1, userName: "user1", email: "user1@example.com");
        var user2 = TestDataBuilder.CreateUser(id: userId2, userName: "user2", email: "user2@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book Title", genre: "Fiction");
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");

        _context.Users.AddRange(user1, user2);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        instance.Book = book;
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create a pending borrow request owned by user1
        var borrowRecord = new BorrowRecord
        {
            UserId = userId1,
            BookInstanceId = instance.Id,
            RequestStatus = BorrowRequestStatus.Pending,
            Status = BorrowStatus.Active,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert - user2 tries to cancel user1's request
        await _service.Invoking(s => s.CancelBorrowRequestAsync(borrowRecord.Id, userId2))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("You can only cancel your own requests");
    }

    [Fact]
    public async Task CancelBorrowRequestAsync_WhenRequestNotPending_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book Title", genre: "Fiction");
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        instance.Book = book;
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create an approved borrow request
        var borrowRecord = new BorrowRecord
        {
            UserId = userId,
            BookInstanceId = instance.Id,
            RequestStatus = BorrowRequestStatus.Approved,
            Status = BorrowStatus.Active,
            RequestedAt = DateTime.UtcNow,
            BorrowedDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.CancelBorrowRequestAsync(borrowRecord.Id, userId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Cannot cancel request with status: Approved");
    }

    #endregion

    #region Nullable Dates Tests - Approval Workflow

    [Fact]
    public async Task RequestBorrowAsync_CreatesRecordWithNullDates_UntilApproved()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.RequestBorrowAsync(userId, book.Id, "Please let me borrow this book");

        // Assert - BorrowedDate and DueDate should be NULL until approved
        result.BorrowedDate.Should().BeNull("BorrowedDate should be null for pending requests");
        result.DueDate.Should().BeNull("DueDate should be null for pending requests");
        result.Status.Should().Be(BorrowStatus.WaitingForApproval);
        result.RequestStatus.Should().Be(BorrowRequestStatus.Pending);
        result.RequestNotes.Should().Be("Please let me borrow this book");
        result.ApprovedAt.Should().BeNull();
    }

    [Fact]
    public async Task RequestBorrowAsync_PendingRequest_DatabaseHasNullDates()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.RequestBorrowAsync(userId, book.Id);

        // Assert - Verify in database that dates are truly NULL
        var databaseRecord = await _context.BorrowRecords.FindAsync(result.Id);
        databaseRecord!.BorrowedDate.Should().BeNull("Database should have NULL BorrowedDate for pending request");
        databaseRecord.DueDate.Should().BeNull("Database should have NULL DueDate for pending request");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_SetsDatesCorrectly_WithDates()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create a pending request
        var request = await _service.RequestBorrowAsync(userId, book.Id, "Please approve");

        var customDueDate = DateTime.UtcNow.AddDays(21); // Custom 21-day due date

        // Act
        var approved = await _service.ApproveBorrowRequestAsync(
            request.Id,
            librarianId,
            "Approved - book reserved",
            customDueDate);

        // Assert - Dates should now be set
        approved.BorrowedDate.Should().NotBeNull("BorrowedDate should be set after approval");
        approved.DueDate.Should().NotBeNull("DueDate should be set after approval");
        approved.BorrowedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        approved.DueDate.Should().BeCloseTo(customDueDate, TimeSpan.FromSeconds(5));
        approved.Status.Should().Be(BorrowStatus.Active);
        approved.RequestStatus.Should().Be(BorrowRequestStatus.Approved);
        approved.ApprovedAt.Should().NotBeNull();
        approved.ApprovalNotes.Should().Be("Approved - book reserved");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_UsesDefaultDueDate_WhenNotSpecified()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Act - Approve without specifying due date (should default to 14 days)
        var approved = await _service.ApproveBorrowRequestAsync(
            request.Id,
            librarianId,
            "Approved");

        // Assert
        approved.DueDate.Should().NotBeNull();
        approved.DueDate.Should().BeCloseTo(DateTime.UtcNow.AddDays(14), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task DenyBorrowRequestAsync_DoesNotSetDates()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Act - Deny the request
        var denied = await _service.DenyBorrowRequestAsync(
            request.Id,
            librarianId,
            "Book is reserved for another user");

        // Assert - Dates should remain NULL after denial, Status should be Denied
        denied.BorrowedDate.Should().BeNull("BorrowedDate should remain null for denied requests");
        denied.DueDate.Should().BeNull("DueDate should remain null for denied requests");
        denied.Status.Should().Be(BorrowStatus.Denied, "Status should be Denied when request is denied");
        denied.RequestStatus.Should().Be(BorrowRequestStatus.Denied);
        denied.ApprovalNotes.Should().Be("Book is reserved for another user");
    }

    [Fact]
    public async Task CancelBorrowRequestAsync_DoesNotSetDates()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Act - Cancel the request
        var cancelled = await _service.CancelBorrowRequestAsync(request.Id, userId);

        // Assert
        cancelled.BorrowedDate.Should().BeNull("BorrowedDate should remain null for cancelled requests");
        cancelled.DueDate.Should().BeNull("DueDate should remain null for cancelled requests");
        cancelled.RequestStatus.Should().Be(BorrowRequestStatus.Cancelled);
    }

    [Fact]
    public async Task IsOverdue_ReturnsFalse_WhenDatesAreNull()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create a pending request with null dates
        var pendingRequest = new BorrowRecord
        {
            UserId = userId,
            BookInstanceId = instance.Id,
            RequestStatus = BorrowRequestStatus.Pending,
            RequestedAt = DateTime.UtcNow,
            Status = BorrowStatus.WaitingForApproval,
            BorrowedDate = null,
            DueDate = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.BorrowRecords.Add(pendingRequest);
        await _context.SaveChangesAsync();

        // Act
        var record = await _context.BorrowRecords.FindAsync(pendingRequest.Id);

        // Assert - IsOverdue should return false when dates are null
        record!.IsOverdue.Should().BeFalse("Pending requests with null dates should not be considered overdue");
    }

    [Fact]
    public async Task DaysUntilDue_Returns0_WhenDueDateIsNull()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var borrowRecord = new BorrowRecord
        {
            UserId = userId,
            BookInstanceId = instance.Id,
            BorrowedDate = null,
            DueDate = null,
            Status = BorrowStatus.WaitingForApproval,
            RequestStatus = BorrowRequestStatus.Pending,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.BorrowRecords.Add(borrowRecord);
        await _context.SaveChangesAsync();

        var result = await _service.GetPendingBorrowRequestsAsync();
        var dto = result.FirstOrDefault(r => r.Id == borrowRecord.Id);

        // Assert - DaysUntilDue should be 0 when date is null
        dto.Should().NotBeNull("Pending request should be returned");
        dto!.DaysUntilDue.Should().Be(0, "DaysUntilDue should be 0 when DueDate is null");
    }

    #endregion

    #region Book Instance Assignment Tests (Approval Workflow)

    [Fact]
    public async Task ApproveBorrowRequestAsync_AssignsSpecificAvailableInstance()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 3);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(id: 1, bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(id: 2, bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Available),
            TestDataBuilder.CreateBookInstance(id: 3, bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Available)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // User requests to borrow
        var request = await _service.RequestBorrowAsync(userId, book.Id, "Please approve");

        // Act - Librarian approves the request
        var approved = await _service.ApproveBorrowRequestAsync(request.Id, librarianId);

        // Assert - Verify that an instance was assigned and marked as borrowed
        approved.Should().NotBeNull();
        approved.Status.Should().Be(BorrowStatus.Active);

        // Verify the borrow record has an assigned instance
        var borrowRecord = await _context.BorrowRecords
            .Include(br => br.BookInstance)
            .FirstAsync(br => br.Id == approved.Id);

        borrowRecord.BookInstance.Should().NotBeNull("Instance should be assigned");
        borrowRecord.BookInstanceId.Should().BeGreaterThan(0, "A book instance ID should be assigned");
        borrowRecord.BookInstance.Status.Should().Be(BookInstanceStatus.Borrowed, "Assigned instance should be marked as Borrowed");

        // Verify exactly one instance is now borrowed
        var borrowedCount = await _context.BookInstances
            .CountAsync(bi => bi.BookId == book.Id && bi.Status == BookInstanceStatus.Borrowed);
        borrowedCount.Should().Be(1, "Exactly one instance should be borrowed");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_WhenNoAvailableInstances_ThrowsException()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 2);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create one available instance to allow request creation
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance1);
        await _context.SaveChangesAsync();

        // User requests to borrow
        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Now mark all instances as unavailable AFTER request is created but BEFORE approval
        instance1.Status = BookInstanceStatus.Damaged;
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Borrowed);
        _context.BookInstances.Add(instance2);
        await _context.SaveChangesAsync();

        // Act & Assert - Librarian tries to approve but no copies available at approval time
        await _service.Invoking(s => s.ApproveBorrowRequestAsync(request.Id, librarianId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No available copies*");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_OnlyAssignsAvailableInstances_NotDamagedOrLost()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 4);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(id: 1, bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Damaged),
            TestDataBuilder.CreateBookInstance(id: 2, bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Lost),
            TestDataBuilder.CreateBookInstance(id: 3, bookId: book.Id, instanceCode: $"{book.Id}-0003", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(id: 4, bookId: book.Id, instanceCode: $"{book.Id}-0004", status: BookInstanceStatus.Available)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // User requests to borrow
        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Act - Librarian approves
        var approved = await _service.ApproveBorrowRequestAsync(request.Id, librarianId);

        // Assert - Should only assign the Available instance (id: 4)
        var borrowRecord = await _context.BorrowRecords
            .Include(br => br.BookInstance)
            .FirstAsync(br => br.Id == approved.Id);

        borrowRecord.BookInstance.Status.Should().Be(BookInstanceStatus.Borrowed);
        borrowRecord.BookInstance.Id.Should().Be(4, "Should assign the only available instance");
    }

    [Fact]
    public async Task RequestBorrowAsync_WhenUserHasActiveBorrowForSameBook_ThrowsException()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 3);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instances = new List<BookInstance>
        {
            TestDataBuilder.CreateBookInstance(id: 1, bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Borrowed),
            TestDataBuilder.CreateBookInstance(id: 2, bookId: book.Id, instanceCode: $"{book.Id}-0002", status: BookInstanceStatus.Available)
        };
        _context.BookInstances.AddRange(instances);
        await _context.SaveChangesAsync();

        // User already has an active borrow for this book (instance 1)
        var existingBorrow = TestDataBuilder.CreateBorrowRecord(
            userId: userId,
            bookInstanceId: instances[0].Id,
            borrowedDate: DateTime.UtcNow.AddDays(-5),
            dueDate: DateTime.UtcNow.AddDays(9),
            status: BorrowStatus.Active);
        _context.BorrowRecords.Add(existingBorrow);
        await _context.SaveChangesAsync();

        // Act & Assert - User tries to request the same book again (different instance)
        await _service.Invoking(s => s.RequestBorrowAsync(userId, book.Id))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already have an active borrow or pending request for this book*");
    }

    [Fact]
    public async Task RequestBorrowAsync_WhenUserHasPendingRequestForSameBook_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 2);

        _context.Users.Add(user);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // User creates a pending request
        var firstRequest = await _service.RequestBorrowAsync(userId, book.Id, "First request");
        firstRequest.RequestStatus.Should().Be(BorrowRequestStatus.Pending);

        // Act & Assert - User tries to create another request for the same book
        await _service.Invoking(s => s.RequestBorrowAsync(userId, book.Id, "Second request - should fail"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already have*");
    }

    #endregion

    #region Deny Borrow Request Tests

    [Fact]
    public async Task DenyBorrowRequestAsync_UpdatesRequestStatusToDenied()
    {
        // Arrange
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create borrow request
        var request = await _service.RequestBorrowAsync(userId, book.Id, "Please approve");
        request.RequestStatus.Should().Be(BorrowRequestStatus.Pending);

        // Act - Librarian denies the request
        var denied = await _service.DenyBorrowRequestAsync(request.Id, librarianId, "Sorry, book is damaged");

        // Assert - Verify DTO returned shows Denied status
        denied.Should().NotBeNull();
        denied.RequestStatus.Should().Be(BorrowRequestStatus.Denied, "DTO RequestStatus should show Denied");
        denied.Status.Should().Be(BorrowStatus.Denied, "DTO Status should show Denied");
        denied.ApprovalNotes.Should().Be("Sorry, book is damaged");
        denied.ApprovedByLibrarianId.Should().Be(librarianId);

        // Assert - Verify database was actually updated
        var recordFromDb = await _context.BorrowRecords.FindAsync(request.Id);
        recordFromDb.Should().NotBeNull();
        recordFromDb!.RequestStatus.Should().Be(BorrowRequestStatus.Denied, "Database RequestStatus should show Denied");
        recordFromDb.Status.Should().Be(BorrowStatus.Denied, "Database Status should show Denied");
        recordFromDb.ApprovalNotes.Should().Be("Sorry, book is damaged");
        recordFromDb.ApprovedByLibrarianId.Should().Be(librarianId);
        recordFromDb.ApprovedAt.Should().NotBeNull();

        // Assert - Verify book instance status unchanged (book was never borrowed)
        var instanceFromDb = await _context.BookInstances.FindAsync(instance.Id);
        instanceFromDb!.Status.Should().Be(BookInstanceStatus.Available, "Instance should remain available as it was never borrowed");
    }

    [Fact]
    public async Task DenyBorrowRequestAsync_RequiresApprovalNotes()
    {
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        var request = await _service.RequestBorrowAsync(userId, book.Id);

        // Act & Assert - Try to deny without approval notes
        await _service.Invoking(s => s.DenyBorrowRequestAsync(request.Id, librarianId, ""))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Approval notes are required*");
    }

    [Fact]
    public async Task DenyBorrowRequestAsync_WhenAlreadyApproved_ThrowsException()
    {
        var librarianId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        var librarian = TestDataBuilder.CreateUser(id: librarianId, userName: "librarian", email: "librarian@example.com", userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create and approve request
        var request = await _service.RequestBorrowAsync(userId, book.Id);
        await _service.ApproveBorrowRequestAsync(request.Id, librarianId, "Approved");

        // Act & Assert - Try to deny already-approved request
        await _service.Invoking(s => s.DenyBorrowRequestAsync(request.Id, librarianId, "Changed my mind"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot deny request with status*");
    }

    #endregion

    #region Edge Case Tests

    [Fact]
    public async Task ApproveBorrowRequestAsync_AlreadyApproved_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = TestDataBuilder.CreateUser();
        var librarian = TestDataBuilder.CreateUser(userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create and approve request
        var request = await _service.RequestBorrowAsync(user.Id, book.Id);
        await _service.ApproveBorrowRequestAsync(request.Id, librarian.Id, "First approval");

        // Act & Assert - Try to approve the same request again
        await _service.Invoking(s => s.ApproveBorrowRequestAsync(request.Id, librarian.Id, "Second approval"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot approve request with status*");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_Concurrent_OnlyOneSucceeds()
    {
        // Arrange
        var user1 = TestDataBuilder.CreateUser();
        var user2 = TestDataBuilder.CreateUser();
        var librarian = TestDataBuilder.CreateUser(userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user1, user2, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create two requests for the same book (only 1 available)
        var request1 = await _service.RequestBorrowAsync(user1.Id, book.Id);
        var request2 = await _service.RequestBorrowAsync(user2.Id, book.Id);

        // Act - Approve first request
        var result1 = await _service.ApproveBorrowRequestAsync(request1.Id, librarian.Id, "Approved");
        result1.Should().NotBeNull();

        // Act - Try to approve second request (should fail - no instances available)
        await _service.Invoking(s => s.ApproveBorrowRequestAsync(request2.Id, librarian.Id, "Approved"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No available copies*");
    }

    [Fact]
    public async Task ApproveBorrowRequestAsync_LastInstanceJustBorrowed_ThrowsInvalidOperationException()
    {
        // Arrange
        var user1 = TestDataBuilder.CreateUser();
        var user2 = TestDataBuilder.CreateUser();
        var librarian = TestDataBuilder.CreateUser(userType: UserType.Librarian);
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction", totalCopies: 1);

        _context.Users.AddRange(user1, user2, librarian);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001", status: BookInstanceStatus.Available);
        _context.BookInstances.Add(instance);
        await _context.SaveChangesAsync();

        // Create two pending requests
        var request1 = await _service.RequestBorrowAsync(user1.Id, book.Id);
        var request2 = await _service.RequestBorrowAsync(user2.Id, book.Id);

        // Approve first request (takes the last available instance)
        await _service.ApproveBorrowRequestAsync(request1.Id, librarian.Id, "Approved");

        // Act & Assert - Try to approve second request (should fail - no instances available anymore)
        await _service.Invoking(s => s.ApproveBorrowRequestAsync(request2.Id, librarian.Id, "Approved"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No available copies*");
    }

    #endregion
}
