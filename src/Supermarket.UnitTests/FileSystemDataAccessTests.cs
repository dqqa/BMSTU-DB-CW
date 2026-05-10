using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Services;
using Supermarket.Infrastructure.DependencyInjection;

namespace Supermarket.UnitTests;

public sealed class FileSystemDataAccessTests
{
    [Fact]
    public async Task FileSystemProvider_ShouldPersistUsersAcrossServiceProviders()
    {
        var dataPath = CreateTempDataPath();
        var configuration = CreateConfiguration(dataPath);

        using (var serviceProvider = BuildServiceProvider(configuration))
        using (var scope = serviceProvider.CreateScope())
        {
            var initializer = scope.ServiceProvider.GetRequiredService<SupermarketDatabaseInitializer>();
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            await initializer.InitializeAsync();
            await userRepository.AddAsync(CreateUser("persisted-user"));
        }

        using (var serviceProvider = BuildServiceProvider(configuration))
        using (var scope = serviceProvider.CreateScope())
        {
            var initializer = scope.ServiceProvider.GetRequiredService<SupermarketDatabaseInitializer>();
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            await initializer.InitializeAsync();

            var user = await userRepository.GetByLoginAsync("persisted-user");

            Assert.NotNull(user);
            Assert.Equal("persisted-user@supermarket.local", user.Email);
        }

        var json = await File.ReadAllTextAsync(dataPath);
        Assert.Contains("persisted-user", json);
    }

    [Fact]
    public async Task FileSystemProvider_ShouldRollbackTransactionOnFailure()
    {
        var dataPath = CreateTempDataPath();
        var configuration = CreateConfiguration(dataPath);

        using var serviceProvider = BuildServiceProvider(configuration);
        using var scope = serviceProvider.CreateScope();

        var initializer = scope.ServiceProvider.GetRequiredService<SupermarketDatabaseInitializer>();
        var transactionManager = scope.ServiceProvider.GetRequiredService<ITransactionManager>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        await initializer.InitializeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            transactionManager.ExecuteAsync(async cancellationToken =>
            {
                await userRepository.AddAsync(CreateUser("rolled-back-user"), cancellationToken);
                throw new InvalidOperationException("rollback");
            }));

        var user = await userRepository.GetByLoginAsync("rolled-back-user");
        Assert.Null(user);
    }

    private static ServiceProvider BuildServiceProvider(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddSupermarketApplication(configuration);
        return services.BuildServiceProvider();
    }

    private static IConfiguration CreateConfiguration(string dataPath) =>
        new DictionaryConfiguration(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = "127.0.0.1:63790",
                ["DataAccess:Provider"] = "FileSystem",
                ["DataAccess:FileSystem:DataPath"] = dataPath,
                ["BusinessLogic:Orders:PaymentTimeoutMinutes"] = "10"
            });

    private static string CreateTempDataPath()
    {
        var directoryPath = Path.Combine(Path.GetTempPath(), "supermarket-filesystem-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directoryPath);
        return Path.Combine(directoryPath, "supermarket.json");
    }

    private static User CreateUser(string login) =>
        new()
        {
            CreatedAtUtc = new DateTime(2026, 5, 6, 12, 0, 0, DateTimeKind.Utc),
            FullName = "Test User",
            Email = $"{login}@supermarket.local",
            Login = login,
            PasswordHash = "HASH::password",
            Phone = "+79990000000",
            Role = UserRole.User
        };

    private sealed class DictionaryConfiguration : IConfiguration
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public DictionaryConfiguration(IReadOnlyDictionary<string, string?> values)
        {
            _values = values;
        }

        public string? this[string key]
        {
            get => _values.TryGetValue(key, out var value) ? value : null;
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => NoChangeToken.Instance;

        public IConfigurationSection GetSection(string key) => new DictionaryConfigurationSection(_values, key);
    }

    private sealed class DictionaryConfigurationSection : IConfigurationSection
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public DictionaryConfigurationSection(IReadOnlyDictionary<string, string?> values, string path)
        {
            _values = values;
            Path = path;
            Key = path.Split(':').Last();
        }

        public string Key { get; }

        public string Path { get; }

        public string? Value
        {
            get => _values.TryGetValue(Path, out var value) ? value : null;
            set => throw new NotSupportedException();
        }

        public string? this[string key]
        {
            get => _values.TryGetValue($"{Path}:{key}", out var value) ? value : null;
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => NoChangeToken.Instance;

        public IConfigurationSection GetSection(string key) => new DictionaryConfigurationSection(_values, $"{Path}:{key}");
    }

    private sealed class NoChangeToken : IChangeToken
    {
        public static NoChangeToken Instance { get; } = new();

        public bool HasChanged => false;

        public bool ActiveChangeCallbacks => false;

        public IDisposable RegisterChangeCallback(Action<object?> callback, object? state) =>
            EmptyDisposable.Instance;
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static EmptyDisposable Instance { get; } = new();

        public void Dispose()
        {
        }
    }
}
