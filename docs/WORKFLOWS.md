# Workflows and Business Processes

This document describes the key workflows and state transitions in the Library Management System.

## 1. Book Borrowing Workflow

The borrowing process follows a multi-step approval workflow with clear status transitions.

### Sequence Diagram: Request to Return

```mermaid
sequenceDiagram
    participant User
    participant API
    participant Librarian
    participant Database

    User->>API: POST /api/borrow/request/{bookId}
    activate API
    API->>Database: Create BorrowRecord (Status: Pending)
    Database-->>API: Record created
    API-->>User: 201 Created (BorrowRecord with Pending status)
    deactivate API

    Note over Librarian: Views pending requests
    Librarian->>API: GET /api/librarian/borrow/requests?status=Pending
    activate API
    API->>Database: Query pending records
    Database-->>API: List of pending borrows
    API-->>Librarian: Pending borrow requests displayed
    deactivate API

    alt Librarian Approves
        Librarian->>API: POST /api/librarian/borrow/requests/{id}/approve
        activate API
        API->>Database: Update BorrowRecord (Status: Approved)
        API->>Database: Update BookInstance (Status: Borrowed)
        Database-->>API: Updated records
        API-->>Librarian: 200 OK - Approved
        API-->>User: Notification: Request approved
        deactivate API

        Note over User: Borrows the book
        User->>API: POST /api/borrow/confirm/{borrowId}
        activate API
        API->>Database: Update BorrowRecord (Status: Active, BorrowedAt: now)
        Database-->>API: Updated
        API-->>User: 200 OK - Book borrowed (Active status)
        deactivate API

        Note over User: Returns the book
        User->>API: POST /api/borrow/return/{borrowId}
        activate API
        API->>Database: Update BorrowRecord (Status: Returned, ReturnedAt: now)
        API->>Database: Update BookInstance (Status: Available)
        Database-->>API: Updated
        API-->>User: 200 OK - Return request submitted
        deactivate API

        Note over Librarian: Confirms return
        Librarian->>API: POST /api/librarian/borrow/{id}/confirm-return
        activate API
        API->>Database: Update BorrowRecord (Status: Returned confirmed)
        Database-->>API: Updated
        API-->>Librarian: 200 OK - Return confirmed
        deactivate API

    else Librarian Denies
        Librarian->>API: POST /api/librarian/borrow/requests/{id}/deny
        activate API
        API->>Database: Update BorrowRecord (Status: Denied)
        Database-->>API: Updated
        API-->>Librarian: 200 OK - Denied
        API-->>User: Notification: Request denied
        deactivate API
    end
```

### State Machine: BorrowRecord Status Transitions

```mermaid
stateDiagram-v2
    [*] --> Pending: User requests borrow

    Pending --> Approved: Librarian approves
    Pending --> Denied: Librarian denies

    Approved --> Active: User confirms borrow
    Approved --> Denied: Librarian cancels

    Active --> Overdue: Overdue date passes
    Active --> Returned: User returns book

    Overdue --> Returned: User returns (late)

    Returned --> [*]: Process complete
    Denied --> [*]: Request rejected

    note right of Pending
        Waiting for librarian
        approval decision
    end note

    note right of Approved
        Approved, waiting for
        user to pick up and
        confirm borrowing
    end note

    note right of Active
        Book is currently with user,
        due for return on deadline
    end note

    note right of Overdue
        Return deadline passed,
        user still has book
    end note

    note right of Returned
        Book returned by user,
        confirmed by librarian
    end note
```

---

## 2. Book Lifecycle Workflow

Books and book instances have separate lifecycle workflows.

### Book Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Active: New book added

    Active --> Archived: Marked for removal
    Archived --> Active: Restored by admin
    Archived --> Deleted: Permanently removed by admin

    note right of Active
        Book is in catalog,
        can be borrowed
    end note

    note right of Archived
        Soft-deleted book,
        hidden from search
    end note

    note right of Deleted
        Permanently deleted,
        data preserved for audit
    end note
```

### BookInstance Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Available: Instance created

    Available --> Borrowed: User borrows (via BorrowRecord)
    Borrowed --> Available: User returns

    Available --> Damaged: Marked damaged
    Available --> Lost: Marked lost
    Available --> UnderMaintenance: Sent for repair

    Damaged --> Available: Repaired
    Damaged --> Archived: Removed from catalog

    UnderMaintenance --> Available: Repair complete
    UnderMaintenance --> Damaged: Repair failed

    Lost --> Archived: Removed from catalog

    Archived --> [*]: Soft-deleted

    note right of Available
        Ready to be borrowed
    end note

    note right of Borrowed
        Currently borrowed by user
        via active BorrowRecord
    end note

    note right of Damaged
        Physical damage,
        not available
    end note

    note right of Lost
        Lost or missing,
        not available
    end note

    note right of UnderMaintenance
        Being repaired,
        temporarily unavailable
    end note
```

---

## 3. User Authentication Workflow

### Login Flow

```mermaid
sequenceDiagram
    participant User
    participant AuthAPI
    participant Database
    participant JWT

    User->>AuthAPI: POST /api/auth/login {email, password}
    activate AuthAPI
    AuthAPI->>Database: Query user by email
    Database-->>AuthAPI: User record

    alt User exists and password matches
        AuthAPI->>AuthAPI: Hash password, compare
        AuthAPI->>JWT: Generate JWT token
        JWT-->>AuthAPI: JWT (access token)
        AuthAPI-->>User: 200 OK {token, user}
        deactivate AuthAPI

        Note over User: User now authenticated
        User->>AuthAPI: GET /api/books (with JWT token)
        activate AuthAPI
        AuthAPI->>AuthAPI: Validate JWT token
        AuthAPI-->>User: 200 OK - Protected resource
        deactivate AuthAPI
    else User not found or password wrong
        AuthAPI-->>User: 401 Unauthorized
        deactivate AuthAPI
    end
```

### Registration Flow

```mermaid
sequenceDiagram
    participant User
    participant AuthAPI
    participant Database
    participant Validation

    User->>AuthAPI: POST /api/auth/register {email, password, firstName}
    activate AuthAPI

    AuthAPI->>Validation: Validate input
    activate Validation
    Validation->>Validation: Check email format
    Validation->>Validation: Check password strength
    Validation-->>AuthAPI: Validation result
    deactivate Validation

    alt Validation passed
        AuthAPI->>Database: Check email not in use
        Database-->>AuthAPI: Email available
        AuthAPI->>AuthAPI: Hash password
        AuthAPI->>Database: Create ApplicationUser
        Database-->>AuthAPI: User created
        AuthAPI-->>User: 201 Created {userId, email}
    else Validation failed
        AuthAPI-->>User: 400 Bad Request {errors}
    else Email already exists
        AuthAPI-->>User: 409 Conflict - Email in use
    end
    deactivate AuthAPI
```

---

## 4. Soft Delete Workflow

Demonstrates how soft deletes work across entities.

```mermaid
graph TB
    subgraph Admin["Admin Action"]
        A["Admin deletes Book"]
    end

    subgraph Soft["Soft Delete Processing"]
        B["Set Book.IsDeleted = true"]
        C["Set Book.DeletedAt = now()"]
        D["Mark all BookInstances as deleted"]
        E["Cancel active BorrowRecords"]
    end

    subgraph DataState["Data State Changes"]
        F["Book hidden from searches"]
        G["Instances unavailable"]
        H["Pending requests cancelled"]
        I["Active borrows forcibly returned"]
    end

    subgraph Restore["Restore Option"]
        J["Admin can restore Book"]
        K["Set IsDeleted = false"]
        L["Clear DeletedAt"]
        M["Book reappears in catalog"]
    end

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    E --> G
    E --> H
    E --> I

    I -.->|User action| J
    J --> K
    K --> L
    L --> M

    style Admin fill:#ff6b6b
    style Soft fill:#ffe066
    style DataState fill:#51cf66
    style Restore fill:#4ecdc4
```

---

## 5. Book Search and Discovery Workflow

```mermaid
graph LR
    User["User initiates search"]
    Input["Enter search query"]
    API["Search API<br/>/api/books/search"]
    Filter["Apply filters:<br/>- Title, Author<br/>- Genre<br/>- Availability"]
    Query["Database Query<br/>IsDeleted = false"]
    Results["Return matching books"]
    Details["User views details"]
    Borrow["User initiates borrow"]

    User --> Input
    Input --> API
    API --> Filter
    Filter --> Query
    Query --> Results
    Results --> Details
    Details --> Borrow

    style User fill:#e3f2fd
    style API fill:#f3e5f5
    style Results fill:#e8f5e9
    style Borrow fill:#fff3e0
```

---

## 6. Role-Based Access Control

### Authorization Decision Tree

```mermaid
graph TD
    A["Incoming Request<br/>with JWT Token"]
    B{"User<br/>Authenticated?"}
    C{"Extract User<br/>Role"}
    D{"User =<br/>User Role?"}
    E{"User =<br/>Librarian?"}
    F{"User =<br/>Admin?"}
    G["Allow Access<br/>User Endpoints"]
    H["Allow Access<br/>Librarian Endpoints"]
    I["Allow Access<br/>Admin Endpoints"]
    J["Deny Access<br/>401 Unauthorized"]
    K["Deny Access<br/>403 Forbidden"]

    A --> B
    B -->|No| J
    B -->|Yes| C
    C --> D
    D -->|Yes| G
    D -->|No| E
    E -->|Yes| H
    E -->|No| F
    F -->|Yes| I
    F -->|No| K

    style A fill:#e3f2fd
    style G fill:#e8f5e9
    style H fill:#fff3e0
    style I fill:#ffebee
    style J fill:#ffcdd2
    style K fill:#ffcdd2
```

### Permission Matrix

| Endpoint | User | Librarian | Admin |
|----------|------|-----------|-------|
| GET /api/books | ✅ | ✅ | ✅ |
| POST /api/books | ❌ | ✅ | ✅ |
| PUT /api/books/{id} | ❌ | ✅ | ✅ |
| DELETE /api/books/{id} | ❌ | ❌ | ✅ |
| POST /api/borrow/request | ✅ | ✅ | ✅ |
| GET /api/librarian/borrow/requests | ❌ | ✅ | ✅ |
| POST /api/librarian/borrow/{id}/approve | ❌ | ✅ | ✅ |
| POST /api/librarian/borrow/{id}/deny | ❌ | ✅ | ✅ |
| GET /api/admin/users | ❌ | ❌ | ✅ |
| POST /api/admin/users/create-librarian | ❌ | ❌ | ✅ |

---

## 7. Error Handling Workflow

```mermaid
sequenceDiagram
    participant Client
    participant Controller
    participant Service
    participant Database
    participant Handler

    Client->>Controller: HTTP Request
    activate Controller

    Controller->>Service: Delegate to service
    activate Service

    Service->>Database: Database operation
    activate Database

    alt Operation succeeds
        Database-->>Service: Data returned
        deactivate Database
        Service-->>Controller: Result
        deactivate Service
        Controller-->>Client: 200 OK {data}
    else Validation error
        Database-->>Service: (no call)
        deactivate Database
        Service-->>Controller: ValidationException
        deactivate Service
        Controller->>Handler: Error handling
        Handler-->>Client: 400 Bad Request {errors}
    else Not found
        Database-->>Service: null/empty
        deactivate Database
        Service-->>Controller: NotFoundException
        deactivate Service
        Controller->>Handler: Error handling
        Handler-->>Client: 404 Not Found
    else Authorization failed
        Controller->>Handler: Unauthorized
        Handler-->>Client: 403 Forbidden
    else Unhandled exception
        Service-->>Controller: Exception
        deactivate Service
        Controller->>Handler: Catch all
        Handler-->>Client: 500 Internal Server Error
    end

    deactivate Controller
```

---

## 8. Overdue Detection Workflow

Background process for detecting overdue books (ready for implementation).

```mermaid
graph TB
    Start["Daily scheduled task"]
    Query["Query active BorrowRecords<br/>WHERE ReturnDeadline < now()"]
    Results["Overdue records found"]
    Update["Update BorrowStatus<br/>to Overdue"]
    Notify["Send notification<br/>to user and librarian"]
    Complete["Task complete<br/>Next run: +24h"]

    Start --> Query
    Query --> Results
    Results --> Update
    Update --> Notify
    Notify --> Complete

    style Start fill:#e3f2fd
    style Results fill:#fff3e0
    style Notify fill:#ffcdd2
    style Complete fill:#e8f5e9
```

---

## Summary

The Library Management System implements sophisticated multi-step workflows for:

1. **Borrowing** - Request → Approve → Borrow → Return → Confirm
2. **Books** - Create → Active → Archive → Restore/Delete
3. **Instances** - Create → Available/Borrowed/Damaged/Lost → Archive
4. **Authentication** - Register → Login → Authenticated access
5. **Authorization** - Role-based access control (User/Librarian/Admin)
6. **Soft Deletes** - Mark deleted → Hide from UI → Restore option → Audit trail
7. **Error Handling** - Validation → Exceptions → Consistent error responses
8. **Overdue Tracking** - Detect late returns → Update status → Notify users

All workflows support error recovery, data consistency, and audit trails for compliance and system reliability.

