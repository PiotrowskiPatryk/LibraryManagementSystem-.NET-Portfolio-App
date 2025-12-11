using Library.Models.Entities;

namespace Library.Extensions;

/// <summary>
/// Extension methods for soft-deletable entities.
/// </summary>
public static class SoftDeletableExtensions
{
    /// <summary>
    /// Marks an entity as restored (un-deleted).
    /// </summary>
    /// <param name="entity">The soft-deletable entity to restore.</param>
    public static void RestoreSoftDeleted(this ISoftDeletable entity)
    {
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletionReason = null;
    }
}
