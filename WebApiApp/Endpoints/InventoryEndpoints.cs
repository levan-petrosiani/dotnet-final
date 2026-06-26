using Services;
using Services.Dtos;

namespace WebApiApp.Endpoints;

public static class InventoryEndpoints
{
    public static void MapInventoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/inventory");

        group.MapGet("/", async (IInventoryService service) =>
        {
            var products = await service.GetAllAsync();
            return Results.Ok(products);
        });

        group.MapGet("/{id}", async (int id, IInventoryService service) =>
        {
            var product = await service.GetByIdAsync(id);
            return product is null ? Results.NotFound() : Results.Ok(product);
        }).WithName("GetProduct");

        group.MapPost("/", async (CreateProductDto dto, IInventoryService service) =>
        {
            var product = await service.CreateAsync(dto);
            return Results.CreatedAtRoute("GetProduct", new { id = product.Id }, product);
        });

        group.MapPut("/{id}", async (int id, UpdateProductDto dto, IInventoryService service) =>
        {
            var product = await service.UpdateAsync(id, dto);
            return product is null ? Results.NotFound() : Results.Ok(product);
        });

        group.MapDelete("/{id}", async (int id, IInventoryService service) =>
        {
            var deleted = await service.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        group.MapGet("/above-price/{price:decimal}", async (decimal price, IInventoryService service) =>
        {
            var products = await service.GetAbovePriceAsync(price);
            return Results.Ok(products);
        });

        group.MapGet("/search", async (string name, IInventoryService service) =>
        {
            var products = await service.SearchByNameAsync(name);
            return Results.Ok(products);
        });

        group.MapGet("/by-supplier/{supplierId}", async (int supplierId, IInventoryService service) =>
        {
            var products = await service.GetBySupplierAsync(supplierId);
            return Results.Ok(products);
        });
    }
}
