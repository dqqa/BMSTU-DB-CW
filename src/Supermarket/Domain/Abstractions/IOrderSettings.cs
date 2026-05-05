namespace Supermarket.Domain.Abstractions;

public interface IOrderSettings
{
    TimeSpan PaymentTimeout { get; }
}
