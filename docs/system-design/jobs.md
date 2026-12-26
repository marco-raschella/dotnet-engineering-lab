# Reliable background job processing

[.NET Engineering Lab](../../README.md) · Hypothetical design

An API accepts work that can take longer than a request. Once accepted, a job should survive restarts and should eventually finish, fail with a recorded reason or wait for an operator. A job status endpoint gives clients a stable way to observe progress.

## Claim, lease and complete

Persist the job and its admission key before responding with 202 and a status location. A claim sets an owner, lease deadline and incrementing claim version in a short transaction. Workers renew leases while healthy. Finishing, failing or renewing a job requires the matching claim version. Retry transient failures with bounded backoff and jitter, and record attempt count and the next eligible time. Send repeatedly failing jobs to a visible terminal or quarantine state.

For PostgreSQL, a short transaction can use `FOR UPDATE SKIP LOCKED` to select eligible rows and assign leases. Skipping permits competing workers to make progress and can weaken fairness. If a worker pauses beyond expiry, another worker can claim the job. The old worker may still reach a downstream side effect, so pass a stable operation ID to that service or use an enforced fencing token when appropriate.

```mermaid
sequenceDiagram
    participant A as API
    participant J as Job store
    participant W as Worker
    participant E as Export store
    A->>J: Persist job and admission key
    J-->>A: Job ID for status URL
    W->>J: Claim job and get lease version
    W->>E: Publish using stable export ID
    W->>J: Complete only if claim version still matches
```

## Cost and alternatives

Use a managed queue when its visibility-timeout and redrive semantics match the workflow. A database job table is useful when admission must commit with domain data and operational scale fits the existing database. Keep claims short, bound concurrent execution and limit per-tenant backlog. Measure age of oldest ready jobs, retry distribution, lease-expiry rate and completion time. Apply the [bounded channel lab](../concurrency/bounded-work.md) inside one worker to regulate process memory and I/O after durable admission.

## Operational limits

An export worker can crash after writing the artifact. On retry, use the same export identity to verify or create the artifact, then record completion under the current claim version. Publish a completed temporary artifact atomically where the storage system supports it.

[PostgreSQL locking clauses](https://www.postgresql.org/docs/17/sql-select.html) · [Competing consumers](https://learn.microsoft.com/en-us/azure/architecture/patterns/competing-consumers)
