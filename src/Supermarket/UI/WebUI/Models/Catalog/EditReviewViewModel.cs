using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Catalog;

public sealed class EditReviewViewModel
{
    public long ProductId { get; set; }

    [Range(1, 5)]
    [Display(Name = "Оценка")]
    public int Rating { get; set; } = 5;

    [Required]
    [Display(Name = "Текст отзыва")]
    public string Text { get; set; } = string.Empty;
}
