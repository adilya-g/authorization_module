using Microsoft.EntityFrameworkCore;
using ProductService.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProductService.Entities;

namespace ProductService.Database;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) 
    { 
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(e =>
        {
            e.HasKey(p => p.Id);
            
            e.Property(p => p.Id).ValueGeneratedOnAdd();

            e.Property(p => p.Name).HasMaxLength(256).IsRequired();
            e.Property(p => p.Description).HasMaxLength(2000);
            e.Property(p => p.Category).HasMaxLength(100);

            e.Property(p => p.Price).HasPrecision(18, 2).IsRequired();

            e.HasIndex(p => p.Category);
            
            e.HasIndex(p => p.Name);
        });
    }
}