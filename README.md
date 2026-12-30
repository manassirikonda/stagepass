# StagePass

A small ticketing app for discovering local events, reserving seats and completing a demo checkout. The main technical problem is keeping inventory consistent when more than one person wants the same seat.

The app uses fictional events, does not collect payments, and is intended to run locally. It is not affiliated with a ticketing company.

## Run locally

Requirements: Docker Desktop (Linux containers), Docker Compose and internet access for the first build.

```sh
docker compose up --build -d
```

Open [localhost:3000](http://localhost:3000). The API health endpoint is [localhost:8080/health](http://localhost:8080/health). If the page opens before the API has finished initializing, wait for the health endpoint and retry.

```sh
docker compose ps
docker compose logs -f backend
docker compose down
```

The database volume survives a normal shutdown. To reset **only this project's demo database**, run `docker compose down -v` (deletes bookings), then start again.

## What it does

- Browse and filter twelve sample events; select up to six seats.
- Hold a seat selection for five minutes; release it or confirm a simulated order.
- Resolve competing reservations in PostgreSQL; repeated checkout returns the same order.
- Show updated inventory with SignalR notifications and polling as a fallback.
- Display aggregate ticket sales and revenue.

## Stack

Next.js / React / TypeScript; C# / ASP.NET Core on .NET 10; EF Core / PostgreSQL; Redis for catalog caching; SignalR; Docker Compose.

```mermaid
flowchart TD
    Browser[Next.js / React] -->|REST| API[ASP.NET Core]
    API -->|EF Core / transactions| DB[(PostgreSQL)]
    API -->|Catalog cache| Cache[(Redis)]
    API -->|SignalR inventory notifications| Browser
```

A reservation, checkout or release locks the event row for the duration of the transaction. Inventory writes for the same event are serialized; different events can proceed independently. PostgreSQL, not Redis, decides whether a seat can be sold. This is deliberately simpler than a distributed lock. See [design notes](docs/design.md) for the trade-offs.

## Tests

The CI workflow runs xUnit business-rule tests, TypeScript checking, an API smoke test and a Playwright booking flow against Docker Compose.

With the application running and Node.js installed locally:

```sh
node tests/smoke.mjs
cd frontend
npm install
npx playwright install chromium
npm run test:e2e
```

With .NET 10 SDK installed locally:

```sh
dotnet test backend/StagePass.Tests/StagePass.Tests.csproj
```

Both test suites that book seats change the demo inventory. Use a fresh demo database when necessary. The Docker build itself does not require Node or .NET installed on the host.

## Scope

This is a local prototype, not a production ticketing service. No authentication, real payments, admin authorization, public cloud deployment or production migrations are included. Hold identifiers act as bearer capabilities. The sales page is intentionally aggregate-only. Do not expose the demo to the public internet without addressing these limitations.

Development started from an AI-assisted starter; review and verification are tracked separately. See [verification notes](docs/verification.md).
