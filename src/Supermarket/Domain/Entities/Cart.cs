namespace Supermarket.Domain.Entities;

public sealed class Cart
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<CartItem> Items { get; set; } = [];

    public void Clear() => Items.Clear();

    public void MergeItems(IEnumerable<CartItem> itemsToMerge)
    {
        foreach (var item in itemsToMerge)
        {
            var existingItem = Items.SingleOrDefault(x => x.ProductId == item.ProductId);
            if (existingItem is null)
            {
                Items.Add(new CartItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity
                });

                continue;
            }

            existingItem.Quantity += item.Quantity;
        }
    }
}
