# Repository maintenance and publication

Repository name: `stagepass`. The project is an independent local ticketing demo using fictional events and simulated payments.

## Before publishing or releasing

1. Review source changes, the tracked file list and commit history for credentials, personal data, database dumps and generated files. The Compose password is a local demonstration default, not a production secret.
2. Build locally and run the relevant regression tests. Record actual results in [verification notes](verification.md). Do not report hosted CI results before they are observed.
3. Retain the npm lockfile when generated and review dependency audit findings. Review licensing before inviting reuse.
4. Add actual application screenshots if useful, excluding browser account details, local personal paths and credentials.
5. Commit meaningful changes with accurate descriptions. Preserve genuine commit history and timestamps.
6. Publish privately for an initial hosted CI check if desired, then review the Actions results before making the repository public. Do not expose the running local demo to the internet.

Suggested repository description: Full-stack event ticketing demo with React, ASP.NET Core, PostgreSQL and transactional seat reservations.

Suggested topics: `react`, `nextjs`, `typescript`, `aspnet-core`, `dotnet`, `postgresql`, `redis`, `signalr`, `docker`, `playwright`.

## Future changes

Track improvements as issues, make incremental changes, test them, and use tags or releases to identify meaningful versions. Known limitations include isolated test data, authentication, production migrations, deployment and performance validation. Maintain accurate technical documentation and record verified implementation and testing results.
