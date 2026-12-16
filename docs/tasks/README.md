# Task backlog

This folder holds the work, cut into tasks small enough for a fast, inexpensive coding model to finish in one sitting without making design decisions. The design decisions are already made in `docs/01-decisions.md` and the specification documents `docs/02` to `docs/09`.

- One file per workstream: `<CODE>-<workstream-name>.md`. Workstream codes and the paths each one owns are in section 10 of `docs/01-decisions.md`.
- `index.md` lists every task with its phase, dependencies and computed wave. It is generated; do not edit it by hand.
- `done/` receives one completion note per finished task. A task is done when `done/<TASK-ID>.md` exists on `main`.

How tasks are run in parallel is described in `docs/11-parallel-work-plan.md`. How to start agents is in `docs/12-agent-runbook.md`.

## Task format

Every task is one third-level heading followed by a fixed list of fields and four fixed sections. The format is parsed by a script, so keep the field names and order exactly.

```markdown
### ING-003 Skinport connector

- Phase: 1
- Size: M
- Model: standard
- Provides: connector:Skinport
- Depends on: milestone:skeleton, contract:IMarketplaceConnector
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/Skinport/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Skinport/`
- Read first: `docs/08-data-sources-and-compliance.md` section 2.2; `docs/06-architecture.md` section 5

**Goal.** One or two sentences: what exists when the task is done and why it matters.

**Steps.**
1. Numbered, concrete steps. Name every file to create, every class, every configuration key.
2. ...

**Acceptance.**
- [ ] Checkable statements, each verifiable by a command or by reading one file.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** What the agent must not do in this task, and which task does it instead.
```

### Field rules

| Field | Rule |
|---|---|
| Identifier | `<CODE>-<three digits>`, unique, never reused. Number in steps of one inside a file, in the order the tasks should normally be done. |
| Phase | 0 to 5, from section 10 of the decisions file. |
| Size | `S` (one file or one small change, under about 150 changed lines), `M` (one feature folder, about 150 to 600 lines including tests), `L` (up to about 1,200 lines; split anything larger). |
| Model | `fast` (mechanical, fully specified: a connector from a template, a content page, a component from the design system), `standard` (ordinary feature work), `senior` (cross-cutting or subtle work: the skeleton, the scheduler, index mathematics, billing state machine, security). See the runbook for which model each word means. |
| Provides | Comma-separated capability names this task creates (vocabulary below), or `none`. |
| Depends on | Comma-separated task identifiers or capability names that must be done first, or `none`. Prefer capability names for work in another workstream. |
| Locks | `none`, or one or more of `schema` (adds an Entity Framework Core migration), `packages` (edits `Directory.Packages.props`), `infrastructure` (edits shared files in `infrastructure/` or `.github/workflows/`). Only one in-progress task may hold a given lock (decisions REPO-4 and REPO-5). |
| Owned paths | Every file or folder the task may create or edit, as paths from the repository root in backticks. A folder path ends with `/` and means everything under it. Two tasks that can run at the same time must not own the same path. A task never edits anything outside its owned paths; if it seems necessary, the task stops and reports. |
| Read first | The exact document sections that contain the specification. The agent reads these, `CLAUDE.md` and `docs/01-decisions.md`, and nothing else is needed. |

### Capability names

A capability is a named thing other tasks wait for. Use these prefixes and the exact names used in the specification documents.

| Prefix | Meaning | Name comes from |
|---|---|---|
| `milestone:` | A fixed checkpoint (list below) | This file |
| `contract:` | An interface or shared type other code implements or calls, for example `contract:IMarketplaceConnector` | `docs/06-architecture.md` |
| `table:` | A group of tables in the launch schema, for example `table:catalogue` | Section headings of `docs/07-data-model.md` section 2, in lower case with hyphens |
| `read-model:` | A named query, for example `read-model:ItemPageQuery` | `docs/07-data-model.md` section 7, exact name |
| `job:` | A background job, exact class name | `docs/06-architecture.md` section 4.2 |
| `connector:` | A data source connector, for example `connector:Skinport` | `docs/08-data-sources-and-compliance.md` |
| `calculator:` | A pure calculation in the Domain project, for example `calculator:SteamMarketFee` | `docs/02-product-specification.md` |
| `component:` | A design system component, exact name | `docs/09-interface-design-system.md` section 4 |
| `page:` | A page type, named by its URL area, for example `page:cs2-item`, `page:marketplace-profile` | `docs/02-product-specification.md` |
| `feature:` | A user-facing feature that is not one page, for example `feature:watchlist`, `feature:alerts-email` | `docs/02-product-specification.md` |
| `seo:` | A piece of search plumbing, for example `seo:sitemaps`, `seo:structured-data-item` | `docs/03-search-engine-optimisation-playbook.md` |
| `content:` | A batch of editorial files, for example `content:glossary-batch-1` | `docs/02-product-specification.md` section 7 |
| `operations:` | An operational capability, for example `operations:staging-deploy`, `operations:backups` | `docs/06-architecture.md` section 9 |
| `owner:` | An action only the owner can do (list below) | This file |

Fixed milestones:

| Name | Meaning | Provided by |
|---|---|---|
| `milestone:skeleton` | Solution, all projects, composition contracts, hosts that start, continuous integration, local database | Last bootstrap task in FND |
| `milestone:launch-schema` | Every table of `docs/07-data-model.md` exists through migrations, with seed data | Last schema task in DAT |
| `milestone:design-foundation` | Tokens, CSS pipeline, layout, header, footer, style guide page | DES |
| `milestone:prices-flowing` | Catalogue imported and at least three connectors writing observations, rollups running | ING |
| `milestone:staging-live` | Staging site reachable and deploying from `main` | OPS |
| `milestone:production-live` | Production site reachable on the domain | OPS |
| `milestone:phase-1-live` | All phase 1 page types live and cohort 1 released | SEO |
| `milestone:accounts` | Sign-in works and the account area exists | ACC |
| `milestone:billing` | A visitor can subscribe and entitlements are enforced | MON |

Fixed owner actions (the OWN file has one task for each, with exact steps):

`owner:github-settings`, `owner:server-ordered`, `owner:cloudflare-account`, `owner:dns-moved`, `owner:mailboxes`, `owner:search-console`, `owner:bing-webmaster`, `owner:steam-web-api-key`, `owner:csfloat-api-key`, `owner:dmarket-api-key`, `owner:marketplace-permission-emails`, `owner:sentry-account`, `owner:grafana-account`, `owner:r2-bucket`, `owner:email-provider`, `owner:business-registration`, `owner:legal-review`, `owner:consent-platform`, `owner:adsense-application`, `owner:payment-provider-account`, `owner:social-accounts`, `owner:discord-application`, `owner:telegram-bot-token`, `owner:google-sign-in-credentials`, `owner:keyword-research`, `owner:browser-extension-store-accounts`.

## Writing rules for tasks

1. A task must be executable by reading only `CLAUDE.md`, `docs/01-decisions.md` and its "Read first" sections. Do not write "as appropriate" or "decide"; state the choice or cite the section that states it.
2. One task, one pull request, one reviewable change. If the steps touch two unrelated folders, split the task.
3. Every code task includes its tests in the same task and the same owned paths (the matching folder under `site/tests/`).
4. Tasks never edit `Program.cs`, a central registration list, the shared layout, `appsettings.json`, the solution file or `Directory.Packages.props` unless that is the whole purpose of the task and the lock says so. Features register themselves (decision REPO-3) and bring their own configuration fragment (`docs/06-architecture.md` section 2.3).
5. No abbreviated identifiers (decision TECH-14).
6. Network calls to real marketplaces are never part of acceptance. Connectors are tested against recorded fixtures.
7. Phase 0 and 1 tasks are written in full detail. Phase 2 and 3 tasks are written in full detail where the specification is complete. Phase 4 and 5 tasks may be coarser (`L`, to be split later) and say so in their goal.

## Completion note

The agent that finishes a task adds `docs/tasks/done/<TASK-ID>.md` in the same pull request:

```markdown
# ING-003 Skinport connector

- Pull request: <link>
- Finished: <date>
- Provides: connector:Skinport
- Deviations from the task: none | <what and why>
- Verified facts: <any "Verify" item from the specification that was checked, with the result>
- Follow-up needed: none | <new task suggestion>
```
