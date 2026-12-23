# Rules for every agent working in this repository

This repository holds the public site virtualeconomyindex.com (`site/`, `content/`, `infrastructure/`, `extension/`, planned in `docs/`). `arbitrage/` is a separate private application: never read or edit it from here. If `/mnt/project-files/skills/start-work.md` exists on your machine, read it first; where it differs from this file on reading, testing or pull requests, it wins.

## Read little
- `docs/` is over 1 MB and `docs/01-decisions.md` is 50 KB. Never read a whole file there: `grep -n "WORD" docs/01-decisions.md`, or `grep -n "^#" FILE` and then the one section. Working from a task in `docs/tasks/`? Read the task and the sections it names under "Read first".
- `docs/01-decisions.md` wins over every other document. Make no design decisions it already makes. If something is missing, contradictory or impossible, say so; do not improvise.

## Rules that are easy to break here
1. **No abbreviated names** in code, file names, database objects or prose: `marketplaceIdentifier`, not `mktId`. Standard technical acronyms (URL, HTML, CSS, API, JSON, SQL, HTTP, DNS, TLS, SVG, CSV) are fine.
2. **Nothing hardcoded.** Fees, limits, intervals, thresholds and switches live in configuration. Secrets come from environment variables and are never committed; this repository is public.
3. **Features register themselves** (`docs/06-architecture.md` section 2.3). Do not edit `Program.cs`, the shared layout, `appsettings.json`, the solution file or `Directory.Packages.props` for a feature. Copy the pattern folder `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/`.
4. **Every page works without JavaScript** and stays inside the script and CSS budgets (`docs/09-interface-design-system.md` section 7).
5. **No money from gambling, case-opening or skin-betting sites**, in code, content or configuration (decision POS-5).
6. A fact marked "Verify" is checked against the primary source by whoever first depends on it.
7. Task work: edit only the task's owned paths, on `task/<TASK-ID>-<short-name>`, and finish with the completion note `docs/tasks/done/<TASK-ID>.md` (`docs/tasks/README.md`).

## Tests
- Run the tests for what you changed, once. Don't run the full suite, compare old and new, or re-run passing tests unless asked; continuous integration runs everything.
- Write a test for logic that can show a wrong price or lose data. None for texts, styles or small changes.
- For a migration, a deletion or a bug that is hard to reproduce, check as much as you need to.
- Never call a real marketplace in a test. Never skip or disable a test to get a green build.
- Do what was asked. If you notice other work worth doing, list it at the end and leave it alone.

## Commands, from the repository root
```
dotnet build site/VirtualEconomyIndex.slnx -v quiet -nologo -clp:NoSummary
dotnet test site/tests/VirtualEconomyIndex.Web.Tests --nologo --filter "Category!=EndToEnd&FullyQualifiedName~PART"   # needs Docker for database tests
dotnet format site/VirtualEconomyIndex.slnx --include FILES
docker compose -f infrastructure/compose.development.yaml up -d --wait mysql      # local MySQL on 127.0.0.1:3307
dotnet run --project site/src/VirtualEconomyIndex.Web                             # http://localhost:5080
dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job <Name>         # one job until complete
```
End-to-end tests need the local database and, once after a build, `pwsh site/tests/VirtualEconomyIndex.EndToEnd/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium`. Owned paths: `python3 .github/scripts/check_owned_paths.py --branch "$(git branch --show-current)" --base origin/main`. Everything else is in `site/README.md` and `docs/tasks/README.md`. A publish check rewrites `packages.lock.json` files: do not commit that. Docker is for development only (TECH-9).
