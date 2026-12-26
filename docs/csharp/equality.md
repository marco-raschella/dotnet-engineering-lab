# Record equality and dictionary keys

[C# language and internals](README.md) · [Engineering Lab](../../README.md)

A reservation reference is unique inside its tenant. A dictionary keyed by the reference alone can send one tenant's lookup to another tenant's reservation. Use both values in an immutable key and make the comparison policy explicit.

## Contract and implementation

[ReservationKey](../../src/EngineeringLab.Core/Language/ReservationKey.cs) is a `readonly record struct` with two string members. C# synthesizes typed equality and hashing from the instance fields. Ordinary string equality compares content with ordinal, case-sensitive semantics. Two independently created strings with the same contents can represent the same key. If the business treats different spellings as equivalent, choose a canonical form at the boundary or supply an `IEqualityComparer<ReservationKey>` with matching equality and hashing.

A record's equality is only as deep as the equality of its members. An array member normally compares by reference. The synthesized equality for a record class also accounts for its equality contract, so otherwise similar base and derived record objects can compare unequal. A `with` expression copies the existing members before applying changes, which can preserve references to mutable objects.

## Failure and alternatives

The demo inserts a mutable record into a set, then changes a field used by its hash. A hash table uses the current hash to find candidate entries. Changing a key's hash after insertion can make lookup or removal fail. A collision is legal because a table checks equality after candidate selection. A hash code is process-local in purpose and should stay out of persistent identifiers or shard assignments.

Use a tuple for a small private lookup, a named record struct for a frequently passed composite key, or a custom comparer for rules local to one collection. Value types are copied as values, and a sufficiently large struct can be expensive to copy. Reference-type members still refer to objects regardless of where the struct is stored. Measure the actual lookup or allocation path if key representation matters.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- equality
```

[Core tests](../../tests/EngineeringLab.UnitTests/CoreTests.cs) exercise independent string instances, equal hash codes and tenant isolation.

## Interview discussion

**A team designs `record CacheKey(string Tenant, string[] Scopes)`. Why do two requests with identical scope text miss each other's entries?** The independently allocated arrays have different identities. Decide whether scope order and duplicates matter, canonicalize accordingly, and make structural comparisons and hash generation follow the same policy.

**Can we persist `GetHashCode()` to route a key consistently across nodes?** The runtime may change the hash implementation and string hashes can vary across processes. Define a stable encoding and choose a separately specified partitioning strategy with a migration plan.

[Records](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) · [Equality comparisons](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/expressions/equality) · [GetHashCode guidance](https://learn.microsoft.com/en-us/dotnet/api/system.object.gethashcode?view=net-10.0)
