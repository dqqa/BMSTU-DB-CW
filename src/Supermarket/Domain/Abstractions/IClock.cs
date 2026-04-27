namespace Supermarket.Domain.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}
