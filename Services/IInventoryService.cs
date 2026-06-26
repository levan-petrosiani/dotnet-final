using Services.Dtos;

namespace Services;

public interface IInventoryService
{
    Task<List<ProductDto>> GetAllAsync();
    Task<ProductDto?> GetByIdAsync(int id);
    Task<ProductDto> CreateAsync(CreateProductDto dto);
    Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<ProductDto>> GetAbovePriceAsync(decimal price);
    Task<List<ProductDto>> SearchByNameAsync(string name);
    Task<List<ProductDto>> GetBySupplierAsync(int supplierId);
}
