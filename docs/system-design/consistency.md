# Eventual consistency and distributed transactions

[.NET Engineering Lab](../../README.md) · Hypothetical design

Inventory and payment have independent stores. The system should converge to a confirmed order when both succeed, or release inventory and cancel or refund when the order cannot complete. Product design must assign meaning to the pending period and provide a path for unresolved outcomes.

## Saga and recovery

Persist a workflow row recording each step, its operation ID and the next action. Record the intent for each step in an outbox in the same transaction as its workflow state. Inventory creates a hold and the payment provider attempts a charge using a stable operation ID. After payment succeeds, the workflow asks inventory to atomically confirm the still-valid hold.

```mermaid
stateDiagram-v2
    [*] --> AwaitingHold
    AwaitingHold --> AwaitingPayment: hold acquired
    AwaitingHold --> Rejected: hold denied
    AwaitingPayment --> PaymentUncertain: deadline exceeded
    PaymentUncertain --> ConfirmingHold: charge verified
    PaymentUncertain --> Compensating: charge failure verified
    PaymentUncertain --> NeedsReview: outcome unresolved
    AwaitingPayment --> ConfirmingHold: charge succeeded
    AwaitingPayment --> Compensating: charge rejected
    ConfirmingHold --> Confirmed: inventory confirms hold
    ConfirmingHold --> Compensating: inventory confirms hold expired
    Compensating --> Cancelled: required reversals recorded
    Compensating --> NeedsReview: retries exhausted
```

An inventory timeout leaves the workflow in ConfirmingHold until a retry or status lookup establishes the outcome. A duplicate confirmation returns the recorded result. Use stable operation IDs for retries and apply replies only to their expected workflow step. Compensation releases any remaining hold and refunds a verified charge when inventory cannot confirm. A failed refund stays pending for retry or review.

## Alternatives and performance

An orchestrator provides a durable place to see progress and recover failures. Choreography reduces central coordination but makes end-to-end flow harder to inspect as participants grow. A shared local transaction gives stronger atomicity if the business can colocate the data. Distributed commit can be appropriate with compatible participants and a recovery plan for coordinator and participant failures. External payment or delivery services usually expose their own business operations and timing. Track time in each pending state and age of unresolved compensations.

## Operational limits

An expired hold cannot establish whether a timed-out charge failed. Reconcile the charge using the original operation ID before closing the workflow. Keep unresolved operations visible for manual review.

[Saga pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga) · [Compensating transactions](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
