namespace EngineeringLab.Core.Bookings;

public sealed class Booking
{
    public Booking(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Capacity = capacity;
    }

    public int Capacity { get; }

    public int Reserved { get; private set; }

    public bool TryReserve(int seats)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seats);
        if (seats > Capacity - Reserved)
        {
            return false;
        }

        Reserved += seats;
        return true;
    }
}
