using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_CreatesUser_WhenRequestIsValid()
    {
        var users = new InMemoryUserRepository();
        var service = new AuthService(users, new FakePasswordHasher());

        var result = await service.RegisterAsync(new RegisterUserRequest(
            "Иван Иванов",
            "IVAN@MAIL.RU",
            "ivanov",
            "StrongP4ss"));

        Assert.Equal(1, result.Id);
        Assert.Equal("ivan@mail.ru", result.Email);
        Assert.Equal("ivanov", result.Login);
        Assert.Single(users.Users);
        Assert.Equal("HASH::StrongP4ss", users.Users.Single().PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenEmailAlreadyExists()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User
        {
            FullName = "Иван Иванов",
            Email = "ivan@mail.ru",
            Login = "existing",
            PasswordHash = "HASH::StrongP4ss"
        });

        var service = new AuthService(users, new FakePasswordHasher());

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(new RegisterUserRequest(
            "Петр Петров",
            "ivan@mail.ru",
            "petrov",
            "AnotherP4ss")));
    }

    [Fact]
    public async Task RegisterAsync_ThrowsValidation_WhenPasswordIsWeak()
    {
        var users = new InMemoryUserRepository();
        var service = new AuthService(users, new FakePasswordHasher());

        await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(new RegisterUserRequest(
            "Иван Иванов",
            "ivan@mail.ru",
            "ivanov",
            "weak")));
    }

    [Fact]
    public async Task LoginAsync_ReturnsUser_WhenCredentialsAreValid()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User
        {
            FullName = "Иван Иванов",
            Email = "ivan@mail.ru",
            Login = "ivanov",
            PasswordHash = "HASH::StrongP4ss"
        });

        var service = new AuthService(users, new FakePasswordHasher());

        var result = await service.LoginAsync(new LoginRequest("ivan@mail.ru", "StrongP4ss"));

        Assert.Equal("Иван Иванов", result.FullName);
        Assert.Equal("ivanov", result.Login);
    }

    [Fact]
    public async Task LoginAsync_ThrowsAuthentication_WhenPasswordIsInvalid()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User
        {
            FullName = "Иван Иванов",
            Email = "ivan@mail.ru",
            Login = "ivanov",
            PasswordHash = "HASH::StrongP4ss"
        });

        var service = new AuthService(users, new FakePasswordHasher());

        await Assert.ThrowsAsync<AuthenticationException>(() => service.LoginAsync(
            new LoginRequest("ivan@mail.ru", "wrong-password")));
    }
}
