using ProductService.DTOs;
using ProductService.Services.Interfaces;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace ProductService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    IProductService productService,
    ILogger<ProductsController> _logger
) : ControllerBase
{
    [HttpGet("{id}")]
    public async Task<IActionResult> GetProductById([FromRoute] Guid id)
    {
        _logger.LogInformation("Запрос API: получение продукта по ID: {ProductId}", id);

        var product = await productService.GetProductByIdAsync(id);
        if (product is null)
        {
            _logger.LogWarning("Продукт с ID {ProductId} не найден", id);
            return NotFound(new { message = "Продукт не найден" });
        }

        var result = ProductResponseDto.FromEntity(product);
        return new JsonResult(result);
    }

    [HttpGet("category/{category}")]
    public async Task<IActionResult> GetProductsByCategory([FromRoute][Required] string category)
    {
        _logger.LogInformation("Запрос API: получение продуктов по категории: {Category}", category);

        var midResult = await productService.GetProductsByCategoryAsync(category);
        var result = midResult.Select(ProductResponseDto.FromEntity).ToList();
        
        return new JsonResult(result);
    }

    [HttpGet("by-ids")]
    public async Task<IActionResult> GetProductsByIds([FromQuery][Required] List<Guid> ids)
    {
        _logger.LogInformation("Запрос API: получение продуктов по списку ID (Количество: {Count})", ids.Count);

        var midResult = await productService.GetProductsByIdsAsync(ids);
        var result = midResult.Select(ProductResponseDto.FromEntity).ToList();
        
        return new JsonResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] ProductCreateDto createDto)
    {
        _logger.LogInformation("Попытка создания нового продукта: {ProductName}", createDto.Name);

        try
        {
            var product = createDto.MapToEntity();
            var createdProduct = await productService.CreateProductAsync(product);
            
            _logger.LogInformation("Продукт {ProductName} успешно создан с ID: {ProductId}", createdProduct.Name, createdProduct.Id);
            
            // CreatedAtAction возвращает статус 201 и ссылку на созданный ресурс
            return CreatedAtAction(
                nameof(GetProductById), 
                new { id = createdProduct.Id }, 
                ProductResponseDto.FromEntity(createdProduct)
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Ошибка валидации при создании продукта: {Error}", ex.Message);
            return new BadRequestObjectResult(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при создании продукта {ProductName}", createDto.Name);
            return StatusCode(500, "Внутренняя ошибка сервера при создании продукта");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct([FromRoute] Guid id, [FromBody] ProductUpdateDto updateDto)
    {
        _logger.LogInformation("Запрос на обновление продукта с ID: {ProductId}", id);

        if (id != updateDto.Id)
        {
            _logger.LogWarning("Несоответствие ID: в пути {PathId}, в теле запроса {BodyId}", id, updateDto.Id);
            return new BadRequestObjectResult(new { message = "ID в пути и в теле запроса не совпадают" });
        }

        try
        {
            var product = updateDto.MapToEntity();
            await productService.UpdateProductAsync(product);
            
            _logger.LogInformation("Продукт {ProductId} успешно обновлен", id);
            return Ok(new { message = "Продукт обновлен" });
        }
        catch (KeyNotFoundException)
        {
            _logger.LogWarning("Не удалось обновить продукт: ID {ProductId} не найден", id);
            return NotFound(new { message = "Продукт не найден" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при обновлении продукта {ProductId}", id);
            return StatusCode(500, "Внутренняя ошибка сервера при обновлении продукта");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct([FromRoute] Guid id)
    {
        _logger.LogInformation("Запрос на удаление продукта с ID: {ProductId}", id);

        var result = await productService.DeleteProductAsync(id);
        
        if (result)
        {
            _logger.LogInformation("Продукт с ID {ProductId} успешно удален", id);
            return Ok(new { message = "Продукт удален" });
        }

        _logger.LogWarning("Попытка удаления несуществующего продукта с ID: {ProductId}", id);
        return NotFound(new { message = "Продукт не найден" });
    }
}