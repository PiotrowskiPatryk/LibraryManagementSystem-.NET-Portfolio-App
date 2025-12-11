using FluentAssertions;
using Library.Data;
using Library.Models.Entities;
using Library.Models.Enums;
using Library.Services;
using Library.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Library.Tests.Unit.Services;

public class UserManagementServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ILogger<UserManagementService>> _loggerMock;
    private readonly UserManagementService _service;

    public UserManagementServiceTests()
    {
        // Arrange: Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<UserManagementService>>();

        // Create a mock UserManager
        var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            userStoreMock.Object, null, null, null, null, null, null, null, null);

        _service = new UserManagementService(_context, _userManagerMock.Object, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task SoftDeleteUserAsync_WithValidUser_SoftDeletesUser()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com", userType: UserType.User);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SoftDeleteUserAsync(userId, "User requested deletion");

        // Assert
        result.Should().NotBeNull();

        // Verify in database with IgnoreQueryFilters to see soft-deleted user
        var deletedUser = await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId);

        deletedUser.Should().NotBeNull();
        deletedUser!.IsDeleted.Should().BeTrue();
        deletedUser.DeletedAt.Should().NotBeNull();
        deletedUser.DeletionReason.Should().Be("User requested deletion");
    }

    [Fact]
    public async Task SoftDeleteUserAsync_WhenUserNotFound_ThrowsException()
    {
        // Arrange
        var nonExistentUserId = Guid.NewGuid().ToString();

        // Act & Assert
        await _service.Invoking(s => s.SoftDeleteUserAsync(nonExistentUserId, "Some reason"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("User not found");
    }

    [Fact]
    public async Task SoftDeleteUserAsync_WhenUserAlreadyDeleted_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.DeletionReason = "Previously deleted";

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.SoftDeleteUserAsync(userId, "Another reason"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("User is already deleted");
    }

    [Fact]
    public async Task SoftDeleteUserAsync_WhenLastAdmin_ThrowsException()
    {
        // Arrange
        var adminId = Guid.NewGuid().ToString();
        var admin = TestDataBuilder.CreateUser(id: adminId, userName: "admin", email: "admin@example.com", userType: UserType.Admin);

        _context.Users.Add(admin);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.SoftDeleteUserAsync(adminId, "Deletion reason"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Cannot delete the last admin");
    }

[Fact]
    public async Task RestoreUserAsync_WithDeletedUser_RestoresUser()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.DeletionReason = "Test deletion";

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.RestoreUserAsync(userId);

        // Assert
        result.Should().NotBeNull();

        // Verify restored in database
        var restoredUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        restoredUser.Should().NotBeNull();
        restoredUser!.IsDeleted.Should().BeFalse();
        restoredUser.DeletedAt.Should().BeNull();
        restoredUser.DeletionReason.Should().BeNull();
    }

    [Fact]
    public async Task RestoreUserAsync_WhenUserNotFound_ThrowsException()
    {
        // Arrange
        var nonExistentUserId = Guid.NewGuid().ToString();

        // Act & Assert
        await _service.Invoking(s => s.RestoreUserAsync(nonExistentUserId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("User not found");
    }

    [Fact]
    public async Task RestoreUserAsync_WhenUserNotDeleted_ThrowsException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = TestDataBuilder.CreateUser(id: userId, userName: "testuser", email: "test@example.com");
        user.IsDeleted = false;

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act & Assert
        await _service.Invoking(s => s.RestoreUserAsync(userId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("User is not deleted");
    }

    [Fact]
    public async Task GetDeletedUsersAsync_ReturnsOnlyDeletedUsers()
    {
        // Arrange
        var activeUserId = Guid.NewGuid().ToString();
        var deletedUserId1 = Guid.NewGuid().ToString();
        var deletedUserId2 = Guid.NewGuid().ToString();

        var activeUser = TestDataBuilder.CreateUser(id: activeUserId, userName: "active", email: "active@example.com");
        var deletedUser1 = TestDataBuilder.CreateUser(id: deletedUserId1, userName: "deleted1", email: "deleted1@example.com");
        var deletedUser2 = TestDataBuilder.CreateUser(id: deletedUserId2, userName: "deleted2", email: "deleted2@example.com");

        deletedUser1.IsDeleted = true;
        deletedUser1.DeletedAt = DateTime.UtcNow.AddDays(-1);
        deletedUser2.IsDeleted = true;
        deletedUser2.DeletedAt = DateTime.UtcNow;

        _context.Users.AddRange(activeUser, deletedUser1, deletedUser2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetDeletedUsersAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().NotContain(u => u.Id == activeUserId);
        result.Should().Contain(u => u.Id == deletedUserId1);
        result.Should().Contain(u => u.Id == deletedUserId2);
    }
}
