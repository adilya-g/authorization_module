using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ProductService.Database;
using ProductService.Repositories;
using ProductService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("ProductsDb")));

builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService.Services.Implementations.ProductService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();