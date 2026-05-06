using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Profile;

public sealed class UpdateContactInfoViewModel
{
    [Required]
    [Display(Name = "ФИО")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    public string? Phone { get; set; }
}
