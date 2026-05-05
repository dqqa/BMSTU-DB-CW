using System.Net.Mail;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class UserService : IUserService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUserRepository _userRepository;

    public UserService(IPasswordHasher passwordHasher, IUserRepository userRepository)
    {
        _passwordHasher = passwordHasher;
        _userRepository = userRepository;
    }

    public async Task<User> GetUserByIdAsync(long userId, CancellationToken cancellationToken = default) =>
        await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

    public async Task<User> UpdateUserRoleAsync(long userId, UserRole newRole, CancellationToken cancellationToken = default)
    {
        var user = await GetUserByIdAsync(userId, cancellationToken);
        user.Role = newRole;
        await _userRepository.UpdateAsync(user, cancellationToken);
        return user;
    }

    public async Task<User> UpdateContactInfoAsync(
        long userId,
        string fullName,
        string email,
        string? phone,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserByIdAsync(userId, cancellationToken);
        var normalizedEmail = NormalizeEmail(email);

        if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase) &&
            await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException("Пользователь с таким email уже зарегистрирован.");
        }

        user.FullName = NormalizeRequired(fullName, "ФИО обязательно.");
        user.Email = normalizedEmail;
        user.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        await _userRepository.UpdateAsync(user, cancellationToken);
        return user;
    }

    public async Task ChangePasswordAsync(
        long userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserByIdAsync(userId, cancellationToken);
        if (!_passwordHasher.Verify(currentPassword, user.PasswordHash))
        {
            throw new AuthenticationException("Текущий пароль указан неверно.");
        }

        ValidatePassword(newPassword);
        user.PasswordHash = _passwordHasher.Hash(newPassword);
        await _userRepository.UpdateAsync(user, cancellationToken);
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = NormalizeRequired(email, "Email обязателен.").ToLowerInvariant();

        try
        {
            _ = new MailAddress(normalized);
        }
        catch (FormatException)
        {
            throw new ValidationException("Некорректный формат email.");
        }

        return normalized;
    }

    private static string NormalizeRequired(string value, string errorMessage)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ValidationException(errorMessage);
        }

        return normalized;
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Пароль обязателен.");
        }

        var hasUpperCase = password.Any(char.IsUpper);
        var hasLowerCase = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);

        if (password.Length < 8 || !hasUpperCase || !hasLowerCase || !hasDigit)
        {
            throw new ValidationException(
                "Пароль должен содержать минимум 8 символов, цифру, строчную и заглавную буквы.");
        }
    }
}
