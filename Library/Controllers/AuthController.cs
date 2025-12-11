using Library.DTOs;
using Library.Interfaces;
using Library.Models.Entities;
using Library.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

/// <summary>
/// Controller for handling authentication operations (register, login).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _logger = logger;
    }

    /// <summary>
    /// Registers a new user account.
    /// </summary>
    /// <param name="registerDto">Registration data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Authentication response with JWT token.</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Check if user already exists
            var existingUser = await _userManager.FindByEmailAsync(registerDto.Email);
            if (existingUser != null)
            {
                return BadRequest(new { message = "User with this email already exists" });
            }

            // Create new user
            var user = new ApplicationUser
            {
                UserName = registerDto.UserName,
                Email = registerDto.Email,
                UserType = UserType.User, // Default user type
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);

            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description);
                return BadRequest(new { message = "Registration failed", errors });
            }

            _logger.LogInformation("New user registered: {Email}", user.Email);

            // Generate JWT token
            var token = _tokenService.GenerateToken(user);
            var expiresAt = _tokenService.GetTokenExpiration();

            var response = new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                Email = user.Email!,
                UserName = user.UserName!,
                UserType = user.UserType,
                ExpiresAt = expiresAt
            };

            return Ok(response);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Authenticates a user and returns a JWT token.
    /// </summary>
    /// <param name="loginDto">Login credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Authentication response with JWT token.</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Find user by email
            var user = await _userManager.FindByEmailAsync(loginDto.Email);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            // Check password
            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in: {Email}", user.Email);

                // Generate JWT token
                var token = _tokenService.GenerateToken(user);
                var expiresAt = _tokenService.GetTokenExpiration();

                var response = new AuthResponseDto
                {
                    Token = token,
                    UserId = user.Id,
                    Email = user.Email!,
                    UserName = user.UserName!,
                    UserType = user.UserType,
                    ExpiresAt = expiresAt
                };

                return Ok(response);
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out: {Email}", user.Email);
                return Unauthorized(new { message = "Account locked out. Please try again later." });
            }

            _logger.LogWarning("Failed login attempt for user: {Email}", loginDto.Email);
            return Unauthorized(new { message = "Invalid email or password" });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Initiates password reset process by generating a reset token.
    /// </summary>
    /// <param name="forgotPasswordDto">Email address for password reset.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success message.</returns>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto forgotPasswordDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByEmailAsync(forgotPasswordDto.Email);

            // Always return success to prevent email enumeration
            if (user == null)
            {
                _logger.LogWarning("Password reset requested for non-existent email: {Email}", forgotPasswordDto.Email);
                return Ok(new { message = "If the email exists, a password reset link has been sent." });
            }

            // Generate password reset token
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);

            _logger.LogWarning("Password reset token generated for user: {Email}, but its functionality is not implemented yet", user.Email);

            // TODO
            // In production, send this token via email
            // For now, we'll return it in the response (NOT RECOMMENDED FOR PRODUCTION)
            return Ok(new
            {
                message = "Not implemented"
            });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Resets user password using the reset token.
    /// </summary>
    /// <param name="resetPasswordDto">Password reset data including token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success or error message.</returns>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByEmailAsync(resetPasswordDto.Email);
            if (user == null)
            {
                return BadRequest(new { message = "Invalid password reset request" });
            }

            // Reset the password
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.NewPassword);

            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description);
                return BadRequest(new { message = "Password reset failed", errors });
            }

            _logger.LogInformation("Password reset successful for user: {Email}", user.Email);

            return Ok(new { message = "Password has been reset successfully. You can now login with your new password." });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }
}
