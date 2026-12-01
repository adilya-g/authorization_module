using ProductService.Entities;
using ProductService.Repositories;
using ProductService.Services.Interfaces;

namespace ProductService.Services.Implementations;

public class ProductService : IProductService
{
    private readonly ProductRepository _repository;

    public ProductService(ProductRepository repository) => _repository = repository;

    public async Task<Product> CreateProductAsync(Product product, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(product.Name))
            throw new ArgumentException("Название продукта обязательно.", nameof(product.Name));
        
        if (product.Price <= 0)
            throw new ArgumentException("Цена продукта должна быть больше нуля.", nameof(product.Price));

        await _repository.AddProductAsync(product, ct);
        return product;
    }

    public async Task<bool> DeleteProductAsync(Guid productId, CancellationToken ct = default)
    {
        var exists = await _repository.FindProductByIdAsync(productId, ct);
        if (exists is null) return false;

        return await _repository.RemoveProductAsync(productId, ct);
    }

    public Task<Product?> GetProductByIdAsync(Guid productId, CancellationToken ct = default)
        => _repository.FindProductByIdAsync(productId, ct);

    public Task<List<Product>> GetProductsByCategoryAsync(string category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Категория не может быть пустой.", nameof(category));

        return _repository.GetProductsByCategoryAsync(category, ct);
    }

    public Task<List<Product>> GetProductsByIdsAsync(IEnumerable<Guid> productIds, CancellationToken ct = default)
        => _repository.GetProductsByIdsAsync(productIds, ct);

    public async Task<Product> UpdateProductAsync(Product product, CancellationToken ct = default)
    {
        var existing = await _repository.FindProductByIdAsync(product.Id, ct);
        if (existing is null)
            throw new KeyNotFoundException($"Продукт с ID {product.Id} не найден.");

        existing.Name = product.Name;
        existing.Description = product.Description;
        existing.Category = product.Category;
        existing.Price = product.Price;
        existing.StockQuantity = product.StockQuantity;
        await _repository.UpdateProductAsync(existing, ct);
        
        return existing;
    }
}