using EngineeringLab.Core.Bookings;
using Microsoft.Net.Http.Headers;

namespace EngineeringLab.Api;

internal sealed class BookingStore
{
    private readonly Dictionary<string, BookingSlot> _slots = new(StringComparer.Ordinal)
    {
        ["matinee"] = new(2),
        ["evening"] = new(8)
    };

    // Booking IDs are fixed. Checking existence requires no snapshot or per-booking lock.
    public bool Contains(string id) => _slots.ContainsKey(id);

    public BookingSnapshot? Find(string id)
    {
        if (!_slots.TryGetValue(id, out BookingSlot? slot))
        {
            return null;
        }

        lock (slot.Gate)
        {
            return slot.Snapshot();
        }
    }

    public (ReservationStatus Status, BookingSnapshot Snapshot) Reserve(
        string id, int seats, IList<EntityTagHeaderValue> allowed)
    {
        BookingSlot slot = _slots[id];
        lock (slot.Gate)
        {
            if (!allowed.Any(tag => tag.Equals(EntityTagHeaderValue.Any)
                || tag.Compare(slot.Tag, useStrongComparison: true)))
            {
                return (ReservationStatus.Stale, slot.Snapshot());
            }

            if (!slot.Booking.TryReserve(seats))
            {
                return (ReservationStatus.Full, slot.Snapshot());
            }

            slot.Tag = NewTag();
            return (ReservationStatus.Applied, slot.Snapshot());
        }
    }

    private static EntityTagHeaderValue NewTag() => new($"\"{Guid.NewGuid():N}\"");

    private sealed class BookingSlot(int capacity)
    {
        public object Gate { get; } = new();

        public Booking Booking { get; } = new(capacity);

        public EntityTagHeaderValue Tag { get; set; } = NewTag();

        public BookingSnapshot Snapshot() => new(new(Booking.Capacity, Booking.Reserved), Tag);
    }
}

internal sealed record BookingView(int Capacity, int Reserved);

internal sealed record BookingSnapshot(BookingView View, EntityTagHeaderValue Tag);

internal enum ReservationStatus { Applied, Stale, Full }
