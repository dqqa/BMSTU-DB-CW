using Supermarket.Domain.Entities;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal static class FilePromotionProjection
{
    public static Product MapProduct(FileDatabaseSnapshot snapshot, Product product)
    {
        var mapped = FileRepositoryUtilities.Clone(product);
        mapped.Promotions = snapshot.ProductPromotions
            .Where(x => x.ProductId == product.Id)
            .Join(snapshot.Promotions, x => x.PromotionId, x => x.Id, (_, promotion) => FileRepositoryUtilities.Clone(promotion))
            .OrderByDescending(x => x.StartsAtUtc)
            .ThenBy(x => x.Name)
            .ToList();
        return mapped;
    }

    public static IReadOnlyCollection<Product> MapProducts(
        FileDatabaseSnapshot snapshot,
        IEnumerable<Product> products) =>
        products.Select(x => MapProduct(snapshot, x)).ToArray();
}
