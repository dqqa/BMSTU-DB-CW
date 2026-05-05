using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class UserServiceTests
{
    [Fact]
    public async Task GetUserByIdAsync_ReturnsExistingUser()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User { FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" });
        var service = CreateService(users);

        var result = await service.GetUserByIdAsync(1);

        Assert.Equal("Иван", result.FullName);
    }

    [Fact]
    public async Task UpdateUserRoleAsync_ChangesRole()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User { FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" });
        var service = CreateService(users);

        var result = await service.UpdateUserRoleAsync(1, UserRole.Manager);

        Assert.Equal(UserRole.Manager, result.Role);
    }

    [Fact]
    public async Task UpdateContactInfoAsync_ChangesFullNameEmailAndPhone()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User { FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" });
        var service = CreateService(users);

        var result = await service.UpdateContactInfoAsync(1, "Иван Иванов", "NEW@MAIL.RU", "+79990000000");

        Assert.Equal("Иван Иванов", result.FullName);
        Assert.Equal("new@mail.ru", result.Email);
        Assert.Equal("+79990000000", result.Phone);
    }

    [Fact]
    public async Task UpdateContactInfoAsync_ThrowsWhenEmailAlreadyExists()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User { FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" });
        await users.AddAsync(new User { FullName = "Петр", Email = "petr@mail.ru", Login = "petr", PasswordHash = "hash" });
        var service = CreateService(users);

        var action = () => service.UpdateContactInfoAsync(1, "Иван", "petr@mail.ru", null);

        await Assert.ThrowsAsync<ConflictException>(action);
    }

    [Fact]
    public async Task ChangePasswordAsync_UpdatesPasswordHash()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User
        {
            FullName = "Иван",
            Email = "ivan@mail.ru",
            Login = "ivan",
            PasswordHash = "HASH::OldPass1"
        });
        var service = CreateService(users);

        await service.ChangePasswordAsync(1, "OldPass1", "NewPass1");

        var user = await users.GetByIdAsync(1);
        Assert.Equal("HASH::NewPass1", user!.PasswordHash);
    }

    [Fact]
    public async Task ChangePasswordAsync_ThrowsWhenCurrentPasswordIsInvalid()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User
        {
            FullName = "Иван",
            Email = "ivan@mail.ru",
            Login = "ivan",
            PasswordHash = "HASH::OldPass1"
        });
        var service = CreateService(users);

        var action = () => service.ChangePasswordAsync(1, "WrongPass1", "NewPass1");

        await Assert.ThrowsAsync<AuthenticationException>(action);
    }

    private static UserService CreateService(InMemoryUserRepository users) =>
        new(new FakePasswordHasher(), users);
}
