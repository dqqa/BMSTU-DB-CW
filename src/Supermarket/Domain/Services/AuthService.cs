using System.Net.Mail;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserDto> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var login = NormalizeRequired(request.Login, "Логин обязателен.");
        var fullName = NormalizeRequired(request.FullName, "ФИО обязательно.");
        ValidatePassword(request.Password);

        if (await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException("Пользователь с таким email уже зарегистрирован.");
        }

        if (await _userRepository.LoginExistsAsync(login, cancellationToken))
        {
            throw new ConflictException("Пользователь с таким логином уже существует.");
        }

        var createdUser = await _userRepository.AddAsync(
            new User
            {
                CreatedAtUtc = DateTime.UtcNow,
                FullName = fullName,
                Email = normalizedEmail,
                Login = login,
                PasswordHash = _passwordHasher.Hash(request.Password),
                Role = UserRole.User
            },
            cancellationToken);

        return Map(createdUser);
    }

    public async Task<UserDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException("Пароль обязателен.");
        }

        var user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new AuthenticationException("Неверный email или пароль.");
        }

        return Map(user);
    }

    private static UserDto Map(User user) =>
        new(user.Id, user.FullName, user.Email, user.Login, user.Role);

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
