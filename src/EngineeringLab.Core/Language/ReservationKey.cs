namespace EngineeringLab.Core.Language;

// Positional members are strings, so generated equality compares their contents.
public readonly record struct ReservationKey(string Tenant, string Reference);

// Demonstration only. Mutating a value that participates in the hash breaks lookup.
public sealed record MutableReservationKey(string Tenant)
{
    public int Batch { get; set; }
}
