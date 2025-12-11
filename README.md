# 📚 Library Management System

A comprehensive library management system built with ASP.NET Core 9.0 and PostgreSQL. Supports three user roles (User, Librarian, Admin) with book borrowing, user management, and administrative capabilities.

## 📊 Project Status

![Tests](https://img.shields.io/badge/tests-260%20passing-brightgreen)
![Coverage](https://img.shields.io/badge/coverage-91.5%25-brightgreen)
![Build](https://img.shields.io/badge/build-passing-brightgreen)
![API Docs](https://img.shields.io/badge/API%20Docs-Swagger-green)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15+-336791)
![License](https://img.shields.io/badge/license-Educational-blue)

## ✨ Key Features

### For Users
- 📖 **Browse Library**: Search and discover books by title, author, or genre
- 🙏 **Request Books**: Request to borrow available books with librarian approval
- 📚 **Track Borrowing**: View your active borrows, requests, and complete history
- 🔄 **Return Books**: Return books with librarian confirmation

### For Librarians
- ✅ **Manage Requests**: Approve or deny borrow requests with custom due dates
- 📋 **Track Circulation**: View all lent books, pending requests, and overdue items
- 📙 **Manage Inventory**: Add books, create instances, update status (damaged, lost, maintenance)
- 🗑️ **Soft Delete**: Remove books with restore option and audit trail

### For Administrators
- 👥 **User Management**: Create, update, delete users and manage roles
- 🎯 **Role Assignment**: Promote users to Librarian or Admin
- 📊 **System Oversight**: View all users, deleted items, and system-wide statistics
- 🔐 **Security**: Manage authentication, permissions, and access control

---

## 🛠️ Tech Stack

- **Backend**: ASP.NET Core 9.0 Web API
- **Database**: PostgreSQL 15+
- **ORM**: Entity Framework Core 9.0
- **Authentication**: ASP.NET Core Identity + JWT Bearer
- **API Documentation**: Swagger/OpenAPI with Swashbuckle
- **Testing**: xUnit, Moq, FluentAssertions, Testcontainers
- **Containerization**: Docker & Docker Compose

## 📋 Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [Git](https://git-scm.com/downloads)

## 🚀 Quick Start

### 1. Clone and Start Database

```bash
git clone <repository-url>
cd Library

# Start PostgreSQL with Docker
docker compose up postgres -d
```

**Database Connection (for pgAdmin or other tools):**
- Host: `localhost`
- Port: `5433` (Note: 5433, not 5432 to avoid conflicts with local PostgreSQL)
- Database: `LibraryDb_Dev`
- Username: `admin`
- Password: `password`

### 2. Run the Application

**Option A: Run with .NET CLI**
```bash
# Build
dotnet build Library.sln

# Run (HTTP)
dotnet run --project Library/Library.csproj --launch-profile http
```

Application URLs:
- HTTP: http://localhost:5065
- HTTPS: https://localhost:7138

**Option B: Run Full Stack with Docker**
```bash
# Build and run everything
docker compose up --build

# Application will be available at http://localhost:8080
```

### 3. Database Migrations

**Migrations are applied automatically on startup.** No manual steps needed.

If you need to create new migrations:
```bash
cd Library
dotnet ef migrations add MigrationName
```

## 📖 Documentation

Complete documentation is available in the `docs/` folder:

### API Documentation
- **[API Reference](docs/API_REFERENCE.md)** - Complete documentation of all 43 API endpoints with request/response examples
- **[Swagger UI](#swagger-ui)** - Interactive API explorer (available at `/swagger` when running)

### Architecture & Design
- **[System Architecture](docs/ARCHITECTURE.md)** - Design patterns, technology stack, layered architecture, and security implementation
- **[Database Schema](docs/DATABASE_SCHEMA.md)** - Entity relationship diagram, database design, and indexes

### Workflows & Processes
- **[Workflows & Business Processes](docs/WORKFLOWS.md)** - Visual diagrams of all major workflows including borrowing, authentication, and soft deletes

### Additional Documentation
- **[POSTMAN_GUIDE.md](postman/POSTMAN_GUIDE.md)** - Postman API testing guide

---

## 🌐 Swagger UI

Interactive API documentation is available when running the application:

```
https://localhost:7138/swagger
```

### How to Test in Swagger
1. Click **"Authorize"** button (top right)
2. Use `/api/auth/register` to create a test account
3. Use `/api/auth/login` to get a JWT token
4. Paste token in format: `Bearer <your_token_here>`
5. Click **"Authorize"** - all endpoints now include your token

---

## 🧪 Testing

### Run Tests

```bash
# Run all tests
dotnet test Library.sln

# Run specific test categories
dotnet test --filter "FullyQualifiedName~Library.Tests.Unit"
dotnet test --filter "FullyQualifiedName~Library.Tests.Integration"
dotnet test --filter "FullyQualifiedName~Library.Tests.E2E"

# Run with verbose output
dotnet test Library.sln -v n
```

### API Testing with Postman

Import the Postman collection to test all API endpoints:

1. **Import** `postman/Library.postman_collection.json` into Postman
2. **Import environment**: `postman/Library.postman_environment.json` (local) or `postman/Library-Docker.postman_environment.json` (Docker)
3. **Start testing** - JWT tokens are saved automatically on login/register

See **[postman/POSTMAN_GUIDE.md](postman/POSTMAN_GUIDE.md)** for detailed usage instructions.

## 🔧 Important Configuration Notes

- **PostgreSQL Port**: The Docker container uses port **5433** (not the default 5432) to avoid conflicts with local PostgreSQL installations
- **Auto-Migrations**: Database migrations are applied automatically when the application starts
- **Authentication**: SCRAM-SHA-256 password encryption is used for database connections
- **Testing**: Tests use in-memory database for unit tests and Testcontainers for integration tests

## 📚 Documentation

- **[IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md)** - Detailed task breakdown and roadmap
- **[FOUND_ISSUES_RESPONSE.md](FOUND_ISSUES_RESPONSE.md)** - Comprehensive Q&A about the codebase
- **[postman/POSTMAN_GUIDE.md](postman/POSTMAN_GUIDE.md)** - Postman API testing guide

## 🏗️ Architecture Overview

The Library Management System implements a **Layered Architecture** following SOLID, DRY, and KISS principles:

```mermaid
graph TB
    Client["🌐 Client<br/>(Web/Mobile)"]
    API["📡 API Layer<br/>(Controllers)"]
    Services["⚙️ Business Logic<br/>(Services)"]
    Data["💾 Data Access<br/>(EF Core)"]
    DB["🗄️ PostgreSQL<br/>(Database)"]

    Auth["🔐 Authentication<br/>(JWT)"]

    Client -->|HTTPS| API
    API -->|Business Logic| Services
    API -->|Auth Check| Auth
    Services -->|Query/Update| Data
    Data -->|SQL| DB

    style Client fill:#e3f2fd
    style API fill:#f3e5f5
    style Services fill:#fff3e0
    style Data fill:#e8f5e9
    style DB fill:#fce4ec
    style Auth fill:#fff9c4
```

### Architectural Principles

- **Separation of Concerns**: Controllers → Services → Data Access
- **Dependency Injection**: Loose coupling via interfaces
- **DTO Pattern**: API contracts separate from database models
- **Async/Await**: Non-blocking I/O for better scalability
- **Soft Deletes**: Data preservation with logical deletion
- **Audit Trail**: Automatic timestamp tracking (CreatedAt, UpdatedAt, DeletedAt)

For detailed architecture information, see [System Architecture](docs/ARCHITECTURE.md).

### Folder Structure

```
Library/
├── Controllers/          # 6 API controllers (43 endpoints)
├── Services/            # Business logic layer
├── Data/                # Entity Framework Core context
├── Models/              # Entities, enums, DTOs
├── Authorization/       # Role-based access control
├── Extensions/          # Reusable extension methods
└── Factories/           # DTO creation factories
```


---

**Built with ❤️ using ASP.NET Core 9.0**
