using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Persistence;

public sealed class InventoryContext(DbContextOptions<InventoryContext> options) : DbContext(options)
{
    public DbSet<StockItem> Stock => Set<StockItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockItem>().Property(item => item.Version).IsConcurrencyToken();
    }
}

public sealed class StockItem
{
    private StockItem() { }

    public StockItem(int id, int available)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentOutOfRangeException.ThrowIfNegative(available);
        Id = id;
        Available = available;
        Version = Guid.NewGuid();
    }

    public int Id { get; private set; }

    public int Available { get; private set; }

    public Guid Version { get; private set; }

    public bool TryAllocate(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (quantity > Available)
        {
            return false;
        }

        Available -= quantity;
        Version = Guid.NewGuid();
        return true;
    }
}
