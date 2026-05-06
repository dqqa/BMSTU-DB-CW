using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class ManagerService : IManagerService
{
    private readonly IAddressRepository _addressRepository;
    private readonly ICourierRepository _courierRepository;
    private readonly IManagerRepository _managerRepository;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IUserRepository _userRepository;

    public ManagerService(
        IAddressRepository addressRepository,
        ICourierRepository courierRepository,
        IManagerRepository managerRepository,
        IOrderItemRepository orderItemRepository,
        IOrderRepository orderRepository,
        IStoreRepository storeRepository,
        IUserRepository userRepository)
    {
        _addressRepository = addressRepository;
        _courierRepository = courierRepository;
        _managerRepository = managerRepository;
        _orderItemRepository = orderItemRepository;
        _orderRepository = orderRepository;
        _storeRepository = storeRepository;
        _userRepository = userRepository;
    }

    public async Task<Manager> GetManagerByIdAsync(long managerId, CancellationToken cancellationToken = default) =>
        await _managerRepository.GetByIdAsync(managerId, cancellationToken)
            ?? throw new NotFoundException("Менеджер не найден.");

    public async Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

        return await _managerRepository.GetByStoreIdAsync(storeId, cancellationToken);
    }

    public async Task<Manager> CreateManagerAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        await ValidateManagerAsync(manager, cancellationToken);
        if (manager.HiredAtUtc == default)
        {
            manager.HiredAtUtc = DateTime.UtcNow;
        }

        return await _managerRepository.AddAsync(manager, cancellationToken);
    }

    public async Task<Manager> UpdateManagerAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        _ = await GetManagerByIdAsync(manager.Id, cancellationToken);
        await ValidateManagerAsync(manager, cancellationToken);
        await _managerRepository.UpdateAsync(manager, cancellationToken);
        return manager;
    }

    public async Task<IReadOnlyCollection<DeliveryOrderDto>> GetStoreDeliveryOrdersAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        await EnsureStoreExistsAsync(storeId, cancellationToken);

        var orders = await LoadOrdersByStoreAsync(storeId, cancellationToken);
        var deliveryOrders = orders
            .Where(x => x.DeliveryType == DeliveryType.Courier)
            .Where(x => x.Status is OrderStatus.Confirmed or OrderStatus.Preparing or OrderStatus.OutForDelivery)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        return await MapDeliveryOrdersAsync(deliveryOrders, cancellationToken);
    }

    public async Task<Order> AssignCourierToStoreOrderAsync(
        long storeId,
        long courierId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        await EnsureStoreExistsAsync(storeId, cancellationToken);
        _ = await _courierRepository.GetByIdAsync(courierId, cancellationToken)
            ?? throw new NotFoundException("Курьер не найден.");

        var order = await LoadStoreOrderAsync(storeId, orderId, cancellationToken);
        if (order.DeliveryType != DeliveryType.Courier)
        {
            throw new ValidationException("Курьера можно назначить только на заказ с доставкой.");
        }

        if (order.Status is not OrderStatus.Confirmed and not OrderStatus.Preparing)
        {
            throw new ValidationException("Курьера можно назначить только на подтвержденный или собираемый заказ.");
        }

        order.CourierId = courierId;
        order.Status = OrderStatus.OutForDelivery;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    public async Task<Order> CompleteStoreDeliveryAsync(
        long storeId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await LoadStoreOrderAsync(storeId, orderId, cancellationToken);
        if (order.Status != OrderStatus.OutForDelivery)
        {
            throw new ValidationException("Завершить можно только заказ в статусе «В доставке».");
        }

        order.Status = OrderStatus.Delivered;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    private async Task ValidateManagerAsync(Manager manager, CancellationToken cancellationToken)
    {
        _ = await _userRepository.GetByIdAsync(manager.UserId, cancellationToken)
            ?? throw new NotFoundException("Пользователь менеджера не найден.");

        await EnsureStoreExistsAsync(manager.StoreId, cancellationToken);
    }

    private async Task EnsureStoreExistsAsync(long storeId, CancellationToken cancellationToken)
    {
        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");
    }

    private async Task<Order> LoadStoreOrderAsync(long storeId, long orderId, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        if (order.StoreId != storeId)
        {
            throw new ValidationException("Заказ не относится к магазину менеджера.");
        }

        order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        return order;
    }

    private async Task<IReadOnlyCollection<Order>> LoadOrdersByStoreAsync(long storeId, CancellationToken cancellationToken)
    {
        var orders = await _orderRepository.GetByStoreIdAsync(storeId, cancellationToken);
        foreach (var order in orders)
        {
            order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        }

        return orders;
    }

    private async Task<IReadOnlyCollection<DeliveryOrderDto>> MapDeliveryOrdersAsync(
        IReadOnlyCollection<Order> orders,
        CancellationToken cancellationToken)
    {
        if (orders.Count == 0)
        {
            return Array.Empty<DeliveryOrderDto>();
        }

        var store = await _storeRepository.GetByIdAsync(orders.First().StoreId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");
        var addressesById = await LoadAddressesByIdAsync(orders.Select(x => x.AddressId), cancellationToken);

        return orders.Select(order =>
        {
            var customerAddress = addressesById.TryGetValue(order.AddressId, out var address)
                ? address.DisplayText
                : "<адрес не найден>";

            return new DeliveryOrderDto(
                order.Id,
                order.UserId,
                order.StoreId,
                store.Address,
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
