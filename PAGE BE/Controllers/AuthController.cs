using FacebookApiBackend.Models;
using FacebookApiBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacebookApiBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserService _userService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        IUserService userService,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _userService = userService;
        _logger = logger;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return BadRequest(ApiResponse<LoginResponse>.ErrorResponse(
                "Username and password are required.",
                "VALIDATION_ERROR",
                400));
        }

        var user = await _userService.ValidateCredentialsAsync(request.Username, request.Password);

        if (user == null)
        {
            _logger.LogWarning("Failed login attempt for user: {Username}", request.Username);
            return Unauthorized(ApiResponse<LoginResponse>.ErrorResponse(
                "Invalid username or password.",
                "AUTH_FAILED",
                401));
        }

        var token = _authService.GenerateToken(user);
        var response = new LoginResponse
        {
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            Username = user.Username,
            Role = user.Role.ToString()
        };

        _logger.LogInformation("User {Username} logged in successfully", user.Username);

        return Ok(ApiResponse<LoginResponse>.SuccessResponse(response, "Login successful"));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse>> Register([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return BadRequest(ApiResponse.ErrorResponse(
                "Username, email, and password are required.",
                "VALIDATION_ERROR",
                400));
        }

        if (request.Password.Length < 6)
        {
            return BadRequest(ApiResponse.ErrorResponse(
                "Password must be at least 6 characters.",
                "VALIDATION_ERROR",
                400));
        }

        try
        {
            var user = await _userService.CreateUserAsync(request.Username, request.Email, request.Password);

            _logger.LogInformation("New user registered: {Username}", user.Username);

            return Ok(ApiResponse.SuccessResponse($"User '{user.Username}' registered successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse.ErrorResponse(ex.Message, "USER_EXISTS", 409));
        }
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> GetCurrentUser()
    {
        var username = User.Identity?.Name;

        if (string.IsNullOrEmpty(username))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse(
                "Unable to identify user.",
                "AUTH_ERROR",
                401));
        }

        var user = await _userService.GetUserByUsernameAsync(username);

        if (user == null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(
                "User not found.",
                "USER_NOT_FOUND",
                404));
        }

        var userInfo = new
        {
            user.Id,
            user.Username,
            user.Email,
            Role = user.Role.ToString(),
            user.CreatedAt
        };

        return Ok(ApiResponse<object>.SuccessResponse(userInfo, "User retrieved successfully"));
    }
}
