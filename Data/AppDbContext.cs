using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Supplier)
            .WithMany(s => s.Products)
            .HasForeignKey(p => p.SupplierId);
    
        modelBuilder.Entity<Supplier>().HasData(
            new Supplier { Id = 1, Name = "Supplier1", Address = "Address of Supplier 1"},
            new Supplier { Id = 2, Name = "Supplier2", Address = "Address of Supplier 2"}
        );

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Banana", Price = 5.00m, Stock = 2, SupplierId = 1},
            new Product { Id = 2, Name = "Apple", Price = 7.00m, Stock = 5, SupplierId = 2},
            new Product { Id = 3, Name = "Orange", Price = 8.00m, Stock = 10, SupplierId = 1}
        );
    }


}
