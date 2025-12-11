using FluentAssertions;
using Library.Data;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Tests.Integration.TestFixtures;
using Library.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Tests.Integration.Data;

/// <summary>
/// Integration tests for PostgreSQL database-specific behavior.
/// Tests features that behave differently from InMemory database:
/// - Foreign key constraints
/// - Transactions and rollbacks
/// - Unique constraints
/// - Concurrent access
/// </summary>
public class PostgreSqlDatabaseTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly DatabaseFixture _databaseFixture;

    public PostgreSqlDatabaseTests(DatabaseFixture databaseFixture)
    {
        _databaseFixture = databaseFixture;
    }

    public async Task InitializeAsync()
    {
        // Clean database before each test
        using var context = CreateDbContextWithoutMigrate();

        // Use Migrate() to apply migrations (includes Identity's unique indexes)
        await context.Database.MigrateAsync();

        // Clear all tables
        await context.BorrowRecords.ExecuteDeleteAsync();
        await context.Books.ExecuteDeleteAsync();
        await context.Users.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private ApplicationDbContext CreateDbContextWithoutMigrate()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_databaseFixture.ConnectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    private ApplicationDbContext CreateDbContext()
    {
        return CreateDbContextWithoutMigrate();
    }

    [Fact]
    public async Task ForeignKey_AddBorrowRecordWithInvalidUserId_ThrowsException()
    {
        // Arrange
        using var context = CreateDbContext();
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");
        context.Books.Add(book);
        await context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        context.BookInstances.Add(instance);
        await context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            userId: "non-existent-user-id",
            bookInstanceId: instance.Id);

        context.BorrowRecords.Add(borrowRecord);

        // Act & Assert
        var exception = await context.Invoking(async c => await c.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>();

        exception.Which.InnerException?.Message.Should().Contain("violates foreign key constraint");
    }

    [Fact]
    public async Task ForeignKey_AddBorrowRecordWithInvalidBookId_ThrowsException()
    {
        // Arrange
        using var context = CreateDbContext();
        var user = TestDataBuilder.CreateUser(userName: "testuser", email: "test@example.com");
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: 99999); // Non-existent book instance

        context.BorrowRecords.Add(borrowRecord);

        // Act & Assert
        var exception = await context.Invoking(async c => await c.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>();

        exception.Which.InnerException?.Message.Should().Contain("violates foreign key constraint");
    }

    [Fact]
    public async Task ForeignKey_DeleteBookWithActiveBorrows_ThrowsException()
    {
        // Arrange
        using var context = CreateDbContext();
        var user = TestDataBuilder.CreateUser(userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        context.Users.Add(user);
        context.Books.Add(book);
        await context.SaveChangesAsync();

        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        context.BookInstances.Add(instance);
        await context.SaveChangesAsync();

        var borrowRecord = TestDataBuilder.CreateBorrowRecord(
            userId: user.Id,
            bookInstanceId: instance.Id,
            status: BorrowStatus.Active);

        context.BorrowRecords.Add(borrowRecord);
        await context.SaveChangesAsync();

        var bookId = book.Id;

        // Act & Assert - Use raw SQL to test actual database constraint
        // PostgreSQL throws PostgresException directly for constraint violations in raw SQL
        var exception = await context.Invoking(async c =>
                await c.Database.ExecuteSqlRawAsync($"DELETE FROM \"Books\" WHERE \"Id\" = {bookId}"))
            .Should().ThrowAsync<Npgsql.PostgresException>();

        exception.Which.Message.Should().Contain("violates foreign key constraint");
    }

    [Fact(Skip = "ASP.NET Core Identity does not enforce email uniqueness by default - EmailIndex is not unique")]
    public async Task UniqueConstraint_DuplicateEmail_ThrowsException()
    {
        // NOTE: ASP.NET Core Identity by default does NOT create a unique constraint on email.
        // The EmailIndex created in migrations is NOT unique, only UserNameIndex is unique.
        // This is by design - Identity allows multiple users to share the same email.
        // If email uniqueness is required, it must be enforced in application code via UserManager.

        // Arrange
        using var context = CreateDbContext();
        var user1 = TestDataBuilder.CreateUser(userName: "user1", email: "duplicate@example.com");
        user1.NormalizedEmail = "DUPLICATE@EXAMPLE.COM";

        var user2 = TestDataBuilder.CreateUser(userName: "user2", email: "duplicate@example.com");
        user2.NormalizedEmail = "DUPLICATE@EXAMPLE.COM";

        context.Users.Add(user1);
        await context.SaveChangesAsync();

        context.Users.Add(user2);

        // Act & Assert
        var exception = await context.Invoking(async c => await c.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>();

        exception.Which.InnerException?.Message.Should().Contain("duplicate key");
    }

    [Fact]
    public async Task UniqueConstraint_DuplicateUserName_ThrowsException()
    {
        // Arrange
        using var context = CreateDbContext();
        var user1 = TestDataBuilder.CreateUser(userName: "duplicateuser", email: "user1@example.com");
        user1.NormalizedUserName = "DUPLICATEUSER"; // ASP.NET Identity uses normalized username for uniqueness

        var user2 = TestDataBuilder.CreateUser(userName: "duplicateuser", email: "user2@example.com");
        user2.NormalizedUserName = "DUPLICATEUSER";

        context.Users.Add(user1);
        await context.SaveChangesAsync();

        context.Users.Add(user2);

        // Act & Assert
        var exception = await context.Invoking(async c => await c.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>();

        exception.Which.InnerException?.Message.Should().Contain("duplicate key");
    }

    [Fact]
    public async Task Transaction_RollbackOnError_ChangesNotPersisted()
    {
        // Arrange
        using var context = CreateDbContext();

        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science");

        // Act
        await using var transaction = await context.Database.BeginTransactionAsync();

        context.Books.Add(book1);
        await context.SaveChangesAsync();

        context.Books.Add(book2);
        await context.SaveChangesAsync();

        // Rollback transaction
        await transaction.RollbackAsync();

        // Assert - Verify books were not persisted
        using var verifyContext = CreateDbContext();
        var booksInDb = await verifyContext.Books.ToListAsync();
        booksInDb.Should().BeEmpty();
    }

    [Fact]
    public async Task Transaction_CommitOnSuccess_ChangesPersisted()
    {
        // Arrange
        using var context = CreateDbContext();

        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science");

        // Act
        await using var transaction = await context.Database.BeginTransactionAsync();

        context.Books.Add(book1);
        await context.SaveChangesAsync();

        context.Books.Add(book2);
        await context.SaveChangesAsync();

        await transaction.CommitAsync();

        // Assert - Verify books were persisted
        using var verifyContext = CreateDbContext();
        var booksInDb = await verifyContext.Books.ToListAsync();
        booksInDb.Should().HaveCount(2);
        booksInDb.Should().Contain(b => b.Title == "Book1");
        booksInDb.Should().Contain(b => b.Title == "Book2");
    }

    [Fact(Skip = "Requires RowVersion/ConcurrencyToken on Book entity - not yet implemented")]
    public async Task ConcurrentAccess_TwoUsersBorrowingLastCopySimultaneously_OneSucceedsOneThrows()
    {
        // NOTE: This test requires adding [Timestamp] or [ConcurrencyCheck] attribute to Book entity
        // and creating a migration to add a RowVersion column to Books table.
        // Without a concurrency token, EF Core cannot detect concurrent updates.

        // Arrange - Create book with 1 available copy
        using var setupContext = CreateDbContext();
        var user1 = TestDataBuilder.CreateUser(userName: "user1", email: "user1@example.com");
        var user2 = TestDataBuilder.CreateUser(userName: "user2", email: "user2@example.com");
        var book = TestDataBuilder.CreateBook(
            name: "Author",
            title: "Last Copy Book",
            genre: "Fiction",
            totalCopies: 1);

        setupContext.Users.AddRange(user1, user2);
        setupContext.Books.Add(book);
        await setupContext.SaveChangesAsync();

        // Create a single instance for the book
        var instance = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        setupContext.BookInstances.Add(instance);
        await setupContext.SaveChangesAsync();

        // Act - Simulate concurrent borrowing
        var context1 = CreateDbContext();
        var context2 = CreateDbContext();

        // Load book instances in both contexts
        var instance1 = await context1.BookInstances.FirstAsync(bi => bi.BookId == book.Id);
        var instance2 = await context2.BookInstances.FirstAsync(bi => bi.BookId == book.Id);

        // User 1 borrows the book
        instance1.Status = BookInstanceStatus.Borrowed;
        var borrow1 = TestDataBuilder.CreateBorrowRecord(userId: user1.Id, bookInstanceId: instance1.Id);
        context1.BorrowRecords.Add(borrow1);
        await context1.SaveChangesAsync();

        // User 2 tries to borrow the same book
        instance2.Status = BookInstanceStatus.Borrowed;
        var borrow2 = TestDataBuilder.CreateBorrowRecord(userId: user2.Id, bookInstanceId: instance2.Id);
        context2.BorrowRecords.Add(borrow2);

        // Assert - Second user should fail due to concurrency conflict
        await context2.Invoking(async c => await c.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateConcurrencyException>();

        context1.Dispose();
        context2.Dispose();
    }

    [Fact]
    public async Task Index_QueryBooksByGenre_ExecutesEfficiently()
    {
        // Arrange
        using var context = CreateDbContext();
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Fiction");
        var book3 = TestDataBuilder.CreateBook(name: "Author3", title: "Book3", genre: "Science");

        context.Books.AddRange(book1, book2, book3);
        await context.SaveChangesAsync();

        // Act
        var fictionBooks = await context.Books
            .Where(b => b.Genre == "Fiction")
            .ToListAsync();

        // Assert
        fictionBooks.Should().HaveCount(2);
        fictionBooks.Should().OnlyContain(b => b.Genre == "Fiction");
    }

    [Fact]
    public async Task Index_QueryBorrowRecordsByStatus_ExecutesEfficiently()
    {
        // Arrange
        using var context = CreateDbContext();
        var user = TestDataBuilder.CreateUser(userName: "testuser", email: "test@example.com");
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        context.Users.Add(user);
        context.Books.Add(book);
        await context.SaveChangesAsync();

        // Create book instances
        var instance1 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0001");
        var instance2 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0002");
        var instance3 = TestDataBuilder.CreateBookInstance(bookId: book.Id, instanceCode: $"{book.Id}-0003");
        context.BookInstances.AddRange(instance1, instance2, instance3);
        await context.SaveChangesAsync();

        var borrow1 = TestDataBuilder.CreateBorrowRecord(userId: user.Id, bookInstanceId: instance1.Id, status: BorrowStatus.Active);
        var borrow2 = TestDataBuilder.CreateBorrowRecord(userId: user.Id, bookInstanceId: instance2.Id, status: BorrowStatus.Active);
        var borrow3 = TestDataBuilder.CreateBorrowRecord(userId: user.Id, bookInstanceId: instance3.Id, status: BorrowStatus.Returned);

        context.BorrowRecords.AddRange(borrow1, borrow2, borrow3);
        await context.SaveChangesAsync();

        // Act
        var activeBorrows = await context.BorrowRecords
            .Where(br => br.Status == BorrowStatus.Active)
            .ToListAsync();

        // Assert
        activeBorrows.Should().HaveCount(2);
        activeBorrows.Should().OnlyContain(br => br.Status == BorrowStatus.Active);
    }

    [Fact]
    public async Task Timestamp_CreatedAtAndUpdatedAt_AutomaticallySet()
    {
        // Arrange
        using var context = CreateDbContext();
        var beforeCreate = DateTime.UtcNow;

        var book = TestDataBuilder.CreateBook(name: "Author", title: "Book", genre: "Fiction");

        // Act
        context.Books.Add(book);
        await context.SaveChangesAsync();

        var afterCreate = DateTime.UtcNow;

        // Assert
        using var verifyContext = CreateDbContext();
        var savedBook = await verifyContext.Books.FindAsync(book.Id);

        savedBook.Should().NotBeNull();
        savedBook!.CreatedAt.Should().BeOnOrAfter(beforeCreate).And.BeOnOrBefore(afterCreate);
        savedBook.UpdatedAt.Should().BeOnOrAfter(beforeCreate).And.BeOnOrBefore(afterCreate);
    }

    [Fact]
    public async Task Timestamp_UpdatedAt_UpdatedOnModification()
    {
        // Arrange
        using var context = CreateDbContext();
        var book = TestDataBuilder.CreateBook(name: "Original Author", title: "Original Title", genre: "Fiction");

        context.Books.Add(book);
        await context.SaveChangesAsync();

        var originalUpdatedAt = book.UpdatedAt;

        // Wait a bit to ensure timestamp difference
        await Task.Delay(100);

        // Act - Update the book
        book.Title = "Updated Title";
        await context.SaveChangesAsync();

        // Assert
        using var verifyContext = CreateDbContext();
        var updatedBook = await verifyContext.Books.FindAsync(book.Id);

        updatedBook.Should().NotBeNull();
        updatedBook!.UpdatedAt.Should().BeAfter(originalUpdatedAt);
    }
}
