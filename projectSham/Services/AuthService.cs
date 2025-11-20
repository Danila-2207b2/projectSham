using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using projectSham.Data;
using projectSham.Models;

namespace projectSham.Services;

public class AuthService
{
    private readonly AppDbContext _context;

    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var hash = HashPassword(password);
        return await _context.Users.FirstOrDefaultAsync(
            u => u.Username == username && u.PasswordHash == hash,
            cancellationToken);
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return (false, "Имя пользователя не может быть пустым.");
        }

        if (password.Length < 4)
        {
            return (false, "Пароль должен содержать минимум 4 символа.");
        }

        var exists = await _context.Users.AnyAsync(u => u.Username == normalized, cancellationToken);
        if (exists)
        {
            return (false, "Такой пользователь уже зарегистрирован.");
        }

        var user = new User
        {
            Username = normalized,
            PasswordHash = HashPassword(password),
            Role = UserRole.User
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task EnsureAdminAsync(CancellationToken cancellationToken = default)
    {
        var admin = await _context.Users.FirstOrDefaultAsync(u => u.Role == UserRole.Admin, cancellationToken);
        var desiredHash = HashPassword("admin");

        if (admin == null)
        {
            admin = new User
            {
                Username = "admin",
                PasswordHash = desiredHash,
                Role = UserRole.Admin
            };

            _context.Users.Add(admin);
        }
        else if (!string.Equals(admin.PasswordHash, desiredHash, StringComparison.OrdinalIgnoreCase))
        {
            admin.PasswordHash = desiredHash;
            _context.Users.Update(admin);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }
}

