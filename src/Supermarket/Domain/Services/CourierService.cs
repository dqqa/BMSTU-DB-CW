using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class CourierService : ICourierService
{
    private readonly ICourierRepository _courierRepository;
    private readonly IAddressRepository _addressRepository;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IStoreRepository _storeRepository;

    public CourierService(
        IAddressRepository addressRepository,
        ICourierRepository courierRepository,
        IOrderItemRepository orderItemRepository,
        IOrderRepository orderRepository,
        IStoreRepository storeRepository)
    {
        _addressRepository = addressRepository;
        _courierRepository = courierRepository;
        _orderItemRepository = orderItemRepository;
        _orderRepository = orderRepository;
        _storeRepository = storeRepository;
    }

    public async Task<Courier> GetCourierByIdAsync(long courierId, CancellationToken cancellationToken = default) =>
        await _courierRepository.GetByIdAsync(courierId, cancellationToken)
            ?? throw new NotFoundException("Курьер не найден.");

    public Task<IReadOnlyCollection<Courier>> GetAvailableCouriersAsync(
        long storeId,
        CancellationToken cancellationToken = default) =>
        _courierRepository.GetCouriersAsync(cancellationToken);

    public async Task<Order> AssignCourierToOrderAsync(
        long courierId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        _ = await GetCourierByIdAsync(courierId, cancellationToken);
        var order = await LoadOrderAsync(orderId, cancellationToken);

        if (order.DeliveryType != DeliveryType.Courier)
        {
            throw new ValidationException("Назначить курьера можно только на заказ с доставкой курьером.");
        }

        if (order.Status is not OrderStatus.Preparing and not OrderStatus.Confirmed)
        {
            throw new ValidationException("Назначить курьера можно только на подтвержденный или собираемый заказ.");
        }

        order.CourierId = courierId;
        order.Status = OrderStatus.OutForDelivery;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    public async Task<Order> UpdateDeliveryStatusAsync(
        long orderId,
        OrderStatus status,
        CancellationToken cancellationToken = default)
    {
        if (status is not OrderStatus.OutForDelivery and not OrderStatus.Delivered)
        {
            throw new ValidationException("Курьер может выставлять только статусы «В доставке» и «Доставлен».");
        }

        var order = await LoadOrderAsync(orderId, cancellationToken);
        if (status == OrderStatus.Delivered && order.Status != OrderStatus.OutForDelivery)
        {
            throw new ValidationException("Доставить можно только заказ в статусе «В доставке».");
        }

        order.Status = status;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    public async Task<Order> CompleteOwnDeliveryAsync(
        long courierId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        _ = await GetCourierByIdAsync(courierId, cancellationToken);
        var order = await LoadOrderAsync(orderId, cancellationToken);

        if (order.CourierId != courierId)
        {
            throw new ValidationException("Курьер не назначен на этот заказ.");
        }

        if (order.Status != OrderStatus.OutForDelivery)
        {
            throw new ValidationException("Доставить можно только заказ в статусе «В доставке».");
        }

        order.Status = OrderStatus.Delivered;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    public async Task<IReadOnlyCollection<DeliveryOrderDto>> GetAvailableDeliveryOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        var availableOrders = (await _orderRepository.GetByDeliveryTypeAndStatusesAsync(
                DeliveryType.Courier,
                [OrderStatus.Confirmed, OrderStatus.Preparing],
                cancellationToken))
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        await LoadOrderItemsAsync(availableOrders, cancellationToken);
        return await MapDeliveryOrdersAsync(availableOrders, cancellationToken);
    }

    public async Task<IReadOnlyCollection<DeliveryOrderDto>> GetActiveDeliveryOrdersAsync(
        long courierId,
        CancellationToken cancellationToken = default)
    {
        _ = await GetCourierByIdAsync(courierId, cancellationToken);

        var activeOrders = (await _orderRepository.GetByCourierIdAndStatusesAsync(
                courierId,
                [OrderStatus.OutForDelivery],
                cancellationToken))
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        await LoadOrderItemsAsync(activeOrders, cancellationToken);
        return await MapDeliveryOrdersAsync(activeOrders, cancellationToken);
    }

    private async Task<Order> LoadOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        return order;
    }

    private async Task LoadOrderItemsAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
    {
        if (orders.Count == 0)
        {
            return;
        }

        var items = await _orderItemRepository.GetByOrderIdsAsync(orders.Select(x => x.Id).ToArray(), cancellationToken);
        var itemsByOrderId = items
            .GroupBy(x => x.OrderId)
            .ToDictionary(x => x.Key, x => (IReadOnlyCollection<OrderItem>)x.OrderBy(item => item.Id).ToArray());

        foreach (var order in orders)
        {
            order.Items = itemsByOrderId.TryGetValue(order.Id, out var orderItems)
                ? orderItems.ToList()
                : [];
        }
    }

    private async Task<IReadOnlyCollection<DeliveryOrderDto>> MapDeliveryOrdersAsync(
        IReadOnlyCollection<Order> orders,
        CancellationToken cancellationToken)
    {
        var storesById = (await _storeRepository.GetAllAsync(cancellationToken))
            .ToDictionary(x => x.Id);
        var addressesById = await LoadAddressesByIdAsync(orders.Select(x => x.AddressId), cancellationToken);

        return orders.Select(order =>
        {
            var storeAddress = storesById.TryGetValue(order.StoreId, out var store)
                ? store.Address
                : "<магазин не найден>";
            var customerAddress = addressesById.TryGetValue(order.AddressId, out var address)
                ? address.DisplayText
                : "<адрес не найден>";

            return new DeliveryOrderDto(
                order.Id,
                order.UserId,
                order.StoreId,
                storeAddress,
                order.AddressId,
                customerAddress,
                order.CourierId,
                order.DeliveryType,
                order.Status,
                order.CreatedAtUtc,
                order.Items.Sum(x => x.TotalPrice));
        }).ToArray();
    }

    private async Task<Dictionary<long, Address>> LoadAddressesByIdAsync(
        IEnumerable<long> addressIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, Address>();

        foreach (var addressId in addressIds.Distinct())
        {
            var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken);
            if (address is not null)
            {
                result[addressId] = address;
            }
        }

        return result;
    }
}
