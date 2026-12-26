# Distributed wallet and transaction processing

[.NET Engineering Lab](../../README.md) · Hypothetical design

Design an internal wallet with one currency per account, no overdrafts and a history that can be reconciled. Assume authoritative transfer processing starts in one relational database. A transfer must post equal debit and credit amounts in the same currency and return a stable outcome for a repeated command.

## Ledger and transaction boundary

Store amounts in integral minor units with explicit currency and checked arithmetic. Higher precision instruments require an explicit precision and rounding policy. Use immutable posting entries linked to the transfer. Correct an error with linked reversing entries. If a balance table is used for admission, update it and the postings in the same transaction. Enforce positive amount and currency rules and add a reconciliation check that rebuilds balances from journaled lines.

Acquire account rows in a stable order, validate balance and account state, write both postings, update balances and commit the idempotency record together. Handle a timeout during commit as an unknown outcome. Read the transfer by its original command key before deciding whether to retry. Emit notifications via an [outbox](../distributed-systems/outbox.md).

## Shards, external settlement and failure

If accounts later move to independent ledgers, use an explicit transfer state with reserved funds and clearing accounts. Each ledger posts local balanced entries. The workflow advances on durable acknowledgements and reconciles pending transfers. An external payment may return a timeout after acceptance, so use an idempotent reference when supported and check the provider's authoritative status before sending another instruction. A prolonged inability to confirm a result needs a visible operational state and a manual review path.

A single ledger simplifies atomicity and reconciliation but concentrates write load. Partition first by an invariant-aligned boundary, such as an independent tenant or ledger. Cross-partition transfers introduce clearing balances, longer completion times and recovery obligations. Track journal-to-balance drift, pending transfer age, unexplained provider settlements and deadlock retries.

## Operational limits

Approve spending on the authoritative ledger. Use replicas for display where their lag is acceptable. For uncertain settlements, retain command and provider references, amount, currency and transition history so operators can reconcile the result and link any corrective entries.

[PostgreSQL transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html) · [PostgreSQL constraints](https://www.postgresql.org/docs/17/ddl-constraints.html) · [Compensating transaction pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
