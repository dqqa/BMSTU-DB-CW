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
}
