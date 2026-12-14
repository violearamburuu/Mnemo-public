# Mnemo

Study assistant built on my own university notes (exported from Notion). Ask questions and get answers from the
notes with citations, take practice exams generated from them, or review quiz cards. It runs on a home server
(Docker) or as a desktop app on Windows (see [Desktop version](#desktop-version-windows)).

## What it does

- **Ask:** pick a subject and ask a question. The answer comes only from that subject's notes and links to the
  sections it used. If the notes don't cover it, Mnemo is told to say so instead of making something up.
- **Exam:** Mnemo writes open and multiple-choice questions from the notes, then grades each answer with short
  feedback, what was missing and where to find it in the notes.
- **Cards:** quiz cards written from the notes. You rate how well you knew each one, and the ones you didn't know
  come back before the ones you did.

How it works: notes are split into sections by heading and stored in SQLite. Full-text search (FTS5) finds the
sections relevant to a question, and only those are sent to the LLM (Gemini, Groq or any OpenAI-compatible API).
It is built with .NET 10 and Blazor Server.

**Why no vector database:** Mnemo runs on an old laptop with 2 slow cores and little free RAM. FTS5 is built into
SQLite, so it needs no ML model and no extra service. The tradeoff is that a question using different words than the
notes can miss the right section. Retrieval is behind an interface (`IChunkRetriever`), so embeddings can be added later.

**Language:** the app is built for Spanish notes. The UI is in Spanish (Uruguay), the AI is told to
answer in Spanish, and the full-text search uses Spanish stopwords and stemming
(`SpanishQueryBuilder`). Code, comments and docs are in English.

> **About this repo:** this is the repo I develop, test and deploy Mnemo from. It started as a private repo;
> its early history was rewritten to remove personal and infrastructure details (server names, addresses,
> local keys and my own planning notes). Server settings never live in the repo: they are read from files
> that are not committed (see [Deploy on your own server](#deploy-on-your-own-server)).
>
> Status: working MVP that I use every day on a small home server. The desktop build is published as a
> [GitHub release](https://github.com/violearamburuu/Mnemo-public/releases).

## Run locally

Requires the .NET 10 SDK.

```powershell
dotnet run --project src/Mnemo.Web --launch-profile http   # http://localhost:5132
dotnet test                                                # all tests, no network calls
```

Health check: `GET /health` returns `Healthy`.

The SQLite database (`mnemo.db`) is created and migrated at startup in `Mnemo:DataDirectory`
(default `src/Mnemo.Web/data/` locally, `/app/data` in Docker, `%LOCALAPPDATA%\Mnemo\data` in the desktop build).
Locally the Configuración page lets you enter AI keys (`Mnemo:KeysEditableInApp` is on in `appsettings.Development.json`).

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
| `src/Mnemo.Application` | Use cases: import, retrieval, ask, exam, quiz cards |
| `src/Mnemo.Infrastructure` | EF Core (SQLite), file importer, LLM clients (OpenAI-compatible, fallback) |
| `src/Mnemo.Web` | Blazor Server UI, HTTP endpoints and desktop mode |
| `tests/Mnemo.Tests` | xUnit tests |
| `desktop/` | Files added to the desktop build: `appsettings.Desktop.json`, `LEEME.txt` |

## Deploy

The image is built **on this PC** (Docker Desktop) and only runs on the home server.

### Deploy on your own server

Nothing about the server is committed. You need:

- A Linux server with Docker and Docker Compose, reachable over SSH with key auth (no password prompt).
- An OpenAI-compatible LLM API. `compose.yaml` expects a LiteLLM container on an external Docker network that the
  Mnemo container joins (see [LLM access](#llm-access)). Without LiteLLM, create the network anyway
  (`docker network create ai`) and put your providers in `.env` as `Llm__Providers__1__...` (provider 0, LiteLLM,
  is skipped when `LITELLM_API_KEY` is empty).
- Docker Desktop and the .NET SDK on the PC that runs `deploy.ps1`.

Then configure two files, both ignored by git:

1. **`deploy.local.ps1` on the PC:** copy `deploy.local.example.ps1` and set `$Server` (`user@host`),
   `$RemoteDir` (folder on the server, relative to the home folder) and `$AppUrls` (printed after the deploy).
   Instead of the file you can set `MNEMO_DEPLOY_SERVER`, `MNEMO_DEPLOY_DIR` and `MNEMO_APP_URLS`.
   Without these values `deploy.ps1` stops and lists what is missing.
2. **`.env` on the server**, next to `compose.yaml`: copy `.env.example` and fill it in: the LiteLLM key,
   `MNEMO_ALLOWED_HOSTS` (the host names you open Mnemo with, plus `localhost`), the uid/gid of your user
   (`id -u`, `id -g`), the Docker network of LiteLLM and the time zone.

HTTPS (needed for the iPhone home screen app) can come from Tailscale Serve in front of port 8090,
for example `tailscale serve --bg --https=8443 http://localhost:8090`.

```powershell
powershell -ExecutionPolicy Bypass -File .\deploy.ps1            # tests, build, send, start, health check
powershell -ExecutionPolicy Bypass -File .\deploy.ps1 -SkipTests
```

What it does: `dotnet test` → `docker build` (tags `mnemo:latest` and `mnemo:<git-sha>`) →
`docker save | ssh <server> docker load` → copies `compose.yaml` to the server folder →
`docker compose up -d` → waits for `/health`.

On the server (`$RemoteDir`, for example `~/apps/mnemo/`):

| Path | What |
|---|---|
| `compose.yaml` | Copied by `deploy.ps1`, don't edit it there |
| `.env` | Key and server settings (see `.env.example`), created by hand, never committed |
| `notes/` | Notion export, mounted read-write (the Apuntes page saves uploads here); must be writable by the container user |
| `data/` | SQLite database and data protection keys |

The app listens on port 8090 of the server.
Rollback: `ssh <server> "docker tag mnemo:<git-sha> mnemo:latest && cd ~/apps/mnemo && docker compose up -d"`.

### LLM access

Mnemo talks to any OpenAI-compatible chat API (`POST {BaseUrl}/chat/completions`). The services ask for a task
(`Answer` or `Exam`) and each provider maps it to one of its models. Providers come from the `Llm:Providers` list,
in order of preference; the ones without an API key are skipped, and the ones with a key but a broken setup
(no valid `BaseUrl`, a missing model) are skipped and logged at startup. When a provider fails for any reason,
including a wrong key or an unknown model, `FallbackLlmClient` logs it and moves to the next one (a 429 asking to
wait 20 s or less is first retried once); if all fail, the last error is shown. Without any key the app still runs;
the Ask, Exam and Cards buttons show a "no AI key" message.

| Setting | Example |
|---|---|
| `Llm:Providers:0:Name` | `Gemini` (used in error messages and logs) |
| `Llm:Providers:0:BaseUrl` | `https://generativelanguage.googleapis.com/v1beta/openai` |
| `Llm:Providers:0:ApiKey` | key from Google AI Studio |
| `Llm:Providers:0:AnswerModel`, `ExamModel` | `gemini-3.6-flash` |
| `Llm:Providers:0:TimeoutSeconds` | `150` (default) |
| `Llm:Providers:1:...` | the next provider, e.g. Groq: `https://api.groq.com/openai/v1`, `openai/gpt-oss-120b` |

As environment variables, `:` becomes `__` (`Llm__Providers__0__ApiKey`).

Keys can also be entered in the app, on the **Configuración** page (⚙ in the header): a Gemini key and an optional
Groq key, each with a "Probar" button that sends a one-word request. They are saved in `llm-keys.json` in the data
folder and used at once, without a restart, after the providers set in the configuration. Base URLs and model
names for these two come from `Llm:Presets` in `appsettings.json`. The page has no login, so editing is **off**
unless `Mnemo:KeysEditableInApp` is `true` (it is in `appsettings.Development.json` and in the desktop build): turn it on only where Mnemo is
reachable from that computer alone. On a server, set the keys in the configuration instead. The file is created
readable by its owner only (0600) on Linux.

On the server, `compose.yaml` sets a single provider: the LiteLLM gateway (`LITELLM_BASE_URL`, default
`http://litellm:4000/v1`, Docker network `ai`) with the key `LITELLM_API_KEY` from `.env` and the task aliases
`mnemo-answer` and `mnemo-exam`, defined in the LiteLLM config. In my setup both use Gemini `gemini-3.6-flash` with
Groq `openai/gpt-oss-120b` as fallback inside LiteLLM. Mnemo's LiteLLM key must allow both aliases **and the
fallback target**, otherwise LiteLLM skips the fallback.

**Why the server goes through LiteLLM and the desktop build doesn't.** The code is the same; only the configuration
differs. On my server LiteLLM already runs for another app, so routing Mnemo through it costs nothing and gives:

- one place for the Gemini and Groq keys, instead of a copy in each app's `.env`;
- a key per app with its own rate limit (Mnemo: 10 requests/min), so one app can't use up the free quota the
  other app shares;
- usage per app, and changing models in the LiteLLM config without redeploying Mnemo.

The desktop build runs on someone else's computer, with no gateway, so it calls Gemini and Groq directly with the
keys entered on the Configuración page, and `FallbackLlmClient` does the fallback that LiteLLM does on the server.

### Backups

Desktop build: close Mnemo and copy `%LOCALAPPDATA%\Mnemo`. Server: a backup script on the server (`~/apps/backup/make-backup.sh` in my setup) copies the database with `sqlite3 .backup` into
`extra/mnemo.db` (the live files are skipped because the db runs in WAL mode). To restore: stop the container,
copy that file to `~/apps/mnemo/data/mnemo.db`, start it again.

## Desktop version (Windows)

Mnemo can also run as a local app on one Windows computer, for someone who doesn't run a server: a zip with
`Mnemo.exe`, no .NET or Docker needed.

```powershell
powershell -ExecutionPolicy Bypass -File .\publish-desktop.ps1             # tests, then artifacts\Mnemo-<git-sha>-win-x64.zip
powershell -ExecutionPolicy Bypass -File .\publish-desktop.ps1 -SkipTests -Version 1.0.0
```

The script publishes a self-contained single-file build (about 50 MB zipped), removes the development settings,
adds `desktop/appsettings.Desktop.json` and `desktop/LEEME.txt` (instructions in Spanish for the user) and renames the
exe to `Mnemo.exe`. Releases are made by hand: run the script with `-Version`, then create the GitHub release and
attach the zip, for example `gh release create v1.0.1 artifacts\Mnemo-1.0.1-win-x64.zip --title "Mnemo v1.0.1" --notes-file notes.md`.

When `appsettings.Desktop.json` is next to the exe, Mnemo runs in desktop mode:

- listens on `http://localhost:5299` only and accepts only loopback host names (`localhost`, `127.0.0.1`, `[::1]`);
  both are set in code, because Mnemo has no login;
- keeps the database, settings and notes in `%LOCALAPPDATA%\Mnemo`, so replacing the program folder keeps them;
- opens the browser when it starts; starting it again while it runs only opens the browser;
- lets the user enter and test the AI keys on the Configuración page.

The console window must stay open: closing it stops Mnemo. Windows SmartScreen warns the first time because the exe
isn't signed ("Más información" → "Ejecutar de todas formas").

## Import notes

Export from Notion as **Markdown & CSV** and upload it from the Apuntes page (see [Upload from the browser](#upload-from-the-browser)),
or unzip it into the notes folder yourself, one top-level folder per subject:

```
notes/
  Theory of Computation 1a2b…/      -> subject "Theory of Computation"
    Automatas 3c4d….md                 -> note "Autómatas" (first # heading, or the file name)
    Unidad 2/Gramaticas.md             -> nested folders belong to the same subject
  Machine Learning/
    06-sesgo-varianza.md
  suelta.md                            -> loose files go to the subject "General"
```

- The import runs **when the app starts**, and again with the "Importar ahora" button on the Apuntes page. Locally the notes folder is `sample-notes/`
  (`appsettings.Development.json`); on the server it is `~/apps/mnemo/notes/`, in the desktop build
  `%LOCALAPPDATA%\Mnemo\notes`.
- Re-importing is safe: unchanged files are skipped (SHA-256 of the content), changed files replace their
  chunks, deleted files are removed. A missing notes folder deletes nothing.
- Only `.md` files are imported. Images (`.png`, `.jpg`, `.gif`, `.webp`) next to a note are shown on its page
  (served by `/apuntes/archivo/{noteId}/...`, only from inside the notes folder); the AI only reads the text.
- Notion HTML is cleaned on import: `<aside>` callouts become `>` quotes, `<u>` and the Notion icon `<img>` are
  removed, `<br>` in tables becomes ` · `. Code blocks are left as they are.
- Subjects never mix: a note belongs to exactly one subject.

**Notion "export page" zips** (one zip per page, `.md` + images at the zip root): the upload page puts each one in its
own folder automatically. When you unzip them by hand, unzip each one into **its own folder** inside the subject folder,
or the `image.png` files of different pages overwrite each other:

```
notes/Software Design/
  Patrones GOF - Creacionales 3ecc…/Patrones GOF - Creacionales 3ecc….md
  Patrones GOF - Creacionales 3ecc…/image.png
```

### Upload from the browser

The "Subir apuntes" card on the Apuntes page saves files into a subject folder (pick an existing subject or type a
new name) and then runs the import. It works from any device that can open Mnemo: the browser sends the files to the
server. It accepts `.md`, images (`.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`) and `.zip`.

- Each file is checked by its content, not only its extension: magic bytes for images and zips, valid UTF-8 for `.md`.
  Rejected files are listed with the reason; the rest of the upload is still saved.
- A `.zip` is extracted with its folders. If it has exactly one `.md` at its root (a Notion page export), it goes into
  a folder named after that note, so `image.png` files of different pages don't overwrite each other. `Part-N.zip`
  files inside a large Notion export are extracted too (one level). Entries Mnemo doesn't use (`.csv`, `.pdf`, ...) are
  skipped and listed.
- A zip with a path that leaves the subject folder (`../`) is refused before anything is written.
- Limits (`UploadLimits`): 20 MB per file, 200 MB per zip, 500 MB extracted, 5000 zip entries, 50 files per upload.
- An existing file with the same name is replaced.
- The whole upload is staged in `notes/.uploads/<id>/` and moved into the subject only when every file is done.
  Leaving the page cancels it: the staging folder is deleted, the notes stay as they were, and a "Subida cancelada"
  message shows on the next page. Leftover staging folders (app restarted mid-upload) are deleted at startup. The
  importer skips hidden files and folders (names starting with `.`), so staged files are never imported.
- Locally the notes folder is `sample-notes/`, so uploads made while running locally land in the repo: don't commit them.
- PDFs are not accepted yet: the importer only reads Markdown.

### Copy the notes by hand

To update the notes on the server without the browser, copy the export there and restart the container:

```powershell
scp -r ".\Theory of Computation" user@your-server:apps/mnemo/notes/
ssh user@your-server "docker restart mnemo"
```
