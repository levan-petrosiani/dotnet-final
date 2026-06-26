# ASP.NET Core Web API — Exam Guide

## Architecture Overview (Multi-Layer / N-Tier)

```
WebApiSolution/
├── Domain/        → Entity classes (plain C# classes)
├── Data/          → EF Core DbContext + database config
├── Services/      → Business logic (the "service layer")
└── WebApiApp/     → Controllers + startup (Program.cs)
```

**Why 4 layers?**
- **Separation of concerns** — each layer has one job
- **Testability** — you can test services without controllers
- **Reusability** — the Domain and Data layers could be reused in another app

---

## Step 1 — Create Solution and Projects

Open **Terminal** (or PowerShell on Windows) and run:

```bash
# 1. Create empty solution file
dotnet new sln -n WebApiSolution

# 2. Create 4 projects (3 class libraries + 1 web app)
dotnet new classlib -n Domain -o Domain
dotnet new classlib -n Data -o Data
dotnet new classlib -n Services -o Services
dotnet new webapi -n WebApiApp -o WebApiApp

# 3. Add all projects to the solution
dotnet sln add Domain Data Services WebApiApp
```

**What just happened?**
- `sln` = solution file (groups projects together)
- `classlib` = class library (no web server, just .dll)
- `webapi` = ASP.NET Core Web API project (has Program.cs, can run)
- `-n` = name, `-o` = output folder

---

## Step 2 — Set Up Project Dependencies

Projects need to reference each other. The rule is:
- **Domain** → nothing (it's the bottom layer)
- **Data** → references Domain + needs EF Core NuGet packages
- **Services** → references Domain + Data
- **WebApiApp** → references Services + needs Swagger NuGet

### 2a — Add NuGet packages to Data project

```bash
cd Data

# For In-Memory Database (choose ONE):
dotnet add package Microsoft.EntityFrameworkCore.InMemory --version 9.0.0

# OR for SQL Server:
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.0.0
```

**Why packages?** EF Core (Entity Framework Core) is Microsoft's ORM — it maps C# objects to database tables without writing SQL.

### 2b — Add project references

```bash
# Data references Domain
cd ../Data
dotnet add reference ../Domain/Domain.csproj

# Services references Domain + Data
cd ../Services
dotnet add reference ../Domain/Domain.csproj
dotnet add reference ../Data/Data.csproj

# WebApiApp references Services + add Swagger
cd ../WebApiApp
dotnet add reference ../Services/Services.csproj
dotnet add package Swashbuckle.AspNetCore --version 6.7.3
```

**What is a project reference?** It means "I can use classes from that project." Services needs Domain (to use `Product` class) and Data (to use `AppDbContext`).

**Why Swagger?** It generates the API documentation page automatically (the UI you see at `http://localhost:5000`).

---

## Step 3 — Domain Layer (Entities)

Delete the auto-generated `Class1.cs` and create these two files:

### Domain/Product.cs

```csharp
namespace Domain;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int SupplierId { get; set; }       // Foreign Key

    public Supplier Supplier { get; set; } = null!;  // Navigation property
}
```

### Domain/Supplier.cs

```csharp
namespace Domain;

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
```

**Why these properties?**
- `Id` — primary key (EF Core conventions: any field named `Id` or `{ClassName}Id` becomes PK)
- `SupplierId` on Product = **foreign key** pointing to Supplier table
- `Supplier` on Product = **navigation property** (lets you access `product.Supplier.Name`)
- `Products` on Supplier = **collection nav property** (lets you access `supplier.Products`)
- `= string.Empty` — avoids null warnings (nullable enabled)
- `= null!` — tells compiler "trust me, this won't be null at runtime" (EF Core fills it)

The result is a **one-to-many relationship**: one Supplier → many Products.

---

## Step 4 — Data Layer (DbContext)

### Data/AppDbContext.cs

```csharp
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
}
```

**What is DbContext?** It's the bridge between your C# code and the database. Think of it as a "virtual database session."

**What is DbSet?** It represents a table. `DbSet<Product>` = the "Products" table. You query it with LINQ.

**Why constructor with DbContextOptions?** That's how the connection string / database provider gets passed in (from Program.cs).

**Why `=> Set<Product>()`?** It's an expression-bodied property that returns the DbSet. EF Core internally manages these sets.

---

## Step 5 — Services Layer (Business Logic)

### Services/InventoryService.cs

```csharp
using Data;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Services;

public class InventoryService
{
    private readonly AppDbContext _db;

    // Constructor injection — ASP.NET automatically creates AppDbContext and passes it here
    public InventoryService(AppDbContext db) => _db = db;

    // ===== CRUD =====

    // GET ALL — return every product, including their supplier info
    public async Task<List<Product>> GetAllAsync() =>
        await _db.Products.Include(p => p.Supplier).ToListAsync();

    // GET BY ID — find one product, or null if not found
    public async Task<Product?> GetByIdAsync(int id) =>
        await _db.Products.Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

    // CREATE — add a new product to the database
    public async Task<Product> CreateAsync(Product product)
    {
        _db.Products.Add(product);         // Track the new product
        await _db.SaveChangesAsync();      // Save to database (INSERT)
        return product;                    // Return with the generated Id
    }

    // UPDATE — find existing product, update fields, save
    public async Task<bool> UpdateAsync(int id, Product updated)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return false;   // Not found

        // Update each field individually
        product.Name = updated.Name;
        product.Price = updated.Price;
        product.Stock = updated.Stock;
        product.SupplierId = updated.SupplierId;

        await _db.SaveChangesAsync();        // Save changes (UPDATE)
        return true;
    }

    // DELETE — find and remove
    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return false;

        _db.Products.Remove(product);        // Mark for deletion
        await _db.SaveChangesAsync();        // Save (DELETE)
        return true;
    }

    // ===== FILTERS (REQUIRED) =====

    // Products with price greater than the given value
    public async Task<List<Product>> GetAbovePriceAsync(decimal price) =>
        await _db.Products.Include(p => p.Supplier)
            .Where(p => p.Price > price)
            .ToListAsync();

    // ===== BONUS ENDPOINTS (required if using In-Memory) =====

    // Search by name (case-insensitive)
    public async Task<List<Product>> SearchByNameAsync(string name) =>
        await _db.Products.Include(p => p.Supplier)
            .Where(p => p.Name.ToLower().Contains(name.ToLower()))
            .ToListAsync();

    // Get all products from a specific supplier
    public async Task<List<Product>> GetBySupplierAsync(int supplierId) =>
        await _db.Products.Include(p => p.Supplier)
            .Where(p => p.SupplierId == supplierId)
            .ToListAsync();

    // Products with stock below or equal to threshold
    public async Task<List<Product>> GetLowStockAsync(int threshold) =>
        await _db.Products.Include(p => p.Supplier)
            .Where(p => p.Stock <= threshold)
            .ToListAsync();
}
```

**Key concepts explained:**

| Concept | Why? |
|---|---|
| `async Task<>` | Database operations take time — `async` doesn't block the thread |
| `Include(p => p.Supplier)` | By default EF Core doesn't load related data. `Include` = "also load the Supplier for each Product" (SQL JOIN) |
| `FirstOrDefaultAsync()` | Get first match or null. `FindAsync(id)` = find by primary key |
| `SaveChangesAsync()` | Actually executes the SQL (INSERT/UPDATE/DELETE). Nothing happens to DB until you call this |
| `Where()` | LINQ filter — translates to SQL `WHERE` clause |
| `ToListAsync()` | Executes the query and returns results as a List |

**Why RETURN bool for update/delete?** So the controller knows if the product existed. If it returns `false`, the controller sends `404 NotFound`.

---

## Step 6 — Web API App Layer (Program.cs)

### WebApiApp/Program.cs

```csharp
using Data;
using Microsoft.EntityFrameworkCore;
using Services;

var builder = WebApplication.CreateBuilder(args);

// ---- DATABASE SETUP ----

// OPTION A: In-Memory Database (no installation needed)
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseInMemoryDatabase("InventoryDB"));

// OPTION B: SQL Server (needs connection string in appsettings.json)
// builder.Services.AddDbContext<AppDbContext>(opt =>
//     opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---- REGISTER SERVICES ----

builder.Services.AddScoped<InventoryService>();   // Create one instance per HTTP request

// ---- DEFAULT ASP.NET CORE SERVICES ----

builder.Services.AddControllers();                // Enable controllers
builder.Services.AddEndpointsApiExplorer();       // Enable endpoint discovery (needed for Swagger)
builder.Services.AddSwaggerGen();                 // Configure Swagger

var app = builder.Build();

// ---- MIDDLEWARE PIPELINE ----

app.UseSwagger();                                 // Generate Swagger JSON
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Inventory API v1");
    c.RoutePrefix = string.Empty;                 // Swagger at root URL
});

app.MapControllers();                             // Map HTTP routes to controller actions
app.Run();
```

**Why `AddScoped<InventoryService>()`?** Scoped = one instance per HTTP request. Every request gets a fresh service (which has its own DbContext). This is the standard pattern.

**Why `AddDbContext` with options?**
- `UseInMemoryDatabase` — database lives in RAM, resets when app restarts. Perfect for exams.
- `UseSqlServer` — connects to real SQL Server. Needs a connection string.

**What is the Middleware Pipeline?** The `app.UseXxx()` calls. Request comes in → Swagger → Controller → Response. Order matters.

### Connection String (for SQL Server mode)

Add to **WebApiApp/appsettings.json**:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InventoryDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": { "Default": "Information" }
  }
}
```

---

## Step 7 — Controller

### WebApiApp/Controllers/InventoryController.cs

```csharp
using Domain;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace WebApiApp.Controllers;

[ApiController]                       // Enables automatic model validation, etc.
[Route("api/inventory")]              // Base route for all actions in this controller
public class InventoryController : ControllerBase
{
    private readonly InventoryService _service;

    // Constructor injection — ASP.NET gives us the service
    public InventoryController(InventoryService service) => _service = service;

    /// <summary>GET /api/inventory — Get all products</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _service.GetAllAsync());

    /// <summary>POST /api/inventory — Create a product</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Product product)
    {
        var created = await _service.CreateAsync(product);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    /// <summary>PUT /api/inventory/{id} — Update a product</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] Product product)
    {
        if (!await _service.UpdateAsync(id, product))
            return NotFound(new { message = $"Product {id} not found" });
        return NoContent();
    }

    /// <summary>DELETE /api/inventory/{id} — Delete a product</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteAsync(id))
            return NotFound(new { message = $"Product {id} not found" });
        return NoContent();
    }

    /// <summary>GET /api/inventory/above-price/{price} — Filter by price</summary>
    [HttpGet("above-price/{price}")]
    public async Task<IActionResult> AbovePrice(decimal price) =>
        Ok(await _service.GetAbovePriceAsync(price));

    // ===== IN-MEMORY BONUS ENDPOINTS =====

    /// <summary>GET /api/inventory/search?name= — Search by name</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string name) =>
        Ok(await _service.SearchByNameAsync(name));

    /// <summary>GET /api/inventory/by-supplier/{id} — Filter by supplier</summary>
    [HttpGet("by-supplier/{id}")]
    public async Task<IActionResult> BySupplier(int id) =>
        Ok(await _service.GetBySupplierAsync(id));

    /// <summary>GET /api/inventory/low-stock/{value} — Low stock products</summary>
    [HttpGet("low-stock/{value}")]
    public async Task<IActionResult> LowStock(int value) =>
        Ok(await _service.GetLowStockAsync(value));
}
```

**HTTP Method Attributes:**

| Attribute | HTTP Method | Route Example |
|---|---|---|
| `[HttpGet]` | GET | `/api/inventory` |
| `[HttpPost]` | POST | `/api/inventory` |
| `[HttpPut("{id}")]` | PUT | `/api/inventory/5` |
| `[HttpDelete("{id}")]` | DELETE | `/api/inventory/5` |
| `[HttpGet("above-price/{price}")]` | GET | `/api/inventory/above-price/100` |
| `[HttpGet("search")]` | GET | `/api/inventory/search?name=laptop` |
| `[HttpGet("by-supplier/{id}")]` | GET | `/api/inventory/by-supplier/1` |
| `[HttpGet("low-stock/{value}")]` | GET | `/api/inventory/low-stock/5` |

**Return types explained:**

| Method | Returns | HTTP Code | Why |
|---|---|---|---|
| `Ok(data)` | 200 OK | Success — body contains the data |
| `CreatedAtAction(name, routeValues, data)` | 201 Created | Success — tells client "resource was created, here's where to find it" |
| `NoContent()` | 204 No Content | Success — used for update/delete, no body needed |
| `NotFound(message)` | 404 Not Found | Error — resource doesn't exist |

**`[FromBody]` vs `[FromQuery]` vs route parameter:**
- `[FromBody] Product` — JSON from the request body (POST/PUT)
- `[FromQuery] string name` — from URL query string `?name=...`
- `int id` (no attribute) — from the URL path `{id}`

---

## Step 8 — Run the Application

```bash
dotnet run --project WebApiApp
```

Terminal will show:
```
Now listening on: http://localhost:5000
```

Open browser → `http://localhost:5000` → Swagger UI appears.

---

## Quick Reference Card (for the exam)

### If using In-Memory:
```
NuGet needed: Microsoft.EntityFrameworkCore.InMemory
Extra work:   +2 bonus endpoints (search, by-supplier, low-stock)
No migrations needed
```

### If using SQL Server:
```
NuGet needed: Microsoft.EntityFrameworkCore.SqlServer
Extra work:   Connection string in appsettings.json
              dotnet ef migrations add InitialCreate
              dotnet ef database update
No bonus endpoints required
```

### Common mistakes to avoid:
1. **Forget `Include(p => p.Supplier)`** — JSON response won't show supplier data
2. **Forget `await` + `async`** — compiler warning, app may hang
3. **Forget `.SaveChangesAsync()`** — data won't persist
4. **Wrong namespace** — make sure each file has the correct `namespace Domain;`, `namespace Data;`, etc.
5. **Forget to register services** — `builder.Services.AddScoped<InventoryService>()` in Program.cs
6. **Wrong .csproj SDK** — WebApiApp needs `Microsoft.NET.Sdk.Web`, others need `Microsoft.NET.Sdk`

### Full terminal sequence (copy-paste ready):

```bash
# 1. Create solution
dotnet new sln -n WebApiSolution

# 2. Create projects
dotnet new classlib -n Domain -o Domain
dotnet new classlib -n Data -o Data
dotnet new classlib -n Services -o Services
dotnet new webapi -n WebApiApp -o WebApiApp

# 3. Add to solution
dotnet sln add Domain Data Services WebApiApp

# 4. Add NuGet packages
cd Data
dotnet add package Microsoft.EntityFrameworkCore.InMemory --version 9.0.0
cd ..

cd WebApiApp
dotnet add package Swashbuckle.AspNetCore --version 6.7.3
cd ..

# 5. Add project references
cd Data && dotnet add reference ../Domain/Domain.csproj && cd ..
cd Services && dotnet add reference ../Domain/Domain.csproj && dotnet add reference ../Data/Data.csproj && cd ..
cd WebApiApp && dotnet add reference ../Services/Services.csproj && cd ..

# 6. Run
dotnet run --project WebApiApp
```

Then write the 6 source files (Product.cs, Supplier.cs, AppDbContext.cs, InventoryService.cs, Program.cs, InventoryController.cs).
