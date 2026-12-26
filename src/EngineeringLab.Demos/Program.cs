using EngineeringLab.Core.Algorithms;
using EngineeringLab.Core.Bookings;
using EngineeringLab.Core.Concurrency;
using EngineeringLab.Core.Language;
using EngineeringLab.Core.Performance;
using EngineeringLab.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

switch (args is [var topic] ? topic : "")
{
    case "equality":
        var reservations = new Dictionary<ReservationKey, int> { [new("north", "R-42")] = 2 };
        Console.WriteLine($"Seats for an independently constructed key: {reservations[new("north", "R-42")]}");
        var mutable = new MutableReservationKey("north") { Batch = 1 };
        var badIndex = new HashSet<MutableReservationKey> { mutable };
        mutable.Batch = 2;
        Console.WriteLine($"Mutable key found after changing its hash input: {badIndex.Contains(mutable)}");
        break;

    case "parsing":
        foreach (var frame in new[] { "125|4096", "125|invalid", "2147483648|1" })
        {
            bool success = FrameParser.TryParseSpan(frame, out var parsed);
            Console.WriteLine($"{frame} -> {(success ? parsed.ToString() : "invalid")}");
        }
        break;

    case "channels":
        await BoundedWork.RunAsync(Enumerable.Range(1, 8), capacity: 2, workers: 2, async (item, token) =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), token);
            Console.WriteLine($"Processed {item}");
        });
        break;

    case "booking":
        var booking = new Booking(3);
        Console.WriteLine($"Reserve two: {booking.TryReserve(2)}");
        Console.WriteLine($"Reserve another two: {booking.TryReserve(2)}");
        Console.WriteLine($"Reserved: {booking.Reserved}/{booking.Capacity}");
        break;

    case "ef":
        await using (var connection = new SqliteConnection("Data Source=:memory:"))
        {
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<InventoryContext>().UseSqlite(connection).Options;
            await using var first = new InventoryContext(options);
            await using var second = new InventoryContext(options);
            await first.Database.EnsureCreatedAsync();
            var stock = new StockItem(1, 3);
            first.Add(stock);
            await first.SaveChangesAsync();
            var stale = await second.Stock.SingleAsync();
            stock.TryAllocate(2);
            await first.SaveChangesAsync();
            stale.TryAllocate(2);
            try
            {
                await second.SaveChangesAsync();
                throw new InvalidOperationException("Expected a stale write to be rejected.");
            }
            catch (DbUpdateConcurrencyException)
            {
                await second.Entry(stale).ReloadAsync();
                Console.WriteLine($"Stale update rejected. Retry against current stock: {stale.TryAllocate(2)}");
            }
        }
        break;

    case "occupancy":
        Console.WriteLine($"Peak simultaneous stays: {PeakOccupancy.Count([new(0, 5), new(2, 5), new(5, 8)])}");
        break;

    default:
        Console.Error.WriteLine("Choose one demo: equality, parsing, channels, booking, ef, occupancy.");
        return 1;
}

return 0;
