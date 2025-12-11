namespace Library.Models.Enums;

/// <summary>
/// Represents the status of a physical book instance.
/// </summary>
public enum BookInstanceStatus
{
    /// <summary>
    /// The book instance is available for borrowing.
    /// </summary>
    Available = 0,

    /// <summary>
    /// The book instance is currently borrowed by a user.
    /// </summary>
    Borrowed = 1,

    /// <summary>
    /// The book instance is damaged and needs repair or replacement.
    /// </summary>
    Damaged = 2,

    /// <summary>
    /// The book instance has been lost.
    /// </summary>
    Lost = 3,

    /// <summary>
    /// The book instance is under maintenance or repair.
    /// </summary>
    UnderMaintenance = 4
}
