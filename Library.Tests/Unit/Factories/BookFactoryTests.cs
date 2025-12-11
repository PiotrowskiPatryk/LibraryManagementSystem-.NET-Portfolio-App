using FluentAssertions;
using Library.DTOs;
using Library.Factories;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Tests.Helpers;

namespace Library.Tests.Unit.Factories;

/// <summary>
/// Unit tests for BookFactory.
/// Tests DTO creation and mapping for both Book and BookInstance entities.
/// </summary>
public class BookFactoryTests
{
    #region CreateBookDto Tests

    [Fact]
    public void CreateBookDto_WithValidBook_CreatesCorrectDto()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(name: "Test Book", title: "Test Title", genre: "Fiction");
        book.Instances = new List<BookInstance>
        {
            new() { Status = BookInstanceStatus.Available, Id = 1 },
            new() { Status = BookInstanceStatus.Available, Id = 2 },
            new() { Status = BookInstanceStatus.Borrowed, Id = 3 }
        };

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(book.Id);
        result.Name.Should().Be("Test Book");
        result.Title.Should().Be("Test Title");
        result.Genre.Should().Be("Fiction");
        result.AvailableCopies.Should().Be(2);
        result.TotalCopies.Should().Be(book.TotalCopies);
        result.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void CreateBookDto_WithNoInstances_SetsAvailableCopiesZero()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook();
        book.Instances = new List<BookInstance>();

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.AvailableCopies.Should().Be(0);
        result.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void CreateBookDto_WithNullInstances_HandlesGracefully()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook();
        book.Instances = null;

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.AvailableCopies.Should().Be(0);
        result.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void CreateBookDto_CountsOnlyAvailableInstances()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook();
        book.Instances = new List<BookInstance>
        {
            new() { Status = BookInstanceStatus.Available, Id = 1 },
            new() { Status = BookInstanceStatus.Damaged, Id = 2 },
            new() { Status = BookInstanceStatus.Borrowed, Id = 3 },
            new() { Status = BookInstanceStatus.Lost, Id = 4 },
            new() { Status = BookInstanceStatus.UnderMaintenance, Id = 5 }
        };

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.AvailableCopies.Should().Be(1);
        result.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void CreateBookDto_AllInstancesUnavailable_SetIsAvailableFalse()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook();
        book.Instances = new List<BookInstance>
        {
            new() { Status = BookInstanceStatus.Borrowed, Id = 1 },
            new() { Status = BookInstanceStatus.Damaged, Id = 2 }
        };

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.AvailableCopies.Should().Be(0);
        result.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void CreateBookDto_MapsAllProperties()
    {
        // Arrange
        var book = TestDataBuilder.CreateBook(
            name: "Custom Name",
            title: "Custom Title",
            genre: "Mystery"
        );
        book.Description = "Test Description";
        book.ImageUrl = "http://example.com/image.jpg";
        book.Instances = new List<BookInstance>();

        // Act
        var result = BookFactory.CreateBookDto(book);

        // Assert
        result.Name.Should().Be("Custom Name");
        result.Title.Should().Be("Custom Title");
        result.Genre.Should().Be("Mystery");
        result.Description.Should().Be("Test Description");
        result.ImageUrl.Should().Be("http://example.com/image.jpg");
        result.CreatedAt.Should().Be(book.CreatedAt);
        result.UpdatedAt.Should().Be(book.UpdatedAt);
    }

    #endregion

    #region CreateBookDtos Tests

    [Fact]
    public void CreateBookDtos_WithMultipleBooks_CreatesAllDtos()
    {
        // Arrange
        var books = new[]
        {
            TestDataBuilder.CreateBook(name: "Book 1"),
            TestDataBuilder.CreateBook(name: "Book 2"),
            TestDataBuilder.CreateBook(name: "Book 3")
        };
        foreach (var book in books)
        {
            book.Instances = new List<BookInstance>();
        }

        // Act
        var result = BookFactory.CreateBookDtos(books).ToList();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("Book 1");
        result[1].Name.Should().Be("Book 2");
        result[2].Name.Should().Be("Book 3");
    }

    [Fact]
    public void CreateBookDtos_WithEmptyCollection_ReturnsEmptyCollection()
    {
        // Arrange
        var books = Array.Empty<Book>();

        // Act
        var result = BookFactory.CreateBookDtos(books).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region CreateInstanceDto Tests

    [Fact]
    public void CreateInstanceDto_WithValidInstance_CreatesCorrectDto()
    {
        // Arrange
        var instance = new BookInstance
        {
            Id = 1,
            BookId = 5,
            InstanceCode = "ISBN-123456",
            Status = BookInstanceStatus.Available,
            Notes = "Perfect condition",
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        var result = BookFactory.CreateInstanceDto(instance);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.BookId.Should().Be(5);
        result.InstanceCode.Should().Be("ISBN-123456");
        result.Status.Should().Be(BookInstanceStatus.Available);
        result.Notes.Should().Be("Perfect condition");
        result.CreatedAt.Should().Be(instance.CreatedAt);
        result.UpdatedAt.Should().Be(instance.UpdatedAt);
    }

    [Fact]
    public void CreateInstanceDto_WithNullNotes_MapsCorrectly()
    {
        // Arrange
        var instance = new BookInstance
        {
            Id = 1,
            BookId = 5,
            InstanceCode = "CODE-001",
            Status = BookInstanceStatus.Borrowed,
            Notes = null
        };

        // Act
        var result = BookFactory.CreateInstanceDto(instance);

        // Assert
        result.Notes.Should().BeNull();
    }

    [Fact]
    public void CreateInstanceDto_WithVariousStatuses_MapsStatusCorrectly()
    {
        // Arrange
        var statuses = new[]
        {
            BookInstanceStatus.Available,
            BookInstanceStatus.Borrowed,
            BookInstanceStatus.Damaged,
            BookInstanceStatus.Lost,
            BookInstanceStatus.UnderMaintenance
        };

        // Act & Assert
        foreach (var status in statuses)
        {
            var instance = new BookInstance
            {
                Id = 1,
                BookId = 1,
                InstanceCode = "TEST",
                Status = status
            };

            var result = BookFactory.CreateInstanceDto(instance);
            result.Status.Should().Be(status);
        }
    }

    #endregion

    #region CreateInstanceDtos Tests

    [Fact]
    public void CreateInstanceDtos_WithMultipleInstances_CreatesAllDtos()
    {
        // Arrange
        var instances = new[]
        {
            new BookInstance { Id = 1, InstanceCode = "CODE-001", BookId = 1, Status = BookInstanceStatus.Available },
            new BookInstance { Id = 2, InstanceCode = "CODE-002", BookId = 1, Status = BookInstanceStatus.Borrowed },
            new BookInstance { Id = 3, InstanceCode = "CODE-003", BookId = 1, Status = BookInstanceStatus.Damaged }
        };

        // Act
        var result = BookFactory.CreateInstanceDtos(instances).ToList();

        // Assert
        result.Should().HaveCount(3);
        result[0].InstanceCode.Should().Be("CODE-001");
        result[1].InstanceCode.Should().Be("CODE-002");
        result[2].InstanceCode.Should().Be("CODE-003");
    }

    [Fact]
    public void CreateInstanceDtos_WithEmptyCollection_ReturnsEmptyCollection()
    {
        // Arrange
        var instances = Array.Empty<BookInstance>();

        // Act
        var result = BookFactory.CreateInstanceDtos(instances).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion
}
