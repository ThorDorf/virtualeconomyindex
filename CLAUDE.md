# Rules for every agent working in this repository

This repository holds two things: the public site virtualeconomyindex.com (`site/`, `content/`, `infrastructure/`, `extension/`, planned in `docs/`) and the private CS Arbitrage application (`arbitrage/`, with its own plan in `arbitrage/docs/`). These rules are for work on the public site.

1. **Work from a task.** Tasks are in `docs/tasks/`. Read `docs/01-decisions.md`, `docs/tasks/README.md`, your task and its "Read first" sections before writing anything. Do not start a task whose dependencies are not done (`python3 docs/tasks/tools/task_index.py ready`).
2. **Edit only your task's owned paths**, plus `docs/tasks/done/<TASK-ID>.md`. Never read or edit `arbitrage/`.
3. **Make no design decisions.** They are in `docs/01-decisions.md` and the specification documents. If something is missing, contradictory or impossible, stop and report it in your pull request or reply. Do not improvise.
4. **`docs/01-decisions.md` wins** over every other document.
5. **No abbreviated names** in code, file names, database objects or prose: `marketplaceIdentifier`, not `mktId`. Standard technical acronyms (URL, HTML, CSS, API, JSON, SQL, HTTP, DNS, TLS, SVG, CSV) are fine.
6. **Nothing hardcoded.** Fees, limits, intervals, thresholds and feature switches live in configuration. Secrets come from environment variables and are never committed.
7. **Never register a feature centrally.** Do not edit `Program.cs`, a shared list, the shared layout, `appsettings.json`, the solution file or `Directory.Packages.props` unless that is your task and it holds the lock. Features register themselves (`docs/06-architecture.md` section 2.3).
8. **Tests come with the code**, in the same task. Never call a real marketplace in a test; use recorded fixtures. Never skip or disable a test to get a green build.
9. **Every page works without JavaScript** and stays inside the script and CSS budgets (`docs/09-interface-design-system.md` section 7).
10. **Facts marked "Verify"** must be checked against the primary source by the first task that depends on them; record the result in the completion note.
11. **One task, one branch (`task/<TASK-ID>-<short-name>`), one draft pull request** titled `<TASK-ID> <title>`. Finish by writing the completion note described in `docs/tasks/README.md`, push once, and mark the pull request ready: a draft gets no checks.
12. **No money from gambling, case-opening or skin-betting sites**, in code, content or configuration (decision POS-5).

Commands, run from the repository root (`site/README.md` explains local development). Docker is for the local database and Testcontainers only, never production (TECH-9); production is published by workstream OPS's workflow, never by hand from here.

```
# Backlog
python3 docs/tasks/tools/task_index.py check
python3 docs/tasks/tools/task_index.py ready

# Restore, format, build (as continuous integration runs them)
dotnet restore site/VirtualEconomyIndex.slnx --locked-mode
dotnet format site/VirtualEconomyIndex.slnx --verify-no-changes --no-restore
dotnet build site/VirtualEconomyIndex.slnx -warnaserror

# Tests before every pull request (integration tests need Docker running)
dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"
dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=Integration&Category!=EndToEnd"   # unit tests only
dotnet test site/VirtualEconomyIndex.slnx --filter "Category=Integration"                       # integration tests only

# End-to-end tests (need the local database below; install Chromium once after a build)
pwsh site/tests/VirtualEconomyIndex.EndToEnd/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium
dotnet test site/tests/VirtualEconomyIndex.EndToEnd

# Owned-path check, as the pull request workflow runs it (on your task branch, after committing)
python3 -m unittest discover -s .github/scripts/tests
python3 .github/scripts/check_owned_paths.py --branch "$(git branch --show-current)" --base origin/main

# Local database: MySQL 8.4 on 127.0.0.1:3307
docker compose -f infrastructure/compose.development.yaml up -d --wait mysql   # start
docker compose -f infrastructure/compose.development.yaml down --volumes       # reset: deletes all local data; then start again

# Run the site (http://localhost:5080, Development, migrates at start, /jobs/run switched off)
dotnet run --project site/src/VirtualEconomyIndex.Web
dotnet run --project site/src/VirtualEconomyIndex.Web -- --migrate             # apply migrations and exit
dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job <Name>      # run one job step after step until complete, then exit
Jobs__Enabled=true dotnet run --project site/src/VirtualEconomyIndex.Web       # then, in a second terminal:
curl "http://localhost:5080/jobs/run?key=development-only"                     # one call of the job runner, exactly as the URL cron makes it

# Publish check (self-contained win-x86, like production; it rewrites packages.lock.json files: do not commit that)
dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained -o /tmp/web-publish
```

A new feature copies the pattern folder `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/` (options, configuration fragment, service collection extension, module).
