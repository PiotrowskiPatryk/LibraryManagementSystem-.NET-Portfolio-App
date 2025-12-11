# Database Schema

## Overview

The Library Management System uses a relational PostgreSQL database with a normalized schema supporting three user roles, book management, and a sophisticated borrowing workflow with status tracking.

## Entity Relationship Diagram

```mermaid
erDiagram
    APPLICATION_USER ||--o{ BORROW_RECORD : "initiates"
    APPLICATION_USER ||--o{ BORROW_RECORD : "approves"
    APPLICATION_USER ||--o{ BORROW_RECORD : "confirms_return"
    BOOK ||--o{ BOOK_INSTANCE : "has"
    BOOK_INSTANCE ||--o{ BORROW_RECORD : "borrowed_as"

    APPLICATION_USER {
        string Id PK
        string Email UK
        string UserName
        string FirstName
        int UserType
        DateTime CreatedAt
        DateTime UpdatedAt
        bool IsDeleted
        DateTime DeletedAt
    }

    BOOK {
        int Id PK
        string Title
        string Author
        string Genre
        string Description
        int TotalCopies
        int AvailableCopies
        DateTime CreatedAt
        DateTime UpdatedAt
        bool IsDeleted
        DateTime DeletedAt
    }

    BOOK_INSTANCE {
        int Id PK
        int BookId FK
        int Status
        DateTime CreatedAt
        DateTime UpdatedAt
        bool IsDeleted
        DateTime DeletedAt
    }

    BORROW_RECORD {
        int Id PK
        string UserId FK
        int BookInstanceId FK
        string ApprovedByUserId FK
        string ConfirmedReturnByUserId FK
        DateTime RequestedAt
        DateTime ApprovedAt
        DateTime BorrowedAt
        DateTime ReturnedAt
        int BorrowStatus
        DateTime CreatedAt
        DateTime UpdatedAt
    }
```

## Entity Definitions

### ApplicationUser

Represents users in the system with role-based access control.

| Column | Type | Constraints | Description |
|--------|------|-----------|-------------|
| Id | NVARCHAR(450) | PK | Primary key (Identity) |
| Email | NVARCHAR(256) | UNIQUE NOT NULL | User email address |
| UserName | NVARCHAR(256) | NOT NULL | Username for authentication |
| FirstName | NVARCHAR(100) | NOT NULL | User's first name |
| PasswordHash | NVARCHAR(MAX) | NOT NULL | Hashed password (via Identity) |
| UserType | INT | NOT NULL | User role (0=User, 1=Librarian, 2=Admin) |
| CreatedAt | TIMESTAMP | NOT NULL | Record creation time |
| UpdatedAt | TIMESTAMP | NOT NULL | Last update time |
| IsDeleted | BOOLEAN | NOT NULL | Soft delete flag |
| DeletedAt | TIMESTAMP | NULL | Soft delete timestamp |

**Indexes:**
- `Email` (Unique)
- `UserName` (Unique)
- `IsDeleted` (for soft delete queries)

---

### Book

Represents books in the library catalog.

| Column | Type | Constraints | Description |
|--------|------|-----------|-------------|
| Id | INT | PK, IDENTITY | Primary key, auto-increment |
| Title | NVARCHAR(255) | NOT NULL | Book title |
| Author | NVARCHAR(255) | NOT NULL | Author name |
| Genre | NVARCHAR(100) | NOT NULL | Book genre/category |
| Description | NVARCHAR(MAX) | NULL | Detailed description |
| TotalCopies | INT | NOT NULL, CHECK > 0 | Total copies in library |
| AvailableCopies | INT | NOT NULL, CHECK >= 0 | Currently available copies |
| CreatedAt | TIMESTAMP | NOT NULL | Record creation time |
| UpdatedAt | TIMESTAMP | NOT NULL | Last update time |
| IsDeleted | BOOLEAN | NOT NULL | Soft delete flag |
| DeletedAt | TIMESTAMP | NULL | Soft delete timestamp |

**Indexes:**
- `Title` (for search)
- `Author` (for search)
- `IsDeleted` (for soft delete queries)

**Constraints:**
- `TotalCopies > 0` - Must have at least one copy
- `AvailableCopies >= 0` - Cannot be negative
- `AvailableCopies <= TotalCopies` - Cannot exceed total

---

### BookInstance

Represents individual physical copies of books.

| Column | Type | Constraints | Description |
|--------|------|-----------|-------------|
| Id | INT | PK, IDENTITY | Primary key, auto-increment |
| BookId | INT | FK NOT NULL | Foreign key to Book |
| Status | INT | NOT NULL | Instance status (0=Available, 1=Borrowed, 2=Damaged, 3=Lost, 4=Under Maintenance) |
| CreatedAt | TIMESTAMP | NOT NULL | Record creation time |
| UpdatedAt | TIMESTAMP | NOT NULL | Last update time |
| IsDeleted | BOOLEAN | NOT NULL | Soft delete flag |
| DeletedAt | TIMESTAMP | NULL | Soft delete timestamp |

**Indexes:**
- `BookId` (FK)
- `Status` (for filtering by status)
- `IsDeleted` (for soft delete queries)

**Foreign Keys:**
- `BookId` → `Book.Id` (ON DELETE CASCADE)

---

### BorrowRecord

Represents borrow requests and active loans, implementing a sophisticated approval workflow.

| Column | Type | Constraints | Description |
|--------|------|-----------|-------------|
| Id | INT | PK, IDENTITY | Primary key, auto-increment |
| UserId | NVARCHAR(450) | FK NOT NULL | Foreign key to ApplicationUser (borrower) |
| BookInstanceId | INT | FK NOT NULL | Foreign key to BookInstance |
| ApprovedByUserId | NVARCHAR(450) | FK NULL | Librarian who approved the request |
| ConfirmedReturnByUserId | NVARCHAR(450) | FK NULL | Librarian who confirmed the return |
| RequestedAt | TIMESTAMP | NOT NULL | When request was created |
| ApprovedAt | TIMESTAMP | NULL | When request was approved/denied |
| BorrowedAt | TIMESTAMP | NULL | When book was actually borrowed |
| ReturnedAt | TIMESTAMP | NULL | When book was returned |
| BorrowStatus | INT | NOT NULL | Status (0=Pending, 1=Approved, 2=Active, 3=Returned, 4=Denied, 5=Overdue) |
| CreatedAt | TIMESTAMP | NOT NULL | Record creation time |
| UpdatedAt | TIMESTAMP | NOT NULL | Last update time |

**Indexes:**
- `UserId` (for user's borrow history)
- `BookInstanceId` (FK)
- `ApprovedByUserId` (FK)
- `ConfirmedReturnByUserId` (FK)
- `BorrowStatus` (for filtering by status)
- Composite: `(UserId, BorrowStatus)` (for finding active borrows)

**Foreign Keys:**
- `UserId` → `ApplicationUser.Id`
- `BookInstanceId` → `BookInstance.Id`
- `ApprovedByUserId` → `ApplicationUser.Id` (NULL allowed)
- `ConfirmedReturnByUserId` → `ApplicationUser.Id` (NULL allowed)

---

## Enum Definitions

### UserType (ApplicationUser.UserType)
- `0` = User - Regular library user
- `1` = Librarian - Staff member with approval permissions
- `2` = Admin - Administrative access

### BookInstanceStatus (BookInstance.Status)
- `0` = Available - Ready to borrow
- `1` = Borrowed - Currently borrowed
- `2` = Damaged - Damaged and unavailable
- `3` = Lost - Lost or missing
- `4` = UnderMaintenance - Being repaired

### BorrowStatus (BorrowRecord.BorrowStatus)
- `0` = Pending - Request awaiting librarian approval
- `1` = Approved - Approved by librarian, awaiting pickup
- `2` = Active - Currently borrowed by user
- `3` = Returned - Successfully returned
- `4` = Denied - Request denied by librarian
- `5` = Overdue - Active borrow exceeding return deadline

### BorrowRequestStatus (not currently used in BorrowRecord, reserved for future use)
- `0` = Pending
- `1` = Approved
- `2` = Rejected

---

## Key Design Patterns

### Soft Delete Implementation

All entities that can be deleted (`ApplicationUser`, `Book`, `BookInstance`) implement soft delete with:
- `IsDeleted` BOOLEAN flag
- `DeletedAt` TIMESTAMP for audit trail
- Global query filters automatically exclude soft-deleted records
- Admin-only access to view soft-deleted items

**Benefits:**
- Data preservation for audit compliance
- Ability to restore deleted items
- Cascading soft delete (e.g., deleting a book soft-deletes all instances)

### Timestamp Auditing

Every entity tracks:
- `CreatedAt` - When record was initially created
- `UpdatedAt` - When record was last modified
- `DeletedAt` (if applicable) - When record was soft-deleted

**Implementation:**
- Automatically set by Entity Framework interceptors
- Provides complete audit trail
- Timestamps in UTC, stored as TIMESTAMP WITH TIMEZONE

### Status Tracking

Multi-status tracking for complex workflows:

**BorrowRecord Flow:**
```
Pending → Approved → Active → Returned
                   ↘ Denied
         ↘ Overdue (while Active)
```

**BookInstance Lifecycle:**
```
Available ↔ Borrowed ↔ Available
   ↓
Damaged/Lost/UnderMaintenance
```

### Relationship Patterns

**One-to-Many:**
- Book has many BookInstances
- ApplicationUser initiates many BorrowRecords
- ApplicationUser approves many BorrowRecords (as librarian)

**Foreign Key Strategy:**
- BookInstance cascades delete with parent Book
- BorrowRecord references are soft-limited (Librarian/ApproverUser may be NULL)

---

## Data Integrity Constraints

### Check Constraints
```sql
CHECK (Book.TotalCopies > 0)
CHECK (Book.AvailableCopies >= 0)
CHECK (Book.AvailableCopies <= Book.TotalCopies)
```

### Unique Constraints
```sql
UNIQUE (ApplicationUser.Email)
UNIQUE (ApplicationUser.UserName)
```

### Foreign Key Relationships
- `BookInstance.BookId` → `Book.Id` (ON DELETE CASCADE)
- `BorrowRecord.UserId` → `ApplicationUser.Id`
- `BorrowRecord.BookInstanceId` → `BookInstance.Id`
- `BorrowRecord.ApprovedByUserId` → `ApplicationUser.Id` (NULL allowed)
- `BorrowRecord.ConfirmedReturnByUserId` → `ApplicationUser.Id` (NULL allowed)

---

## Query Performance Considerations

### Frequently Used Indexes
1. **User Authentication:** `ApplicationUser(Email)`, `ApplicationUser(UserName)`
2. **Book Search:** `Book(Title)`, `Book(Author)`, `Book(Genre)`
3. **Soft Delete Filtering:** `(IsDeleted, CreatedAt)` on all entities
4. **User Borrows:** `BorrowRecord(UserId, BorrowStatus)`
5. **Book Availability:** `BookInstance(BookId, Status)`

### Query Optimization Tips
- Always filter by `IsDeleted = false` (done automatically by EF Core)
- Use composite indexes for frequently joined queries
- Avoid N+1 queries with `.Include()` in EF Core
- Paginate large result sets

---

## Migration History

### Initial Migration (20251126171002)
- Created core entities: ApplicationUser, Book, BookInstance, BorrowRecord
- Implemented soft delete pattern
- Added audit timestamps
- Configured indexes and constraints
- Set up cascading deletes

### Follow-up Migrations
- Added BorrowStatus.Denied (enhanced workflow)
- Added explicit cascade delete marking
- Fine-tuned indexes based on query patterns

---

## Database Connection

**Provider:** PostgreSQL (via Npgsql)
**Connection String:** Configured in `appsettings.json`

**Development Environment:**
```
Server=localhost;Port=5433;Database=LibraryDb_Dev;User Id=postgres;Password=postgres;
```

**Production Environment:**
Connection configured via environment variables for security.

---

## Backup and Maintenance

### Recommended Maintenance
- Regular VACUUM to maintain index health
- Analyze query plans on large datasets
- Monitor table bloat from soft deletes
- Archive old soft-deleted records periodically

### Backup Strategy
- Daily snapshots recommended
- Point-in-time recovery capability
- Test restore procedures regularly
- Store backups in separate geographic location for production

