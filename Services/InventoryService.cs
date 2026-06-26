using Data;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Services.Dtos;

namespace Services;

public class InventoryService : IInventoryService
{
    private readonly AppDbContext _db;

    public InventoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ProductDto>> GetAllAsync()
    {
        return await _db.Products
            .Include(p => p.Supplier)
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await _db.Products
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

        return product is null ? null : ToDto(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Price = dto.Price,
            Stock = dto.Stock,
            SupplierId = dto.SupplierId
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        await _db.Entry(product).Reference(p => p.Supplier).LoadAsync();

        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return null;

        product.Name = dto.Name;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.SupplierId = dto.SupplierId;

        await _db.SaveChangesAsync();

        await _db.Entry(product).Reference(p => p.Supplier).LoadAsync();

        return ToDto(product);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<ProductDto>> GetAbovePriceAsync(decimal price)
    {
        return await _db.Products
            .Include(p => p.Supplier)
            .Where(p => p.Price > price)
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    public async Task<List<ProductDto>> SearchByNameAsync(string name)
    {
        return await _db.Products
            .Include(p => p.Supplier)
            .Where(p => p.Name.Contains(name))
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    public async Task<List<ProductDto>> GetBySupplierAsync(int supplierId)
    {
        return await _db.Products
            .Include(p => p.Supplier)
            .Where(p => p.SupplierId == supplierId)
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    private static ProductDto ToDto(Product p) =>
        new(p.Id, p.Name, p.Price, p.Stock, p.SupplierId, p.Supplier.Name);
}
