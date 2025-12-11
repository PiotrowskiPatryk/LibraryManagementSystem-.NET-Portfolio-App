# System Architecture

Comprehensive overview of the Library Management System's architecture, design patterns, technology choices, and implementation strategies.

## Table of Contents

1. [System Overview](#system-overview)
2. [Technology Stack](#technology-stack)
3. [Project Structure](#project-structure)
4. [Layered Architecture](#layered-architecture)
5. [Design Patterns](#design-patterns)
6. [Authentication & Authorization](#authentication--authorization)
7. [Data Management](#data-management)
8. [Business Logic](#business-logic)
9. [Testing Strategy](#testing-strategy)
10. [Error Handling](#error-handling)
11. [Performance Considerations](#performance-considerations)
12. [Security Implementation](#security-implementation)

---

## System Overview

The Library Management System is a comprehensive web API built with ASP.NET Core 9.0, designed to manage book borrowing, inventory, and user roles. The system supports three user roles (User, Librarian, Admin) with progressive permission levels and implements sophisticated multi-step approval workflows for book borrowing.

### High-Level Architecture

```mermaid
graph TB
    Client["Client Applications"]
    LoadBalancer["Load Balancer / HTTPS"]

    subgraph API["ASP.NET Core Web API"]
        Controllers["Controllers Layer<br/>(6 Controllers)"]
        Services["Services Layer<br/>(Business Logic)"]
        Repositories["Data Access Layer<br/>(Entity Framework Core)"]
    end

    subgraph Auth["Authentication & Authorization"]
        JWT["JWT Token Validation"]
        Claims["Claims-based Security"]
        Policies["Authorization Policies"]
    end

    subgraph Data["Data Management"]
        EF["Entity Framework Core 9.0"]
        Migrations["Database Migrations"]
    end

    DB["PostgreSQL Database"]
    Cache["Cache Layer (Future)"]

    Client -->|HTTPS| LoadBalancer
    LoadBalancer --> Controllers
    Controllers --> Auth
    Controllers --> Services
    Services --> Repositories
    Repositories --> EF
    Auth --> Policies
    EF --> DB
    Services -.->|Optional| Cache
```

### Key Characteristics

- **RESTful API**: JSON-based, standard HTTP methods (GET, POST, PUT, DELETE)
- **Stateless Authentication**: JWT bearer tokens, no session state
- **Role-Based Access Control**: Three tiers of permissions (User, Librarian, Admin)
- **Database-Driven**: PostgreSQL with Entity Framework Core ORM
- **Async/Await**: All I/O operations are asynchronous
- **Soft Deletes**: Data preservation with logical deletion flags
- **Audit Trail**: Timestamps on all entities (CreatedAt, UpdatedAt, DeletedAt)

---

## Technology Stack

### Backend Framework
- **ASP.NET Core 9.0**: Modern, cross-platform web framework
  - Justification: Latest stable version with performance improvements, native JSON serialization, built-in dependency injection
  - Nullable reference types enabled for type safety
  - Implicit usings for cleaner syntax

### Database
- **PostgreSQL 15+**: Robust relational database
  - Justification: Excellent JSON support, strong ACID compliance, superior to SQL Server for this project scale
- **Entity Framework Core 9.0**: ORM for data access
  - Justification: Type-safe queries, automatic migrations, built-in async support
- **Npgsql 9.0.2**: PostgreSQL driver for .NET
  - Justification: Official, well-maintained driver with excellent performance

### Authentication & Security
- **ASP.NET Core Identity**: User management and authentication
  - Password hashing with PBKDF2
  - Account lockout protection (5 failed attempts = 15 min lockout)
  - Email uniqueness enforcement
- **JWT (JSON Web Tokens)**: Stateless authentication
  - Token expiration: 24 hours (configurable)
  - Signed with HS256 (symmetric key)
  - Claims-based: UserId, UserName, Email, UserType

### API Documentation
- **Swashbuckle.AspNetCore 6.6.1**: Swagger/OpenAPI integration
  - Interactive API documentation at `/swagger` endpoint
  - JWT authentication scheme configured
  - XML comments from source code included
- **OpenAPI 3.0**: Standard API specification format

### Testing
- **xUnit**: Testing framework
  - Justification: Modern, extensible, aligned with .NET 9.0 standards
- **Moq**: Mocking framework
  - Justification: Lightweight, fluent API, excellent for unit testing services
- **WebApplicationFactory**: Integration testing infrastructure
  - Built into ASP.NET Core, perfect for E2E testing APIs
  - Test database isolation
  - 256 tests currently passing

### Additional Libraries
- **System.Text.Json**: JSON serialization (built-in, no external dependency)
- **Microsoft.AspNetCore.Authorization**: Policy-based authorization
- **Microsoft.Extensions.Logging**: Structured logging

### Development Tools
- **Docker**: Container orchestration (Linux-based)
  - Multi-stage build for optimized image size
  - PostgreSQL service container for development
- **Docker Compose**: Service orchestration (PostgreSQL + API)

---

## Project Structure

```
Library/
├── Library/                              # Main API project
│   ├── Controllers/                     # 6 API controllers
│   │   ├── AuthController.cs           # Authentication (4 endpoints)
│   │   ├── BooksController.cs          # Book management (15 endpoints)
│   │   ├── BorrowController.cs         # User borrowing (8 endpoints)
│   │   ├── LibrarianBorrowController.cs # Librarian approval (5 endpoints)
│   │   ├── AdminController.cs          # Admin operations (6 endpoints)
│   │   └── UserController.cs           # User management (5 endpoints)
│   │
│   ├── Services/                        # Business logic layer
│   │   ├── IBookService & BookService
│   │   ├── IBorrowService & BorrowService
│   │   ├── ITokenService & TokenService
│   │   └── IUserManagementService & UserManagementService
│   │
│   ├── Data/                            # Data access layer
│   │   ├── ApplicationDbContext.cs      # EF Core context
│   │   ├── DbInitializer.cs            # Database seeding
│   │   └── Migrations/                 # Database schema migrations
│   │
│   ├── Models/                          # Domain entities
│   │   ├── Entities/
│   │   │   ├── ApplicationUser.cs      # User entity (Identity)
│   │   │   ├── Book.cs                 # Book entity
│   │   │   ├── BookInstance.cs         # Physical book copy
│   │   │   └── BorrowRecord.cs         # Borrow transaction
│   │   ├── Enums/
│   │   │   ├── UserType.cs             # 0=User, 1=Librarian, 2=Admin
│   │   │   ├── BookInstanceStatus.cs   # Instance status enum
│   │   │   └── BorrowStatus.cs         # Request status enum
│   │   ├── Configuration/
│   │   │   └── JwtSettings.cs          # JWT configuration
│   │   └── Interfaces/
│   │       └── IAuditableEntity.cs     # Auditing interface
│   │
│   ├── DTOs/                            # Data transfer objects
│   │   ├── Auth DTOs (Register, Login, Token responses)
│   │   ├── Book DTOs (Create, Update, Read)
│   │   ├── Borrow DTOs (Request, Response, Status)
│   │   └── User DTOs (Admin management)
│   │
│   ├── Extensions/                      # Extension methods
│   │   ├── ServiceCollectionExtensions.cs
│   │   ├── ApplicationBuilderExtensions.cs
│   │   ├── ClaimsPrincipalExtensions.cs
│   │   └── BorrowRecordExtensions.cs
│   │
│   ├── Authorization/                   # Authorization policies
│   │   ├── AuthorizationPolicies.cs    # Policy definitions
│   │   └── UserTypeAuthorizationHandler.cs
│   │
│   ├── Factories/                       # Factory patterns
│   │   └── BookFactory.cs              # DTO creation from entities
│   │
│   ├── Exceptions/                      # Custom exceptions
│   │   ├── ResourceNotFoundException.cs
│   │   └── ValidationException.cs
│   │
│   ├── Interfaces/                      # Service interfaces
│   │   └── (Detailed below)
│   │
│   ├── Program.cs                       # Application entry point
│   ├── appsettings.json                # Configuration
│   ├── appsettings.Development.json    # Dev configuration
│   ├── Dockerfile                      # Container configuration
│   └── Library.csproj                  # Project configuration
│
├── Library.Tests/                       # Test projects
│   ├── Unit/                           # Unit tests (~100 tests)
│   │   ├── Services/
│   │   ├── Controllers/
│   │   └── Validators/
│   ├── Integration/                    # Integration tests (~150 tests)
│   │   ├── Api/
│   │   ├── Data/
│   │   └── Auth/
│   └── E2E/                            # End-to-end tests (~6 tests)
│
├── docs/                               # Documentation
│   ├── DATABASE_SCHEMA.md              # Database schema & ERD
│   ├── WORKFLOWS.md                    # Workflow diagrams
│   ├── API_REFERENCE.md                # Complete API docs
│   ├── ARCHITECTURE.md                 # This file
│   └── POSTMAN_GUIDE.md                # Postman testing guide
│
└── docker-compose.yml                  # Docker orchestration
```

---

## Layered Architecture

The system follows a classic 3-layer architectural pattern for clean separation of concerns:

### 1. **Presentation Layer (Controllers)**

Controllers handle HTTP request/response processing and validation.

- **Responsibility**: Route requests, validate input, return responses
- **Technologies**: ASP.NET Core MVC, [ApiController], routing
- **Example**: `BooksController.GetAllBooks()` → calls `BookService.GetAllBooksAsync()`

```csharp
[ApiController]
[Route("api/[controller]")]
public sealed class BooksController
{
    public async Task<ActionResult<IEnumerable<BookDto>>> GetAllBooks(CancellationToken cancellationToken)
    {
        var books = await bookService.GetAllBooksAsync(cancellationToken);
        return Ok(books);
    }
}
```

### 2. **Business Logic Layer (Services)**

Services contain core business logic, validation, and orchestration.

- **Responsibility**: Enforce business rules, coordinate data access, manage transactions
- **Technologies**: SOLID principles, interfaces for abstraction, dependency injection
- **Example**: `BookService.CreateBookAsync()` validates data, creates book and instances

```csharp
public interface IBookService
{
    Task<BookDto> CreateBookAsync(CreateBookDto createBookDto, CancellationToken cancellationToken);
    Task<BookDto?> GetBookByIdAsync(int id, CancellationToken cancellationToken);
    Task<IEnumerable<BookDto>> SearchBooksAsync(string? name, string? genre, bool? availableOnly, CancellationToken cancellationToken);
}
```

### 3. **Data Access Layer (Entity Framework Core)**

Entity Framework Core handles all database operations with automatic migrations.

- **Responsibility**: Data persistence, query execution, relationship management
- **Technologies**: EF Core 9.0, LINQ to Entities, async queries
- **Example**: `DbContext.Books.Where(b => !b.IsDeleted).ToListAsync()`

```csharp
public sealed class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<Book> Books { get; set; }
    public DbSet<BookInstance> BookInstances { get; set; }
    public DbSet<BorrowRecord> BorrowRecords { get; set; }
}
```

### Data Flow Example

```
Client Request (JSON)
    ↓
Controller (validate input, deserialize JSON)
    ↓
Service (business logic, authorization checks)
    ↓
Entity Framework (generate SQL, execute query)
    ↓
PostgreSQL Database
    ↓
Entity objects
    ↓
Factory (convert entities to DTOs)
    ↓
Controller (serialize DTOs to JSON)
    ↓
HTTP Response (200 OK with JSON body)
```

---

## Design Patterns

### 1. **Service Layer Pattern**

Business logic is isolated in service classes, not scattered in controllers.

```csharp
// ❌ Anti-pattern (logic in controller)
[HttpPost]
public async Task<ActionResult> CreateBook(CreateBookDto dto)
{
    var book = new Book { Title = dto.Title, ... };
    await _dbContext.Books.AddAsync(book);
    // ... more complex logic
    await _dbContext.SaveChangesAsync();
    return Ok(book);
}

// ✅ Correct pattern (logic in service)
public interface IBookService
{
    Task<BookDto> CreateBookAsync(CreateBookDto createBookDto, CancellationToken cancellationToken);
}

[HttpPost]
public async Task<ActionResult> CreateBook(CreateBookDto dto)
{
    var result = await _bookService.CreateBookAsync(dto, cancellationToken);
    return CreatedAtAction(nameof(GetBookById), new { id = result.Id }, result);
}
```

### 2. **Repository Pattern (via DbContext)**

Entity Framework Core DbContext acts as a repository, abstracting data access.

```csharp
// Service uses DbContext to query data
public async Task<BookDto?> GetBookByIdAsync(int id, CancellationToken cancellationToken)
{
    var book = await _context.Books
        .AsNoTracking()
        .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted, cancellationToken);

    return book != null ? _factory.CreateBookDto(book) : null;
}
```

### 3. **Data Transfer Object (DTO) Pattern**

DTOs decouple API contracts from database entities.

```csharp
// Entity (database model)
public sealed class Book : IAuditableEntity, ISoftDeletable
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Author { get; set; } = null!;
    public bool IsDeleted { get; set; }
}

// DTO (API response)
public class BookDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Author { get; set; } = null!;
}

// Usage in controller
var bookDto = await _bookService.GetBookByIdAsync(id, cancellationToken);
return Ok(bookDto); // Never expose entity directly
```

### 4. **Factory Pattern**

Factory classes create DTOs from entities consistently.

```csharp
public static class BookFactory
{
    public static BookDto CreateBookDto(Book book)
    {
        return new BookDto
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Genre = book.Genre,
            Description = book.Description,
            TotalCopies = book.TotalCopies,
            AvailableCopies = book.AvailableCopies,
            CreatedAt = book.CreatedAt,
            UpdatedAt = book.UpdatedAt
        };
    }

    public static IEnumerable<BookDto> CreateBookDtos(IEnumerable<Book> books)
    {
        return books.Select(CreateBookDto);
    }
}
```

### 5. **Extension Method Pattern**

Common operations are encapsulated in extension methods for reusability.

```csharp
// Extension for getting user ID from JWT claims
public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new InvalidOperationException("User ID claim not found");
    }
}

// Usage in controller
var userId = this.GetUserId(); // Clean, reusable
```

### 6. **Policy-Based Authorization Pattern**

Authorization is expressed as policies, not scattered in individual checks.

```csharp
// Define policies in DI setup
public static class AuthorizationPolicies
{
    public const string RequireUser = nameof(RequireUser);
    public const string RequireLibrarian = nameof(RequireLibrarian);
    public const string RequireAdmin = nameof(RequireAdmin);
}

// Use policies in controllers
[Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
public async Task<ActionResult<BookDto>> CreateBook([FromBody] CreateBookDto dto)
{
    // Only Librarian or Admin can reach this
}
```

---

## Authentication & Authorization

### Authentication: JWT Bearer Tokens

1. **Registration/Login**: User provides credentials
2. **Token Generation**: Valid credentials generate 24-hour JWT token
3. **Token Storage**: Client stores token (browser localStorage, secure cookie, etc.)
4. **Token Usage**: Client includes token in Authorization header: `Bearer <token>`
5. **Token Validation**: Every request validates signature and expiration

### JWT Token Structure

```
Header.Payload.Signature

Header:
{
  "alg": "HS256",
  "typ": "JWT"
}

Payload:
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "email": "john@example.com",
  "nameid": "john@example.com",
  "unique_name": "johndoe",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "User",
  "iat": 1702395600,
  "exp": 1702482000,
  "iss": "LibraryApi",
  "aud": "LibraryApp"
}

Signature: HMACSHA256(Header.Payload, secret_key)
```

### Authorization: Role-Based Access Control (RBAC)

Three roles with progressive permissions:

```mermaid
graph TD
    A["User (0)"] -->|Can Request| B["Borrow Books"]
    A --> C["Search Books"]
    A --> D["View Own History"]

    E["Librarian (1)"] -->|Can Do| F["All User Actions"]
    E --> G["Approve/Deny Requests"]
    E --> H["Create/Edit Books"]
    E --> I["Manage Instances"]

    J["Admin (2)"] -->|Can Do| K["All Librarian Actions"]
    J --> L["Create Librarians"]
    J --> M["Delete Users"]
    J --> N["View Soft Deleted Items"]
```

### Permission Matrix

| Feature | User | Librarian | Admin |
|---------|------|-----------|-------|
| Browse Books | ✅ | ✅ | ✅ |
| Request Borrow | ✅ | ✅ | ✅ |
| Create Book | ❌ | ✅ | ✅ |
| Update Book | ❌ | ✅ | ✅ |
| Delete Book | ❌ | ❌ | ✅ |
| Approve Requests | ❌ | ✅ | ✅ |
| Manage Librarians | ❌ | ❌ | ✅ |
| Delete Users | ❌ | ❌ | ✅ |

---

## Data Management

### Entity Framework Core Configuration

Global query filters automatically exclude soft-deleted records:

```csharp
// In ApplicationDbContext.OnModelCreating()
modelBuilder.Entity<Book>()
    .HasQueryFilter(b => !b.IsDeleted);

modelBuilder.Entity<BookInstance>()
    .HasQueryFilter(bi => !bi.IsDeleted);

modelBuilder.Entity<BorrowRecord>()
    .HasQueryFilter(br => !br.IsDeleted); // No filter, keep all records

modelBuilder.Entity<ApplicationUser>()
    .HasQueryFilter(u => !u.IsDeleted);
```

### Soft Delete Implementation

All user-facing entities (User, Book, BookInstance) implement soft delete:

```csharp
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}

public interface IAuditableEntity
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

public sealed class Book : IAuditableEntity, ISoftDeletable
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Author { get; set; } = null!;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### Database Migrations

Entity Framework Core automatically manages schema changes:

```bash
# Create migration after model changes
dotnet ef migrations add "Description of changes" --project Library

# Apply migrations to database
dotnet ef database update --project Library

# View migration history
dotnet ef migrations list --project Library
```

### Relationships and Cascade Rules

```
Book (1) ←→ (*) BookInstance
├─ Relationship: One-to-many
├─ Cascade Delete: ON DELETE CASCADE
└─ When book deleted: All instances soft-deleted

BookInstance (1) ←→ (*) BorrowRecord
├─ Relationship: One-to-many
├─ Cascade Delete: ON DELETE RESTRICT (no cascade)
└─ When instance deleted: Active borrows must be resolved

ApplicationUser (1) ←→ (*) BorrowRecord
├─ Relationship: One-to-many (as borrower)
├─ Additional: One-to-many (as approver), One-to-many (as return confirmer)
└─ Cascade Delete: ON DELETE RESTRICT
```

---

## Business Logic

### Borrowing Workflow State Machine

```mermaid
stateDiagram-v2
    [*] --> Pending: User requests

    Pending --> Approved: Librarian approves
    Pending --> Denied: Librarian denies
    Pending --> [*]: Request cancelled

    Approved --> Active: User picks up book
    Approved --> Denied: Librarian cancels

    Active --> Returned: User returns book
    Active --> Overdue: Deadline passes

    Overdue --> Returned: User returns (late)

    Returned --> [*]: Process complete
    Denied --> [*]: Request rejected
```

### Book Instance Lifecycle

```
Available → Borrowed (via BorrowRecord)
Available → Damaged (manual update)
Available → Lost (manual update)
Available → UnderMaintenance (manual update)

Damaged → Available (after repair)
Damaged → Archived (beyond repair)

UnderMaintenance → Available (repair complete)
UnderMaintenance → Damaged (repair failed)

Lost → Archived (written off)

All → Archived (soft delete)
```

### Soft Delete Cascade

When a book is deleted, the system:

1. Sets `Book.IsDeleted = true`
2. Sets `Book.DeletedAt = DateTime.UtcNow`
3. Soft-deletes all `BookInstance` records for that book
4. Cancels all `Pending` and `Approved` borrow requests
5. Forcibly returns all `Active` borrows
6. Preserves all historical `Returned` and `Denied` records

---

## Testing Strategy

- E2E Tests
- Integration Tests
- Unit Tests

### Unit Testing Example

```csharp
[Fact]
public async Task CreateBook_WithValidData_CreatesBookAndInstances()
{
    // Arrange
    var bookService = new BookService(_mockDbContext.Object);
    var createDto = new CreateBookDto
    {
        Title = "Test Book",
        Author = "Test Author",
        TotalCopies = 3
    };

    // Act
    var result = await bookService.CreateBookAsync(createDto, CancellationToken.None);

    // Assert
    Assert.NotNull(result);
    Assert.Equal("Test Book", result.Title);
    Assert.Equal(3, result.TotalCopies);
}
```

### Integration Testing Example

```csharp
[Fact]
public async Task GetBooks_ReturnsAllBooks()
{
    // Arrange - Use real database via WebApplicationFactory
    using var app = new LibraryWebApplicationFactory();
    var client = app.CreateClient();

    // Act
    var response = await client.GetAsync("/api/books");

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    var content = await response.Content.ReadAsStringAsync();
    var books = JsonSerializer.Deserialize<List<BookDto>>(content);
    Assert.NotEmpty(books);
}
```

---

## Error Handling

### Global Exception Handling

A middleware catches unhandled exceptions and returns consistent error responses:

```csharp
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            ResourceNotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };

        var response = new { message = exception?.Message };
        await context.Response.WriteAsJsonAsync(response);
    });
});
```

### Custom Exceptions

```csharp
public class ResourceNotFoundException : Exception
{
    public ResourceNotFoundException(string message) : base(message) { }
}

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}

// Usage
if (book == null)
    throw new ResourceNotFoundException("Book not found");
```

---

## Performance Considerations

### Database Optimization

1. **Query Filtering**: All queries exclude soft-deleted records via global filters
2. **Async/Await**: All I/O operations are async to avoid thread starvation
3. **AsNoTracking()**: Read-only queries use AsNoTracking for memory efficiency
4. **Eager Loading**: Use `.Include()` to prevent N+1 queries
5. **Pagination**: (Ready for implementation) Large datasets should be paginated

### Indexing Strategy

```sql
-- User authentication
CREATE UNIQUE INDEX idx_user_email ON "AspNetUsers"("Email");
CREATE UNIQUE INDEX idx_user_username ON "AspNetUsers"("UserName");

-- Book searches
CREATE INDEX idx_book_title ON "Books"("Title");
CREATE INDEX idx_book_author ON "Books"("Author");
CREATE INDEX idx_book_genre ON "Books"("Genre");

-- Soft delete filtering
CREATE INDEX idx_book_deleted ON "Books"("IsDeleted", "CreatedAt");

-- Borrow queries
CREATE INDEX idx_borrow_user ON "BorrowRecords"("UserId", "BorrowStatus");
CREATE INDEX idx_borrow_instance ON "BorrowRecords"("BookInstanceId");
CREATE INDEX idx_borrow_status ON "BorrowRecords"("BorrowStatus");

-- Instance queries
CREATE INDEX idx_instance_book ON "BookInstances"("BookId", "Status");
CREATE INDEX idx_instance_deleted ON "BookInstances"("IsDeleted");
```

---

## Security Implementation

### Password Security

```csharp
// Password requirements enforced via Identity options
options.Password.RequireDigit = true;                    // At least one digit
options.Password.RequireLowercase = true;                // At least one lowercase
options.Password.RequireUppercase = true;                // At least one uppercase
options.Password.RequireNonAlphanumeric = false;          // Special chars optional
options.Password.RequiredLength = 8;                     // Minimum 8 characters

// Passwords hashed using PBKDF2 (ASP.NET Core Identity default)
// Never stored in plain text
```

### Account Lockout

```csharp
options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);  // 15 min lockout
options.Lockout.MaxFailedAccessAttempts = 5;                        // After 5 failures
options.Lockout.AllowedForNewUsers = true;                          // Applies to new accounts
```

### Token Security

```csharp
// JWT validation parameters
var parameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidateAudience = true,
    ValidateLifetime = true,
    ValidateIssuerSigningKey = true,
    ValidIssuer = "LibraryApi",
    ValidAudience = "LibraryApp",
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
    ClockSkew = TimeSpan.Zero  // No tolerance for clock skew
};
```

### HTTPS Enforcement

```csharp
app.UseHttpsRedirection();  // Automatically redirect HTTP → HTTPS
```

### Input Validation

```csharp
// Data annotations in DTOs
public class CreateBookDto
{
    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string Title { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = null!;
}

// Validated in controllers
if (!ModelState.IsValid)
    return BadRequest(ModelState);
```

---

## Deployment Architecture

### Docker Container Structure

```
Dockerfile (Multi-stage build)
├── Stage 1: Build
│   └── Compile C# code to IL
├── Stage 2: Publish
│   └── Generate optimized release binaries
└── Stage 3: Runtime
    └── Run API in lightweight ASP.NET Core runtime

Result: Docker image (~200MB)
```

### Docker Compose Stack

```yaml
Services:
  api:
    - ASP.NET Core 9.0 Web API
    - Ports: 8080 (HTTP), 8081 (HTTPS)
    - Environment: Development/Production

  postgres:
    - PostgreSQL 15+
    - Volume: Persistent data storage
    - Health check: Available before API starts
```

---

## Future Enhancements

### Ready for Implementation
1. **Caching Layer**: Redis for frequently accessed data (books, user profiles)
2. **Background Jobs**: Hangfire for scheduled tasks (overdue notifications, cleanup)
3. **Pagination**: Implement cursor-based pagination for large result sets
4. **API Versioning**: Support multiple API versions (v1, v2) with deprecation paths
5. **Rate Limiting**: Throttle requests per user/IP to prevent abuse
6. **GraphQL**: Alternative query language alongside REST

### Architectural Improvements
1. **Event Sourcing**: Capture all state changes as events for audit trail
2. **CQRS**: Separate read and write models for better scalability
3. **Microservices**: Split into independent services (Books, Borrowing, Users)
4. **API Gateway**: Centralized authentication, rate limiting, routing

---

## Summary

The Library Management System demonstrates modern ASP.NET Core architecture with:

✅ **Clean Architecture**: Separation of concerns via layered design

✅ **SOLID Principles**: Single responsibility, dependency injection, interface segregation

✅ **Security**: JWT authentication, role-based authorization, password hashing

✅ **Data Integrity**: Soft deletes, audit trails, cascading operations

✅ **Testing**: 256 comprehensive tests covering unit, integration, E2E

✅ **Performance**: Async/await, query optimization, proper indexing

✅ **Maintainability**: Clear folder structure, consistent patterns, well-documented

✅ **Scalability**: Ready for caching, background jobs, and growth

The architecture provides a solid foundation for a production-grade library management system while remaining easy to understand, maintain, and extend.
