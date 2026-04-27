using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.IntegrationTests.Fixtures;

namespace Supermarket.IntegrationTests.Scenarios;

[Collection(PostgresCollection.Name)]
public sealed class UserRepositoryIntegrationTests
{
    private readonly PostgresDockerFixture _fixture;

    public UserRepositoryIntegrationTests(PostgresDockerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistUser_AndDetectUniqueConflict()
    {
        await _fixture.ResetDatabaseAsync();
        await using var dbContext = _fixture.CreateDbContext();
        var repository = new UserRepository(dbContext);

        var created = await repository.AddAsync(
            new User
            {
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                FullName = "Иван Иванов",
                Email = "ivanov@example.com",
                Login = "ivanov",
                PasswordHash = "hash-1",
                Role = UserRole.User,
                Phone = "+79990000001"
            });

        Assert.True(created.Id > 0);
        Assert.True(await repository.EmailExistsAsync(created.Email));
        Assert.True(await repository.LoginExistsAsync(created.Login));

        var byId = await repository.GetByIdAsync(created.Id);
        var byEmail = await repository.GetByEmailAsync(created.Email);
        var byLogin = await repository.GetByLoginAsync(created.Login);

        Assert.NotNull(byId);
        Assert.Equal(created.Email, byId!.Email);
        Assert.NotNull(byEmail);
        Assert.Equal(created.Id, byEmail!.Id);
        Assert.NotNull(byLogin);
        Assert.Equal(created.Id, byLogin!.Id);

        var duplicateUser = new User
        {
            CreatedAtUtc = created.CreatedAtUtc,
            FullName = "Петр Петров",
            Email = created.Email,
            Login = "petrov",
            PasswordHash = "hash-2",
            Role = UserRole.User
        };

        await Assert.ThrowsAsync<ConflictException>(() => repository.AddAsync(duplicateUser));
    }
}
