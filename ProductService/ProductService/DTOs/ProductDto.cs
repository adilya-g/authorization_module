using System.ComponentModel.DataAnnotations;
using ProductService.Entities;

namespace ProductService.DTOs;

public class ProductCreateDto
{
    [Required(ErrorMessage = "Название продукта обязательно")]
    [MaxLength(256, ErrorMessage = "Название не может быть длиннее 256 символов")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Цена должна быть больше нуля")]
    public decimal Price { get; set; }

    [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Количество на складе не может быть отрицательным")]
    public int StockQuantity { get; set; }

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public Product MapToEntity() => new Product
    {
        Id = Guid.NewGuid(),
        Name = this.Name,
        Description = this.Description ?? string.Empty,
        Price = this.Price,
        StockQuantity = this.StockQuantity,
        Category = this.Category
    };
}

public class ProductUpdateDto
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(256)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public Product MapToEntity() => new Product
    {
        Id = this.Id,
        Name = this.Name,
        Description = this.Description ?? string.Empty,
        Price = this.Price,
        StockQuantity = this.StockQuantity,
        Category = this.Category
    };
}