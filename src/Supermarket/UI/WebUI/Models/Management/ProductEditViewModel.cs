using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Management;

public sealed class ProductEditViewModel
{
    public long Id { get; set; }

    [Display(Name = "Категория")]
    [Range(1, long.MaxValue, ErrorMessage = "Выберите категорию.")]
    public long CategoryId { get; set; }

    [Display(Name = "Название товара")]
    [Required(ErrorMessage = "Введите название товара.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Цена")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Цена должна быть больше нуля.")]
    public decimal Price { get; set; }

    [Display(Name = "Единицы измерения")]
    [Required(ErrorMessage = "Введите единицы измерения.")]
    public string Units { get; set; } = string.Empty;

    [Display(Name = "Скидка, %")]
    [Range(typeof(decimal), "0", "100", ErrorMessage = "Скидка должна быть от 0 до 100.")]
    public decimal Discount { get; set; }
}
