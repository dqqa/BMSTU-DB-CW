using Microsoft.EntityFrameworkCore;
using Npgsql;
using Supermarket.Domain.Exceptions;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

internal static class RepositoryUtilities
{
    public static void ValidatePositiveId(long id, string name)
    {
        if (id <= 0)
        {
            throw new ValidationException($"{name} должен быть больше нуля.");
        }
    }

    public static void ValidateRequired(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException($"{name} обязателен.");
        }
    }

    public static void ValidateEntity<T>(T? entity, string name)
        where T : class
    {
        if (entity is null)
        {
            throw new ValidationException($"{name} обязателен.");
        }
    }

    public static async Task SaveChangesAsync(SupermarketDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgresException)
        {
            throw postgresException.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation =>
                    new ConflictException("Нарушено ограничение уникальности при сохранении данных."),
                PostgresErrorCodes.ForeignKeyViolation =>
                    new ValidationException("Нарушена ссылочная целостность при сохранении данных."),
                PostgresErrorCodes.CheckViolation =>
                    new ValidationException("Нарушено ограничение проверки при сохранении данных."),
                _ => new ValidationException("Ошибка сохранения данных в базе.")
            };
        }
    }
}
