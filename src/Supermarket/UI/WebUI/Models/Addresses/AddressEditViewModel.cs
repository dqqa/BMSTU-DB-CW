using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Addresses;

public sealed class AddressEditViewModel
{
    public long Id { get; set; }

    [Required]
    [Display(Name = "Город")]
    public string City { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Улица")]
    public string Street { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Дом")]
    public string House { get; set; } = string.Empty;

    [Display(Name = "Квартира")]
    public string? Apartment { get; set; }

    [Required]
    [Display(Name = "Почтовый индекс")]
    public string PostalCode { get; set; } = string.Empty;
}
