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
11. **One task, one branch (`task/<TASK-ID>-<short-name>`), one draft pull request** titled `<TASK-ID> <title>`. Finish by writing the completion note described in `docs/tasks/README.md`.
12. **No money from gambling, case-opening or skin-betting sites**, in code, content or configuration (decision POS-5).

Commands (the foundation task FND updates this section once the solution exists):

```
python3 docs/tasks/tools/task_index.py check
python3 docs/tasks/tools/task_index.py ready
dotnet build site/VirtualEconomyIndex.slnx -warnaserror
dotnet test site/VirtualEconomyIndex.slnx
```
