namespace Supermarket.TechnologicalUI;

public sealed record DemoSeedSnapshot(
    long AdminUserId,
    long CustomerUserId,
    long CustomerAddressId,
    long ManagerUserId,
    long ManagerId,
    long CourierUserId,
    long CourierId,
    long StoreId,
    long CategoryId,
    long MilkProductId,
    long JuiceProductId);
