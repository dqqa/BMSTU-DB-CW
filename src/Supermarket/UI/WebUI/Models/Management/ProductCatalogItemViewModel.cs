namespace Supermarket.WebUI.Models.Management;

public sealed class ProductCatalogItemViewModel
{
    public long Id { get; init; }

    public long CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public decimal Discount { get; init; }

    public decimal FinalPrice { get; init; }

    public string Units { get; init; } = string.Empty;
}
