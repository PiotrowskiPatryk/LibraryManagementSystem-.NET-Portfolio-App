namespace Library.Models.Entities;

/// <summary>
/// Interface for entities that support soft deletion.
/// Entities implementing this interface will be automatically excluded from queries
/// unless explicitly included via IgnoreQueryFilters().
/// </summary>
public interface ISoftDeletable
{
    /// <summary>
    /// Indicates whether the entity has been soft-deleted.
    /// </summary>
    bool IsDeleted { get; set; }

    /// <summary>
    /// The date and time when the entity was soft-deleted (UTC).
    /// </summary>
    DateTime? DeletedAt { get; set; }

    /// <summary>
    /// The reason for soft-deleting the entity.
    /// </summary>
    string? DeletionReason { get; set; }
}
