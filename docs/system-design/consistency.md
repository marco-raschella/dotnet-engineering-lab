# Eventual consistency and distributed transactions

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

Inventory and payment have independent stores. The system should converge to a confirmed order when both succeed, or release inventory and cancel or refund when the order cannot complete. Product design must assign meaning to the pending period and provide a path for unresolved outcomes.

## Saga and recovery

Persist a workflow row recording each step, its operation ID and the next action. Publish the intent for each step using the same transaction as its workflow state. Inventory creates a hold, payment authorizes using a stable reference, and the workflow either confirms the order or starts compensation. A database can atomically update one service's state and schedule its own follow-up. Cross-service atomicity is replaced by explicit transitions and recovery rules.

```mermaid
stateDiagram-v2
    [*] --> AwaitingHold
    AwaitingHold --> AwaitingPayment: hold acquired
    AwaitingHold --> Rejected: hold denied
    AwaitingPayment --> PaymentUncertain: deadline exceeded
    PaymentUncertain --> Confirmed: charge verified and hold valid
    PaymentUncertain --> Compensating: failure or expired hold confirmed
    PaymentUncertain --> NeedsReview: outcome unresolved
    AwaitingPayment --> Confirmed: payment accepted and hold valid
    AwaitingPayment --> Compensating: rejection or expired hold
    Compensating --> Cancelled: required reversals recorded
    Compensating --> NeedsReview: retries exhausted
```

In this model a success transition assumes inventory has atomically confirmed the still-valid hold. Compensation is a new business operation. A refund can fail, have a fee or appear later on a statement. Step retries, out-of-order replies and repeated compensation each need stable identities and monotonic state changes. A successful late payment after inventory release needs reconciliation and potentially a refund.

## Alternatives and performance

An orchestrator provides a durable place to see progress and recover failures. Choreography reduces central coordination but makes end-to-end flow harder to inspect as participants grow. A shared local transaction gives stronger atomicity if the business can colocate the data. Distributed commit can be appropriate with compatible participants and a recovery plan for coordinator and participant failures. External payment or delivery services usually expose their own business operations and timing. Track time in each pending state and age of unresolved compensations.

## Interview discussion

**Payment times out. Why can immediate compensation create a second failure?** A response timeout can conceal a successful charge. Releasing inventory can lead to a paid order with no stock. Keep the unknown outcome durable, query or reconcile by the original operation ID, then advance the appropriate state.

[Saga pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga) · [Compensating transactions](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
