# ghlearning-channel-sample

[![.NET](https://github.com/gordon-hung/ghlearning-channel-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-channel-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-channel-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-channel-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-channel-sample)

**English** | [繁體中文](README.zh-TW.md)

An ASP.NET Core Web API that demonstrates [`System.Threading.Channels`](https://learn.microsoft.com/dotnet/core/extensions/channels). Channels are synchronization data structures that pass data between producers and consumers asynchronously. They ship with .NET (no extra package is needed since .NET Core 3.0).

HTTP requests act as **producers**: each request becomes a `ChannelCommand` written to a channel. A background **consumer** reads the commands one at a time and stores them in SQLite, so writes are serialized without locking the request thread.

## Tech stack

- .NET 11 / ASP.NET Core Web API
- `System.Threading.Channels` (unbounded, single reader)
- SQLite (`Microsoft.Data.Sqlite`)
- OpenTelemetry (OTLP exporter, Prometheus, runtime and ASP.NET Core instrumentation)
- OpenAPI + Swagger UI
- xUnit and NSubstitute

## Two patterns

| Pattern | Classes | Behaviour |
|---|---|---|
| Single channel | `Channels/SingleChannel` | One singleton channel and one consumer for every request. |
| Multiple channels | `Dispatchers/MultipleDispatcher` + `Channels/MultipleChannel` | One channel per application key, created on demand. Each channel counts down `ChannelSettings:Expiry` seconds and disposes itself when idle; every new request extends the expiry. |

`SequenceGeneratorUtil` gives every command an increasing sequence number per application, and `ChannelRepo` writes the commands to the `message` table.

## Project structure

| Project | Responsibility |
|---|---|
| `ChannelSample.AppHost` | Web API, channels, dispatcher, SQLite repository and OpenTelemetry setup. |
| `ChannelSample.AppHost.UnitTest` | Unit tests for the channels, dispatcher, repository (in-memory SQLite), sequence generator and controllers. |

## API

| Method | Route | Description |
|---|---|---|
| POST | `/api/singlechannel` | Pushes `{ "message": "..." }` to the single channel. |
| POST | `/api/multiplechannel/first` | Pushes a message to the `FirstPushCommandAsync` channel. |
| POST | `/api/multiplechannel/second` | Pushes a message to the `SecondPushCommandAsync` channel. |
| GET | `/info` | Host information and the current `ChannelSettings`. |
| GET | `/healthz`, `/live` | Health checks. |

## Configuration

| Key | Description |
|---|---|
| `ChannelSettings:Expiry` | Idle lifetime of a multiple channel, in seconds (600 by default, 60 in Development). |
| `ConnectionStrings:Sqlite` | SQLite connection string, e.g. `Data Source=channel.db`. |
| `OTLP_ENDPOINT_URL`, `SERVICE_NAME` | OpenTelemetry exporter endpoint and service name (see `launchSettings.json`). |

## Getting started

Prerequisite: [.NET 11 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project ChannelSample.AppHost
```

In Development, open `/swagger` to try the API, or use `ChannelSample.AppHost/ChannelSample.AppHost.http`.

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
