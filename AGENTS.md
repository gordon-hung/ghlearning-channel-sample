# AGENTS.md

Instructions for AI coding agents (Codex, Claude Code, GitHub Copilot, Cursor and similar tools) working in **ghlearning-channel-sample**.

## Read the README first

Before changing anything, read the project documentation:

- [README.md](README.md) - English
- [README.zh-TW.md](README.zh-TW.md) - Traditional Chinese (繁體中文)

The README explains what this sample demonstrates, how it is organised and how to run it. Treat it as the source of truth for the intent of the project.

**Keep both README files in sync.** When a change affects behaviour, configuration, setup steps or project structure described in the README, update `README.md` and `README.zh-TW.md` in the same change.

## Repository facts

- GitHub: `gordon-hung/ghlearning-channel-sample`
- Solution: `ChannelSample.sln`
- Target framework: .NET 11 (`net11.0`), defined once in `Directory.Build.props` together with `ImplicitUsings` and `Nullable`. Do not add `<TargetFramework>` to individual project files.
- Projects:
  - `ChannelSample.AppHost.UnitTest/ChannelSample.AppHost.UnitTest.csproj` (tests)
  - `ChannelSample.AppHost/ChannelSample.AppHost.csproj` (web)

## Build and test

```bash
dotnet restore
dotnet build
dotnet test
```

Tests must stay isolated: never connect to a real database server, OpenTelemetry collector or any other external service. Replace clients with substitutes or in-memory implementations. Keep line coverage at 80% or above, and make sure `dotnet build` succeeds without new warnings.

CI runs on GitHub Actions: `.github/workflows/codecov.yml`, `.github/workflows/dotnet.yml`. Keep the `dotnet-version` in every workflow in line with the target framework.

## Conventions

- Follow the existing code style and `.editorconfig`. Match the surrounding code before introducing new patterns.
- Async methods end with `Async`; interfaces start with `I`; prefer constructor or `[FromServices]` injection.
- Tests use xUnit + NSubstitute. Do not introduce other test or mocking frameworks (NUnit, MSTest, Moq, FakeItEasy). Add or update tests together with behaviour changes. Unit tests must not need external services (databases, brokers, the Internet).
- Values in `appsettings*.json` are local development samples. Never commit real secrets, tokens or connection strings.
- Commit messages follow Conventional Commits (`feat:`, `fix:`, `refactor:`, `docs:`, `chore:`, `ci:`).

## Project notes

- `MultipleDispatcher`, `MultipleChannel`, `ChannelRepo` and `SequenceGeneratorUtil` are `internal`; the test project sees them through `InternalsVisibleTo` in the csproj.
- Channels process commands on a background task with a one-second delay. Tests poll with `TestHelpers.WaitUntilAsync` instead of fixed sleeps; keep it that way to avoid flaky tests.
- `ChannelRepo` tests use an in-memory SQLite connection (`Data Source=:memory:`); never point tests at a file database.
- OpenTelemetry packages that only ship prereleases (Prometheus exporter, EF Core / gRPC instrumentation) are on their latest beta on purpose.
