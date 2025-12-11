using Library.Authorization;
using Library.DTOs;
using Library.Models.Enums;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
public sealed class AdminController(IUserManagementService userManagementService)
    : ControllerBase
{
    /// <summary>
    /// Get all users (Admin only)
    /// </summary>
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers(CancellationToken cancellationToken)
    {
        try
        {
            var users = await userManagementService.GetAllUsersAsync(cancellationToken);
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
    [HttpGet("users/{userId}")]
    public async Task<ActionResult<UserDto>> GetUserById(string userId, CancellationToken cancellationToken)
    {
        try
        {
            var user = await userManagementService.GetUserByIdAsync(userId, cancellationToken);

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
    /// Get users by type (Admin only)
    /// </summary>
    [HttpGet("users/by-type/{userType}")]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetUsersByType(UserType userType, CancellationToken cancellationToken)
    {
        try
        {
            var users = await userManagementService.GetUsersByTypeAsync(userType, cancellationToken);
            return Ok(users);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Update user role (Admin only)
    /// </summary>
    [HttpPut("users/{userId}/role")]
    public async Task<ActionResult<UserDto>> UpdateUserRole(string userId, [FromBody] UpdateUserRoleDto updateUserRoleDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await userManagementService.UpdateUserRoleAsync(userId, updateUserRoleDto.UserType, cancellationToken);

            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(user);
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
    /// Create a new librarian account (Admin only)
    /// </summary>
    [HttpPost("librarians")]
    public async Task<ActionResult<UserDto>> CreateLibrarian([FromBody] CreateLibrarianDto createLibrarianDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var librarian = await userManagementService.CreateLibrarianAsync(createLibrarianDto, cancellationToken);
            return CreatedAtAction(nameof(GetUserById), new { userId = librarian.Id }, librarian);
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
    /// Delete a user (Admin only)
    /// </summary>
    [HttpDelete("users/{userId}")]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await userManagementService.DeleteUserAsync(userId, cancellationToken);

            if (!result)
            {
                return NotFound(new { message = "User not found" });
            }

            return NoContent();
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
}
