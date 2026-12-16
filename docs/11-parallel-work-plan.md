# Parallel work plan

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

How many agents work on this repository at the same time without colliding. The mechanism is simple: every task declares the paths it owns and what it waits for, a script computes which tasks may run together, and each task is one branch and one pull request.

## 1. The five rules

1. **One task, one branch, one pull request.** Branch name `task/<TASK-ID>-<short-name>` from the latest `main`. Nobody pushes to `main`.
2. **A task edits only its owned paths**, plus its completion note `docs/tasks/done/<TASK-ID>.md`. Continuous integration fails a pull request that touches anything else (task FND builds that check).
3. **A task starts only when everything it depends on is done.** Done means the completion note is on `main`.
4. **Locks serialise the few shared files.** `schema` (Entity Framework Core migrations), `packages` (`Directory.Packages.props`), `infrastructure` (shared Compose and workflow files). At most one in-progress task per lock.
5. **A task that needs something outside its paths stops and reports.** It does not improvise. The orchestrator or the owner adds or changes a task.

## 2. Why collisions do not happen

| Collision source | How the design removes it |
|---|---|
| Central registration (`Program.cs`, lists of services, jobs, routes) | Features register themselves and are discovered by assembly scanning (decision REPO-3). Hosts are written once in the foundation chain. |
| Shared configuration file | Each feature brings its own configuration fragment file; `appsettings.json` is not edited by feature tasks. |
| Shared stylesheet and style guide page | One CSS file and one style guide entry file per component, collected by a generated index. |
| Navigation, sitemaps | Contributed through provider interfaces, not a central list. |
| Database migrations and the model snapshot | The whole launch schema is created early by a short serial chain; later schema tasks hold the `schema` lock. |
| Package versions | Central package management with the full initial list created in the foundation chain; later additions hold the `packages` lock. |
| Two agents on one page | One page area (one folder) per task; large pages are split into tasks with disjoint files. |
| Content | One Markdown file or one named batch per task. |
| The other plan | `arbitrage/` is never read or edited by these tasks (decision REPO-1). |

`python3 docs/tasks/tools/task_index.py check` verifies the backlog: every dependency resolves, there are no cycles, and no two tasks that could run at the same time own the same path. It passes on the backlog as committed (752 tasks). Run it again after any edit to a task file.

## 3. The order of work

The dependency graph has 65 levels, but most of the depth is two deliberate serial chains. In practice the work has this shape:

| Stage | What runs | Agents at once | Why |
|---|---|---|---|
| 1. Owner start | OWN "Before any agent starts" | the owner | Accounts, server, keys |
| 2. Foundation chain | FND-001 to FND-025, strictly in order | 1 senior agent | Everything else builds on the skeleton. Content tasks (CNT) and owner tasks can run beside it because they touch no code. |
| 3. Schema chain and first fan-out | DAT schema chain (serial, `schema` lock); in parallel: DAT domain types and calculators, DES foundation chain, ING connector contract, OPS, CNT | 4 to 6 | Disjoint projects |
| 4. Wide fan-out | ING connectors (one each), DAT read models (one each), DES components (one each), SEO plumbing, TLS calculators, CNT | 8 to 12 | This is where parallelism pays: about 250 tasks with no mutual dependencies |
| 5. Pages | WEB pages, TLS tool pages, ING jobs, VAL experiment set-up, EXP pilot chain | 8 to 12 | Each page waits only for its own read models and components |
| 6. Release | SEO launch checklist, cohort release, OPS production | 2 to 3 | Mostly serial by nature |
| 7. Phase 2 onwards | ACC, MON, API, GRO, EXP by the same rules, gated by VAL results | 6 to 10 | |

A sensible ceiling is 10 to 12 concurrent agents. Above that, review and merge become the bottleneck, not writing.

## 4. The orchestration loop

One orchestrator (a senior model, or the owner) repeats this loop. The exact prompts are in `12-agent-runbook.md`.

1. `git pull` on `main`.
2. `python3 docs/tasks/tools/task_index.py ready --phase <current phase> --limit <N>` prints a batch of tasks whose dependencies are done, that hold no common lock and own no common path.
3. Start one agent per task, each in its own git worktree on its own branch, with the model tier the task names.
4. Each agent implements, runs the build and tests, writes its completion note, pushes and opens a draft pull request.
5. A reviewer (senior model) reviews each pull request against the task's acceptance list. Fix requests go back to the same agent.
6. Merge when continuous integration is green and the review passes. Merge order within a batch does not matter, because the batch has no shared paths.
7. Repeat. Owner actions that became ready are printed at the end of step 2.

## 5. Merge and conflict rules

- Squash merge, pull request title `<TASK-ID> <title>`.
- A pull request that is behind `main` is updated by merging `main` into it, never by rebasing shared history.
- A merge conflict means a rule was broken (two tasks touched one file). Do not resolve it by hand and move on: find which task left its owned paths, fix that task's file list, and re-run the check script.
- If two ready tasks turn out to need the same new file, the orchestrator runs them one after the other and adds a dependency line to the later task.

## 6. Model tiers

Each task names a tier. The mapping is in the runbook and can be changed in one place.

| Tier | Tasks | Use for |
|---|---|---|
| `fast` | 159 | Fully specified mechanical work: a connector from the template, a component from the design system, a glossary batch |
| `standard` | 410 | Ordinary feature work |
| `senior` | 146 | The skeleton, the scheduler, index mathematics, the billing state machine, security-sensitive code, reviews |
| `owner` | 37 | Only the owner can do it |

## 7. Quality gates on every pull request

Build with warnings as errors, unit and integration tests, format check, the owned-paths check, the script and CSS size budgets once the design foundation exists, and end-to-end tests for page tasks. A task is not done because its code exists; it is done when its acceptance list is ticked and the completion note is merged.

## 8. When the plan and reality disagree

- A specification is wrong or contradicts `01-decisions.md`: the task stops, the agent writes what it found in the pull request, and the decision or specification is corrected in its own small pull request first.
- A "Verify" fact turns out different (an endpoint, a limit, a licence): the agent records it in the completion note, and the orchestrator updates the specification and any dependent tasks.
- A task is too large: split it in the task file, keep the original identifier for the first part, give new parts the next free numbers, re-run the check and the index.
