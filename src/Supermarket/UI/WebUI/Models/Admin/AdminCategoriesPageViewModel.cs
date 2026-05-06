namespace Supermarket.WebUI.Models.Admin;

public sealed class AdminCategoriesPageViewModel
{
    public IReadOnlyCollection<CategoryItemViewModel> Items { get; init; } = Array.Empty<CategoryItemViewModel>();

    public CategoryEditViewModel EditForm { get; init; } = new();
}
