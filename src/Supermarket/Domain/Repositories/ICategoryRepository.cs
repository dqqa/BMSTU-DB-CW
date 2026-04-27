using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(long categoryId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default);

    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);

    Task DeleteAsync(long categoryId, CancellationToken cancellationToken = default);
}
