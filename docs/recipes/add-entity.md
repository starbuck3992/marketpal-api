# Recipe: Add a new domain entity

> Read first: `src/MarketPal.Infrastructure/Persistence/CLAUDE.md`

End-to-end: domain → EF config → DbSet → migration → repository.

## Steps

### 1. Domain entity

`src/MarketPal.Domain/{Schema}/Foo.cs`

```csharp
using MarketPal.Domain.Common;

namespace MarketPal.Domain.{Schema};

public class Foo : BaseEntity                  // Id, CreatedAt, UpdatedAt come from BaseEntity
{
    public Guid StockId { get; set; }
    public required string Name { get; set; }
    public decimal Value { get; set; }

    // Navigation properties (optional)
    public Stock Stock { get; set; } = null!;
}
```

Domain has zero EF attributes — keep it pure.

### 2. EF configuration

`src/MarketPal.Infrastructure/Persistence/Configurations/{Schema}/FooConfiguration.cs`

```csharp
using MarketPal.Domain.{Schema};
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.{Schema};

public class FooConfiguration : IEntityTypeConfiguration<Foo>
{
    public void Configure(EntityTypeBuilder<Foo> builder)
    {
        builder.ToTable("foos", "{schema}");                    // ALWAYS set schema
        builder.HasKey(e => e.Id);

        // String constraints
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);

        // Decimal precision — match the FMP Clamp(...) args if the value comes from FMP
        builder.Property(e => e.Value).HasPrecision(24, 2);

        // Indexes
        builder.HasIndex(e => new { e.StockId, e.Name }).IsUnique();

        // Relationships
        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
```

Required calls: `ToTable(name, schema)`, `HasMaxLength` for strings, `HasPrecision` for decimals. Auto-discovered via `ApplyConfigurationsFromAssembly` — no manual DI wiring.

### 3. Add DbSet to AppDbContext

`src/MarketPal.Infrastructure/Persistence/AppDbContext.cs`

```csharp
// {Schema} schema
public DbSet<Foo> Foos => Set<Foo>();
```

### 4. Repository interface + implementation

**Interface** (`src/MarketPal.Application/Common/Interfaces/IFooRepository.cs`):
```csharp
using MarketPal.Domain.{Schema};

namespace MarketPal.Application.Common.Interfaces;

public interface IFooRepository : IRepository<Foo>
{
    Task<List<Foo>> GetByStockIdAsync(Guid stockId, CancellationToken ct = default);
    void Remove(Foo entity);                // not on IRepository<T> — add per-repo when needed
}
```

**Implementation** (`src/MarketPal.Infrastructure/Persistence/Repositories/FooRepository.cs`):
```csharp
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.{Schema};
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class FooRepository : RepositoryBase<Foo>, IFooRepository
{
    private readonly AppDbContext _context;

    public FooRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<Foo>> GetByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.Foos
            .AsNoTracking()
            .Where(f => f.StockId == stockId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);
    }

    public void Remove(Foo entity)
    {
        _context.Foos.Remove(entity);
    }
}
```

### 5. Register in DI

`src/MarketPal.Infrastructure/DependencyInjection.cs`

```csharp
services.AddScoped<IFooRepository, FooRepository>();
```

### 6. Create the migration

```bash
dotnet ef migrations add AddFoo \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

Review the generated migration `.cs` file before committing. EF sometimes does surprising things (column reorders, default value rewrites).

### 7. Apply migration locally

```bash
dotnet ef database update \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

In production, migrations are auto-applied on API startup — they ship with the next deploy.

### 8. Build

```bash
dotnet build
```

## Optional: navigation from existing entities

If `Foo` belongs to `Stock` (one Stock → many Foos), add a navigation collection on `Stock`:

```csharp
// in Stock.cs
public List<Foo> Foos { get; set; } = [];
```

And configure the inverse in `FooConfiguration` (already done if using `HasOne(e => e.Stock).WithMany(s => s.Foos)`).

## Update documentation

If your entity introduces a new schema or a new pattern (e.g., a soft-delete flag, a new index strategy), update:
- `Infrastructure/Persistence/CLAUDE.md` — for the pattern
- Root `CLAUDE.md` — schema table, if a new schema is being introduced
