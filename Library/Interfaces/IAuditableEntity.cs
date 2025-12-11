namespace Library.Interfaces;

/// <summary>
/// Interface for entities that track creation and update timestamps.
/// Implementing this interface enables automatic timestamp management by the DbContext.
/// </summary>
public interface IAuditableEntity
{
    /// <summary>
    /// The date and time when the entity was created (UTC).
    /// </summary>
    DateTime CreatedAt { get; set; }

    /// <summary>
    /// The date and time when the entity was last updated (UTC).
    /// </summary>
    DateTime UpdatedAt { get; set; }
}
