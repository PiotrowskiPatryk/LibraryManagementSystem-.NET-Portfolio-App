# Postman API Testing Guide

This guide explains how to use the Postman collection to test the Library Management System API locally.

## 📦 Files Included

- **Library.postman_collection.json** - Complete API collection with all endpoints
- **Library.postman_environment.json** - Environment for local development (localhost:5065)
- **Library-Docker.postman_environment.json** - Environment for Docker deployment (localhost:8080)

## 🚀 Getting Started

### 1. Import Collection into Postman

1. Open Postman
2. Click **Import** button (top left)
3. Select **Library.postman_collection.json**
4. Click **Import**

### 2. Import Environment

1. Click the environment dropdown (top right, next to the eye icon)
2. Select **Import**
3. Import either:
   - **Library.postman_environment.json** (for `dotnet run` - port 5065)
   - **Library-Docker.postman_environment.json** (for Docker - port 8080)
4. Select the imported environment from the dropdown

### 3. Start Testing

The collection is organized into 4 folders:

1. **Authentication** - Register, Login, Password Reset
2. **Books** - Browse, Search, CRUD operations
3. **Borrow/Return** - Borrowing and returning books
4. **Admin** - User management (Admin only)

## 🔐 Authentication Workflow

### Step 1: Register or Login

1. Open **Authentication** folder
2. Run **Register User** or **Login** request
3. The JWT token will be automatically saved to `{{jwt_token}}` variable
4. All subsequent requests will use this token

### Step 2: Test Protected Endpoints

All requests that require authentication already have the Bearer token configured:
```
Authorization: Bearer {{jwt_token}}
```

The token is automatically set from the environment variable.

## 📝 Example Usage Workflow

### For Regular Users:

1. **Register/Login** → Saves JWT token automatically
2. **Get All Books** → Browse available books (no auth needed)
3. **Borrow Book** → POST `/api/borrow/{bookId}` (requires auth)
4. **Get My Active Borrows** → See your borrowed books
5. **Return Book** → POST `/api/borrow/{borrowId}/return`
6. **Get My Borrow History** → View complete history

### For Librarians:

1. **Create Admin Account** (see below)
2. **Login as Admin** → Get admin token
3. **Create Librarian** → POST `/api/admin/librarians`
4. **Login as Librarian** → Get librarian token
5. **Create Book** → POST `/api/books`
6. **Update Book** → PUT `/api/books/{id}`
7. **Get All Lent Books** → Monitor borrowing
8. **Get Overdue Books** → Check overdue items

### For Admins:

1. **Create Admin Account** (see below)
2. **Login as Admin** → Get admin token
3. **Get All Users** → View all system users
4. **Update User Role** → Promote users to Librarian
5. **Create Librarian** → Create librarian accounts
6. **Delete User** → Remove user accounts

## 👑 Creating Admin Account

By default, registration creates regular users. To create an admin account:

### Option 1: Direct Database Update

```bash
# Connect to PostgreSQL
docker exec -it library_postgres psql -U admin -d LibraryDb_Dev

# Update user type to Admin (2)
UPDATE "AspNetUsers" SET "UserType" = 2 WHERE "Email" = 'admin@example.com';

# Exit
\q
```

### Option 2: Register then Promote (using pgAdmin)

1. Register a user via API: `POST /api/auth/register`
2. Open pgAdmin and connect to the database
3. Run SQL:
   ```sql
   UPDATE "AspNetUsers"
   SET "UserType" = 2
   WHERE "Email" = 'youremail@example.com';
   ```

## 🔧 Environment Variables

The collection uses these variables:

| Variable | Description | Auto-set |
|----------|-------------|----------|
| `base_url` | API base URL | Manual |
| `jwt_token` | JWT authentication token | Auto (on login/register) |
| `user_id` | Current user ID | Auto (on login/register) |
| `user_email` | Current user email | Auto (on login/register) |

### Switching Environments

- **Local (.NET CLI)**: Select "Library API - Local" environment (port 5065)
- **Docker**: Select "Library API - Docker" environment (port 8080)

## 📚 API Endpoints Overview

### Authentication (No Auth Required)
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login and get JWT token
- `POST /api/auth/forgot-password` - Request password reset
- `POST /api/auth/reset-password` - Reset password with token

### Books
- `GET /api/books` - Get all books (public)
- `GET /api/books/{id}` - Get book by ID (public)
- `GET /api/books/search` - Search books (public)
- `POST /api/books` - Create book (Librarian+)
- `PUT /api/books/{id}` - Update book (Librarian+)
- `DELETE /api/books/{id}` - Delete book (Librarian+)

### Borrow/Return (User+)
- `POST /api/borrow/{bookId}` - Borrow a book
- `POST /api/borrow/{borrowId}/return` - Return a book
- `GET /api/borrow/my-books` - Get active borrows
- `GET /api/borrow/history` - Get borrow history
- `GET /api/borrow/lent-books` - Get all lent books (Librarian+)
- `GET /api/borrow/overdue` - Get overdue books (Librarian+)

### Admin (Admin Only)
- `GET /api/admin/users` - Get all users
- `GET /api/admin/users/{userId}` - Get user by ID
- `GET /api/admin/users/by-type/{userType}` - Get users by type
- `PUT /api/admin/users/{userId}/role` - Update user role
- `POST /api/admin/librarians` - Create librarian account
- `DELETE /api/admin/users/{userId}` - Delete user

## 🎯 User Types

- **0** = User (regular user, can borrow books)
- **1** = Librarian (can manage books and view all borrows)
- **2** = Admin (full system access, can manage users)

## 💡 Tips

1. **Auto-save tokens**: Login/Register requests automatically save the JWT token to environment
2. **Token expiration**: Tokens expire after 24 hours (1440 minutes)
3. **Bearer auth**: All protected endpoints use Bearer token authentication
4. **Role hierarchy**: Admin > Librarian > User (higher roles can access lower role endpoints)
5. **Public endpoints**: Books browsing/searching doesn't require authentication

## 🐛 Troubleshooting

### "Unauthorized" errors
- Make sure you've logged in/registered first
- Check that the JWT token is saved in environment (click eye icon)
- Verify token hasn't expired (check `expiresAt` in login response)

### "Forbidden" errors
- You don't have the required role for this endpoint
- Check your user type in the login response
- Admin endpoints require Admin role, etc.

### Connection refused
- Verify the application is running
- Check you're using the correct environment (Local vs Docker)
- Confirm the port matches your running application

## 📖 Additional Resources

- [API Documentation](./README.md)
- [Development Guidelines](./CLAUDE.md)
- [Implementation Plan](./IMPLEMENTATION_PLAN.md)

---

🤖 Generated with [Claude Code](https://claude.com/claude-code)
