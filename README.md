# Mnemo

Self-hosted study assistant built on my own university notes (exported from Notion).
Ask questions and get answers from the notes with citations, or take an exam generated from them.

> Status: work in progress. See [PROGRESS.md](PROGRESS.md) for the plan and what's done.

## Run locally

Requires the .NET 10 SDK.

```powershell
dotnet run --project src/Mnemo.Web --launch-profile http   # http://localhost:5132
dotnet test                                                # all tests, no network calls
```

Health check: `GET /health` returns `Healthy`.

## Project layout

| Project | What it holds |
|---|---|
| `src/Mnemo.Domain` | Entities and domain rules, no dependencies |
| `src/Mnemo.Application` | Use cases: import, retrieval, ask, exam |
| `src/Mnemo.Infrastructure` | EF Core (SQLite), file importer, LiteLLM client |
| `src/Mnemo.Web` | Blazor Server UI and HTTP endpoints |
| `tests/Mnemo.Tests` | xUnit tests |

## Deploy

_Coming in step 2._

## Import notes

_Coming in step 6._
