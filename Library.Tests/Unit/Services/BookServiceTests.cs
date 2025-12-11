using FluentAssertions;
using Library.Data;
using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Services;
using Library.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Library.Tests.Unit.Services;

public class BookServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<BookService>> _loggerMock;
    private readonly BookService _service;

    public BookServiceTests()
    {
        // Arrange: Setup in-memory database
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

    [Fact]
    public async Task GetAllBooksAsync_WhenNoBooksExist_ReturnsEmptyList()
    {
        // Arrange: (empty database)

        // Act
        var result = await _service.GetAllBooksAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllBooksAsync_WhenBooksExist_ReturnsAllBooksOrderedByCreatedAt()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction", createdAt: DateTime.UtcNow.AddDays(-2));
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3, createdAt: DateTime.UtcNow.AddDays(-1));
        var book3 = TestDataBuilder.CreateBook(name: "Author3", title: "Book3", genre: "History", totalCopies: 2, createdAt: DateTime.UtcNow);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.GetAllBooksAsync()).ToList();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("Author3"); // Most recent first
        result[1].Name.Should().Be("Author2");
        result[2].Name.Should().Be("Author1");
    }

    [Fact]
    public async Task GetBookByIdAsync_WhenBookExists_ReturnsBookDto()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Test Author",
            title: "Test Book",
            description: "Test Description");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create instances for the book (available)
        var bookInstances = new List<BookInstance>();
        for (int i = 0; i < book.TotalCopies; i++)
        {
            bookInstances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book.Id,
                instanceCode: $"{book.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(bookInstances);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetBookByIdAsync(book.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(book.Id);
        result.Name.Should().Be("Test Author");
        result.Title.Should().Be("Test Book");
        result.AvailableCopies.Should().Be(5);
    }

    [Fact]
    public async Task GetBookByIdAsync_WhenBookDoesNotExist_ReturnsNull()
    {
        // Arrange: (empty database)

        // Act
        var result = await _service.GetBookByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task SearchBooksAsync_WithNameFilter_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "John Doe", title: "Book A", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Jane Smith", title: "John's Story", genre: "Biography", totalCopies: 3);
        var book3 = TestDataBuilder.CreateBook(name: "Bob Wilson", title: "Another Book", genre: "Science", totalCopies: 2);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.SearchBooksAsync(name: "John")).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(b => b.Name == "John Doe");
        result.Should().Contain(b => b.Title == "John's Story");
    }

    [Fact]
    public async Task SearchBooksAsync_WithGenreFilter_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science Fiction", totalCopies: 3);
        var book3 = TestDataBuilder.CreateBook(name: "Author3", title: "Book3", genre: "History", totalCopies: 2);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.SearchBooksAsync(genre: "Fiction")).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(b => b.Genre == "Fiction");
        result.Should().Contain(b => b.Genre == "Science Fiction");
    }

    [Fact]
    public async Task SearchBooksAsync_WithAvailableOnlyFilter_ReturnsOnlyAvailableBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Available Book", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Unavailable Book", genre: "Science", totalCopies: 2);

        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Create instances for book1 (available)
        var book1Instances = new List<BookInstance>();
        for (int i = 0; i < book1.TotalCopies; i++)
        {
            book1Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book1.Id,
                instanceCode: $"{book1.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book1Instances);

        // Create instances for book2 (unavailable - all borrowed)
        var book2Instances = new List<BookInstance>();
        for (int i = 0; i < book2.TotalCopies; i++)
        {
            book2Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book2.Id,
                instanceCode: $"{book2.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Borrowed));
        }
        _context.BookInstances.AddRange(book2Instances);
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.SearchBooksAsync(availableOnly: true)).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Available Book");
        result[0].AvailableCopies.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateBookAsync_WithValidData_CreatesAndReturnsBook()
    {
        // Arrange
        var createDto = new CreateBookDto
        {
            Name = "New Author",
            Title = "New Book",
            Genre = "Fiction",
            Description = "A new book",
            ImageUrl = "https://example.com/book.jpg",
            TotalCopies = 10
        };

        // Act
        var result = await _service.CreateBookAsync(createDto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("New Author");
        result.Title.Should().Be("New Book");
        result.TotalCopies.Should().Be(10);
        result.AvailableCopies.Should().Be(10); // Initially all copies available

        // Verify database
        var bookInDb = await _context.Books.FindAsync(result.Id);
        bookInDb.Should().NotBeNull();
        bookInDb!.Name.Should().Be("New Author");
    }

    [Fact]
    public async Task UpdateBookAsync_WhenBookExists_UpdatesAndReturnsBook()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Original Author",
            title: "Original Title",
            genre: "Fiction");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto
        {
            Name = "Updated Author",
            Title = "Updated Title",
            Genre = "Science Fiction"
        };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Author");
        result.Title.Should().Be("Updated Title");
        result.Genre.Should().Be("Science Fiction");
    }

    [Fact]
    public async Task UpdateBookAsync_WhenBookDoesNotExist_ReturnsNull()
    {
        // Arrange
        var updateDto = new UpdateBookDto { Name = "Updated Author" };

        // Act
        var result = await _service.UpdateBookAsync(999, updateDto);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateBookAsync_WhenIncreasingTotalCopies_AdjustsAvailableCopies()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Author",
            title: "Title",
            genre: "Fiction",
            totalCopies: 10);

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create 10 instances: 7 available and 3 borrowed
        var bookInstances = new List<BookInstance>();
        for (int i = 0; i < 7; i++)
        {
            bookInstances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book.Id,
                instanceCode: $"{book.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        for (int i = 7; i < 10; i++)
        {
            bookInstances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book.Id,
                instanceCode: $"{book.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Borrowed));
        }
        _context.BookInstances.AddRange(bookInstances);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { TotalCopies = 15 }; // +5 copies

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert
        result!.TotalCopies.Should().Be(15);
        result.AvailableCopies.Should().Be(12); // 7 + 5
    }

    #region Branch Coverage Tests - SearchBooksAsync Combinations

    [Fact]
    public async Task SearchBooksAsync_WithNoFilters_ReturnsAllBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3);

        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Act - all parameters are null
        var result = (await _service.SearchBooksAsync(name: null, genre: null, availableOnly: null)).ToList();

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchBooksAsync_WithNameAndGenreFilters_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "John Doe", title: "Fiction Book", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "John Smith", title: "Science Book", genre: "Science", totalCopies: 3);
        var book3 = TestDataBuilder.CreateBook(name: "Jane Doe", title: "Another Fiction", genre: "Fiction", totalCopies: 2);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Act - combine name and genre filters
        var result = (await _service.SearchBooksAsync(name: "John", genre: "Fiction")).ToList();

        // Assert - should match name "John" AND genre "Fiction"
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("John Doe");
    }

    [Fact]
    public async Task SearchBooksAsync_WithNameAndAvailableOnlyFilters_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "John Doe", title: "Available", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "John Smith", title: "Unavailable", genre: "Science", totalCopies: 2);
        var book3 = TestDataBuilder.CreateBook(name: "Jane Doe", title: "Available", genre: "History", totalCopies: 3);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Create instances for book1 (available)
        var book1Instances = new List<BookInstance>();
        for (int i = 0; i < book1.TotalCopies; i++)
        {
            book1Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book1.Id,
                instanceCode: $"{book1.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book1Instances);

        // Create instances for book2 (unavailable - all borrowed)
        var book2Instances = new List<BookInstance>();
        for (int i = 0; i < book2.TotalCopies; i++)
        {
            book2Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book2.Id,
                instanceCode: $"{book2.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Borrowed));
        }
        _context.BookInstances.AddRange(book2Instances);

        // Create instances for book3 (available)
        var book3Instances = new List<BookInstance>();
        for (int i = 0; i < book3.TotalCopies; i++)
        {
            book3Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book3.Id,
                instanceCode: $"{book3.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book3Instances);
        await _context.SaveChangesAsync();

        // Act - combine name and availableOnly filters
        var result = (await _service.SearchBooksAsync(name: "John", availableOnly: true)).ToList();

        // Assert - should match name "John" AND available
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("John Doe");
        result[0].AvailableCopies.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task SearchBooksAsync_WithGenreAndAvailableOnlyFilters_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Fiction Available", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Fiction Unavailable", genre: "Fiction", totalCopies: 2);
        var book3 = TestDataBuilder.CreateBook(name: "Author3", title: "Science Available", genre: "Science", totalCopies: 3);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Create instances for book1 (available)
        var book1Instances = new List<BookInstance>();
        for (int i = 0; i < book1.TotalCopies; i++)
        {
            book1Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book1.Id,
                instanceCode: $"{book1.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book1Instances);

        // Create instances for book2 (unavailable - all borrowed)
        var book2Instances = new List<BookInstance>();
        for (int i = 0; i < book2.TotalCopies; i++)
        {
            book2Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book2.Id,
                instanceCode: $"{book2.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Borrowed));
        }
        _context.BookInstances.AddRange(book2Instances);

        // Create instances for book3 (available)
        var book3Instances = new List<BookInstance>();
        for (int i = 0; i < book3.TotalCopies; i++)
        {
            book3Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book3.Id,
                instanceCode: $"{book3.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book3Instances);
        await _context.SaveChangesAsync();

        // Act - combine genre and availableOnly filters
        var result = (await _service.SearchBooksAsync(genre: "Fiction", availableOnly: true)).ToList();

        // Assert - should match genre "Fiction" AND available
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Fiction Available");
    }

    [Fact]
    public async Task SearchBooksAsync_WithAllFilters_ReturnsMatchingBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "John Doe", title: "Fiction Book", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "John Smith", title: "Fiction Unavailable", genre: "Fiction", totalCopies: 2);
        var book3 = TestDataBuilder.CreateBook(name: "Jane Doe", title: "Science Book", genre: "Science", totalCopies: 3);

        _context.Books.AddRange(book1, book2, book3);
        await _context.SaveChangesAsync();

        // Create instances for book1 (available)
        var book1Instances = new List<BookInstance>();
        for (int i = 0; i < book1.TotalCopies; i++)
        {
            book1Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book1.Id,
                instanceCode: $"{book1.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book1Instances);

        // Create instances for book2 (unavailable - all borrowed)
        var book2Instances = new List<BookInstance>();
        for (int i = 0; i < book2.TotalCopies; i++)
        {
            book2Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book2.Id,
                instanceCode: $"{book2.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Borrowed));
        }
        _context.BookInstances.AddRange(book2Instances);

        // Create instances for book3 (available)
        var book3Instances = new List<BookInstance>();
        for (int i = 0; i < book3.TotalCopies; i++)
        {
            book3Instances.Add(TestDataBuilder.CreateBookInstance(
                bookId: book3.Id,
                instanceCode: $"{book3.Id}-{(i + 1):D4}",
                status: BookInstanceStatus.Available));
        }
        _context.BookInstances.AddRange(book3Instances);
        await _context.SaveChangesAsync();

        // Act - all three filters combined
        var result = (await _service.SearchBooksAsync(name: "John", genre: "Fiction", availableOnly: true)).ToList();

        // Assert - should match all three conditions
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("John Doe");
    }

    [Fact]
    public async Task SearchBooksAsync_WithEmptyStringName_TreatedAsNoFilter()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3);

        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Act - empty string should be treated as no filter (IsNullOrWhiteSpace check)
        var result = (await _service.SearchBooksAsync(name: "", genre: null, availableOnly: null)).ToList();

        // Assert - returns all books
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchBooksAsync_WithWhitespaceGenre_TreatedAsNoFilter()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Book1", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Book2", genre: "Science", totalCopies: 3);

        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Act - whitespace should be treated as no filter
        var result = (await _service.SearchBooksAsync(name: null, genre: "   ", availableOnly: null)).ToList();

        // Assert - returns all books
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchBooksAsync_WithAvailableOnlyFalse_ReturnsAllBooks()
    {
        // Arrange
        var book1 = TestDataBuilder.CreateBook(name: "Author1", title: "Available", genre: "Fiction");
        var book2 = TestDataBuilder.CreateBook(name: "Author2", title: "Unavailable", genre: "Science", totalCopies: 2);

        _context.Books.AddRange(book1, book2);
        await _context.SaveChangesAsync();

        // Act - availableOnly = false means don't filter
        var result = (await _service.SearchBooksAsync(availableOnly: false)).ToList();

        // Assert - returns all books (including unavailable)
        result.Should().HaveCount(2);
    }

    #endregion

    #region Branch Coverage Tests - UpdateBookAsync Partial Updates

    [Fact]
    public async Task UpdateBookAsync_WithOnlyNameUpdate_UpdatesOnlyName()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Original Author",
            title: "Original Title",
            genre: "Original Genre",
            description: "Original Description");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Name = "Updated Author" };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - only Name should be updated
        result!.Name.Should().Be("Updated Author");
        result.Title.Should().Be("Original Title");
        result.Genre.Should().Be("Original Genre");
        result.Description.Should().Be("Original Description");
    }

    [Fact]
    public async Task UpdateBookAsync_WithOnlyTitleUpdate_UpdatesOnlyTitle()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Original Author",
            title: "Original Title",
            genre: "Original Genre");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Title = "Updated Title" };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - only Title should be updated
        result!.Name.Should().Be("Original Author");
        result.Title.Should().Be("Updated Title");
        result.Genre.Should().Be("Original Genre");
    }

    [Fact]
    public async Task UpdateBookAsync_WithOnlyGenreUpdate_UpdatesOnlyGenre()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Original Author",
            title: "Original Title",
            genre: "Original Genre");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Genre = "Updated Genre" };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - only Genre should be updated
        result!.Name.Should().Be("Original Author");
        result.Title.Should().Be("Original Title");
        result.Genre.Should().Be("Updated Genre");
    }

    [Fact]
    public async Task UpdateBookAsync_WithOnlyDescriptionUpdate_UpdatesOnlyDescription()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Author",
            title: "Title",
            genre: "Genre",
            description: "Original Description");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Description = "Updated Description" };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - only Description should be updated
        result!.Description.Should().Be("Updated Description");
        result.Name.Should().Be("Author");
    }

    [Fact]
    public async Task UpdateBookAsync_WithOnlyImageUrlUpdate_UpdatesOnlyImageUrl()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Author",
            title: "Title",
            genre: "Genre");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { ImageUrl = "https://example.com/new-image.jpg" };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - only ImageUrl should be updated
        result!.ImageUrl.Should().Be("https://example.com/new-image.jpg");
        result.Name.Should().Be("Author");
    }

    [Fact]
    public async Task UpdateBookAsync_WithNullValues_DoesNotUpdateThoseFields()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Original Author",
            title: "Original Title",
            genre: "Original Genre",
            description: "Original Description");

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // UpdateDto with all null values (should not update anything)
        var updateDto = new UpdateBookDto
        {
            Name = null,
            Title = null,
            Genre = null,
            Description = null,
            ImageUrl = null,
            TotalCopies = null
        };

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - nothing should be updated
        result!.Name.Should().Be("Original Author");
        result.Title.Should().Be("Original Title");
        result.Genre.Should().Be("Original Genre");
        result.Description.Should().Be("Original Description");
        result.ImageUrl.Should().Be("https://example.com/book.jpg"); // Default value from TestDataBuilder
    }

    [Fact]
    public async Task UpdateBookAsync_WithEmptyStringName_DoesNotUpdateName()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Original Author", title: "Title", genre: "Genre");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Name = "" }; // Empty string

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - Name should not be updated (IsNullOrWhiteSpace check)
        result!.Name.Should().Be("Original Author");
    }

    [Fact]
    public async Task UpdateBookAsync_WithWhitespaceTitle_DoesNotUpdateTitle()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Author", title: "Original Title", genre: "Genre");
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBookDto { Title = "   " }; // Whitespace

        // Act
        var result = await _service.UpdateBookAsync(book.Id, updateDto);

        // Assert - Title should not be updated
        result!.Title.Should().Be("Original Title");
    }

    #endregion
}
