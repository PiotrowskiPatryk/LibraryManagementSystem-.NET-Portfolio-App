using Library.Authorization;
using Library.DTOs;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // All endpoints require authentication
public sealed class UserController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserManagementService userManagementService, ILogger<UserController> logger)
    {
        _userManagementService = userManagementService;
        _logger = logger;
    }

    /// <summary>
    /// Get all users (Admin only)
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers(CancellationToken cancellationToken)
    {
        try
        {
            var users = await _userManagementService.GetAllUsersAsync(cancellationToken);
            return Ok(users);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get user by ID (Admin only)
    /// </summary>
    [HttpGet("{userId}")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    public async Task<ActionResult<UserDto>> GetUserById(string userId, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userManagementService.GetUserByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(user);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Soft delete a user (Admin only)
    /// </summary>
    [HttpDelete("{userId}")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    public async Task<ActionResult<UserDto>> SoftDeleteUser(string userId, [FromBody] SoftDeleteUserDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _userManagementService.SoftDeleteUserAsync(userId, dto.DeletionReason ?? "Admin deletion", cancellationToken);
            _logger.LogInformation("User soft deleted: UserId={UserId}", userId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Restore a deleted user (Admin only)
    /// </summary>
    [HttpPost("{userId}/restore")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    public async Task<ActionResult<UserDto>> RestoreUser(string userId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _userManagementService.RestoreUserAsync(userId, cancellationToken);
            _logger.LogInformation("User restored: UserId={UserId}", userId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get all deleted users (Admin only)
    /// </summary>
    [HttpGet("deleted/all")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetDeletedUsers(CancellationToken cancellationToken)
    {
        try
        {
            var deletedUsers = await _userManagementService.GetDeletedUsersAsync(cancellationToken);
            return Ok(deletedUsers);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }
}
