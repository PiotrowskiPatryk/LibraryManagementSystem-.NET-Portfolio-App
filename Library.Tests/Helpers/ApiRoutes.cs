namespace Library.Tests.Helpers;

/// <summary>
/// Constants for API routes used in tests.
/// Centralized to avoid magic strings and maintain consistency.
/// </summary>
public static class ApiRoutes
{
    public static class Auth
    {
        public const string Register = "/api/auth/register";
        public const string Login = "/api/auth/login";
        public const string ForgotPassword = "/api/auth/forgot-password";
    }

    public static class Books
    {
        public const string Base = "/api/books";
        public const string Search = "/api/books/search";
        public const string Deleted = "/api/books/deleted";

        public static string ById(int id) => $"/api/books/{id}";
        public static string RestoreBook(int id) => $"/api/books/{id}/restore";
        public static string SoftDeleteBook(int id) => $"/api/books/{id}";
        public static string SoftDeleteInstance(int bookId, int instanceId) => $"/api/books/{bookId}/instances/{instanceId}";
        public static string RestoreInstance(int bookId, int instanceId) => $"/api/books/{bookId}/instances/{instanceId}/restore";
        public static string DeletedInstances(int bookId) => $"/api/books/{bookId}/instances/deleted";
    }

    public static class Borrow
    {
        public const string MyBooks = "/api/borrow/my-books";
        public const string MyRequests = "/api/borrow/my-requests";
        public const string History = "/api/borrow/history";
        public const string LentBooks = "/api/borrow/lent-books";
        public const string Overdue = "/api/borrow/overdue";

        public static string RequestBorrow(int bookId) => $"/api/borrow/request/{bookId}";
        public static string ReturnBook(int borrowId) => $"/api/borrow/{borrowId}/return";
        public static string CancelRequest(int requestId) => $"/api/borrow/requests/{requestId}/cancel";
    }

    public static class Librarian
    {
        public const string PendingRequests = "/api/librarian/borrow/requests";

        public static string ApproveBorrow(int requestId) => $"/api/librarian/borrow/requests/{requestId}/approve";
        public static string DenyBorrow(int requestId) => $"/api/librarian/borrow/requests/{requestId}/deny";
        public static string ConfirmReturn(int borrowId) => $"/api/librarian/borrow/{borrowId}/confirm-return";
    }

    public static class Admin
    {
        public const string Users = "/api/admin/users";
        public const string Librarians = "/api/admin/librarians";

        public static string UserById(string userId) => $"/api/admin/users/{userId}";
        public static string UsersByType(string userType) => $"/api/admin/users/by-type/{userType}";
        public static string UpdateUserRole(string userId) => $"/api/admin/users/{userId}/role";
    }
}
