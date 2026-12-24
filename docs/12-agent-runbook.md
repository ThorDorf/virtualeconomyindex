# Agent runbook

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

How to start the work. Three ways, from least to most hands-on. All three follow `11-parallel-work-plan.md`.

## 0. Before the first agent

1. Merge the planning pull request so `docs/` is on `main`.
2. Follow `13-owner-checklist.md`. It says, stage by stage, what the owner does and when to paste which prompt to start agents. Stage 1 (simply.com and GitHub secrets, about 30 minutes) can happen while the first agents work; only the first publish (OPS-022) waits for it.
3. Decide the model for each tier. Suggested: `fast` = Claude Haiku 5.5 (`claude-haiku-5-5`), `standard` = Claude Sonnet 5.5 (`claude-sonnet-5-5`), `senior` = Claude Opus 5.5 (`claude-opus-5-5`). Reviews always use the senior tier.

Useful commands, from the repository root:

```
python3 docs/tasks/tools/task_index.py check              # backlog is consistent
python3 docs/tasks/tools/task_index.py ready              # everything that may start now
python3 docs/tasks/tools/task_index.py ready --phase 1 --limit 8   # a batch safe to run together
python3 docs/tasks/tools/task_index.py index              # rebuild docs/tasks/index.md
```

## 1. Easiest: ask in the project chat

Paste this into the project chat. It runs one batch and reports back; repeat it until the phase is done.

> In the virtualeconomyindex repository, act as orchestrator following docs/12-agent-runbook.md section 4. Current phase: 0. Run one batch of up to 8 tasks in parallel, each with a subagent in its own worktree using the model tier the task names. Merge each pull request when continuous integration is green (senior tasks get a senior review first), and tell me which tasks merged, which need me, and which owner actions are now ready.

## 2. One task by hand

Use this for the critical path (FND-001, FND-005, FND-009, FND-012, FND-006, FND-014, FND-016, OPS-001, OPS-010, OPS-021, OPS-022, one at a time, senior tier) and whenever you want to watch a task closely. Paste into a Claude Code session opened on the repository:

> Read CLAUDE.md, docs/01-decisions.md and docs/tasks/README.md. Then execute task **FND-001** from docs/tasks/FND-foundation.md exactly as written: read its "Read first" sections, work on branch `task/FND-001-<short-name>` from the latest main, edit only its owned paths, run its acceptance checks, write docs/tasks/done/FND-001.md, push, and open a draft pull request titled "FND-001 <title>". If anything in the task is impossible, contradictory or needs a file outside its owned paths, stop and tell me instead of improvising.

## 3. Many tasks from a terminal

Each agent needs its own working copy. Git worktrees give that without cloning:

```
git fetch origin
for TASK in $(python3 docs/tasks/tools/task_index.py ready --phase 1 --limit 8 | grep -o '^[A-Z]\{3\}-[0-9]\{3\}'); do
  git worktree add "../worktrees/$TASK" -b "task/$TASK" origin/main
done
```

Then start one Claude Code session per worktree with the prompt of section 2 (replace the task identifier and file). Non-interactive form, to be verified against `claude --help` for your installed version:

```
cd ../worktrees/ING-006 && claude -p "<the prompt of section 2 for ING-006>" --model claude-haiku-5-5
```

Remove a worktree after its pull request merges: `git worktree remove ../worktrees/ING-006`.

## 4. The orchestrator's procedure

An orchestrating agent (senior tier) follows these steps for each batch.

1. `git checkout main && git pull`. Run `python3 docs/tasks/tools/task_index.py check`; if it reports problems, fix the task files first.
2. Run `python3 docs/tasks/tools/task_index.py ready --phase <phase> --limit <N>`. The output is the batch. Do not add tasks to it by hand: the script has already excluded tasks that share a lock or a path.
3. For each task in the batch, start one subagent in an isolated worktree with the prompt of section 2 and the model of the task's tier. Start them in one message so they run concurrently.
4. When a subagent returns, check that continuous integration is green and the completion note exists. For tasks marked `senior`, a senior model also reviews the pull request against the acceptance list. Request fixes from the same subagent, at most twice; after that, mark the task as needing the owner.
5. Merge passing pull requests (squash). Each merge publishes to simply.com by FTP (HOST-5); if production breaks, revert the merge first and fix after. Then `git pull` and run the check script again.
6. Report: merged tasks, failed tasks with the reason, owner actions now ready, and the next batch.

Rules for the orchestrator: never resolve a merge conflict by hand (see the parallel work plan, section 5); never skip or disable a test to get a green build; never start a task whose dependencies are not on `main`; never edit the folder of another plan; never merge a task that deviates from `01-decisions.md` without the owner.

## 5. The first two weeks, step by step

| When | Who | What |
|---|---|---|
| Day 1 | Owner | Stage 0 and stage 1 of `13-owner-checklist.md`: merge the planning pull request; simply.com checks and six GitHub secrets (about 30 minutes) |
| Days 1 to 2 | One senior agent | The critical path FND-001, FND-005, FND-009, FND-012, FND-006, FND-014, FND-016, OPS-001, OPS-010, OPS-021 |
| Days 1 to 5 | Fast and standard agents | CNT-001, then content batches; they touch only `content/` |
| Day 2 or 3 | Senior agent and owner | OPS-022: first publish; the owner opens the hosting probe page and pastes its output into the pull request (stage 2) |
| Days 2 to 5 | Orchestrator, 4 to 8 agents | Rest of FND, DAT schema chain, DES foundation, ING contract and keyless connectors |
| When the site answers | Owner | Stage 3: OWN-005 scheduled URL, OWN-014 Search Console, OWN-012 two emails |
| Days 5 to 14 | Orchestrator, 8 to 12 agents | Read models, components, jobs, first item pages, fee calculator, sitemap |

## 6. When something goes wrong

| Symptom | Do this |
|---|---|
| The ready list is empty but work remains | An owner action or a gate is blocking. `task_index.py ready` prints ready owner actions; the index shows what each blocked task waits for. |
| An agent says the task is contradictory | Read its report, correct the specification or `01-decisions.md` in a small pull request, then rerun the task. |
| Continuous integration fails the owned-paths check | The agent left its paths. Either revert those edits or, if the task file was wrong, fix the task file first. |
| A demand test fails | Leave the dependent tasks unstarted; record the result in the assumption register. |
| Two pull requests conflict | Stop merging; find the task that broke its path list; fix and re-run the check script. |

## 7. Keeping the plan alive

After each phase: rebuild the index, update `14-assumptions-evidence-and-validation.md` with measured results, and correct any specification that the completion notes show to be wrong. The decisions file changes only by its own pull request.
