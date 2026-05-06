using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Orders;

public sealed class CreateOrderFormViewModel
{
    [Required]
    [Display(Name = "Магазин")]
    public long StoreId { get; set; }

    [Required]
    [Display(Name = "Адрес")]
    public long AddressId { get; set; }

    [Required]
    [Display(Name = "Способ получения")]
    public DeliveryTypeOption DeliveryType { get; set; } = DeliveryTypeOption.Courier;
}
