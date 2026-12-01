using Microsoft.EntityFrameworkCore;
using ProductService.Database;
using ProductService.Entities;

namespace ProductService.Repositories;

public class ProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db) => _db = db;

    public async Task AddProductAsync(Product product, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        product.CreatedAt ??= now;
        product.UpdatedAt ??= now;

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> RemoveProductAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null) return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task UpdateProductAsync(Product product, CancellationToken ct = default)
    {
        product.UpdatedAt = DateTime.UtcNow;
        _db.Products.Update(product);
        await _db.SaveChangesAsync(ct);
    }

    public Task<Product?> FindProductByIdAsync(Guid productId, CancellationToken ct = default)
        => _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);

    public Task<List<Product>> GetProductsByCategoryAsync(string category, CancellationToken ct = default)
        => _db.Products
              .Where(p => p.Category == category)
              .AsNoTracking()
              .ToListAsync(ct);

    public Task<List<Product>> GetProductsByCreatedPeriodAsync(DateTime start, DateTime end, CancellationToken ct = default)
        => _db.Products
              .Where(p => p.CreatedAt >= start && p.CreatedAt <= end)
              .AsNoTracking()
              .ToListAsync(ct);

    public Task<List<Product>> GetProductsByUpdatedPeriodAsync(DateTime start, DateTime end, CancellationToken ct = default)
        => _db.Products
              .Where(p => p.UpdatedAt >= start && p.UpdatedAt <= end)
              .AsNoTracking()
              .ToListAsync(ct);

    public Task<List<Product>> GetProductsByIdsAsync(IEnumerable<Guid> productIds, CancellationToken ct = default)
    {
        if (productIds == null || !productIds.Any())
            return Task.FromResult(new List<Product>());

        return _db.Products
                  .Where(p => productIds.Contains(p.Id))
                  .AsNoTracking()
                  .ToListAsync(ct);
    }
}