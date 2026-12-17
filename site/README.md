# Site solution

`VirtualEconomyIndex.slnx` is the public site virtualeconomyindex.com: one ASP.NET Core application (`VirtualEconomyIndex.Web`) that serves pages, `/api/` and `/embed/`, and runs background jobs in short steps when `/jobs/run` is called (decisions MIN-2 and TECH-4). Every command below runs from the repository root; `CLAUDE.md` lists them all.

## Local development

You need the .NET SDK of `site/global.json` and Docker (local database and Testcontainers only; never production, TECH-9).

```bash
docker compose -f infrastructure/compose.development.yaml up -d --wait mysql   # MySQL 8.4 on 127.0.0.1:3307
dotnet run --project site/src/VirtualEconomyIndex.Web -- --migrate             # applies migrations, exits
dotnet run --project site/src/VirtualEconomyIndex.Web                          # http://localhost:5080: pages, /api/, /embed/, /health; /jobs/run switched off
dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job <Name>      # one run of one job, step after step until complete, then exit
Jobs__Enabled=true dotnet run --project site/src/VirtualEconomyIndex.Web       # then, in a second terminal:
curl "http://localhost:5080/jobs/run?key=development-only"                     # one call of the job runner, exactly as the URL cron makes it
docker compose -f infrastructure/compose.development.yaml down --volumes       # reset the local database (deletes its data)
```

There is one application, not a separate worker process: the Web host loads the Worker jobs and the Api endpoints by module scanning, migrates at start in every environment, and `--migrate` and `--run-job` are flags of the same host. `--run-job` takes the same database lock as `/jobs/run`, ignores the schedule and `Jobs:Enabled`, and exits 0 (completed), 1 (failed), 2 (lock held) or 3 (unknown name, known names listed). `appsettings.Development.json` holds the local connection string, `Jobs:Enabled` false and `Owner:Key` `development-only`. Logs go to the console in Development and to the `application_log` table elsewhere. Building the Web project fetches the Tailwind standalone binary into `site/.tools/` and builds `Styles/site.css` when it exists.

Production is the simply.com suite, published by the workflow `.github/workflows/deploy.yml` on every merge to `main` (HOST-5). The publish check `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained -o /tmp/web-publish` builds the same output locally.

## Projects

| Project | What it holds |
|---|---|
| `src/VirtualEconomyIndex.Domain` | Entities, value objects, fee and index mathematics, calculators; no dependencies |
| `src/VirtualEconomyIndex.Data` | Database context, migrations, queries, writers, migrator, composition contracts (modules, host commands, job hooks) |
| `src/VirtualEconomyIndex.Ingestion` | One folder per data source connector; fetches and normalises, never touches the database |
| `src/VirtualEconomyIndex.Notifications` | Email, Telegram, Discord and web push senders |
| `src/VirtualEconomyIndex.Worker` | Class library: schedule reader, step-based job runner, `/jobs/run`, all jobs |
| `src/VirtualEconomyIndex.Api` | Class library: public data endpoints under `/api/` and embeds under `/embed/` |
| `src/VirtualEconomyIndex.Web` | The one deployable application and the only `Program.cs`: Razor Pages, `/health`, features |
| `tests/<Project>.Tests` | Unit tests and integration tests (`Category=Integration`, Testcontainers MySQL) of one project |
| `tests/VirtualEconomyIndex.EndToEnd` | Playwright smoke tests (`Category=EndToEnd`) against the running site and the local database |

A new feature copies the pattern folder `src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/` and registers itself with a module (`docs/06-architecture.md` section 2.3); nobody edits `Program.cs`.

## Commands that do not exist yet

| Command | Added by |
|---|---|
| `dotnet run --project site/src/VirtualEconomyIndex.Web -- --seed-sample-data` (migrate, load the sample data, exit) | workstream DAT |
| Any real job name for `--run-job` and `/jobs/run` (today the job list is empty) | workstream ING and the other job owners |
| Migrations (`dotnet ef migrations add`, run from inside `site/` because the tool manifest is `site/.config/dotnet-tools.json`) | workstream DAT |
