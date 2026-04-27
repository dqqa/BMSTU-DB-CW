using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class CartService : ICartService
{
    private readonly ICartItemRepository _cartItemRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IClock _clock;
    private readonly IProductRepository _productRepository;

    public CartService(
        ICartItemRepository cartItemRepository,
        ICartRepository cartRepository,
        IClock clock,
        IProductRepository productRepository)
    {
        _cartItemRepository = cartItemRepository;
        _cartRepository = cartRepository;
        _clock = clock;
        _productRepository = productRepository;
    }

    public Task<Cart> GetCartByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        GetOrCreateCartAsync(userId, cancellationToken);

    public async Task<Cart> AddToCartAsync(
        long userId,
        long productId,
        double quantity,
        CancellationToken cancellationToken = default)
    {
        ValidateQuantity(quantity);
        _ = await _productRepository.GetByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var existingItem = cart.Items.SingleOrDefault(x => x.ProductId == productId);

        if (existingItem is null)
        {
            existingItem = await _cartItemRepository.AddAsync(
                new CartItem
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = quantity
                },
                cancellationToken);

            cart.Items.Add(existingItem);
            return cart;
        }

        existingItem.Quantity += quantity;
        await _cartItemRepository.UpdateAsync(existingItem, cancellationToken);
        return cart;
    }

    public async Task<Cart> RemoveFromCartAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var existingItem = cart.Items.SingleOrDefault(x => x.ProductId == productId)
            ?? throw new NotFoundException("Позиция корзины не найдена.");

        await _cartItemRepository.DeleteAsync(existingItem.ProductId, cart.Id, cancellationToken);
        cart.Items.Remove(existingItem);
        return cart;
    }

    public async Task<Cart> UpdateCartItemAsync(
        long userId,
        long productId,
        double quantity,
        CancellationToken cancellationToken = default)
    {
        ValidateQuantity(quantity);

        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        var existingItem = cart.Items.SingleOrDefault(x => x.ProductId == productId)
            ?? throw new NotFoundException("Позиция корзины не найдена.");

        existingItem.Quantity = quantity;
        await _cartItemRepository.UpdateAsync(existingItem, cancellationToken);
        return cart;
    }

    public async Task<Cart> ClearCartAsync(long userId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        foreach (var item in cart.Items.ToArray())
        {
            await _cartItemRepository.DeleteAsync(item.ProductId, cart.Id, cancellationToken);
        }

        cart.Clear();
        return cart;
    }

    private async Task<Cart> GetOrCreateCartAsync(long userId, CancellationToken cancellationToken)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = await _cartRepository.AddAsync(
                new Cart
                {
                    UserId = userId,
                    CreatedAtUtc = _clock.UtcNow
                },
                cancellationToken);
        }

        cart.Items = (await _cartItemRepository.GetByCartIdAsync(cart.Id, cancellationToken)).ToList();
        return cart;
    }

    private static void ValidateQuantity(double quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationException("Количество должно быть больше нуля.");
        }
    }
}
