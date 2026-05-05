using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface ICategoryService
{
    Task<Category> GetCategoryByIdAsync(long categoryId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<Category> CreateCategoryAsync(string name, CancellationToken cancellationToken = default);

    Task<Category> UpdateCategoryAsync(long categoryId, string name, CancellationToken cancellationToken = default);

    Task DeleteCategoryAsync(long categoryId, CancellationToken cancellationToken = default);
}
