# Design notes

## Reservation lifecycle

AVAILABLE -> HELD -> SOLD. An active hold expires after five minutes or can be released. The seat query treats expired holds as available immediately; the next reservation for that event clears expired ownership in the database. Checkout never accepts an expired hold.

## Concurrency

All inventory mutations take the same PostgreSQL event-row lock inside a transaction. A competing caller waits, reads committed inventory and receives HTTP 409 if the seat is no longer available. The unique index on order HoldId is an additional guard against duplicate orders. Prices are taken from the database, not the browser. The lock is coarse: one hot event can become a bottleneck. A next step would be ordered seat-level locks and measurements under contention, not adding distributed locks without evidence.

## Cache and notifications

Redis caches only the catalog for two minutes. If the cache fails, the catalog falls back to the database. Availability is queried directly. SignalR sends an event ID after commit, and the browser fetches authoritative inventory. It is a best-effort notification, not a reliable event bus; polling handles missed notifications and hold expiry. Multiple API instances would need a SignalR backplane or service.

## API

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /api/events | Catalog |
| GET | /api/events/{id}/seats | Current inventory |
| POST | /api/holds | Reserve `{ "eventId": 1, "seats": ["A1"] }` |
| POST | /api/holds/{id}/checkout | Confirm simulated order |
| DELETE | /api/holds/{id} | Release reservation |
| GET | /api/summary | Aggregate sales |
| GET | /health | PostgreSQL connectivity |

Validation errors use 400, missing IDs 404, conflicting reservations 409, mutation rate limiting 429. SignalR uses `/hubs/inventory` on the API port; local CORS allows only the two loopback frontend origins. The UI accesses REST through Next.js rewrites.

## Local demo decisions

- EF Core EnsureCreated initializes a fresh schema, then seeds events. It is not a migrations system. Do not share the volume with the older Java version. Multi-instance startup and migration coordination are outside scope.
- The Compose password is a non-secret local default. Only frontend and API ports are published, bound to loopback. Production requires secret management, TLS, authentication, authorization, rate limits at the edge, protected order identifiers and separate operational access.
- The fixed-window limiter operates per observed IP, which may be the frontend proxy. A deployment should configure trusted forwarding and limits accordingly.
- No actual performance or load-test measurements are available. The design favors correctness and clarity over throughput claims.
