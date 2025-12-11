using Library.Data;
using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Tests.Helpers;

/// <summary>
/// Seeds the database with initial test data for manual testing and development.
/// This helper is exclusive to the test project and should be used only for testing scenarios.
/// </summary>
public static class DatabaseSeeder
{
    /// <summary>
    /// Seeds the database with sample books and instances.
    /// Only seeds if no books exist in the database.
    /// </summary>
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        try
        {
            // Check if books already exist
            if (await context.Books.AnyAsync())
            {
                return;
            }

            // Create sample books
            var books = new List<Book>
            {
                new Book
                {
                    Name = "Robert C. Martin",
                    Title = "Clean Code: A Handbook of Agile Software Craftsmanship",
                    Genre = "Technology",
                    Description = "A handbook for writing better code. Learn how to write code that is clean, readable, and maintainable.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8235141-M.jpg",
                    TotalCopies = 3,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Martin Fowler",
                    Title = "Refactoring: Improving the Design of Existing Code",
                    Genre = "Technology",
                    Description = "A guide to refactoring code to make it cleaner, simpler, and more maintainable.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8252124-M.jpg",
                    TotalCopies = 2,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Eric Evans",
                    Title = "Domain-Driven Design: Tackling Complexity in the Heart of Software",
                    Genre = "Technology",
                    Description = "Comprehensive guide to implementing domain-driven design in complex software projects.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8129095-M.jpg",
                    TotalCopies = 2,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "George R. R. Martin",
                    Title = "A Song of Ice and Fire: A Game of Thrones",
                    Genre = "Fantasy",
                    Description = "An epic fantasy novel set in a world of political intrigue and supernatural threats.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/7725359-M.jpg",
                    TotalCopies = 4,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "J.R.R. Tolkien",
                    Title = "The Lord of the Rings",
                    Genre = "Fantasy",
                    Description = "A classic fantasy epic following the journey of a hobbit to destroy a magical ring.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/7932677-M.jpg",
                    TotalCopies = 5,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Agatha Christie",
                    Title = "Murder on the Orient Express",
                    Genre = "Mystery",
                    Description = "A classic detective mystery featuring Hercule Poirot investigating a murder on a luxury train.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8256319-M.jpg",
                    TotalCopies = 3,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Stephen King",
                    Title = "The Shining",
                    Genre = "Horror",
                    Description = "A psychological horror novel about a family isolated in a haunted hotel during winter.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8431190-M.jpg",
                    TotalCopies = 2,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Isaac Asimov",
                    Title = "Foundation",
                    Genre = "Science Fiction",
                    Description = "A science fiction classic about the fall and rise of galactic civilizations using psychohistory.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8421597-M.jpg",
                    TotalCopies = 3,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Douglas Adams",
                    Title = "The Hitchhiker's Guide to the Galaxy",
                    Genre = "Science Fiction",
                    Description = "A humorous science fiction novel about the last human and an alien guide traveling through space.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8215662-M.jpg",
                    TotalCopies = 2,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Book
                {
                    Name = "Paulo Coelho",
                    Title = "The Alchemist",
                    Genre = "Fiction",
                    Description = "A philosophical tale about a shepherd boy's quest to find his personal legend.",
                    ImageUrl = "https://covers.openlibrary.org/b/id/8256292-M.jpg",
                    TotalCopies = 4,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            // Add books to context
            await context.Books.AddRangeAsync(books);
            await context.SaveChangesAsync();

            // Create instances for each book
            var instances = new List<BookInstance>();
            foreach (var book in books)
            {
                for (int i = 1; i <= book.TotalCopies; i++)
                {
                    instances.Add(new BookInstance
                    {
                        BookId = book.Id,
                        InstanceCode = $"{book.Id}-{i:D4}",
                        Status = BookInstanceStatus.Available,
                        Notes = null,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }

            await context.BookInstances.AddRangeAsync(instances);
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to seed database with test data", ex);
        }
    }
}
