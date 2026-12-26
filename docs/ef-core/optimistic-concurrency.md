# Optimistic concurrency and rollback

[.NET Engineering Lab](../../README.md)

Two checkouts read three units in stock and each wants two. A check in application memory can approve both. The write needs a condition that connects the database state to the version each checkout read.

## Mechanics and reproduction

[InventoryContext](../../src/EngineeringLab.Persistence/InventoryContext.cs) configures an application-managed GUID concurrency token. A tracked entity has original and current property values. When allocating units, the model changes stock and generates a new token. EF Core binds the original version into the update predicate and the new version into its changes. Update SQL has this shape, with provider-specific syntax:

```sql
UPDATE Stock
SET Available = @remaining, Version = @newVersion
WHERE Id = @id AND Version = @originalVersion;
```

When the expected row was changed by another writer, the command affects zero rows and EF raises `DbUpdateConcurrencyException`. A duplicate insert generally reports a provider-specific constraint failure through a different exception. The example uses SQLite with one open in-memory connection and separate tracking contexts. Sequential commits reproduce a stale snapshot reliably without needing scheduler timing.

[The integration test](../../tests/EngineeringLab.IntegrationTests/InventoryTests.cs) mixes a valid update with a stale update in one `SaveChangesAsync`. EF Core's default transaction behavior for a relational provider gives the batch atomicity. A fresh context verifies both persisted quantities, then reruns the allocation rule and saves a request that fits. Relationship changes and domain decisions may need to be recomputed as well.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- ef
dotnet test tests/EngineeringLab.IntegrationTests --filter FullyQualifiedName~InventoryTests
```

## Trade-offs and limitations

After a conflict, reapply the command to current stock. Updating the original token while keeping a quantity computed from stale stock can violate the allocation rule. Keep retries bounded under contention.

SQL Server can use database-generated `rowversion`. SQLite uses an application-managed token in this example. A hot stock counter may benefit from a single conditional decrement that checks available stock. Check the affected row count and update any version used by other write paths. EF Core’s `ExecuteUpdateAsync` requires an explicit concurrency predicate.

Row versions protect the rows they cover. An invariant spanning distinct rows can require a schema constraint, a shared serialization row or an isolation level that detects conflicting transactions.

[Concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) · [Transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions) · [ExecuteUpdate](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete)
