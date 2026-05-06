using System.ComponentModel.DataAnnotations;

namespace Supermarket.WebUI.Models.Admin;

public sealed class CategoryEditViewModel
{
    public long Id { get; set; }

    [Required]
    [Display(Name = "Название категории")]
    public string Name { get; set; } = string.Empty;
}
