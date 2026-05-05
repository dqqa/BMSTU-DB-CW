using Supermarket.Domain.Abstractions;

namespace Supermarket.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
