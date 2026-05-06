using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Admin;

public sealed class StoreEditViewModel
{
    public long Id { get; set; }

    [Required]
    [Display(Name = "Адрес")]
    public string Address { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000")]
    [Display(Name = "Площадь")]
    public decimal Area { get; set; }

    [Required]
    [Display(Name = "Телефон")]
    public string PhoneNumber { get; set; } = string.Empty;
}
