namespace ProductService.Services.Interfaces;

using ProductService.Entities;

public interface IProductService
{
    Task<Product> CreateProductAsync(Product product, CancellationToken ct = default);
    Task<bool> DeleteProductAsync(Guid productId, CancellationToken ct = default);
    Task<Product?> GetProductByIdAsync(Guid productId, CancellationToken ct = default);
    Task<List<Product>> GetProductsByCategoryAsync(string category, CancellationToken ct = default);
    Task<List<Product>> GetProductsByIdsAsync(IEnumerable<Guid> productIds, CancellationToken ct = default);
    Task<Product> UpdateProductAsync(Product product, CancellationToken ct = default);
}