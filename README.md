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

The SQLite database (`mnemo.db`) is created and migrated at startup in `Mnemo:DataDirectory`
(default `src/Mnemo.Web/data/` locally, `/app/data` in Docker).

### Database migrations

```powershell
dotnet tool restore     # installs dotnet-ef from dotnet-tools.json
dotnet ef migrations add <Name> -p src/Mnemo.Infrastructure -s src/Mnemo.Infrastructure -o Persistence/Migrations
```

The full-text index (`ChunksFts`, SQLite FTS5) is created with raw SQL in the `AddChunkFullTextSearch` migration.

## Project layout

| Project | What it holds |
|---|---|
| `src/Mnemo.Domain` | Entities and domain rules, no dependencies |
| `src/Mnemo.Application` | Use cases: import, retrieval, ask, exam |
| `src/Mnemo.Infrastructure` | EF Core (SQLite), file importer, LiteLLM client |
| `src/Mnemo.Web` | Blazor Server UI and HTTP endpoints |
| `tests/Mnemo.Tests` | xUnit tests |

## Deploy

The image is built **on this PC** (Docker Desktop) and only runs on the home server.

```powershell
powershell -ExecutionPolicy Bypass -File .\deploy.ps1            # tests, build, send, start, health check
powershell -ExecutionPolicy Bypass -File .\deploy.ps1 -SkipTests
```

What it does: `dotnet test` → `docker build` (tags `mnemo:latest` and `mnemo:<git-sha>`) →
`docker save | ssh your-server docker load` → copies `compose.yaml` to `~/apps/mnemo/` →
`docker compose up -d` → waits for `/health`.

On the server (`~/apps/mnemo/`):

| Path | What |
|---|---|
| `compose.yaml` | Copied by `deploy.ps1`, don't edit it there |
| `.env` | `LITELLM_API_KEY`, created by hand, never committed |
| `notes/` | Notion export, mounted read-only |
| `data/` | SQLite database and data protection keys |

URLs: `https://your-server.your-tailnet.ts.net:8443` (Tailscale Serve) or `http://your-server:8090`.
Rollback: `ssh your-server "docker tag mnemo:<git-sha> mnemo:latest && cd ~/apps/mnemo && docker compose up -d"`.

## Import notes

_Coming in step 6._
