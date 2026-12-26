# Conditional writes and problem details

[ASP.NET Core and Web APIs](README.md) · [Engineering Lab](../../README.md)

Two clients read the same booking and both submit a reservation. A strong entity tag identifies the version a client observed. Require `If-Match` on the state-changing request and evaluate the precondition at the same boundary as the write.

## API contract

The Minimal API exposes `GET /bookings/{id}` and `POST /bookings/{id}`. GET returns capacity and reserved seats plus an ETag. POST submits a positive number of seats against that same target. ASP.NET Core binds the route and JSON payload. The handler validates input and headers, then the [store](../../src/EngineeringLab.Api/BookingStore.cs) compares and updates under a per-booking lock. Random opaque tags are replaced on each successful write, including across process lifetimes. The host keeps state in memory and starts with two demonstration bookings.

| Result | Client interpretation |
| --- | --- |
| `200 OK` | The write applied. Use the new representation and ETag. |
| `400 Bad Request` | The input or validator list is invalid. |
| `404 Not Found` | The route has no matching booking. |
| `409 Conflict` | The version matched but available capacity could not satisfy the request. |
| `412 Precondition Failed` | None of the supplied strong tags matched. Read current state and reconsider the command. |
| `428 Precondition Required` | Supply an `If-Match` precondition. |

`If-Match: *` checks existence. It deliberately provides no version comparison and remains subject to capacity. Teams that require a specific version for every write can choose a stricter application contract. Weak tags never satisfy strong comparison. In this lab, `AddProblemDetails` and the exception/status middleware provide machine-readable errors with compatible content negotiation. HTTP tests exercise the contract using `WebApplicationFactory`.

## Run the lab

In one terminal:

```bash
dotnet run --project src/EngineeringLab.Api -- --urls http://127.0.0.1:5080
```

In a second terminal:

```bash
url=http://127.0.0.1:5080/bookings/matinee
tag=$(curl -fsS -D - -o /dev/null "$url" | awk 'tolower($1) == "etag:" { sub(/\r$/, "", $2); print $2 }')
curl -i "$url" -H "If-Match: $tag" -H 'Content-Type: application/json' -d '{"seats":1}'
curl -i "$url" -H "If-Match: $tag" -H 'Content-Type: application/json' -d '{"seats":1}'
```

The first POST returns 200 and the second returns 412. See the [integration tests](../../tests/EngineeringLab.IntegrationTests/BookingApiTests.cs).

## Trade-offs and interview discussion

**Why can two requests pass even when middleware checks the header?** The check and mutation can interleave. A database-backed service normally couples the version predicate and update in a single statement or transaction. Authorization and representation-specific validator policy matter in a real deployment.

**Can a client safely resend the same write with the latest ETag after a timeout?** The first request may have applied. Fetching a new ETag only tells you the current version. To distinguish an intentional second reservation from a retry, use a durable command ID scoped to the client or tenant, validate that the payload matches, and persist the outcome with the mutation.

**What is the cost of checking an ETag?** Header parsing and comparison are small compared with a contended database write in this scenario. The practical cost comes from conflict frequency and additional reads during recovery. For capacity-only commands, an atomic conditional decrement may avoid unnecessary conflicts from unrelated changes.

[HTTP semantics and If-Match](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.1) · [RFC 6585 and 428](https://www.rfc-editor.org/rfc/rfc6585.html#section-3) · [Minimal API integration tests](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/test-min-api?view=aspnetcore-10.0)
