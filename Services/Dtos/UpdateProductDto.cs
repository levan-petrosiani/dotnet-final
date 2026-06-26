using System.ComponentModel.DataAnnotations;

namespace Services.Dtos;

public record UpdateProductDto(
    [Required][StringLength(50)] string Name,
    [Required][Range(1, 100)] decimal Price,
    [Required] int Stock,
    [Required] int SupplierId
);
