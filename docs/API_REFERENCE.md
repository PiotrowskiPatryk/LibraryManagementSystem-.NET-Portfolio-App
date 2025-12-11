# API Reference

Complete API documentation for the Library Management System. All endpoints use JSON for request/response bodies and require HTTPS in production.

## Table of Contents

1. [Authentication](#authentication)
2. [Books Management](#books-management)
3. [Borrowing](#borrowing)
4. [Librarian Operations](#librarian-operations)
5. [User Management](#user-management)
6. [Admin Operations](#admin-operations)
7. [Error Handling](#error-handling)
8. [Authentication in Swagger](#authentication-in-swagger)

---

## Authentication

Base URL: `/api/auth`

All authentication endpoints are public (no JWT required).

### 1. Register User

**Endpoint:** `POST /api/auth/register`

**Description:** Creates a new user account. New users are assigned the "User" role by default.

**Authentication:** None required

**Request Body:**
```json
{
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "password": "SecurePass123",
  "firstName": "John"
}
```

**Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "expiresAt": "2025-12-12T12:30:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Validation failed or email already exists
  ```json
  {
    "message": "User with this email already exists"
  }
  ```

**Password Requirements:**
- Minimum 8 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one digit
- Cannot contain special characters

---

### 2. Login

**Endpoint:** `POST /api/auth/login`

**Description:** Authenticates a user and returns a JWT token for subsequent requests.

**Authentication:** None required

**Request Body:**
```json
{
  "email": "john.doe@example.com",
  "password": "SecurePass123"
}
```

**Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "expiresAt": "2025-12-12T12:30:00Z"
}
```

**Error Responses:**
- `401 Unauthorized` - Invalid credentials or account locked
  ```json
  {
    "message": "Invalid email or password"
  }
  ```

**Account Lockout:** After 5 failed login attempts, account is locked for 15 minutes.

---

### 3. Forgot Password

**Endpoint:** `POST /api/auth/forgot-password`

**Description:** Initiates password reset process. Returns success regardless of whether email exists (for security).

**Authentication:** None required

**Request Body:**
```json
{
  "email": "john.doe@example.com"
}
```

**Response (200 OK):**
```json
{
  "message": "If the email exists, a password reset link has been sent."
}
```

**Status:** Ready for implementation - currently returns placeholder response.

---

### 4. Reset Password

**Endpoint:** `POST /api/auth/reset-password`

**Description:** Resets user password using a valid reset token (from email link).

**Authentication:** None required

**Request Body:**
```json
{
  "email": "john.doe@example.com",
  "token": "reset-token-from-email",
  "newPassword": "NewSecurePass456"
}
```

**Response (200 OK):**
```json
{
  "message": "Password has been reset successfully. You can now login with your new password."
}
```

**Error Responses:**
- `400 Bad Request` - Invalid token or validation failed
  ```json
  {
    "message": "Password reset failed",
    "errors": ["Token is invalid or expired"]
  }
  ```

---

## Books Management

Base URL: `/api/books`

### 1. Get All Books

**Endpoint:** `GET /api/books`

**Description:** Retrieves all active books in the catalog. Returns publicly available book information.

**Authentication:** None required (public endpoint)

**Query Parameters:** None

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "title": "1984",
    "author": "George Orwell",
    "genre": "Fiction",
    "description": "Dystopian novel about totalitarianism",
    "totalCopies": 5,
    "availableCopies": 3,
    "createdAt": "2025-11-01T10:30:00Z",
    "updatedAt": "2025-11-15T14:22:00Z"
  }
]
```

---

### 2. Get Book by ID

**Endpoint:** `GET /api/books/{id}`

**Description:** Retrieves detailed information about a specific book.

**Authentication:** None required (public endpoint)

**Path Parameters:**
- `id` (integer, required) - Book ID

**Response (200 OK):**
```json
{
  "id": 1,
  "title": "1984",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel about totalitarianism",
  "totalCopies": 5,
  "availableCopies": 3,
  "createdAt": "2025-11-01T10:30:00Z",
  "updatedAt": "2025-11-15T14:22:00Z"
}
```

**Error Responses:**
- `404 Not Found` - Book does not exist

---

### 3. Get Book Instances

**Endpoint:** `GET /api/books/{id}/instances`

**Description:** Gets all physical copies (instances) of a specific book.

**Authentication:** None required (public endpoint)

**Path Parameters:**
- `id` (integer, required) - Book ID

**Response (200 OK):**
```json
[
  {
    "id": 101,
    "bookId": 1,
    "status": 0,
    "instanceCode": "ISBN-123-001",
    "createdAt": "2025-11-01T10:30:00Z",
    "updatedAt": "2025-11-15T14:22:00Z"
  },
  {
    "id": 102,
    "bookId": 1,
    "status": 1,
    "instanceCode": "ISBN-123-002",
    "createdAt": "2025-11-01T10:30:00Z",
    "updatedAt": "2025-11-15T14:22:00Z"
  }
]
```

**Status Codes:**
- `0` = Available
- `1` = Borrowed
- `2` = Damaged
- `3` = Lost
- `4` = Under Maintenance

**Error Responses:**
- `404 Not Found` - Book does not exist

---

### 4. Search Books

**Endpoint:** `GET /api/books/search`

**Description:** Searches books by title, author, genre, and availability.

**Authentication:** None required (public endpoint)

**Query Parameters:**
- `name` (string, optional) - Search by book title or author name
- `genre` (string, optional) - Filter by genre
- `availableOnly` (boolean, optional) - If true, returns only books with available copies

**Examples:**
- `GET /api/books/search?name=orwell`
- `GET /api/books/search?genre=fiction&availableOnly=true`
- `GET /api/books/search?name=1984&availableOnly=true`

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "title": "1984",
    "author": "George Orwell",
    "genre": "Fiction",
    "description": "Dystopian novel about totalitarianism",
    "totalCopies": 5,
    "availableCopies": 3
  }
]
```

---

### 5. Create Book

**Endpoint:** `POST /api/books`

**Description:** Creates a new book and automatically generates N physical instances based on `totalCopies`.

**Authentication:** Required (Librarian, Admin)

**Request Body:**
```json
{
  "title": "1984",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel about totalitarianism",
  "totalCopies": 5
}
```

**Response (201 Created):**
```json
{
  "id": 1,
  "title": "1984",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel about totalitarianism",
  "totalCopies": 5,
  "availableCopies": 5,
  "createdAt": "2025-12-11T12:30:00Z",
  "updatedAt": "2025-12-11T12:30:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Validation failed
- `401 Unauthorized` - Not authenticated
- `403 Forbidden` - User role insufficient

---

### 6. Update Book

**Endpoint:** `PUT /api/books/{id}`

**Description:** Updates book metadata (title, author, description, genre).

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `id` (integer, required) - Book ID

**Request Body:**
```json
{
  "title": "1984 - Updated Edition",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel (updated description)"
}
```

**Response (200 OK):**
```json
{
  "id": 1,
  "title": "1984 - Updated Edition",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel (updated description)",
  "totalCopies": 5,
  "availableCopies": 3,
  "updatedAt": "2025-12-11T13:45:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Validation failed
- `404 Not Found` - Book not found
- `403 Forbidden` - User role insufficient

---

### 7. Soft Delete Book

**Endpoint:** `DELETE /api/books/{id}`

**Description:** Soft-deletes a book and all its instances. Book can be restored later. Active borrow requests are cancelled.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `id` (integer, required) - Book ID

**Request Body (Optional):**
```json
{
  "deletionReason": "Book removed from catalog"
}
```

**Response (200 OK):**
```json
{
  "id": 1,
  "title": "1984",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel about totalitarianism",
  "totalCopies": 5,
  "availableCopies": 0,
  "isDeleted": true,
  "deletedAt": "2025-12-11T14:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Invalid operation
- `404 Not Found` - Book not found
- `403 Forbidden` - User role insufficient

---

### 8. Restore Book

**Endpoint:** `POST /api/books/{id}/restore`

**Description:** Restores a soft-deleted book and makes it searchable again. Does not restore instances.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `id` (integer, required) - Book ID

**Response (200 OK):**
```json
{
  "id": 1,
  "title": "1984",
  "author": "George Orwell",
  "genre": "Fiction",
  "description": "Dystopian novel about totalitarianism",
  "totalCopies": 5,
  "availableCopies": 0,
  "isDeleted": false,
  "deletedAt": null
}
```

**Error Responses:**
- `400 Bad Request` - Book not deleted
- `404 Not Found` - Book not found
- `403 Forbidden` - User role insufficient

---

### 9. Get Deleted Books

**Endpoint:** `GET /api/books/deleted`

**Description:** Lists all soft-deleted books. Admin/Librarian only.

**Authentication:** Required (Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "title": "1984",
    "author": "George Orwell",
    "genre": "Fiction",
    "isDeleted": true,
    "deletedAt": "2025-12-11T14:00:00Z"
  }
]
```

---

### 10. Create Book Instance

**Endpoint:** `POST /api/books/{bookId}/instances`

**Description:** Manually creates a new instance for an existing book.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID

**Request Body:**
```json
{
  "instanceCode": "ISBN-123-006"
}
```

**Response (201 Created):**
```json
{
  "id": 106,
  "bookId": 1,
  "status": 0,
  "instanceCode": "ISBN-123-006",
  "createdAt": "2025-12-11T15:00:00Z",
  "updatedAt": "2025-12-11T15:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Validation failed or book has active borrows
- `404 Not Found` - Book not found
- `403 Forbidden` - User role insufficient

---

### 11. Get Book Instance

**Endpoint:** `GET /api/books/{bookId}/instances/{instanceId}`

**Description:** Gets details of a specific book instance.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID
- `instanceId` (integer, required) - Instance ID

**Response (200 OK):**
```json
{
  "id": 101,
  "bookId": 1,
  "status": 0,
  "instanceCode": "ISBN-123-001",
  "createdAt": "2025-11-01T10:30:00Z",
  "updatedAt": "2025-11-15T14:22:00Z"
}
```

**Error Responses:**
- `404 Not Found` - Instance or book not found
- `403 Forbidden` - User role insufficient

---

### 12. Update Instance Status

**Endpoint:** `PUT /api/books/{bookId}/instances/{instanceId}/status`

**Description:** Updates the status of a book instance (Available, Borrowed, Damaged, Lost, UnderMaintenance).

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID
- `instanceId` (integer, required) - Instance ID

**Request Body:**
```json
{
  "status": 2,
  "notes": "Water damage on spine"
}
```

**Status Codes:**
- `0` = Available
- `1` = Borrowed
- `2` = Damaged
- `3` = Lost
- `4` = Under Maintenance

**Response (200 OK):**
```json
{
  "id": 101,
  "bookId": 1,
  "status": 2,
  "instanceCode": "ISBN-123-001",
  "updatedAt": "2025-12-11T15:30:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Invalid status
- `404 Not Found` - Instance or book not found
- `403 Forbidden` - User role insufficient

---

### 13. Soft Delete Instance

**Endpoint:** `DELETE /api/books/{bookId}/instances/{instanceId}`

**Description:** Soft-deletes a book instance. Instance can be restored.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID
- `instanceId` (integer, required) - Instance ID

**Request Body:**
```json
{
  "deletionReason": "Instance damaged beyond repair"
}
```

**Response (200 OK):**
```json
{
  "id": 101,
  "bookId": 1,
  "status": 2,
  "isDeleted": true,
  "deletedAt": "2025-12-11T15:45:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Cannot delete borrowed instance
- `404 Not Found` - Instance or book not found
- `403 Forbidden` - User role insufficient

---

### 14. Restore Instance

**Endpoint:** `POST /api/books/{bookId}/instances/{instanceId}/restore`

**Description:** Restores a soft-deleted book instance.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID
- `instanceId` (integer, required) - Instance ID

**Response (200 OK):**
```json
{
  "id": 101,
  "bookId": 1,
  "status": 0,
  "instanceCode": "ISBN-123-001",
  "isDeleted": false,
  "deletedAt": null
}
```

**Error Responses:**
- `400 Bad Request` - Instance not deleted
- `404 Not Found` - Instance or book not found
- `403 Forbidden` - User role insufficient

---

### 15. Get Deleted Instances

**Endpoint:** `GET /api/books/{bookId}/instances/deleted`

**Description:** Lists all soft-deleted instances for a book.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID

**Response (200 OK):**
```json
[
  {
    "id": 105,
    "bookId": 1,
    "status": 2,
    "instanceCode": "ISBN-123-005",
    "isDeleted": true,
    "deletedAt": "2025-12-10T10:00:00Z"
  }
]
```

**Error Responses:**
- `404 Not Found` - Book not found
- `403 Forbidden` - User role insufficient

---

## Borrowing

Base URL: `/api/borrow`

All borrowing endpoints require authentication.

### 1. Request Borrow

**Endpoint:** `POST /api/borrow/request/{bookId}`

**Description:** Creates a new borrow request for a book. Requires librarian approval before user can pick up.

**Authentication:** Required (User, Librarian, Admin)

**Path Parameters:**
- `bookId` (integer, required) - Book ID

**Request Body (Optional):**
```json
{
  "requestNotes": "Needed for thesis research"
}
```

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 0,
  "requestedAt": "2025-12-11T16:00:00Z",
  "createdAt": "2025-12-11T16:00:00Z",
  "updatedAt": "2025-12-11T16:00:00Z"
}
```

**Status Codes:**
- `0` = Pending (waiting for librarian approval)
- `1` = Approved (ready to pick up)
- `2` = Active (user has book)
- `3` = Returned (returned by user)
- `4` = Denied (rejected by librarian)
- `5` = Overdue (due date passed, user still has book)

**Error Responses:**
- `400 Bad Request` - No available copies or user already has maximum borrows
- `401 Unauthorized` - Not authenticated
- `404 Not Found` - Book not found

---

### 2. Get My Requests

**Endpoint:** `GET /api/borrow/my-requests`

**Description:** Lists all borrow requests made by the authenticated user.

**Authentication:** Required (User, Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 0,
    "requestedAt": "2025-12-11T16:00:00Z"
  }
]
```

---

### 3. Cancel Request

**Endpoint:** `POST /api/borrow/requests/{requestId}/cancel`

**Description:** Cancels a pending borrow request. Cannot cancel approved or active borrows.

**Authentication:** Required (User, Librarian, Admin)

**Path Parameters:**
- `requestId` (integer, required) - Request ID

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 4,
  "requestedAt": "2025-12-11T16:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Cannot cancel approved/active requests
- `401 Unauthorized` - Not authenticated or not request owner
- `404 Not Found` - Request not found

---

### 4. Return Book

**Endpoint:** `POST /api/borrow/{borrowId}/return`

**Description:** Initiates book return. Librarian must confirm receipt.

**Authentication:** Required (User, Librarian, Admin)

**Path Parameters:**
- `borrowId` (integer, required) - Borrow record ID

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 3,
  "returnedAt": "2025-12-11T17:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Book not currently active borrow
- `401 Unauthorized` - Not authenticated or not borrower
- `404 Not Found` - Borrow record not found

---

### 5. Get My Active Borrows

**Endpoint:** `GET /api/borrow/my-books`

**Description:** Lists all currently borrowed books by authenticated user.

**Authentication:** Required (User, Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 2,
    "borrowedAt": "2025-12-11T16:30:00Z",
    "approvedAt": "2025-12-11T16:15:00Z"
  }
]
```

---

### 6. Get My Borrow History

**Endpoint:** `GET /api/borrow/history`

**Description:** Lists complete borrowing history for authenticated user (all statuses).

**Authentication:** Required (User, Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 3,
    "requestedAt": "2025-12-01T10:00:00Z",
    "returnedAt": "2025-12-11T17:00:00Z"
  },
  {
    "id": 502,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 102,
    "borrowStatus": 2,
    "requestedAt": "2025-12-10T14:00:00Z",
    "borrowedAt": "2025-12-11T10:00:00Z"
  }
]
```

---

### 7. Get All Lent Books

**Endpoint:** `GET /api/borrow/lent-books`

**Description:** Lists all currently lent books in the system. Librarian/Admin only.

**Authentication:** Required (Librarian, Admin)

**Query Parameters:**
- `status` (string, optional) - Filter by status (e.g., "Active", "Pending", "Returned")

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 2,
    "borrowedAt": "2025-12-11T16:30:00Z"
  }
]
```

---

### 8. Get Overdue Books

**Endpoint:** `GET /api/borrow/overdue`

**Description:** Lists all books that are overdue (return deadline passed). Librarian/Admin only.

**Authentication:** Required (Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 5,
    "borrowedAt": "2025-12-01T10:00:00Z",
    "returnDeadline": "2025-12-08T23:59:59Z"
  }
]
```

---

## Librarian Operations

Base URL: `/api/librarian/borrow`

All librarian endpoints require Librarian or Admin authentication.

### 1. Get Pending Requests

**Endpoint:** `GET /api/librarian/borrow/requests`

**Description:** Lists all pending borrow requests awaiting librarian approval.

**Authentication:** Required (Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 0,
    "requestedAt": "2025-12-11T16:00:00Z"
  }
]
```

---

### 2. Approve Request

**Endpoint:** `POST /api/librarian/borrow/requests/{requestId}/approve`

**Description:** Approves a pending borrow request and sets the return deadline.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `requestId` (integer, required) - Request ID

**Request Body:**
```json
{
  "dueDate": "2025-12-25T23:59:59Z",
  "approvalNotes": "Approved for thesis research"
}
```

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 1,
  "approvedAt": "2025-12-11T16:15:00Z",
  "approvedByUserId": "librarian-id-123"
}
```

**Error Responses:**
- `400 Bad Request` - Request already processed or instance unavailable
- `404 Not Found` - Request not found
- `403 Forbidden` - User role insufficient

---

### 3. Deny Request

**Endpoint:** `POST /api/librarian/borrow/requests/{requestId}/deny`

**Description:** Denies a pending borrow request. Approval notes (reason) required.

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `requestId` (integer, required) - Request ID

**Request Body:**
```json
{
  "approvalNotes": "Book currently in high demand"
}
```

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 4,
  "approvedAt": "2025-12-11T16:15:00Z",
  "approvedByUserId": "librarian-id-123"
}
```

**Error Responses:**
- `400 Bad Request` - Approval notes required or request already processed
- `404 Not Found` - Request not found
- `403 Forbidden` - User role insufficient

---

### 4. Get Returned Books Awaiting Confirmation

**Endpoint:** `GET /api/librarian/borrow/returned-books`

**Description:** Lists all books that users have returned but not yet confirmed by librarian.

**Authentication:** Required (Librarian, Admin)

**Response (200 OK):**
```json
[
  {
    "id": 501,
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "bookInstanceId": 101,
    "borrowStatus": 3,
    "returnedAt": "2025-12-11T17:00:00Z"
  }
]
```

---

### 5. Confirm Return

**Endpoint:** `POST /api/librarian/borrow/{borrowId}/confirm-return`

**Description:** Confirms book return and optionally updates instance status (if damaged, lost, etc.).

**Authentication:** Required (Librarian, Admin)

**Path Parameters:**
- `borrowId` (integer, required) - Borrow record ID

**Request Body:**
```json
{
  "instanceStatus": 0,
  "returnNotes": "Book returned in excellent condition"
}
```

**Instance Status Codes:**
- `0` = Available (returned in good condition)
- `2` = Damaged (needs repair)
- `3` = Lost (instance is missing)
- `4` = Under Maintenance (needs inspection)

**Response (200 OK):**
```json
{
  "id": 501,
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "bookInstanceId": 101,
  "borrowStatus": 3,
  "confirmedReturnByUserId": "librarian-id-123",
  "returnedAt": "2025-12-11T17:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Book not in returned status
- `404 Not Found` - Borrow record not found
- `403 Forbidden` - User role insufficient

---

## User Management

Base URL: `/api/user`

All user management endpoints require Admin authentication.

### 1. Get All Users

**Endpoint:** `GET /api/user`

**Description:** Lists all users in the system.

**Authentication:** Required (Admin)

**Response (200 OK):**
```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "userName": "johndoe",
    "userType": 0,
    "createdAt": "2025-11-01T10:00:00Z",
    "isDeleted": false
  }
]
```

---

### 2. Get User by ID

**Endpoint:** `GET /api/user/{userId}`

**Description:** Gets details for a specific user.

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "createdAt": "2025-11-01T10:00:00Z",
  "updatedAt": "2025-12-11T12:00:00Z",
  "isDeleted": false
}
```

**Error Responses:**
- `404 Not Found` - User not found
- `403 Forbidden` - User role insufficient

---

### 3. Soft Delete User

**Endpoint:** `DELETE /api/user/{userId}`

**Description:** Soft-deletes a user account. User data is preserved for audit trail.

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Request Body:**
```json
{
  "deletionReason": "User requested account deletion"
}
```

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "isDeleted": true,
  "deletedAt": "2025-12-11T13:00:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Cannot delete system user
- `404 Not Found` - User not found
- `403 Forbidden` - User role insufficient

---

### 4. Restore User

**Endpoint:** `POST /api/user/{userId}/restore`

**Description:** Restores a soft-deleted user account.

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "isDeleted": false,
  "deletedAt": null
}
```

**Error Responses:**
- `400 Bad Request` - User not deleted
- `404 Not Found` - User not found
- `403 Forbidden` - User role insufficient

---

### 5. Get Deleted Users

**Endpoint:** `GET /api/user/deleted/all`

**Description:** Lists all soft-deleted users.

**Authentication:** Required (Admin)

**Response (200 OK):**
```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "userName": "johndoe",
    "userType": 0,
    "isDeleted": true,
    "deletedAt": "2025-12-11T13:00:00Z"
  }
]
```

---

## Admin Operations

Base URL: `/api/admin`

All admin endpoints require Admin authentication.

### 1. Get All Users

**Endpoint:** `GET /api/admin/users`

**Description:** Lists all users in the system.

**Authentication:** Required (Admin)

**Response (200 OK):**
```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "userName": "johndoe",
    "userType": 0,
    "createdAt": "2025-11-01T10:00:00Z"
  }
]
```

---

### 2. Get User by ID

**Endpoint:** `GET /api/admin/users/{userId}`

**Description:** Gets details for a specific user.

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 0,
  "createdAt": "2025-11-01T10:00:00Z",
  "updatedAt": "2025-12-11T12:00:00Z"
}
```

**Error Responses:**
- `404 Not Found` - User not found

---

### 3. Get Users by Type

**Endpoint:** `GET /api/admin/users/by-type/{userType}`

**Description:** Filters users by type (User, Librarian, Admin).

**Authentication:** Required (Admin)

**Path Parameters:**
- `userType` (integer, required) - User type: 0=User, 1=Librarian, 2=Admin

**Response (200 OK):**
```json
[
  {
    "id": "librarian-uuid-123",
    "email": "librarian@library.com",
    "userName": "librarian1",
    "userType": 1,
    "createdAt": "2025-10-01T10:00:00Z"
  }
]
```

---

### 4. Update User Role

**Endpoint:** `PUT /api/admin/users/{userId}/role`

**Description:** Changes a user's role (User → Librarian → Admin).

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Request Body:**
```json
{
  "userType": 1
}
```

**User Types:**
- `0` = User
- `1` = Librarian
- `2` = Admin

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john.doe@example.com",
  "userName": "johndoe",
  "userType": 1,
  "updatedAt": "2025-12-11T13:30:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Invalid role
- `404 Not Found` - User not found

---

### 5. Create Librarian

**Endpoint:** `POST /api/admin/librarians`

**Description:** Creates a new librarian account directly (bypassing user registration).

**Authentication:** Required (Admin)

**Request Body:**
```json
{
  "email": "librarian@library.com",
  "userName": "librarian1",
  "password": "SecurePass123",
  "firstName": "Jane"
}
```

**Response (201 Created):**
```json
{
  "id": "librarian-uuid-123",
  "email": "librarian@library.com",
  "userName": "librarian1",
  "userType": 1,
  "createdAt": "2025-12-11T13:45:00Z"
}
```

**Error Responses:**
- `400 Bad Request` - Email already exists or validation failed
- `403 Forbidden` - User role insufficient

---

### 6. Delete User

**Endpoint:** `DELETE /api/admin/users/{userId}`

**Description:** Deletes a user account (hard delete, not soft delete).

**Authentication:** Required (Admin)

**Path Parameters:**
- `userId` (string, required) - User ID (UUID)

**Response (204 No Content)** - Empty body on success

**Error Responses:**
- `400 Bad Request` - Cannot delete system user
- `404 Not Found` - User not found

---

## Error Handling

All error responses follow a consistent JSON format:

### Standard Error Response

```json
{
  "message": "Human-readable error message",
  "errors": ["Optional array of detailed error messages"]
}
```

### HTTP Status Codes

| Status | Meaning | Example |
|--------|---------|---------|
| 200 | Success | Request completed successfully |
| 201 | Created | Resource created (POST/PUT) |
| 204 | No Content | Success with no response body (DELETE) |
| 400 | Bad Request | Validation failed, malformed request |
| 401 | Unauthorized | No authentication token or invalid token |
| 403 | Forbidden | Authenticated but insufficient permissions |
| 404 | Not Found | Resource does not exist |
| 499 | Request Timeout | Request cancelled by user |
| 500 | Internal Server Error | Unexpected server error |

### Common Error Scenarios

**Validation Error (400):**
```json
{
  "message": "Registration failed",
  "errors": ["Password must contain at least one uppercase letter"]
}
```

**Authentication Error (401):**
```json
{
  "message": "Invalid email or password"
}
```

**Permission Error (403):**
```json
{
  "message": "User role insufficient for this operation"
}
```

**Not Found Error (404):**
```json
{
  "message": "Book not found"
}
```

---

## Authentication in Swagger

When testing with Swagger UI (`/swagger` endpoint):

1. **Register or Login First**
   - Use `/api/auth/register` or `/api/auth/login`
   - Copy the `token` from response

2. **Add Token to Swagger UI**
   - Click the "Authorize" button at the top of Swagger
   - Paste: `Bearer YOUR_TOKEN_HERE` (where YOUR_TOKEN_HERE is the actual token)
   - Click "Authorize"

3. **Test Protected Endpoints**
   - All subsequent requests will include the token automatically
   - Token expires after 24 hours (or as configured)

### Example JWT Token Flow

```
Register → Get Token → Authorize in Swagger → Test Protected Endpoints
```

For detailed testing instructions, see the Postman collection in the `postman/` folder.
