namespace Library.Models.Enums;

/// <summary>
/// Defines the types of users in the library system.
/// </summary>
public enum UserType
{
    /// <summary>
    /// Standard library user who can browse and borrow books.
    /// </summary>
    User = 0,

    /// <summary>
    /// Library staff member who can manage books and lending operations.
    /// </summary>
    Librarian = 1,

    /// <summary>
    /// System administrator with full access to user and librarian features.
    /// </summary>
    Admin = 2
}
