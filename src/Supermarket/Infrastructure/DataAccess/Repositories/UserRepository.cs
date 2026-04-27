using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly SupermarketDbContext _dbContext;

    public UserRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetByIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        var entity = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        ValidateRequired(email, nameof(email));
        return await _dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken);
    }

    public async Task<bool> LoginExistsAsync(string login, CancellationToken cancellationToken = default)
    {
        ValidateRequired(login, nameof(login));
        return await _dbContext.Users.AnyAsync(x => x.Login == login, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ValidateRequired(email, nameof(email));

        var entity = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default)
    {
        ValidateRequired(login, nameof(login));

        var entity = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Login == login, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ValidateEntity(user, nameof(user));

        var entity = user.ToEntity();
        await _dbContext.Users.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ValidateEntity(user, nameof(user));
        ValidatePositiveId(user.Id, nameof(user.Id));

        var entity = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == user.Id, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        entity.CreatedAtUtc = user.CreatedAtUtc;
        entity.FullName = user.FullName;
        entity.Email = user.Email;
        entity.Login = user.Login;
        entity.PasswordHash = user.PasswordHash;
        entity.Role = user.Role;
        entity.Phone = user.Phone;

        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
