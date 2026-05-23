using FacebookApiBackend.Models;

namespace FacebookApiBackend.Services;

public interface IUserService
{
    Task<User?> ValidateCredentialsAsync(string username, string password);
    Task<User?> GetUserByUsernameAsync(string username);
    Task<User?> GetUserByIdAsync(string id);
    Task<User> CreateUserAsync(string username, string email, string password, UserRole role = UserRole.User);
    Task<List<User>> GetAllUsersAsync();
}

public class InMemoryUserService : IUserService
{
    private readonly Dictionary<string, User> _users = new();
    private readonly IAuthService _authService;
    private readonly ILogger<InMemoryUserService> _logger;

    public InMemoryUserService(IAuthService authService, ILogger<InMemoryUserService> logger)
    {
        _authService = authService;
        _logger = logger;
        SeedDefaultUsers();
    }

    private void SeedDefaultUsers()
    {
        var adminUser = new User
        {
            Id = Guid.NewGuid().ToString(),
            Username = "admin",
            Email = "admin@example.com",
            PasswordHash = _authService.HashPassword("admin123"),
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow
        };

        var regularUser = new User
        {
            Id = Guid.NewGuid().ToString(),
            Username = "user",
            Email = "user@example.com",
            PasswordHash = _authService.HashPassword("user123"),
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _users[adminUser.Username] = adminUser;
        _users[regularUser.Username] = regularUser;

        _logger.LogInformation("Seeded default users: admin/admin123 (Admin), user/user123 (User)");
    }

    public async Task<User?> ValidateCredentialsAsync(string username, string password)
    {
        await Task.CompletedTask;

        if (_users.TryGetValue(username, out var user))
        {
            if (_authService.VerifyPassword(password, user.PasswordHash))
            {
                return user;
            }
        }

        return null;
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        await Task.CompletedTask;
        return _users.TryGetValue(username, out var user) ? user : null;
    }

    public async Task<User?> GetUserByIdAsync(string id)
    {
        await Task.CompletedTask;
        return _users.Values.FirstOrDefault(u => u.Id == id);
    }

    public async Task<User> CreateUserAsync(string username, string email, string password, UserRole role = UserRole.User)
    {
        await Task.CompletedTask;

        if (_users.ContainsKey(username))
        {
            throw new InvalidOperationException($"User with username '{username}' already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Username = username,
            Email = email,
            PasswordHash = _authService.HashPassword(password),
            Role = role,
            CreatedAt = DateTime.UtcNow
        };

        _users[username] = user;
        _logger.LogInformation("Created new user: {Username} with role {Role}", username, role);

        return user;
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        await Task.CompletedTask;
        return _users.Values.ToList();
    }
}
