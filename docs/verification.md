# Verification

## Initial local verification - December 30, 2026

Environment: Windows 11, Docker Desktop with Linux containers, .NET 10 SDK container, PostgreSQL 17, Redis 7 Alpine and Chromium. Tests were executed on the developer's laptop, not in the original source-authoring environment.

| Check | Observed result |
| --- | --- |
| Docker Compose build and startup | Both application images built; four services running |
| API health | HTTP 200, `{"status":"UP"}`; PostgreSQL connectivity checked by the endpoint |
| PostgreSQL and Redis startup | Both containers reported healthy |
| Manual booking | Selected A3 and A4, reserved both and confirmed a $190 simulated order |
| Cross-session inventory | Held seats visible in a separate browser session; sold seats unavailable |
| Release and expiration | Manual release and five-minute expiry returned seats to available inventory |
| Sales summary | Two tickets, $190 demo revenue and 192 seats after the initial manual booking |
| API smoke test | Passed: concurrent holds, idempotent checkout, price, release and validation |
| xUnit | 9/9 passed; build reported zero warnings and errors |
| SignalR | WebSocket HTTP 101; `InventoryChanged` message observed when another session held a seat |
| Polling | Repeated successful seat requests observed |
| Playwright | 1/1 passed: browse events and book an available seat |

## Subsequent changes

- Homepage redesign: eight manual regression checks passed (navigation, search, category filtering, seat map, pricing, reserve/release and sales view).
- Catalog expansion: eight manual regression checks passed (12 events, realistic showtimes, categories, search, preserved bookings, new seat inventory, reserve/release and sales totals). Total event capacity increased to 576.

The initial automated suite results predate these two updates. A full automated regression run against the latest revision is still pending.

## Reproduce

See the [README](../README.md#tests) for the Docker and host-tool commands. The smoke and Playwright tests create demo bookings. Use disposable data or a separate test environment when needed. Do not delete a database volume containing data you wish to keep.

## Remaining verification and limitations

- Hosted GitHub Actions execution and full automated regression against the latest revision.
- Standalone TypeScript check, dependency vulnerability audit and dependency lockfile verification.
- Redis cache effectiveness and failure recovery, load testing, comprehensive security and accessibility testing.
- Separate test database, authentication, authorization, production migrations and deployment are not implemented.

These results describe a local portfolio prototype, not production readiness or measured performance at scale.
