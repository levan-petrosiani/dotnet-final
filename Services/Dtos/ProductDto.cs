namespace Services.Dtos;

public record ProductDto(
    int Id,
    string Name,
    decimal Price,
    int Stock,
    int SupplierId,
    string SupplierName
);
