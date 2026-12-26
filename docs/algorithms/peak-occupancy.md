# Peak occupancy with a sweep line

[.NET Engineering Lab](../../README.md)

A hotel needs peak demand for historic stays. With checkout and check-in at the same boundary, model each stay as `[start, end)`. Counting both guests at that instant overestimates the required capacity.

## Implementation and correctness

[PeakOccupancy](../../src/EngineeringLab.Core/Algorithms/PeakOccupancy.cs) creates an arrival delta of +1 and departure delta of -1 for each valid interval, sorts by time and delta, then scans once. The sum after processing all events at a timestamp equals the population present at that time. Processing departures first prevents the intermediate count from reporting a false spike. During arrivals at the same time the count rises to the correct final count, so retaining the maximum throughout the scan is safe. Duplicate intervals count separately. Reversed and zero-length intervals are rejected in this model.

Sorting dominates at **O(n log n)** time. The explicit endpoints use **O(n)** extra space. Comparisons use the platform's tuple ordering, so subtracting timestamps and risking overflow is unnecessary. Unlike counting at every unit of time, cost depends on the number of stays.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- occupancy
```

[Core tests](../../tests/EngineeringLab.UnitTests/CoreTests.cs) exercise touching intervals, duplicate stays, extreme timestamps and a deterministic comparison against a direct count.

## Trade-offs and limitations

For sorted arrivals, a min-heap of active departures avoids materializing every endpoint. Evict departures at or before each arrival. Heap size is bounded by peak occupancy. A difference array is an alternative when timestamps are dense integers over a small range.

The result is a historical snapshot. Use it for capacity planning. Live admission requires an atomic write boundary as described in the [booking study](../system-design/booking.md).

[Tuple comparison in .NET](https://learn.microsoft.com/en-us/dotnet/api/system.valuetuple-2.compareto?view=net-10.0) · [List sorting](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.list-1.sort?view=net-10.0) · [PriorityQueue](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.priorityqueue-2?view=net-10.0)
