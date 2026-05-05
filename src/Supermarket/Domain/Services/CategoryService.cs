using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<Category> GetCategoryByIdAsync(long categoryId, CancellationToken cancellationToken = default) =>
        await _categoryRepository.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new NotFoundException("Категория не найдена.");

    public Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        _categoryRepository.GetCategoriesAsync(cancellationToken);

    public async Task<Category> CreateCategoryAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        return await _categoryRepository.AddAsync(new Category { Name = normalizedName }, cancellationToken);
    }

    public async Task<Category> UpdateCategoryAsync(long categoryId, string name, CancellationToken cancellationToken = default)
    {
        var category = await GetCategoryByIdAsync(categoryId, cancellationToken);
        category.Name = NormalizeName(name);
        await _categoryRepository.UpdateAsync(category, cancellationToken);
        return category;
    }

    public async Task DeleteCategoryAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        _ = await GetCategoryByIdAsync(categoryId, cancellationToken);
        await _categoryRepository.DeleteAsync(categoryId, cancellationToken);
    }

    private static string NormalizeName(string name)
    {
        var normalized = name.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ValidationException("Название категории обязательно.");
        }

        return normalized;
    }
}
