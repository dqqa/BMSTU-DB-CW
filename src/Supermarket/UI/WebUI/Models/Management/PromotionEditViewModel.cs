using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Management;

public sealed class PromotionEditViewModel
{
    public long Id { get; set; }

    [Display(Name = "Название акции")]
    [Required(ErrorMessage = "Введите название акции.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Required(ErrorMessage = "Введите описание акции.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Текст бейджа")]
    [Required(ErrorMessage = "Введите текст бейджа.")]
    public string BadgeText { get; set; } = string.Empty;

    [Display(Name = "Начало акции")]
    public DateTime StartsAtLocal { get; set; }

    [Display(Name = "Окончание акции")]
    public DateTime EndsAtLocal { get; set; }

    public List<long> SelectedProductIds { get; set; } = [];
}
