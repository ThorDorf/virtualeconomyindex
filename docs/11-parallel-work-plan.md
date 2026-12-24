# Parallel work plan

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

How many agents work on this repository at the same time without colliding. The mechanism is simple: every task declares the paths it owns and what it waits for, a script computes which tasks may run together, and each task is one branch and one pull request.

## 1. The five rules

1. **One task, one branch, one pull request.** Branch name `task/<TASK-ID>-<short-name>` from the latest `main`. Nobody pushes to `main`.
2. **A task edits only its owned paths**, plus its completion note `docs/tasks/done/<TASK-ID>.md`. Continuous integration fails a pull request that touches anything else (task FND builds that check).
3. **A task starts only when everything it depends on is done.** Done means the completion note is on `main`.
4. **Locks serialise the few shared files.** `schema` (Entity Framework Core migrations), `packages` (`Directory.Packages.props`), `infrastructure` (the publish workflow and shared infrastructure files). At most one in-progress task per lock.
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
| The other plan | The folder of the other plan is never read or edited by these tasks (decision REPO-1). |

`python3 docs/tasks/tools/task_index.py check` verifies the backlog: every dependency resolves, there are no cycles, and no two tasks that could run at the same time own the same path. It passes on the backlog as committed (712 tasks). Run it again after any edit to a task file.

## 3. The order of work

| Stage | What runs | Agents at once | Why |
|---|---|---|---|
| 1. Owner start | Stages 0 and 1 of `13-owner-checklist.md` | the owner, about 30 minutes | Planning pull request merged, simply.com checked, six GitHub secrets |
| 2. Live in days | The critical path FND-001, FND-005, FND-009, FND-012, FND-006, FND-014, FND-016, OPS-001, OPS-010, OPS-021, OPS-022, with the rest of FND and OPS beside it | 1 to 3 | A first page on the domain and deploy on every merge. Content tasks (CNT) run beside it because they touch no code. |
| 3. First fan-out | DAT schema chain (serial, `schema` lock); in parallel: DAT domain types and calculators, DES foundation, ING connector contract and the keyless connectors, CNT | 4 to 8 | Disjoint projects |
| 4. Wide fan-out | DAT read models, DES components, SEO plumbing, TLS calculators, ING jobs | 8 to 12 | Hundreds of tasks with no mutual dependencies |
| 5. Pages | WEB pages and TLS tool pages as their read models and components land | 8 to 12 | Each page waits only for its own parts |
| 6. Phase 2 onwards | ACC, MON, API, GRO, EXP by the same rules | 6 to 10 | |

A sensible ceiling is 10 to 12 concurrent agents.

## 4. The orchestration loop

One orchestrator (a senior model, or the owner) repeats this loop. The exact prompts are in `12-agent-runbook.md`.

1. `git pull` on `main`.
2. `python3 docs/tasks/tools/task_index.py ready --phase <current phase> --limit <N>` prints a batch of tasks whose dependencies are done, that hold no common lock and own no common path.
3. Start one agent per task, each in its own git worktree on its own branch, with the model tier the task names.
4. Each agent implements, runs the build and tests, writes its completion note, pushes and opens a draft pull request.
5. Merge as soon as continuous integration is green (decision REPO-2). Only tasks marked `senior` get a review by a senior model first. A merge publishes to production within minutes; if it breaks something, revert it and fix forward.
6. Merge. Merge order within a batch does not matter, because the batch has no shared paths.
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
| `fast` | 157 | Fully specified mechanical work: a connector from the template, a component from the design system, a glossary batch |
| `standard` | 400 | Ordinary feature work |
| `senior` | 123 | The skeleton, the scheduler, index mathematics, the billing state machine, security-sensitive code, reviews |
| `owner` | 28 | Only the owner can do it |

## 7. Quality gates on every pull request

Build with warnings as errors, unit and integration tests, format check, the owned-paths check, the script and CSS size budgets once the design foundation exists, and end-to-end tests for page tasks. A task is not done because its code exists; it is done when its acceptance list is ticked and the completion note is merged.

## 8. When the plan and reality disagree

- A specification is wrong or contradicts `01-decisions.md`: the task stops, the agent writes what it found in the pull request, and the decision or specification is corrected in its own small pull request first.
- A "Verify" fact turns out different (an endpoint, a limit, a licence): the agent records it in the completion note, and the orchestrator updates the specification and any dependent tasks.
- A task is too large: split it in the task file, keep the original identifier for the first part, give new parts the next free numbers, re-run the check and the index.
