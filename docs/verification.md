# Verification

Source and configuration are included for the .NET version. The authoring environment does not have Docker or the .NET SDK and cannot reach the npm/NuGet registries. Do not treat this as a verified runnable release yet.

Local checks: TypeScript syntax transpilation, JavaScript syntax, JSON/YAML/XML parsing, and archive integrity. These are not a substitute for a complete build or runtime tests.

Pending: NuGet restore, .NET compilation, xUnit execution, Next.js build and full type check, PostgreSQL and Redis integration, SignalR browser behavior, Playwright execution, and GitHub Actions execution. No test-pass badge or screenshots are supplied before the runtime checks.

After a successful local build, capture the event list and reservation flow with your browser; do not include credentials or personal details. Record the commands and actual results, and commit the npm lockfile generated on your machine. Review package audit output and apply necessary updates.
