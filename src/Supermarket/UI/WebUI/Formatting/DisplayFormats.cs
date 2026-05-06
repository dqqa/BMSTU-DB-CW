using Supermarket.Domain.Enums;

namespace Supermarket.WebUI.Formatting;

public static class DisplayFormats
{
    public const string Kilograms = "кг";
    public const string Pieces = "шт";

    public static string NormalizeUnit(string? units)
    {
        if (string.Equals(units, Kilograms, StringComparison.OrdinalIgnoreCase))
        {
            return Kilograms;
        }

        return Pieces;
    }

    public static bool AllowsFractionalQuantity(string? units) =>
        string.Equals(NormalizeUnit(units), Kilograms, StringComparison.Ordinal);

    public static string FormatMoney(decimal amount) =>
        $"{amount:F2} руб.";

    public static string FormatQuantity(double quantity, string? units)
    {
        var normalized = NormalizeUnit(units);
        return AllowsFractionalQuantity(normalized)
            ? $"{quantity:F2} {normalized}"
            : $"{quantity:F0} {normalized}";
    }

    public static string QuantityStep(string? units) =>
        AllowsFractionalQuantity(units) ? "0.01" : "1";

    public static string QuantityMin(string? units) =>
        AllowsFractionalQuantity(units) ? "0.01" : "1";

    public static string QuantityValue(double quantity, string? units) =>
        AllowsFractionalQuantity(units)
            ? quantity.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
            : quantity.ToString("F0", System.Globalization.CultureInfo.InvariantCulture);

    public static string FormatOrderStatus(string? status) =>
        status switch
        {
            nameof(OrderStatus.Pending) => "Ожидает подтверждения",
            nameof(OrderStatus.Confirmed) => "Подтвержден",
            nameof(OrderStatus.Preparing) => "Сборка",
            nameof(OrderStatus.OutForDelivery) => "В доставке",
            nameof(OrderStatus.Delivered) => "Доставлен",
            nameof(OrderStatus.Cancelled) => "Отменен",
            _ => status ?? string.Empty
        };

    public static string FormatDeliveryType(string? deliveryType) =>
        deliveryType switch
        {
            nameof(DeliveryType.Courier) => "Курьер",
            nameof(DeliveryType.Pickup) => "Самовывоз",
            _ => deliveryType ?? string.Empty
        };

    public static string FormatRole(string? role) =>
        role switch
        {
            nameof(UserRole.Guest) => "Гость",
            nameof(UserRole.User) => "Покупатель",
            nameof(UserRole.Manager) => "Менеджер",
            nameof(UserRole.Administrator) => "Администратор",
            "Customer" => "Покупатель",
            "Courier" => "Курьер",
            _ => role ?? string.Empty
        };
}
