using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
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
        var service = new UserService(users);

        var result = await service.GetUserByIdAsync(1);

        Assert.Equal("Иван", result.FullName);
    }

    [Fact]
    public async Task UpdateUserRoleAsync_ChangesRole()
    {
        var users = new InMemoryUserRepository();
        await users.AddAsync(new User { FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" });
        var service = new UserService(users);

        var result = await service.UpdateUserRoleAsync(1, UserRole.Manager);

        Assert.Equal(UserRole.Manager, result.Role);
    }
}
