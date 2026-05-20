using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly SupermarketDbContext _dbContext;

    public OrderRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        ValidateEntity(order, nameof(order));

        var entity = order.ToEntity();
        await _dbContext.Orders.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        entity.Items = [];
        return entity.ToDomain();
    }

    public async Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(orderId, nameof(orderId));

        var entity = await _dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Order>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        return await _dbContext.Orders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Order>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        return await _dbContext.Orders
            .AsNoTracking()
            .Where(x => x.StoreId == storeId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Order>> GetByDeliveryTypeAndStatusesAsync(
        DeliveryType deliveryType,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default)
    {
        if (statuses.Count == 0)
        {
            return [];
        }

        return await _dbContext.Orders
            .AsNoTracking()
            .Where(x => x.DeliveryType == deliveryType && statuses.Contains(x.Status))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Order>> GetByCourierIdAndStatusesAsync(
        long courierId,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(courierId, nameof(courierId));

        if (statuses.Count == 0)
        {
            return [];
        }

        return await _dbContext.Orders
            .AsNoTracking()
            .Where(x => x.CourierId == courierId && statuses.Contains(x.Status))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        ValidateEntity(order, nameof(order));
        ValidatePositiveId(order.Id, nameof(order.Id));

        var entity = await _dbContext.Orders.SingleOrDefaultAsync(x => x.Id == order.Id, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        entity.UserId = order.UserId;
        entity.StoreId = order.StoreId;
        entity.AddressId = order.AddressId;
        entity.CourierId = order.CourierId;
        entity.Status = order.Status;
        entity.DeliveryType = order.DeliveryType;
        entity.CreatedAtUtc = order.CreatedAtUtc;
        entity.PayBeforeUtc = order.PayBeforeUtc;
        entity.DeliverAtUtc = order.DeliverAtUtc;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}

public sealed class OrderItemRepository : IOrderItemRepository
{
    private readonly SupermarketDbContext _dbContext;

    public OrderItemRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrderItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(itemId, nameof(itemId));

        var entity = await _dbContext.OrderItems
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<OrderItem>> GetByOrderIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(orderId, nameof(orderId));

        return await _dbContext.OrderItems
            .AsNoTracking()
            .Where(x => x.OrderId == orderId)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<OrderItem>> GetByOrderIdsAsync(
        IReadOnlyCollection<long> orderIds,
        CancellationToken cancellationToken = default)
    {
        if (orderIds.Count == 0)
        {
            return [];
        }

        return await _dbContext.OrderItems
            .AsNoTracking()
            .Where(x => orderIds.Contains(x.OrderId))
            .OrderBy(x => x.OrderId)
            .ThenBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        ValidateEntity(item, nameof(item));

        var entity = item.ToEntity();
        await _dbContext.OrderItems.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        ValidateEntity(item, nameof(item));
        ValidatePositiveId(item.Id, nameof(item.Id));

        var entity = await _dbContext.OrderItems.SingleOrDefaultAsync(x => x.Id == item.Id, cancellationToken)
            ?? throw new NotFoundException("Позиция заказа не найдена.");

        entity.OrderId = item.OrderId;
        entity.ProductId = item.ProductId;
        entity.ProductName = item.ProductName;
        entity.Quantity = item.Quantity;
        entity.UnitPrice = item.UnitPrice;
        entity.Discount = item.Discount;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
