using EngineeringLab.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.IntegrationTests;

public class InventoryTests
{
    [Fact]
    public async Task Stale_inventory_write_rolls_back_the_batch_and_retry_rechecks_availability()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<InventoryContext>().UseSqlite(connection).Options;
        await using var first = new InventoryContext(options);
        await using var second = new InventoryContext(options);
        await first.Database.EnsureCreatedAsync();
        var stocked = new StockItem(2, 3);
        first.AddRange(new StockItem(1, 4), stocked);
        await first.SaveChangesAsync();

        var secondView = await second.Stock.OrderBy(item => item.Id).ToListAsync();
        Assert.True(stocked.TryAllocate(2));
        await first.SaveChangesAsync();

        Assert.True(secondView[0].TryAllocate(1));
        Assert.True(secondView[1].TryAllocate(2));
        var conflict = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        Assert.Same(secondView[1], Assert.Single(conflict.Entries).Entity);

        await using var retry = new InventoryContext(options);
        var current = await retry.Stock.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(4, current[0].Available);
        Assert.Equal(1, current[1].Available);
        Assert.False(current[1].TryAllocate(2));
        Assert.True(current[1].TryAllocate(1));
        await retry.SaveChangesAsync();
        Assert.Equal(0, (await first.Stock.AsNoTracking().SingleAsync(item => item.Id == 2)).Available);
    }
}
