# ghlearning-channel-sample

[![.NET](https://github.com/gordon-hung/ghlearning-channel-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-channel-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-channel-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-channel-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-channel-sample)

[English](README.md) | **繁體中文**

示範 [`System.Threading.Channels`](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/channels) 的 ASP.NET Core Web API。Channel 是一組同步資料結構，用來在生產者與消費者之間非同步地傳遞資料，已內建於 .NET（.NET Core 3.0 起不需額外安裝套件）。

HTTP 要求扮演**生產者**：每個要求都會變成一個 `ChannelCommand` 寫入 channel。背景的**消費者**一次讀取一個指令並寫入 SQLite，讓寫入動作依序執行，又不會鎖住處理要求的執行緒。

## 技術堆疊

- .NET 11 / ASP.NET Core Web API
- `System.Threading.Channels`（無上限、單一讀取者）
- SQLite（`Microsoft.Data.Sqlite`）
- OpenTelemetry（OTLP exporter、Prometheus、Runtime 與 ASP.NET Core instrumentation）
- OpenAPI + Swagger UI
- xUnit 與 NSubstitute

## 兩種模式

| 模式 | 類別 | 行為 |
|---|---|---|
| 單一 channel | `Channels/SingleChannel` | 所有要求共用一個 singleton channel 與一個消費者。 |
| 多個 channel | `Dispatchers/MultipleDispatcher` + `Channels/MultipleChannel` | 每個 application key 一個 channel，需要時才建立。每個 channel 會倒數 `ChannelSettings:Expiry` 秒，閒置到期時自行釋放；每個新要求都會延長期限。 |

`SequenceGeneratorUtil` 依 application 為每個指令產生遞增序號，`ChannelRepo` 則把指令寫入 `message` 資料表。

## 專案結構

| 專案 | 職責 |
|---|---|
| `ChannelSample.AppHost` | Web API、channel、dispatcher、SQLite repository 與 OpenTelemetry 設定。 |
| `ChannelSample.AppHost.UnitTest` | channel、dispatcher、repository（記憶體內 SQLite）、序號產生器與 controller 的單元測試。 |

## API

| 方法 | 路由 | 說明 |
|---|---|---|
| POST | `/api/singlechannel` | 把 `{ "message": "..." }` 推入單一 channel。 |
| POST | `/api/multiplechannel/first` | 把訊息推入 `FirstPushCommandAsync` channel。 |
| POST | `/api/multiplechannel/second` | 把訊息推入 `SecondPushCommandAsync` channel。 |
| GET | `/info` | 主機資訊與目前的 `ChannelSettings`。 |
| GET | `/healthz`、`/live` | 健康檢查。 |

## 設定

| 設定鍵 | 說明 |
|---|---|
| `ChannelSettings:Expiry` | 多 channel 模式中 channel 的閒置存活秒數（預設 600，Development 為 60）。 |
| `ConnectionStrings:Sqlite` | SQLite 連線字串，例如 `Data Source=channel.db`。 |
| `OTLP_ENDPOINT_URL`、`SERVICE_NAME` | OpenTelemetry exporter 端點與服務名稱（見 `launchSettings.json`）。 |

## 快速開始

先安裝 [.NET 11 SDK](https://dotnet.microsoft.com/download)。

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project ChannelSample.AppHost
```

在 Development 環境開啟 `/swagger` 試用 API，或使用 `ChannelSample.AppHost/ChannelSample.AppHost.http`。

## 給 AI 代理

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
