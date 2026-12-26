using EngineeringLab.Core.Algorithms;
using EngineeringLab.Core.Bookings;
using EngineeringLab.Core.Language;
using EngineeringLab.Core.Performance;

namespace EngineeringLab.UnitTests;

public class CoreTests
{
    [Fact]
    public void Record_keys_are_value_based_and_tenant_scoped()
    {
        var lookup = new Dictionary<ReservationKey, int> { [new("north", "R-42")] = 2 };

        Assert.Equal(2, lookup[new("north", string.Concat("R-", 42))]);
        Assert.False(lookup.ContainsKey(new("south", "R-42")));
        Assert.Equal(new ReservationKey("north", "R-42").GetHashCode(),
            new ReservationKey("north", string.Concat("R-", 42)).GetHashCode());
    }

    [Theory]
    [InlineData("0|0", 0, 0)]
    [InlineData("0005|001", 5, 1)]
    [InlineData("2147483647|4096", int.MaxValue, 4096)]
    public void Both_parsers_return_the_same_fields(string frame, int sequence, int bytes)
    {
        Assert.True(FrameParser.TryParseSplit(frame, out var split));
        Assert.True(FrameParser.TryParseSpan(frame, out var span));
        Assert.Equal((sequence, bytes), split);
        Assert.Equal(split, span);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1|")]
    [InlineData("|2")]
    [InlineData("1|2|3")]
    [InlineData("1|2|")]
    [InlineData("-1|2")]
    [InlineData("1| 2")]
    [InlineData("2147483648|2")]
    [InlineData("1|2\0")]
    [InlineData("١|2")]
    public void Both_parsers_reject_invalid_frames_and_clear_output(string frame)
    {
        Assert.False(FrameParser.TryParseSplit(frame, out var split));
        Assert.False(FrameParser.TryParseSpan(frame, out var span));
        Assert.Equal((0, 0), split);
        Assert.Equal(split, span);
    }

    [Fact]
    public void Rejected_booking_preserves_state_and_exact_capacity_is_allowed()
    {
        var booking = new Booking(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => booking.TryReserve(0));
        Assert.True(booking.TryReserve(2));
        Assert.False(booking.TryReserve(2));
        Assert.Equal(2, booking.Reserved);
        Assert.True(booking.TryReserve(1));
        Assert.False(booking.TryReserve(int.MaxValue));
        Assert.Equal(booking.Capacity, booking.Reserved);
    }

    [Fact]
    public void Occupancy_uses_half_open_intervals_and_counts_duplicates()
    {
        Assert.Equal(2, PeakOccupancy.Count([new(5, 9), new(0, 5), new(0, 5)]));
        Assert.Equal(1, PeakOccupancy.Count([new(long.MinValue, 0), new(0, long.MaxValue)]));
        Assert.Equal(0, PeakOccupancy.Count([]));
        Assert.Throws<ArgumentException>(() => PeakOccupancy.Count([new(4, 4)]));
    }

    [Fact]
    public void Sweep_matches_a_brute_force_oracle()
    {
        var random = new Random(241);
        for (int run = 0; run < 100; run++)
        {
            Stay[] stays = Enumerable.Range(0, random.Next(20))
                .Select(_ => random.Next(-9, 10))
                .Select(start => new Stay(start, start + random.Next(1, 10)))
                .ToArray();

            int expected = Enumerable.Range(-9, 29)
                .Max(time => stays.Count(stay => stay.Start <= time && time < stay.End));
            Assert.Equal(expected, PeakOccupancy.Count(stays));
        }
    }
}
