using FluentAssertions;
using Library.Data;
using Library.Exceptions;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Services;
using Library.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Library.Tests.Unit.Services;

/// <summary>
/// Unit tests for BookService instance-related methods.
/// Tests instance creation, querying, status updates, and counting operations.
/// </summary>
public class BookInstanceServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<BookService>> _loggerMock;
    private readonly BookService _service;

    public BookInstanceServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<BookService>>();
        _service = new BookService(_context, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region CreateInstanceAsync Tests

    [Fact]
    public async Task CreateInstanceAsync_WithValidData_CreatesInstance()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instanceCode = "ISBN-123456";

        // Act
        var result = await _service.CreateInstanceAsync(book.Id, instanceCode);

        // Assert
        result.Should().NotBeNull();
        result.BookId.Should().Be(book.Id);
        result.InstanceCode.Should().Be(instanceCode);
        result.Status.Should().Be(BookInstanceStatus.Available);
        result.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateInstanceAsync_WithNullInstanceCode_ThrowsException()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(book.Id, null))
            .Should().ThrowAsync<ValidationException>()
            .WithMessage("*Instance code is required*");
    }

    [Fact]
    public async Task CreateInstanceAsync_WithEmptyInstanceCode_ThrowsException()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(book.Id, ""))
            .Should().ThrowAsync<ValidationException>()
            .WithMessage("*Instance code is required*");
    }

    [Fact]
    public async Task CreateInstanceAsync_WithWhitespaceInstanceCode_ThrowsException()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(book.Id, "   "))
            .Should().ThrowAsync<ValidationException>()
            .WithMessage("*Instance code is required*");
    }

    [Fact]
    public async Task CreateInstanceAsync_WithInvalidBookId_ThrowsException()
    {
        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(99999, "ISBN-123"))
            .Should().ThrowAsync<ResourceNotFoundException>()
            .WithMessage("*Book*not found*");
    }

    [Fact]
    public async Task CreateInstanceAsync_WithDuplicateInstanceCode_ThrowsException()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instanceCode = "ISBN-123456";
        await _service.CreateInstanceAsync(book.Id, instanceCode);

        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(book.Id, instanceCode))
            .Should().ThrowAsync<ValidationException>()
            .WithMessage($"*Instance code '{instanceCode}' already exists*");
    }

    [Fact]
    public async Task CreateInstanceAsync_PersistsToDatabase()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instanceCode = "ISBN-123456";

        // Act
        var result = await _service.CreateInstanceAsync(book.Id, instanceCode);

        // Assert - Verify it was actually saved to database
        var savedInstance = await _context.BookInstances.FirstOrDefaultAsync(i => i.Id == result.Id);
        savedInstance.Should().NotBeNull();
        savedInstance!.InstanceCode.Should().Be(instanceCode);
        savedInstance.BookId.Should().Be(book.Id);
    }

    [Fact]
    public async Task CreateInstanceAsync_MultipleInstancesWithDifferentCodes_AllSucceed()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act
        var instance1 = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instance2 = await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        var instance3 = await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Assert
        instance1.InstanceCode.Should().Be("ISBN-001");
        instance2.InstanceCode.Should().Be("ISBN-002");
        instance3.InstanceCode.Should().Be("ISBN-003");

        var allInstances = await _context.BookInstances.Where(i => i.BookId == book.Id).ToListAsync();
        allInstances.Should().HaveCount(3);
    }

    #endregion

    #region GetInstancesByBookIdAsync Tests

    [Fact]
    public async Task GetInstancesByBookIdAsync_WithValidBookId_ReturnsAllInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Act
        var result = await _service.GetInstancesByBookIdAsync(book.Id);

        // Assert
        result.Should().HaveCount(3);
        result.Select(i => i.InstanceCode).Should().Contain(new[] { "ISBN-001", "ISBN-002", "ISBN-003" });
    }

    [Fact]
    public async Task GetInstancesByBookIdAsync_WithNoInstances_ReturnsEmptyList()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetInstancesByBookIdAsync(book.Id);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetInstancesByBookIdAsync_OrdersByInstanceCode()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Add in non-alphabetical order
        await _service.CreateInstanceAsync(book.Id, "ISBN-003");
        await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        await _service.CreateInstanceAsync(book.Id, "ISBN-002");

        // Act
        var result = (await _service.GetInstancesByBookIdAsync(book.Id)).ToList();

        // Assert - Should be ordered
        result[0].InstanceCode.Should().Be("ISBN-001");
        result[1].InstanceCode.Should().Be("ISBN-002");
        result[2].InstanceCode.Should().Be("ISBN-003");
    }

    #endregion

    #region GetAvailableInstanceAsync Tests

    [Fact]
    public async Task GetAvailableInstanceAsync_WithAvailableInstance_ReturnsInstance()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-001");

        // Act
        var result = await _service.GetAvailableInstanceAsync(book.Id);

        // Assert
        result.Should().NotBeNull();
        result!.InstanceCode.Should().Be("ISBN-001");
        result.Status.Should().Be(BookInstanceStatus.Available);
    }

    [Fact]
    public async Task GetAvailableInstanceAsync_WithNoAvailableInstances_ReturnsNull()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = await _service.CreateInstanceAsync(book.Id, "ISBN-001");

        // Change status to borrowed
        instance.Status = BookInstanceStatus.Borrowed;
        _context.SaveChanges();

        // Act
        var result = await _service.GetAvailableInstanceAsync(book.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAvailableInstanceAsync_WithMultipleAvailable_ReturnsFirst()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        await _service.CreateInstanceAsync(book.Id, "ISBN-002");

        // Act
        var result = await _service.GetAvailableInstanceAsync(book.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Status.Should().Be(BookInstanceStatus.Available);
    }

    #endregion

    #region GetInstanceByCodeAsync Tests

    [Fact]
    public async Task GetInstanceByCodeAsync_WithValidCode_ReturnsInstance()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-123456");

        // Act
        var result = await _service.GetInstanceByCodeAsync("ISBN-123456");

        // Assert
        result.Should().NotBeNull();
        result!.InstanceCode.Should().Be("ISBN-123456");
        result.Book.Should().NotBeNull();
        result.Book!.Id.Should().Be(book.Id);
    }

    [Fact]
    public async Task GetInstanceByCodeAsync_WithInvalidCode_ReturnsNull()
    {
        // Act
        var result = await _service.GetInstanceByCodeAsync("NONEXISTENT");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetInstanceByIdAsync Tests

    [Fact]
    public async Task GetInstanceByIdAsync_WithValidId_ReturnsInstance()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var created = await _service.CreateInstanceAsync(book.Id, "ISBN-001");

        // Act
        var result = await _service.GetInstanceByIdAsync(created.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.InstanceCode.Should().Be("ISBN-001");
    }

    [Fact]
    public async Task GetInstanceByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Act
        var result = await _service.GetInstanceByIdAsync(99999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region UpdateInstanceStatusAsync Tests

    [Fact]
    public async Task UpdateInstanceStatusAsync_ChangesStatus()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = await _service.CreateInstanceAsync(book.Id, "ISBN-001");

        // Act
        var result = await _service.UpdateInstanceStatusAsync(instance.Id, BookInstanceStatus.Borrowed);

        // Assert
        result.Status.Should().Be(BookInstanceStatus.Borrowed);
    }

    [Fact]
    public async Task UpdateInstanceStatusAsync_WithNotes_SavesNotes()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var notes = "Damaged on page 45";

        // Act
        var result = await _service.UpdateInstanceStatusAsync(instance.Id, BookInstanceStatus.Damaged, notes);

        // Assert
        result.Status.Should().Be(BookInstanceStatus.Damaged);
        result.Notes.Should().Be(notes);
    }

    [Fact]
    public async Task UpdateInstanceStatusAsync_WithInvalidInstanceId_ThrowsException()
    {
        // Act & Assert
        await _service.Invoking(s => s.UpdateInstanceStatusAsync(99999, BookInstanceStatus.Lost))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Book instance with ID 99999 not found*");
    }

    [Fact]
    public async Task UpdateInstanceStatusAsync_PersistsChanges()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instanceId = instance.Id;

        // Act
        await _service.UpdateInstanceStatusAsync(instanceId, BookInstanceStatus.UnderMaintenance);

        // Assert - Verify persistence by querying directly
        var updated = await _context.BookInstances.FirstAsync(i => i.Id == instanceId);
        updated.Status.Should().Be(BookInstanceStatus.UnderMaintenance);
    }

    #endregion

    #region GetAvailableCountAsync Tests

    [Fact]
    public async Task GetAvailableCountAsync_CountsOnlyAvailable()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance1 = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instance2 = await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        var instance3 = await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Change statuses
        instance1.Status = BookInstanceStatus.Available;
        instance2.Status = BookInstanceStatus.Borrowed;
        instance3.Status = BookInstanceStatus.Damaged;
        _context.SaveChanges();

        // Act
        var count = await _service.GetAvailableCountAsync(book.Id);

        // Assert
        count.Should().Be(1);
    }

    [Fact]
    public async Task GetAvailableCountAsync_WithNoInstances_ReturnsZero()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act
        var count = await _service.GetAvailableCountAsync(book.Id);

        // Assert
        count.Should().Be(0);
    }

    [Fact]
    public async Task GetAvailableCountAsync_WithAllAvailable_ReturnsCorrectCount()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Act
        var count = await _service.GetAvailableCountAsync(book.Id);

        // Assert
        count.Should().Be(3);
    }

    #endregion

    #region GetBorrowedCountAsync Tests

    [Fact]
    public async Task GetBorrowedCountAsync_CountsOnlyBorrowed()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance1 = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instance2 = await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        var instance3 = await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Change statuses
        instance1.Status = BookInstanceStatus.Available;
        instance2.Status = BookInstanceStatus.Borrowed;
        instance3.Status = BookInstanceStatus.Borrowed;
        _context.SaveChanges();

        // Act
        var count = await _service.GetBorrowedCountAsync(book.Id);

        // Assert
        count.Should().Be(2);
    }

    [Fact]
    public async Task GetBorrowedCountAsync_WithNoInstances_ReturnsZero()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act
        var count = await _service.GetBorrowedCountAsync(book.Id);

        // Assert
        count.Should().Be(0);
    }

    [Fact]
    public async Task GetBorrowedCountAsync_IgnoresOtherStatuses()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance1 = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instance2 = await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        var instance3 = await _service.CreateInstanceAsync(book.Id, "ISBN-003");
        var instance4 = await _service.CreateInstanceAsync(book.Id, "ISBN-004");

        // Change statuses - only one borrowed
        instance1.Status = BookInstanceStatus.Borrowed;
        instance2.Status = BookInstanceStatus.Damaged;
        instance3.Status = BookInstanceStatus.Lost;
        instance4.Status = BookInstanceStatus.UnderMaintenance;
        _context.SaveChanges();

        // Act
        var count = await _service.GetBorrowedCountAsync(book.Id);

        // Assert
        count.Should().Be(1);
    }

    #endregion

    #region GetTotalCountAsync Tests

    [Fact]
    public async Task GetTotalCountAsync_CountsAllInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        await _service.CreateInstanceAsync(book.Id, "ISBN-003");

        // Act
        var count = await _service.GetTotalCountAsync(book.Id);

        // Assert
        count.Should().Be(3);
    }

    [Fact]
    public async Task GetTotalCountAsync_IgnoresStatus()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var instance1 = await _service.CreateInstanceAsync(book.Id, "ISBN-001");
        var instance2 = await _service.CreateInstanceAsync(book.Id, "ISBN-002");
        var instance3 = await _service.CreateInstanceAsync(book.Id, "ISBN-003");
        var instance4 = await _service.CreateInstanceAsync(book.Id, "ISBN-004");

        // Change statuses
        instance1.Status = BookInstanceStatus.Available;
        instance2.Status = BookInstanceStatus.Borrowed;
        instance3.Status = BookInstanceStatus.Damaged;
        instance4.Status = BookInstanceStatus.Lost;
        _context.SaveChanges();

        // Act
        var count = await _service.GetTotalCountAsync(book.Id);

        // Assert - Should count all regardless of status
        count.Should().Be(4);
    }

    [Fact]
    public async Task GetTotalCountAsync_WithNoInstances_ReturnsZero()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Act
        var count = await _service.GetTotalCountAsync(book.Id);

        // Assert
        count.Should().Be(0);
    }

    #endregion

    #region CancellationToken Tests

    [Fact]
    public async Task CreateInstanceAsync_RespectsCancellationToken()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test", title: "Test Book", genre: "Fiction");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var cts = new System.Threading.CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        await _service.Invoking(s => s.CreateInstanceAsync(book.Id, "ISBN-001", cts.Token))
            .Should().ThrowAsync<OperationCanceledException>();
    }

    #endregion
}
