namespace Supermarket.Domain.Exceptions;

public sealed class OrderExpiredException : DomainException
{
    public OrderExpiredException(long orderId, DateTime payBeforeUtc)
        : base($"Заказ {orderId} неактивен: время оплаты истекло в {payBeforeUtc:O}.")
    {
        OrderId = orderId;
        PayBeforeUtc = payBeforeUtc;
    }

    public long OrderId { get; }

    public DateTime PayBeforeUtc { get; }
}
