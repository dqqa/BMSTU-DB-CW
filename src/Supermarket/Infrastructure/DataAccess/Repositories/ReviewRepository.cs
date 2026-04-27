using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class ReviewRepository : IReviewRepository
{
    private readonly SupermarketDbContext _dbContext;

    public ReviewRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(reviewId, nameof(reviewId));

        var entity = await _dbContext.Reviews
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == reviewId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));

        return await _dbContext.Reviews
            .AsNoTracking()
            .Where(x => x.ProductId == productId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Review?> GetByUserAndProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));
        ValidatePositiveId(productId, nameof(productId));

        var entity = await _dbContext.Reviews
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default)
    {
        ValidateEntity(review, nameof(review));

        var entity = review.ToEntity();
        await _dbContext.Reviews.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Review review, CancellationToken cancellationToken = default)
    {
        ValidateEntity(review, nameof(review));
        ValidatePositiveId(review.Id, nameof(review.Id));

        var entity = await _dbContext.Reviews.SingleOrDefaultAsync(x => x.Id == review.Id, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        entity.UserId = review.UserId;
        entity.ProductId = review.ProductId;
        entity.Text = review.Text;
        entity.Rating = review.Rating;
        entity.CreatedAtUtc = review.CreatedAtUtc;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(reviewId, nameof(reviewId));

        var entity = await _dbContext.Reviews.SingleOrDefaultAsync(x => x.Id == reviewId, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        _dbContext.Reviews.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
