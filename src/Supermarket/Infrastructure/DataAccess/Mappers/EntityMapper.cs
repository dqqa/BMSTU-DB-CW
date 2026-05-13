using Supermarket.Domain.Entities;
using Supermarket.Infrastructure.DataAccess.Entities;

namespace Supermarket.Infrastructure.DataAccess.Mappers;

internal static class EntityMapper
{
    public static User ToDomain(this UserEntity entity) =>
        new()
        {
            Id = entity.Id,
            CreatedAtUtc = entity.CreatedAtUtc,
            FullName = entity.FullName,
            Email = entity.Email,
            Login = entity.Login,
            PasswordHash = entity.PasswordHash,
            Role = entity.Role,
            Phone = entity.Phone
        };

    public static UserEntity ToEntity(this User entity) =>
        new()
        {
            Id = entity.Id,
            CreatedAtUtc = entity.CreatedAtUtc,
            FullName = entity.FullName,
            Email = entity.Email,
            Login = entity.Login,
            PasswordHash = entity.PasswordHash,
            Role = entity.Role,
            Phone = entity.Phone
        };

    public static Address ToDomain(this AddressEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            City = entity.City,
            Street = entity.Street,
            House = entity.House,
            Apartment = entity.Apartment,
            PostalCode = entity.PostalCode
        };

    public static AddressEntity ToEntity(this Address entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            City = entity.City,
            Street = entity.Street,
            House = entity.House,
            Apartment = entity.Apartment,
            PostalCode = entity.PostalCode
        };

    public static Category ToDomain(this CategoryEntity entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name
        };

    public static CategoryEntity ToEntity(this Category entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name
        };

    public static Store ToDomain(this StoreEntity entity) =>
        new()
        {
            Id = entity.Id,
            Address = entity.Address,
            Area = entity.Area,
            PhoneNumber = entity.PhoneNumber
        };

    public static StoreEntity ToEntity(this Store entity) =>
        new()
        {
            Id = entity.Id,
            Address = entity.Address,
            Area = entity.Area,
            PhoneNumber = entity.PhoneNumber
        };

    public static Product ToDomain(this ProductEntity entity) =>
        new()
        {
            Id = entity.Id,
            CategoryId = entity.CategoryId,
            Name = entity.Name,
            Price = entity.Price,
            Units = entity.Units,
            Discount = entity.Discount,
            Promotions = entity.Promotions
                .Where(x => x.Promotion is not null)
                .Select(x => x.Promotion!.ToDomain())
                .ToList()
        };

    public static ProductEntity ToEntity(this Product entity) =>
        new()
        {
            Id = entity.Id,
            CategoryId = entity.CategoryId,
            Name = entity.Name,
            Price = entity.Price,
            Units = entity.Units,
            Discount = entity.Discount
        };

    public static Promotion ToDomain(this PromotionEntity entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            BadgeText = entity.BadgeText,
            StartsAtUtc = entity.StartsAtUtc,
            EndsAtUtc = entity.EndsAtUtc
        };

    public static PromotionEntity ToEntity(this Promotion entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            BadgeText = entity.BadgeText,
            StartsAtUtc = entity.StartsAtUtc,
            EndsAtUtc = entity.EndsAtUtc
        };

    public static StoreProduct ToDomain(this StoreProductEntity entity) =>
        new()
        {
            StoreId = entity.StoreId,
            ProductId = entity.ProductId,
            Quantity = entity.Quantity
        };

    public static StoreProductEntity ToEntity(this StoreProduct entity) =>
        new()
        {
            StoreId = entity.StoreId,
            ProductId = entity.ProductId,
            Quantity = entity.Quantity
        };

    public static Cart ToDomain(this CartEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            CreatedAtUtc = entity.CreatedAtUtc,
            Items = entity.Items.Select(ToDomain).ToList()
        };

    public static CartEntity ToEntity(this Cart entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            CreatedAtUtc = entity.CreatedAtUtc
        };

    public static CartItem ToDomain(this CartItemEntity entity) =>
        new()
        {
            Id = entity.Id,
            CartId = entity.CartId,
            ProductId = entity.ProductId,
            Quantity = entity.Quantity
        };

    public static CartItemEntity ToEntity(this CartItem entity) =>
        new()
        {
            Id = entity.Id,
            CartId = entity.CartId,
            ProductId = entity.ProductId,
            Quantity = entity.Quantity
        };

    public static Order ToDomain(this OrderEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            StoreId = entity.StoreId,
            AddressId = entity.AddressId,
            CourierId = entity.CourierId,
            Status = entity.Status,
            DeliveryType = entity.DeliveryType,
            CreatedAtUtc = entity.CreatedAtUtc,
            PayBeforeUtc = entity.PayBeforeUtc,
            DeliverAtUtc = entity.DeliverAtUtc,
            Items = entity.Items.Select(ToDomain).ToList()
        };

    public static OrderEntity ToEntity(this Order entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            StoreId = entity.StoreId,
            AddressId = entity.AddressId,
            CourierId = entity.CourierId,
            Status = entity.Status,
            DeliveryType = entity.DeliveryType,
            CreatedAtUtc = entity.CreatedAtUtc,
            PayBeforeUtc = entity.PayBeforeUtc,
            DeliverAtUtc = entity.DeliverAtUtc
        };

    public static OrderItem ToDomain(this OrderItemEntity entity) =>
        new()
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            ProductId = entity.ProductId,
            ProductName = entity.ProductName,
            Quantity = entity.Quantity,
            UnitPrice = entity.UnitPrice,
            Discount = entity.Discount
        };

    public static OrderItemEntity ToEntity(this OrderItem entity) =>
        new()
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            ProductId = entity.ProductId,
            ProductName = entity.ProductName,
            Quantity = entity.Quantity,
            UnitPrice = entity.UnitPrice,
            Discount = entity.Discount
        };

    public static Review ToDomain(this ReviewEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            ProductId = entity.ProductId,
            Text = entity.Text,
            Rating = entity.Rating,
            CreatedAtUtc = entity.CreatedAtUtc
        };

    public static ReviewEntity ToEntity(this Review entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            ProductId = entity.ProductId,
            Text = entity.Text,
            Rating = entity.Rating,
            CreatedAtUtc = entity.CreatedAtUtc
        };

    public static Courier ToDomain(this CourierEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId
        };

    public static CourierEntity ToEntity(this Courier entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId
        };

    public static Manager ToDomain(this ManagerEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            StoreId = entity.StoreId,
            HiredAtUtc = entity.HiredAtUtc
        };

    public static ManagerEntity ToEntity(this Manager entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            StoreId = entity.StoreId,
            HiredAtUtc = entity.HiredAtUtc
        };
}
