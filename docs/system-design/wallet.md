# Distributed wallet and transaction processing

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

Design an internal wallet with one currency per account, no overdrafts and a history that can be reconciled. Assume authoritative transfer processing starts in one relational database. A transfer must post equal debit and credit amounts in the same currency and return a stable outcome for a repeated command.

## Ledger and transaction boundary

Store amounts in integral minor units with explicit currency and checked arithmetic. Higher precision instruments require an explicit precision and rounding policy. Use immutable posting entries linked to the transfer. Correct an error with linked reversing entries. If a balance table is used for admission, update it and the postings in the same transaction. Enforce positive amount and currency rules and add a reconciliation check that rebuilds balances from journaled lines.

Acquire account rows in a stable order, validate balance and account state, write both postings, update balances and commit the idempotency record together. Handle a timeout during commit as an unknown outcome. Read the transfer by its original command key before deciding whether to retry. Emit notifications via an [outbox](../distributed-systems/outbox.md).

## Shards, external settlement and failure

If accounts later move to independent ledgers, use an explicit transfer state with reserved funds and clearing accounts. Each ledger posts local balanced entries. The workflow advances on durable acknowledgements and reconciles pending transfers. An external payment may return a timeout after acceptance, so use an idempotent reference when supported and check the provider's authoritative status before sending another instruction. A prolonged inability to confirm a result needs a visible operational state and a manual review path.

A single ledger simplifies atomicity and reconciliation but concentrates write load. Partition first by an invariant-aligned boundary, such as an independent tenant or ledger. Cross-partition transfers introduce clearing balances, longer completion times and recovery obligations. Track journal-to-balance drift, pending transfer age, unexplained provider settlements and deadlock retries.

## Interview discussion

**A read replica shows sufficient funds. Can the API use it to approve a debit?** Replica freshness can help the display. Approval belongs on the authoritative ledger under an atomic predicate or a locking transaction. A cached or lagged value permits two requests to spend the same balance.

**Which data would an operator need to recover from a payment timeout?** The original command and provider references, the durable state transition history, the amount and currency, and a way to query or reconcile the provider outcome. Reprocess by command identity, preserving links from any corrective entries to the original transfer.

[PostgreSQL transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html) · [PostgreSQL constraints](https://www.postgresql.org/docs/17/ddl-constraints.html) · [Compensating transaction pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
