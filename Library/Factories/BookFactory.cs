using Library.DTOs;
using Library.Extensions;
using Library.Models.Entities;

namespace Library.Factories;

/// <summary>
/// Factory for creating DTOs from Book and BookInstance entities.
/// Handles DTO mapping, availability calculations, and construction logic.
/// Responsible for transforming domain entities into presentation objects.
/// </summary>
public static class BookFactory
{
    /// <summary>
    /// Creates a BookDto from a Book entity.
    /// Calculates available copies based on instance statuses.
    /// </summary>
    /// <param name="book">The Book entity with loaded Instances</param>
    /// <returns>A mapped BookDto with calculated availability</returns>
    public static BookDto CreateBookDto(Book book)
    {
        var availableCopies = book.Instances?.Count(i => i.IsAvailable()) ?? 0;

        return new BookDto
        {
            Id = book.Id,
            Name = book.Name,
            Title = book.Title,
            Genre = book.Genre,
            Description = book.Description,
            ImageUrl = book.ImageUrl,
            TotalCopies = book.TotalCopies,
            AvailableCopies = availableCopies,
            IsAvailable = availableCopies > 0,
            CreatedAt = book.CreatedAt,
            UpdatedAt = book.UpdatedAt
        };
    }

    /// <summary>
    /// Creates a collection of BookDtos from Book entities.
    /// </summary>
    /// <param name="books">The collection of Book entities</param>
    /// <returns>Mapped collection of BookDtos</returns>
    public static IEnumerable<BookDto> CreateBookDtos(IEnumerable<Book> books)
    {
        return books.Select(CreateBookDto);
    }

    /// <summary>
    /// Creates a BookInstanceDto from a BookInstance entity.
    /// </summary>
    /// <param name="instance">The BookInstance entity</param>
    /// <returns>A mapped BookInstanceDto</returns>
    public static BookInstanceDto CreateInstanceDto(BookInstance instance)
    {
        return new BookInstanceDto
        {
            Id = instance.Id,
            BookId = instance.BookId,
            InstanceCode = instance.InstanceCode,
            Status = instance.Status,
            Notes = instance.Notes,
            CreatedAt = instance.CreatedAt,
            UpdatedAt = instance.UpdatedAt
        };
    }

    /// <summary>
    /// Creates a collection of BookInstanceDtos from BookInstance entities.
    /// </summary>
    /// <param name="instances">The collection of BookInstance entities</param>
    /// <returns>Mapped collection of BookInstanceDtos</returns>
    public static IEnumerable<BookInstanceDto> CreateInstanceDtos(IEnumerable<BookInstance> instances)
    {
        return instances.Select(CreateInstanceDto);
    }
}
