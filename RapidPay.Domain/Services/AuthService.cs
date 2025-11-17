using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RapidPay.Infrastructure.Data;
using RapidPay.Infrastructure.Entities;

namespace RapidPay.Domain.Services
{
    public class AuthService
    {
        private readonly IDbContextFactory<RapidPayDbContext> _contextFactory;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IDbContextFactory<RapidPayDbContext> contextFactory,
            ILogger<AuthService> logger)
        {
            _contextFactory = contextFactory;
            _logger = logger;
        }

        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                var user = await context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (user == null)
                {
                    _logger.LogWarning("Authentication failed: User {Username} not found", username);
                    return null;
                }

                if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                {
                    _logger.LogWarning("Authentication failed: Invalid password for user {Username}", username);
                    return null;
                }

                user.LastLoginAt = DateTime.UtcNow;
                await context.SaveChangesAsync();

                _logger.LogInformation("User {Username} authenticated successfully", username);
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error authenticating user {Username}", username);
                return null;
            }
        }

        public async Task<(bool Success, User? User, string Message)> RegisterAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
            {
                return (false, null, "Username must be at least 3 characters long");
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                return (false, null, "Password must be at least 6 characters long");
            }

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                var existingUser = await context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (existingUser != null)
                {
                    return (false, null, "Username already exists");
                }

                var user = new User
                {
                    Username = username,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                };

                context.Users.Add(user);
                await context.SaveChangesAsync();

                _logger.LogInformation("User {Username} registered successfully", username);
                return (true, user, "User registered successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering user {Username}", username);
                return (false, null, "An error occurred while registering the user");
            }
        }
    }
}
