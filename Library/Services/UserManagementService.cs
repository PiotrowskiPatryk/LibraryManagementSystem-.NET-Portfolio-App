using Library.Data;
using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Services;

public class UserManagementService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    ILogger<UserManagementService> logger)
    : IUserManagementService
{
    public async Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await context.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            userDtos.Add(await MapToDtoAsync(user, cancellationToken));
        }

        return userDtos;
    }

    public async Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        return await MapToDtoAsync(user, cancellationToken);
    }

    public async Task<IEnumerable<UserDto>> GetUsersByTypeAsync(UserType userType, CancellationToken cancellationToken = default)
    {
        var users = await context.Users
            .Where(u => u.UserType == userType)
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            userDtos.Add(await MapToDtoAsync(user, cancellationToken));
        }

        return userDtos;
    }

    public async Task<UserDto?> UpdateUserRoleAsync(string userId, UserType newUserType, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        // Prevent changing own role
        var currentUserType = user.UserType;
        if (currentUserType == UserType.Admin && newUserType != UserType.Admin)
        {
            var adminCount = await context.Users.CountAsync(u => u.UserType == UserType.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                throw new InvalidOperationException("Cannot change the last admin's role");
            }
        }

        user.UserType = newUserType;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to update user role: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("User role updated: UserId={UserId}, OldRole={OldRole}, NewRole={NewRole}",
            userId, currentUserType, newUserType);

        return await MapToDtoAsync(user, cancellationToken);
    }

    public async Task<UserDto> CreateLibrarianAsync(CreateLibrarianDto createLibrarianDto, CancellationToken cancellationToken = default)
    {
        // Check if username or email already exists
        var existingUser = await userManager.FindByNameAsync(createLibrarianDto.UserName);
        if (existingUser != null)
        {
            throw new InvalidOperationException("Username already exists");
        }

        existingUser = await userManager.FindByEmailAsync(createLibrarianDto.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("Email already exists");
        }

        var librarian = new ApplicationUser
        {
            UserName = createLibrarianDto.UserName,
            Email = createLibrarianDto.Email,
            UserType = UserType.Librarian,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(librarian, createLibrarianDto.Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to create librarian: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Librarian created: UserId={UserId}, UserName={UserName}",
            librarian.Id, librarian.UserName);

        return await MapToDtoAsync(librarian, cancellationToken);
    }

    public async Task<bool> DeleteUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return false;
        }

        // Prevent deleting admin if it's the last one
        if (user.UserType == UserType.Admin)
        {
            var adminCount = await context.Users.CountAsync(u => u.UserType == UserType.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                throw new InvalidOperationException("Cannot delete the last admin");
            }
        }

        // Check if user has active borrows
        var hasActiveBorrows = await context.BorrowRecords
            .AnyAsync(br => br.UserId == userId && br.Status == BorrowStatus.Active, cancellationToken);

        if (hasActiveBorrows)
        {
            throw new InvalidOperationException("Cannot delete user with active borrows. Please return all books first.");
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to delete user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("User deleted: UserId={UserId}, UserName={UserName}", userId, user.UserName);

        return true;
    }

    public async Task<UserDto> SoftDeleteUserAsync(string userId, string reason, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (user.IsDeleted)
        {
            throw new InvalidOperationException("User is already deleted");
        }

        // Prevent deleting the last admin
        if (user.UserType == UserType.Admin)
        {
            var adminCount = await context.Users
                .IgnoreQueryFilters()
                .CountAsync(u => u.UserType == UserType.Admin && !u.IsDeleted, cancellationToken);
            if (adminCount <= 1)
            {
                throw new InvalidOperationException("Cannot delete the last admin");
            }
        }

        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.DeletionReason = reason;
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User soft deleted: UserId={UserId}, UserName={UserName}, Reason={Reason}",
            userId, user.UserName, reason);

        return await MapToDtoAsync(user, cancellationToken);
    }

public async Task<UserDto> RestoreUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (!user.IsDeleted)
        {
            throw new InvalidOperationException("User is not deleted");
        }

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.DeletionReason = null;
        user.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User restored: UserId={UserId}, UserName={UserName}", userId, user.UserName);

        return await MapToDtoAsync(user, cancellationToken);
    }

    public async Task<IEnumerable<UserDto>> GetDeletedUsersAsync(CancellationToken cancellationToken = default)
    {
        var deletedUsers = await context.Users
            .IgnoreQueryFilters()
            .Where(u => u.IsDeleted)
            .OrderByDescending(u => u.DeletedAt)
            .ToListAsync(cancellationToken);

        var userDtos = new List<UserDto>();
        foreach (var user in deletedUsers)
        {
            userDtos.Add(await MapToDtoAsync(user, cancellationToken));
        }

        return userDtos;
    }

    private async Task<UserDto> MapToDtoAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        var activeBorrowCount = await context.BorrowRecords
            .CountAsync(br => br.UserId == user.Id && br.Status == BorrowStatus.Active, cancellationToken);

        var isLockedOut = await userManager.IsLockedOutAsync(user);

        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName ?? "Unknown",
            Email = user.Email ?? "Unknown",
            UserType = user.UserType,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            IsLockedOut = isLockedOut,
            ActiveBorrowCount = activeBorrowCount
        };
    }
}
