namespace EngineeringLab.Core.Algorithms;

public readonly record struct Stay(long Start, long End);

public static class PeakOccupancy
{
    public static int Count(IEnumerable<Stay> stays)
    {
        ArgumentNullException.ThrowIfNull(stays);
        var changes = new List<(long Time, int Delta)>();
        foreach (Stay stay in stays)
        {
            if (stay.Start >= stay.End)
            {
                throw new ArgumentException("A stay must end after it begins.", nameof(stays));
            }

            changes.Add((stay.Start, 1));
            changes.Add((stay.End, -1));
        }

        // Tuple ordering processes departures before arrivals at the same time.
        changes.Sort();
        int active = 0;
        int peak = 0;
        foreach ((_, int delta) in changes)
        {
            active += delta;
            peak = Math.Max(peak, active);
        }

        return peak;
    }
}
