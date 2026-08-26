using Microsoft.EntityFrameworkCore;
using ProductApi.Application.Interfaces;
using ProductApi.Domain.Entities;

namespace ProductApi.Infrastructure.Data.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Product?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
}
