using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Management;

public sealed class InventoryEditViewModel
{
    [Display(Name = "Товар")]
    [Range(1, long.MaxValue, ErrorMessage = "Выберите товар.")]
    public long ProductId { get; set; }

    [Display(Name = "Количество")]
    [Range(typeof(double), "0.01", "1.7976931348623157E+308", ErrorMessage = "Количество должно быть больше нуля.")]
    public double Quantity { get; set; }
}
