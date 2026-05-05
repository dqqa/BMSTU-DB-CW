using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class CourierService : ICourierService
{
    private readonly ICourierRepository _courierRepository;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IOrderRepository _orderRepository;

    public CourierService(
        ICourierRepository courierRepository,
        IOrderItemRepository orderItemRepository,
        IOrderRepository orderRepository)
    {
        _courierRepository = courierRepository;
        _orderItemRepository = orderItemRepository;
        _orderRepository = orderRepository;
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
            throw new ValidationException("Курьер может выставлять только статусы OutForDelivery и Delivered.");
        }

        var order = await LoadOrderAsync(orderId, cancellationToken);
        if (status == OrderStatus.Delivered && order.Status != OrderStatus.OutForDelivery)
        {
            throw new ValidationException("Доставить можно только заказ в статусе OutForDelivery.");
        }

        order.Status = status;
        await _orderRepository.UpdateAsync(order, cancellationToken);
        return order;
    }

    private async Task<Order> LoadOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        return order;
    }
}
