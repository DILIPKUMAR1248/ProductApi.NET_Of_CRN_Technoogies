using ProductApi.Domain.Entities;

namespace ProductApi.Application.Interfaces;

public interface IUnitOfWork
{
    IProductRepository Products { get; }
    IRepository<Item> Items { get; }
    IRepository<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
