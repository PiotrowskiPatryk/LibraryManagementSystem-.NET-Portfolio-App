using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Extensions;

/// <summary>
/// Extension methods for BookInstance entities to simplify availability checks
/// </summary>
public static class BookInstanceExtensions
{
    /// <summary>
    /// Checks if the book instance is available for borrowing
    /// </summary>
    /// <param name="instance">The book instance to check</param>
    /// <returns>True if the instance status is Available, false otherwise</returns>
    public static bool IsAvailable(this BookInstance instance)
    {
        return instance.Status == BookInstanceStatus.Available;
    }

    /// <summary>
    /// Filters a query to only include available book instances
    /// </summary>
    /// <param name="query">The query to filter</param>
    /// <returns>Filtered query containing only available instances</returns>
    public static IQueryable<BookInstance> WhereAvailable(this IQueryable<BookInstance> query)
    {
        return query.Where(i => i.Status == BookInstanceStatus.Available);
    }

    /// <summary>
    /// Gets the count of available instances in a query
    /// </summary>
    /// <param name="query">The query to count</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The number of available instances</returns>
    public static async Task<int> CountAvailableAsync(
        this IQueryable<BookInstance> query,
        CancellationToken cancellationToken = default)
    {
        return await query
            .Where(i => i.Status == BookInstanceStatus.Available)
            .CountAsync(cancellationToken);
    }

    /// <summary>
    /// Filters a query to only include borrowed book instances
    /// </summary>
    /// <param name="query">The query to filter</param>
    /// <returns>Filtered query containing only borrowed instances</returns>
    public static IQueryable<BookInstance> WhereBorrowed(this IQueryable<BookInstance> query)
    {
        return query.Where(i => i.Status == BookInstanceStatus.Borrowed);
    }

    /// <summary>
    /// Gets the count of borrowed instances in a query
    /// </summary>
    /// <param name="query">The query to count</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The number of borrowed instances</returns>
    public static async Task<int> CountBorrowedAsync(
        this IQueryable<BookInstance> query,
        CancellationToken cancellationToken = default)
    {
        return await query
            .Where(i => i.Status == BookInstanceStatus.Borrowed)
            .CountAsync(cancellationToken);
    }
}
