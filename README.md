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

Export from Notion as **Markdown & CSV** and unzip it into the notes folder, one top-level folder per subject:

```
notes/
  Theory of Computation 1a2b…/      -> subject "Theory of Computation"
    Automatas 3c4d….md                 -> note "Autómatas" (first # heading, or the file name)
    Unidad 2/Gramaticas.md             -> nested folders belong to the same subject
  Machine Learning/
    06-sesgo-varianza.md
  suelta.md                            -> loose files go to the subject "General"
```

- The import runs **when the app starts**. Locally the notes folder is `sample-notes/`
  (`appsettings.Development.json`); on the server it is `~/apps/mnemo/notes/`.
- Re-importing is safe: unchanged files are skipped (SHA-256 of the content), changed files replace their
  chunks, deleted files are removed. A missing notes folder deletes nothing.
- Only `.md` files are read (CSV and images are ignored). Subjects never mix: a note belongs to exactly one subject.

To update the notes on the server, copy the export there and restart the container:

```powershell
scp -r ".\Theory of Computation" user@your-server:apps/mnemo/notes/
ssh user@your-server "docker restart mnemo"
```
