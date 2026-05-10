using System.Text.Json;
using Supermarket.Domain.Exceptions;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal static class FileRepositoryUtilities
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static T Clone<T>(T value)
    {
        if (value is null)
        {
            return default!;
        }

        return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!;
    }

    public static IReadOnlyCollection<T> CloneCollection<T>(IEnumerable<T> items) =>
        items.Select(Clone).ToArray();

    public static void ThrowUniqueConstraint() =>
        throw new ConflictException("Нарушено ограничение уникальности при сохранении данных.");

    public static void ThrowForeignKeyConstraint() =>
        throw new ValidationException("Нарушена ссылочная целостность при сохранении данных.");
}
