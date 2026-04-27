namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class CategoryEntity
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<ProductEntity> Products { get; set; } = [];
}
