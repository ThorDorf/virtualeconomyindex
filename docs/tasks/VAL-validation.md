# VAL: Validation experiments and the assumption register

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

## Purpose

This workstream owns the experiments, the measurement queries and the assumption register of `docs/14-assumptions-evidence-and-validation.md` (called "the validation document" below), as decided in EVD-2 to EVD-7 of `docs/01-decisions.md`. It builds two small pieces of the site (a first-party event counter and a labelled "notify me" form), sets up each experiment, reads each one out against its numeric thresholds, and prepares the three gate reviews that only the owner can decide. Where the validation document disagrees with the decisions file, the decisions file wins.

Set-up tasks are merged where one piece of work serves several experiments (VAL-009, VAL-010, VAL-011). Every experiment that another workstream waits for has its own read-out task.

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| VAL-001 | VAL-E01 set-up: seeded term lists and classification rules | 1 | none |
| VAL-002 | Traffic model re-run and VAL-E01 read-out | 1 | `feature:validation-model-re-run` |
| VAL-003 | Gate A review | 1 | `feature:validation-gate-a-decided` |
| VAL-004 | Experiment registry and first-party event counter | 0 | `feature:validation-event-counter` |
| VAL-005 | Demand-test component and sign-up endpoint | 0 | `component:ValidationSlot`, `feature:validation-demand-test-form` |
| VAL-006 | Experiment results report | 1 | `feature:validation-results-report` |
| VAL-007 | VAL-E02 set-up: search measurement queries by page type | 1 | `feature:validation-search-measurement` |
| VAL-008 | VAL-E03 set-up: second-vertical pilot comparison | 1 | none |
| VAL-009 | VAL-E04 and VAL-E05 set-up: rich result batch and the tool-against-article pair | 2 | none |
| VAL-010 | VAL-E06 and VAL-E07 set-up: alert form with channel choice | 1 | none |
| VAL-011 | VAL-E08, VAL-E09 and VAL-E10 set-up: inventory tracking, extension and weekly email forms | 2 | none |
| VAL-012 | VAL-E11 set-up: labelled price test on the pricing page | 1 | none |
| VAL-013 | VAL-E12 set-up: headline variants and one-question survey | 1 | none |
| VAL-014 | Recurring: monthly update of the assumption register | 1 | none |
| VAL-015 | VAL-E13 set-up: tagged links for hand-posted social posts | 2 | none |
| VAL-016 | VAL-E02 read-out at days 90 and 180 | 2 | none |
| VAL-017 | VAL-E03 read-out | 2 | none |
| VAL-018 | Gate B review | 2 | `feature:validation-second-vertical-decided` |
| VAL-019 | VAL-E04 and VAL-E05 read-out | 2 | none |
| VAL-020 | VAL-E06 and VAL-E07 read-out | 2 | `feature:validation-alert-channels-passed` |
| VAL-021 | VAL-E08 read-out | 2 | `feature:validation-inventory-tracking-passed` |
| VAL-022 | VAL-E09 read-out | 2 | `feature:validation-extension-passed` |
| VAL-023 | VAL-E10 read-out | 2 | `feature:validation-weekly-email-passed` |
| VAL-024 | VAL-E11 read-out | 2 | `feature:validation-pricing-passed` |
| VAL-025 | VAL-E12 read-out | 2 | none |
| VAL-026 | VAL-E13 read-out | 2 | `feature:validation-social-posts-passed` |
| VAL-027 | Gate C review (rolling) | 2 | none |
| VAL-028 | VAL-E15 set-up: advertising revenue measurement | 3 | none |
| VAL-029 | VAL-E15 and VAL-E16 read-out | 3 | none |
| VAL-030 | VAL-E14 set-up: German test of 50 pages | 4 | none |
| VAL-031 | VAL-E14 read-out | 4 | `feature:validation-german-passed` |

**A capability ending in `-passed` exists only if the experiment passed.** The "Provides" field of a read-out task names the capability for the parser. If the decision is "fail", "inconclusive" or "not passed", the completion note says `Provides: none`, the task is still done, and the tasks that wait for the capability stay blocked. That is the intended effect of EVD-3. `feature:validation-second-vertical-decided` is provided whatever the owner decides at gate B.

## Owned paths

| Path | Use |
|---|---|
| `docs/14-assumptions-evidence-and-validation.md` | The validation document and its register |
| `docs/validation/` | One result note per experiment (`VAL-E01.md` to `VAL-E18.md`), gate records, the model, queries and count files |
| `site/src/VirtualEconomyIndex.Web/Features/Validation/` | The counter, the component and one folder per experiment under `Experiments/` |
| `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/` | Tests, mirrored |
| `site/src/VirtualEconomyIndex.Web/Configuration/Web.Validation*.json` | Configuration fragments of this workstream (architecture section 2.3); only files with this prefix |
| `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/validation.js` | The one client script, VAL-004 only (the folder belongs to DES; only this file is ours) |

## Conventions for every VAL task

1. **Code.** Namespace `VirtualEconomyIndex.Web.Features.Validation`. Registration through `ValidationModule` (`IFeatureModule`, `IEndpointModule`; REPO-3). No task edits `Program.cs`, a page of another workstream, or adds a migration. All text is in `.resx` files read through `IStringLocalizer` (TECH-12). Every switch defaults to `false` (TECH-13).
2. **No personal tracking.** No cookie, no browser storage, no address, no user agent string and no identifier is stored by any VAL code. The only personal data is the email address a visitor types into a demand-test form.
3. **Honest wording.** Every demand-test form shows the fixed sentence of VAL-005 saying that the feature does not exist yet. No task may weaken it.
4. **Experiment keys** are the lower-case experiment identifier, for example `val-e06`. Arm and event names are lower case with hyphens.
5. **Read-out procedure.** (a) The owner downloads the counts with the report of VAL-006 and, for search metrics, runs the queries of VAL-007 in the BigQuery console; the read-out agent commits the files as `docs/validation/data/<experiment-identifier>-<date>.csv`. The files hold counts only, never email addresses. (b) The agent computes each metric exactly as defined in section 5 of the validation document, with a 95 percent Wilson interval for every rate. (c) The agent applies, in order, the full-sample rule and the low-traffic rule of section 5 and writes one of four decisions: `pass`, `fail`, `inconclusive`, `not passed`. (d) The result note `docs/validation/<experiment-identifier>.md` has these headings: Question, Period, Counts, Metrics, Thresholds, Decision, Action that follows, Register rows to update, Caveats. (e) A read-out task edits neither the register nor the gate C log: VAL-014 and VAL-027 do that from the note.
6. **Read-out tasks have no build.** Their acceptance is the note; `dotnet build` is not required.

## Schema requested from DAT

`docs/07-data-model.md` has no table for this workstream. VAL-004 and VAL-005 depend on `table:validation`: one DAT schema task (lock `schema`) that adds a section "Validation" to the data model, these tables, their entity classes and configurations.

| Table | Columns and keys |
|---|---|
| `validation_event_counts` | Primary key `(event_date DATE, experiment_key VARCHAR(40), arm_key VARCHAR(40), event_name VARCHAR(40))`; `event_count BIGINT` |
| `validation_sign_ups` | `identifier BIGINT`; `experiment_key VARCHAR(40)`; `arm_key VARCHAR(40)`; `normalized_email VARCHAR(256)`; `choice_keys VARCHAR(200)` null (ticked choices, comma-separated); `page_type VARCHAR(32)`; `created_at_utc`; `notified_at_utc` null; `delete_after_utc`. UQ `(experiment_key, normalized_email)`; IX `(delete_after_utc)` |

## Capabilities requested from other workstreams

| Capability | Workstream | What this file needs |
|---|---|---|
| `table:validation` | DAT | The schema above |
| Slot calls in page templates | WEB, TLS | Each page task named in "Depends on" renders `<vc:validation-slot name="..." />` at the position the VAL task states; an empty slot renders nothing |
| `robots.txt` rule | SEO | `Disallow: /validation/` |
| `feature:second-vertical-pilot` | EXP | 300 to 500 pilot pages of the second vertical released in their own cohort and sitemap file (POS-6) |
| `feature:advertising-slot-switch` | MON | Slots that can be enabled for one page type (MON-7) |
| Privacy text | CNT | The privacy page names the demand-test forms, their purpose and the 12-month deletion |

---

## Gate A (phase 1)

### VAL-001 VAL-E01 set-up: seeded term lists and classification rules

- Phase: 1
- Size: S
- Model: fast
- Provides: none
- Depends on: milestone:prices-flowing
- Locks: none
- Owned paths: `docs/validation/VAL-E01/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E01; `docs/research/09-evidence-demand-and-traffic-model.md` sections 1.2 and 7

**Goal.** The owner has ready-to-paste term lists for the keyword tool and a written rule for sorting exported rows into the eight query classes, so the export day (OWN-019) takes one day.

**Steps.**
1. From the catalogue read models write `docs/validation/VAL-E01/seed-items.txt` (every base skin, knife and glove name, bare and with " price"), `seed-containers.txt` (each container with " price", " contents", " skins"), and `seed-tools.txt`, `seed-marketplaces.txt`, `seed-glossary.txt`, `seed-head-terms.txt` with the terms of review 09 section 7, export 2.
2. Write `audit-sample.txt`: 200 item names, 100 from the top fifth by demand score and 100 from the rest, chosen with a fixed random seed stated in the file.
3. Write `classification-rules.md`: one table mapping landing-page URL patterns of the eight exported sites, and keyword patterns, to classes A to H, with "brand" as a ninth label.
4. Write `export-checklist.md`: the eight exports of VAL-E01 with the file name each must have.

**Acceptance.**
- [ ] The six seed files, the audit sample, the rules and the checklist exist.
- [ ] `seed-items.txt` has two lines per base item.

**Out of scope.** Buying the tool and making the exports (OWN-019). Re-running the model (VAL-002).

### VAL-002 Traffic model re-run and VAL-E01 read-out

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:validation-model-re-run
- Depends on: VAL-001, owner:keyword-research
- Locks: none
- Owned paths: `docs/validation/traffic-model.md`, `docs/validation/VAL-E01.md`, `docs/validation/data/VAL-E01-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` sections 4 and 5 (VAL-E01) and 6 (gate A); `docs/research/09-evidence-demand-and-traffic-model.md` section 4; `docs/research/08-evidence-search.md` section 4

**Goal.** The traffic model's judged inputs for class volumes, the global multiplier, language reach, rank share and click-through rate are replaced with measured values, and the owner has the numbers gate A needs.

**Steps.**
1. Classify the export rows with `classification-rules.md`. Record per class: measured global volume, number of terms, brand share.
2. Compute the share of top-ten places held by sites with authority under 40 or younger than two years (export 3), the overview share per class (export 4) and the audit share.
3. Write `docs/validation/traffic-model.md`: every input with its old value, new value and source; the formula of section 4; base, low and high outputs for months 6, 12, 18 and 24, and 10th, 50th and 90th percentiles from 40,000 lognormal draws (method of review 09 section 4.5; state the seed). Click-through rates come only from the table in section 4 of the validation document, column chosen by the measured overview share.
4. Write `docs/validation/VAL-E01.md` by convention 5, with the three thresholds and the decision.

**Acceptance.**
- [ ] `traffic-model.md` shows old and new value for every input and the new percentile table.
- [ ] `VAL-E01.md` states pass or fail for each of the three thresholds.
- [ ] No number in either file lacks a source line.

**Out of scope.** Editing EVD-1 (VAL-003 decides). Loading keywords into the site's keyword table (workstream SEO).

### VAL-003 Gate A review

- Phase: 1
- Size: S
- Model: owner
- Provides: feature:validation-gate-a-decided
- Depends on: VAL-002
- Locks: none
- Owned paths: `docs/validation/gate-a.md`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 6, gate A; `docs/validation/VAL-E01.md`; `docs/validation/traffic-model.md`; `docs/01-decisions.md` decisions EVD-1 and EVD-4

**Goal.** The owner decides, from measured keyword data, whether phase 1 proceeds as planned, and the decision is on record. Time: one hour. Cost: 0.

**Steps.**
1. Read the three threshold results and the new percentile table.
2. Find the matching row or rows in the gate A decision table and choose the action. More than one row can apply.
3. Dictate to an agent: the date, the row or rows, the action, and any change to cohort 1 contents or to the pilot vertical. The agent writes `docs/validation/gate-a.md`.
4. If the re-run median differs from EVD-1 by more than 30 percent, or the order of verticals changes, ask an agent to open a separate pull request that edits `docs/01-decisions.md`, and merge it.

**Acceptance.**
- [ ] `docs/validation/gate-a.md` names the decision table row or rows and the action.
- [ ] Any change to EVD-1 or POS-6 is merged in the decisions file, or the note says "no change".

**Out of scope.** Reordering cohort contents in code (workstream SEO, from the gate record).

## Build and set-up (phases 0 to 2: see each task's Phase field)

### VAL-004 Experiment registry and first-party event counter

- Phase: 0
- Size: M
- Model: standard
- Provides: feature:validation-event-counter
- Depends on: milestone:skeleton, table:validation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Counter/`, `site/src/VirtualEconomyIndex.Web/Features/Validation/ValidationModule.cs`, `site/src/VirtualEconomyIndex.Web/Features/Validation/ValidationServiceCollectionExtensions.cs`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Validation.json`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/validation.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Counter/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, "Rules shared by all experiments"; `docs/06-architecture.md` sections 2.3 and 3; this file, "Conventions" and "Schema requested from DAT"

**Goal.** Any experiment can count exposures and actions per arm and day without cookies, although public HTML is cached and identical for every visitor (HOST-2).

**Steps.**
1. `ValidationOptions`: `Validation:Enabled`, and per experiment `Validation:Experiments:<key>` with `Enabled`, `StartsOn`, `EndsOn`, `Arms` (name and weight), `ArmRule` (`Random` or `Week`) and `Events` (allowed names).
2. `POST /validation/events/` (JSON `experimentKey`, `armKey`, `eventName`): reject with 400 anything not in the registry or outside its dates; ignore requests from the crawlers named in `CrawlerLogs:Crawlers`; add one to `validation_event_counts` with `INSERT ... ON DUPLICATE KEY UPDATE`; answer 204 with `Cache-Control: no-store`. Limit to 60 requests a minute per address with `System.Threading.RateLimiting`; the address is not stored.
3. `validation.js` (ECMAScript module, under 2 KB compressed): for each element with `data-validation-experiment`, draw an arm by the weights in `data-validation-arms` (with the rule `Week`: the arm at index ISO week number modulo the number of arms), show the matching `<template data-validation-arm>`, send `exposure` with `navigator.sendBeacon`, and send the event named by `data-validation-event` on click. If the page URL has the query parameter `validation-arrival=<experimentKey>`, send `arrival` for that experiment with the arm `<utm_source>-<utm_campaign>`. It writes no cookie and no storage.
4. Tests: registry validation, date window, crawler skip, increment, rate limit.

**Acceptance.**
- [ ] An unknown experiment, arm or event returns 400 and writes nothing.
- [ ] Two valid posts give `event_count` 2 for that day.
- [ ] `validation.js` contains neither `document.cookie` nor `localStorage` nor `sessionStorage`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Forms (VAL-005). The report (VAL-006).

### VAL-005 Demand-test component and sign-up endpoint

- Phase: 0
- Size: M
- Model: standard
- Provides: component:ValidationSlot, feature:validation-demand-test-form
- Depends on: VAL-004, milestone:design-foundation, component:FormField, contract:IRetentionRule
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/DemandTest/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/DemandTest/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, "Rules shared by all experiments"; `docs/09-interface-design-system.md` section 4 (forms); this file, "Conventions"

**Goal.** One labelled "coming soon, notify me" form that every demand test reuses, with wording that cannot mislead.

**Steps.**
1. `ValidationSlotViewComponent` (`<vc:validation-slot name="..." />`): renders the experiments listed under `Validation:Slots:<name>` that are enabled and inside their dates, each wrapped for `validation.js`; otherwise renders nothing. Without script nothing is shown, except an arm marked `IsDefault` in configuration, which is rendered as ordinary HTML.
2. `DemandTestForm` partial: a "Not built yet" label, a title and one sentence from the experiment's resources, an email field, optional tick boxes from `Validation:Experiments:<key>:Choices`, a hidden honeypot field, the button "Notify me", and this fixed sentence: "This feature is not built yet. Leave your email address and we will send you one message when it opens. We use the address for nothing else and delete it after that message, or after 12 months."
3. `POST /validation/sign-ups/`: validate the address, drop honeypot hits silently, insert into `validation_sign_ups` with `delete_after_utc` 12 months ahead (a duplicate is ignored), count the event `sign-up`, answer 204.
4. `ValidationSignUpRetentionRule`, an `IRetentionRule` (ING-026) registered by this folder's module: deletes rows of `validation_sign_ups` past `delete_after_utc` in batches. `DataRetentionJob` runs it daily inside the scheduled `/jobs/run` calls (TECH-4); there is no `BackgroundService` or timer.
5. Tests: rendering on and off, fixed sentence present, duplicate, honeypot, retention.

**Acceptance.**
- [ ] A disabled or expired experiment renders no markup.
- [ ] The fixed sentence appears in every rendered form.
- [ ] A second sign-up with the same address adds no row and no count.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Placing slots in pages (the page's own workstream). Sending the "now open" message (the feature's own workstream, when it ships).

### VAL-006 Experiment results report

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:validation-results-report
- Depends on: VAL-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Report/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Report/`
- Read first: this file, "Conventions"; `docs/06-architecture.md` section 9.5 (secrets)

**Goal.** The owner can download the counts of any experiment as a CSV file without database access, and the file holds no personal data.

**Steps.**
1. `GET /validation/report.csv?experiment=<key>`: requires the header `X-Validation-Report-Token` to equal `Validation:ReportToken` (environment variable `Validation__ReportToken`), compared in constant time. A missing, empty or wrong token returns 404. Responses carry `Cache-Control: no-store` and `X-Robots-Tag: noindex`.
2. Output rows: `date, experiment, arm, event, count` from `validation_event_counts`, followed by `date, experiment, arm, sign-up-choice, count` aggregated from `validation_sign_ups` (one row per ticked choice, plus `any`). Email addresses are never selected.
3. Tests: token rules, row shape, absence of the email column.

**Acceptance.**
- [ ] Without the token the endpoint returns 404.
- [ ] No query in the folder selects `normalized_email`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Charts or a dashboard page. Search Console data (VAL-007).

### VAL-007 VAL-E02 set-up: search measurement queries by page type

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:validation-search-measurement
- Depends on: owner:search-console, seo:sitemap-programmatic
- Locks: none
- Owned paths: `docs/validation/queries/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E02; `docs/03-search-engine-optimisation-playbook.md` sections 2.5 and 10.1; `docs/07-data-model.md` section 2.4 (`page_index_states`, `indexation_checks`, `crawler_hits_daily`); `docs/01-decisions.md` section 5

**Goal.** The four metrics of VAL-E02 can be produced by running saved queries, by page type, cohort, device and vertical, so every later read-out uses the same definitions.

**Steps.**
1. `docs/validation/queries/page-list.sql` (MySQL): released pages with `url_path`, `page_type`, `game_identifier`, `cohort_identifier`, `released_at_utc`, `search_engine_is_indexed`.
2. `shown-and-ranking.sql` (BigQuery, table `searchdata_url_impression`; verify the table and column names): per URL and device for a 28-day window, impressions, clicks, impression-weighted average position, and the same restricted to queries that contain the page's name (joined from an uploaded page list).
3. `click-through-by-position.sql`: non-branded clicks and impressions by page type, device and position bucket (1 to 5, 6 to 10, 11 to 20). Brand terms are a parameter list.
4. `site-totals.sql`: organic clicks in the last 28 days.
5. `README.md`: how to run each query, the parameters, and the exact metric definitions copied from VAL-E02.

**Acceptance.**
- [ ] Four query files and the README exist; each query states its window parameters.
- [ ] The README's definitions match section 5 of the validation document word for word.

**Out of scope.** Running the queries for a result (VAL-016). The weekly indexation check (workstream SEO and OWN-021).

### VAL-008 VAL-E03 set-up: second-vertical pilot comparison

- Phase: 1
- Size: S
- Model: fast
- Provides: none
- Depends on: VAL-007, feature:second-vertical-pilot
- Locks: none
- Owned paths: `docs/validation/VAL-E03/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E03; `docs/validation/queries/README.md`; `docs/01-decisions.md` decision POS-6

**Goal.** The pilot pages and the Counter-Strike 2 comparison pages are fixed in writing before any result is seen, so the comparison cannot be tuned afterwards.

**Steps.**
1. Write `docs/validation/VAL-E03/design.md`: the pilot vertical, its cohort number and sitemap file name, the pilot release date, the number of pilot pages by page type, and the comparison group (the cohort 1 item pages).
2. State the comparison rule: both groups are read at the same age in days since their own release; metrics are those of VAL-E02 plus impressions and clicks per indexed page in 28 days; medians and totals are reported.
3. Add `pilot-comparison.sql` under the same folder: the VAL-007 queries filtered by `game_identifier`, returning one row per group.
4. Copy the pass and fail thresholds of VAL-E03 into the design file.

**Acceptance.**
- [ ] `design.md` names both groups, both release dates and the thresholds.
- [ ] The file is merged before the pilot is 30 days old.

**Out of scope.** Building or releasing pilot pages (workstream EXP). The read-out (VAL-017).

### VAL-009 VAL-E04 and VAL-E05 set-up: rich result batch and the tool-against-article pair

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: milestone:phase-1-live, seo:structured-data-item, seo:structured-data-case, page:tool-trade-up-calculator
- Locks: none
- Owned paths: `docs/validation/VAL-E04/`, `docs/validation/VAL-E05/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E04 and VAL-E05; `docs/03-search-engine-optimisation-playbook.md` sections 5.3 and 9; `docs/01-decisions.md` decision SEO-4

**Goal.** Two search-side experiments have fixed test groups and baselines.

**Steps.**
1. `docs/validation/VAL-E04/batch.md`: the 50 variant pages (the released variants with the highest demand score, each with at least 3 marketplaces) and the 10 test cases and 30 control cases, drawn with a stated random seed. Hand the list to workstream SEO as the configuration value of its markup test batch.
2. `check-sheet.md`: one row per marked-up page with columns indexed, price shown in live snippet, date checked; and a row for policy warnings.
3. `docs/validation/VAL-E05/design.md`: the tool URL, the article URL, the outreach list (at most 40 sites, the same for both), the outreach week, and the referring domains of each URL on the start date from the Search Console Links report.

**Acceptance.**
- [ ] The batch lists 50 variant pages, 10 test cases and 30 control cases, with the seed.
- [ ] The VAL-E05 design records both baselines and one shared outreach list.

**Out of scope.** Emitting the markup (workstream SEO). Sending outreach emails (the owner).

### VAL-010 VAL-E06 and VAL-E07 set-up: alert form with channel choice

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-005, page:cs2-item
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/AlertDemand/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationAlertDemand.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/AlertDemand/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E06 and VAL-E07; this file, "Conventions"

**Goal.** Item pages measure how many visitors ask for price alerts and which channels they tick.

**Steps.**
1. Configuration fragment: experiment `val-e06` with arms `form` and `none`, weight 1 each; events `exposure`, `sign-up`; choices `email`, `telegram`, `discord`, `browser-notification`, with `email` ticked by default; slot `item-page-after-comparison`; `Enabled` false.
2. Resources: title "Price alerts", sentence "Get a message when this item crosses a price you set.", and the choice labels.
3. Arm `none` renders an empty template, so both arms count exposures.
4. Test: the slot renders both templates and the four choices; the fixed sentence of VAL-005 is present.
5. State in the completion note the required samples (1,233 exposures in arm `form`; 97 sign-ups) and that the owner starts the test by setting `Validation__Experiments__val-e06__Enabled=true`.

**Acceptance.**
- [ ] With the experiment enabled, the item page slot contains the form with four tick boxes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Real alerts and any channel integration (workstream ACC, after VAL-020).

### VAL-011 VAL-E08, VAL-E09 and VAL-E10 set-up: inventory tracking, extension and weekly email forms

- Phase: 2
- Size: M
- Model: standard
- Provides: none
- Depends on: VAL-005, page:tool-inventory-value, page:tools-hub, page:cs2-item, page:index, page:cs2-movers
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/InventoryTracking/`, `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/Extension/`, `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/WeeklyEmail/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationDemandForms.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/InventoryTracking/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/Extension/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/WeeklyEmail/`, `docs/validation/VAL-E08/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E08 to VAL-E10; this file, "Conventions"

**Goal.** Three more demand tests run on existing pages with the shared form.

**Steps.**
1. `val-e08`: slot `inventory-value-result`; one arm; title "Track this inventory daily"; events `exposure` (sent from the tool page), `completion` (sent when a result is shown) and `sign-up`.
2. `val-e09`: slots `item-page-sidebar` and `tools-hub-footer`; one arm; title "Browser extension"; sentence "See these prices on Steam pages."; configured to end 30 days after `StartsOn`.
3. `val-e10`: slots `index-page-footer` and `movers-page-footer`; one arm; title "Weekly market email"; sentence "One email a week with index moves and top movers. It has not started yet."
4. All three default to `Enabled` false. Resources and one rendering test per experiment.
5. Add `docs/validation/VAL-E08/inventory-return.sql` (MySQL): distinct `steam_identifier` values in `inventory_imports` with a finished import, and those with another finished import on a later date within 7 days.

**Acceptance.**
- [ ] Each experiment renders in its slots when enabled and nowhere when disabled.
- [ ] The return query selects counts only.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Portfolios, the extension and the newsletter themselves (workstreams ACC and GRO, after the read-outs).

### VAL-012 VAL-E11 set-up: labelled price test on the pricing page

- Phase: 1
- Size: M
- Model: standard
- Provides: none
- Depends on: VAL-005, page:pricing
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/Pricing/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationPricing.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/Pricing/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E11 (including the ethics rule); `docs/05-monetisation-plan.md` sections 6.1 and 6.3; `docs/01-decisions.md` decision MON-2

**Goal.** The pricing page measures interest in Plus and Pro at three price pairs before billing exists, and nobody can be charged or misled.

**Steps.**
1. Experiment `val-e11`, slot `pricing-plans`, arms `pair-a` (Plus 5.99, Pro 24 euro), `pair-b` (8.99, 49), `pair-c` (3.99, 79), with the dollar prices of MON-2 scaled by the same ratios, all in configuration.
2. Arm choice is by calendar week, not per page view: set `ArmRule` to `Week` (VAL-004), so every visitor in one ISO week sees the same pair.
3. Above the plans render the fixed notice: "These plans are not available yet. We are testing interest and prices. The price you see may change before launch. Nothing is charged, and we do not ask for payment details." Each plan button reads "Notify me"; events `plus-click`, `pro-click`; the form has the tick box "I need commercial use of the data" (choice `commercial-use`) and stores the arm.
4. Tests: notice present in every arm; the rendered element carries the week rule; no payment field exists.

**Acceptance.**
- [ ] The notice is rendered in all three arms and no arm contains a checkout link.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Billing (workstream MON, after VAL-024). Honouring the lowest tested price at launch (workstream MON; VAL-024 hands over the list).

### VAL-013 VAL-E12 set-up: headline variants and one-question survey

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-005, page:home, page:cs2-game-hub
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Validation/Experiments/NeutralityMessage/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationNeutralityMessage.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Validation/Experiments/NeutralityMessage/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E12; `docs/01-decisions.md` decisions POS-1, POS-2 and POS-5

**Goal.** The home page and the game hub measure whether a neutrality headline changes what visitors do next.

**Steps.**
1. Experiment `val-e12`, slot `hero-headline`, arms `neutrality` ("Prices from every marketplace. We sell nothing.") and `coverage` ("Every Counter-Strike 2 item, every marketplace, full price history."), weight 1 each. The arm `coverage` is marked `IsDefault`, so visitors without script and search engines see one stable headline.
2. Events: `exposure`, and `onward-click` sent on the first click on any link inside the page's main element.
3. Survey in slot `hub-footer`: the question "Why did you pick this site today?" with four buttons: `independence` ("It does not sell skins"), `coverage` ("It covers many marketplaces"), `history` ("Price history"), `other`. Each button sends one event with that name and then shows "Thank you".
4. Tests: both arms render; the survey sends one of four allowed events.

**Acceptance.**
- [ ] The HTML without script shows the `coverage` headline once.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Changing page titles or meta descriptions (workstream SEO, after VAL-025).

### VAL-014 Recurring: monthly update of the assumption register

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-003
- Locks: none
- Owned paths: `docs/14-assumptions-evidence-and-validation.md`, `docs/validation/register-log.md`, `docs/validation/VAL-E17.md`, `docs/validation/VAL-E18.md`
- Read first: `docs/14-assumptions-evidence-and-validation.md` sections 3, 4 and 5 ("Measurements that need no build of their own"); the result notes in `docs/validation/`

**Goal.** On the first Monday of each month the register shows the current grade, probability and verdict of every assumption, so the owner never plans on a figure that a measurement has replaced. Acceptance is the first run; the task then repeats monthly.

**Steps.**
1. For every result note added since the last run, update the matching register rows: grade (a measured result is grade A), probability, verdict and the note's file name as evidence.
2. Record the month's tracked figures in `docs/validation/register-log.md`: Steam average players, the two published market values, total visits, search clicks, their ratio (VAL-E17), returning-visit share, outbound click share and credited new users (VAL-E16).
3. When cohort 3 opens, set up and later read VAL-E18 as described in section 5 and write its note.
4. If a measured input differs from the model's base value by more than 30 percent, update `docs/validation/traffic-model.md` and state the new percentiles; flag it for the owner in the log.
5. Never change a threshold after its experiment has started; record a proposed change in the log instead.

**Acceptance.**
- [ ] `docs/validation/register-log.md` has a dated entry with every tracked figure or "not yet available".
- [ ] Every experiment with a result note has that note cited in its register rows.

**Out of scope.** Editing `docs/01-decisions.md` (the owner, through the gate tasks).

## Phase 2: read-outs and gates

### VAL-015 VAL-E13 set-up: tagged links for hand-posted social posts

- Phase: 2
- Size: S
- Model: fast
- Provides: none
- Depends on: VAL-004, owner:social-accounts, page:index, page:cs2-movers
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationSocialPosts.json`, `docs/validation/VAL-E13/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E13; `docs/04-traffic-growth-and-retention-playbook.md` section 5.1 (post types and conduct rules)

**Goal.** The owner can post one chart a day by hand on three free channels for four weeks, and every arrival is counted per post, before any posting automation is built (EVD-3).

**Steps.**
1. The start date is the first Monday at least 7 days after this task starts. Configuration: experiment `val-e13`, event `arrival`, and 84 arms named `<channel>-<date>` for the channels `bluesky`, `telegram`, `discord` and the 28 dates; `EndsOn` 7 days after the last date.
2. `docs/validation/VAL-E13/post-sheet.md`: 28 rows per channel with the date, the post type (daily index close or top movers, alternating), the fixed text pattern, and the full tagged link `https://virtualeconomyindex.com/indexes/cs2-100/?utm_source=<channel>&utm_medium=manual-post&utm_campaign=<date>&validation-arrival=val-e13` (movers posts link to `/cs2/movers/gainers/`).
3. `instructions.md` for the owner: post between 16:00 and 18:00 Coordinated Universal Time, attach a screenshot of the chart, no paid platform, no replies to strangers, and tick the row.

**Acceptance.**
- [ ] The post sheet has 84 rows with unique links.
- [ ] The configuration fragment lists 84 arms and defaults to disabled.

**Out of scope.** The post generator and channel senders (workstream GRO, after VAL-026).

### VAL-016 VAL-E02 read-out at days 90 and 180

- Phase: 2
- Size: M
- Model: standard
- Provides: none
- Depends on: VAL-007, milestone:phase-1-live
- Locks: none
- Owned paths: `docs/validation/VAL-E02.md`, `docs/validation/data/VAL-E02-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E02; `docs/validation/queries/README.md`; this file, convention 5

**Goal.** The owner has the measured indexation, exposure, ranking and click-through figures of cohort 1 by page type, set against the gate B thresholds. Run at day 90 and again at day 180 after cohort 1 was released; interim figures at days 30 and 60 are added to the same note without a decision.

**Steps.**
1. Obtain the query outputs (convention 5) and the newest `indexation_checks` rows.
2. For each page type compute the indexed share, shown share, ranking share and click-through rate, each with its count, its Wilson interval, and split by device.
3. Fill the threshold table of VAL-E02 with `pass`, `fail`, `inconclusive` or `too few pages` per cell, and the whole-site figures (organic clicks in 28 days, referring domains).
4. Compute the model inputs this replaces: rank share per class and click-through rate per position bucket; hand them to VAL-014.
5. Write `docs/validation/VAL-E02.md` with one dated section per reading.

**Acceptance.**
- [ ] The note has a filled threshold table for day 90 (and later day 180) with counts behind every share.
- [ ] Desktop and mobile click-through rates are shown separately.

**Out of scope.** The decision (VAL-018). Opening cohorts (OWN-021).

### VAL-017 VAL-E03 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-008, VAL-016
- Locks: none
- Owned paths: `docs/validation/VAL-E03.md`, `docs/validation/data/VAL-E03-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E03; `docs/validation/VAL-E03/design.md`; this file, convention 5

**Goal.** The pilot vertical is compared with Counter-Strike 2 on the same metrics at the same age, ready for gate B.

**Steps.**
1. Run `pilot-comparison.sql` for both groups at the pilot's age of 90 days (and again at 180 days), using the Counter-Strike 2 figures from the reading at the same age.
2. Report for each group: pages, indexed share, shown share, ranking share, click-through rate, and median and total impressions and clicks per indexed page in 28 days.
3. Compute the two ratios (impressions and clicks per indexed page, pilot divided by Counter-Strike 2) and the difference in indexed share.
4. Apply the thresholds of VAL-E03 and write the decision. State plainly that this is a comparison of medians without a significance test.

**Acceptance.**
- [ ] `docs/validation/VAL-E03.md` shows both groups side by side with the two ratios and one decision.

**Out of scope.** Choosing the expansion order (VAL-018).

### VAL-018 Gate B review

- Phase: 2
- Size: S
- Model: owner
- Provides: feature:validation-second-vertical-decided
- Depends on: VAL-016, VAL-017
- Locks: none
- Owned paths: `docs/validation/gate-b-090.md`, `docs/validation/gate-b-180.md`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 6, gate B; `docs/validation/VAL-E02.md`; `docs/validation/VAL-E03.md`; `docs/validation/register-log.md`; `docs/01-decisions.md` decisions POS-6 and EVD-5

**Goal.** Ninety days after cohort 1 was released, and again at 180 days, the owner decides whether to scale Counter-Strike 2, scale the second vertical, or stop and rethink. Time: two hours each. Cost: 0.

**Steps.**
1. Read the two notes. Counter-Strike 2 "passes" when the item row and the whole-site figures of VAL-E02 pass; it "fails" when either fails.
2. Find the row of the gate B decision table that matches the two results and take its action.
3. Dictate the record to an agent: date, both results with their key numbers, the table row, the action, and the order of verticals for phase 4.
4. Ask an agent to open a pull request that updates POS-6 and the phase table in `docs/01-decisions.md` if the order or the phase 4 content changes; merge it.
5. At day 180 repeat with the second readings. If the row is "stop and rethink", choose one of the three options named there and record why.

**Acceptance.**
- [ ] `docs/validation/gate-b-090.md` names the table row, the action and the order of verticals.
- [ ] The decisions file agrees with the record.

**Out of scope.** Building any catalogue (workstream EXP, which waits for this task's capability).

### VAL-019 VAL-E04 and VAL-E05 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-009
- Locks: none
- Owned paths: `docs/validation/VAL-E04.md`, `docs/validation/VAL-E05.md`, `docs/validation/VAL-E04/check-sheet.md`, `docs/validation/data/VAL-E04-*.csv`, `docs/validation/data/VAL-E05-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E04 and VAL-E05; `docs/validation/VAL-E04/batch.md`; `docs/validation/VAL-E05/design.md`; this file, convention 5

**Goal.** Two search-side results are on record: whether a price shows in snippets, and whether the tool out-earned the article in links.

**Steps.**
1. VAL-E04, 60 days after the batch pages were indexed: from the completed check sheet and the Search Console product snippets report compute indexed marked-up pages, those showing a price, and the share; the indexed share of test and control cases; any policy warning or manual action.
2. Apply the thresholds. With fewer than 59 indexed pages a result between 10 and 30 percent is `inconclusive`.
3. VAL-E05, 90 days after the outreach week: new referring domains to each URL since the baseline, from the Search Console Links report (Bing Webmaster Tools only if the owner has switched that upgrade on, HOST-7); the ratio; the decision. State that one pair cannot give statistical confidence.
4. Write both notes by convention 5.

**Acceptance.**
- [ ] `VAL-E04.md` gives the share with its counts and the policy-warning line.
- [ ] `VAL-E05.md` gives both domain counts against their baselines.

**Out of scope.** Rolling markup out or removing it (workstream SEO, from the note).

### VAL-020 VAL-E06 and VAL-E07 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:validation-alert-channels-passed
- Depends on: VAL-010, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E06.md`, `docs/validation/data/VAL-E06-*.csv`, `docs/validation/VAL-E07.md`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E06 and VAL-E07; this file, convention 5

**Goal.** The owner knows whether email alerts are worth building and which further channels, if any, people asked for.

**Steps.**
1. Read out when arm `form` has 1,233 exposures, or 90 days after the start, whichever comes first.
2. VAL-E06: sign-ups divided by exposures of arm `form`; pass at 2 percent, fail under 0.7 percent; otherwise the low-traffic rule (early pass at 25 sign-ups).
3. VAL-E07: for each of Telegram, Discord and browser notification, sign-ups ticking it divided by all sign-ups; pass at 25 percent, fail under 10 percent, with 97 sign-ups as the full sample (early pass for a channel at 25 ticks).
4. Write both notes. In `VAL-E07.md` list the channels that passed.
5. The capability is provided only if VAL-E06 passed and at least one channel other than email passed; the note names those channels, and only those may be built.

**Acceptance.**
- [ ] Both notes state counts, rates with intervals and one decision each.
- [ ] `VAL-E07.md` lists passed channels or says "none".

**Out of scope.** Stage 2 of VAL-E06 (click rate on fired alerts), which VAL-014 reads once email alerts exist.

### VAL-021 VAL-E08 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:validation-inventory-tracking-passed
- Depends on: VAL-011, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E08.md`, `docs/validation/data/VAL-E08-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E08; this file, convention 5

**Goal.** The owner knows whether inventory tracking beyond the one-off value tool is worth building.

**Steps.**
1. Read out at 585 tool-page exposures and 97 completions, or 90 days after the start.
2. Completion rate: `completion` events divided by `exposure` events of `val-e08`. Pass at 5 percent, fail under 2 percent.
3. Return rate: from `docs/validation/VAL-E08/inventory-return.sql`, profiles valued again on a later day within 7 days divided by profiles valued, for profiles first valued at least 7 days before the read-out. Pass at 25 percent, fail under 10 percent.
4. Report also the share of submitted profiles whose inventory was public, and the "track this daily" sign-ups divided by completions (recorded, no threshold).
5. Decision: `pass` only if both rates pass; `fail` if either fails; otherwise by the rules of section 5.

**Acceptance.**
- [ ] The note states both rates with counts and intervals, the public share and one decision.

**Out of scope.** Portfolios and daily valuation (workstream ACC, which waits for this capability).

### VAL-022 VAL-E09 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:validation-extension-passed
- Depends on: VAL-011, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E09.md`, `docs/validation/data/VAL-E09-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E09; `docs/research/10-evidence-product-and-revenue.md` section 4; this file, convention 5

**Goal.** The owner knows whether the browser extension stays in the plan.

**Steps.**
1. Read out 30 days after the start. Full sample: 765 exposures.
2. Rate: `sign-up` events divided by `exposure` events of `val-e09`, in total and per slot. Pass at 3 percent, fail under 1 percent; with fewer than 765 exposures apply the low-traffic rule (early pass at 23 sign-ups; early fail from 383 exposures).
3. Add a caveat section: a sign-up is weaker than an install, and the platform risks of review 10 section 4 are not tested here.
4. Write the note. If the decision is `fail`, state that the extension tasks of workstream GRO are not to be started.

**Acceptance.**
- [ ] The note states the rate per slot and in total, with counts, and one decision.

**Out of scope.** Any extension code (workstream GRO, which waits for this capability).

### VAL-023 VAL-E10 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:validation-weekly-email-passed
- Depends on: VAL-011, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E10.md`, `docs/validation/data/VAL-E10-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E10; this file, convention 5

**Goal.** The owner knows whether the automated weekly email is worth building.

**Steps.**
1. Read out at 2,065 exposures, or 90 days after the start.
2. Rate: `sign-up` events divided by `exposure` events of `val-e10`. Pass at 1 percent, fail under 0.3 percent; below the full sample apply the low-traffic rule (early pass at 21 sign-ups; early fail from 1,033 exposures).
3. State the subscriber count the measured rate implies at the model's median visits for month 12, and compare it with the target of 1,500 to 2,500.
4. Write the note. Record that the click-rate threshold (2.5 percent pass, under 1.2 percent fail, over six issues) is read by VAL-014 once the email is running, and that the email is stopped if it fails.

**Acceptance.**
- [ ] The note states the rate with counts and interval, the implied subscriber count and one decision.

**Out of scope.** The newsletter itself (workstream GRO, which waits for this capability).

### VAL-024 VAL-E11 read-out

- Phase: 2
- Size: S
- Model: senior
- Provides: feature:validation-pricing-passed
- Depends on: VAL-012, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E11.md`, `docs/validation/data/VAL-E11-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E11; `docs/01-decisions.md` decisions MON-1 and MON-2; `docs/05-monetisation-plan.md` section 6.1; this file, convention 5

**Goal.** The owner has a tested answer on whether to build billing and at which prices, with the weakness of a small sample stated plainly.

**Steps.**
1. Read out after each price pair has run at least three full weeks and 12 weeks in total.
2. Per pair: exposures, `plus-click` and `pro-click` counts and rates with intervals, sign-ups, and sign-ups ticking `commercial-use` (Pro enquiries).
3. Decision: pass if the pooled Plus click rate is at least 4 percent or there are at least 5 Pro enquiries; fail if it is under 1.5 percent with no enquiry; otherwise the low-traffic rule.
4. Price: name a preferred Plus price only if every pair has at least 20 Plus clicks, choosing the highest click rate times price; otherwise state "the prices of MON-2 stand". Report Pro enquiries per price.
5. Write the note with a proposed new text for MON-2, and the list of experiment sign-ups by pair so that workstream MON can honour the lowest tested price.

**Acceptance.**
- [ ] The note has the per-pair table, one decision and a proposed MON-2 text or "no change".

**Out of scope.** Editing MON-2 (the owner, at VAL-027). Billing (workstream MON, which waits for this capability).

### VAL-025 VAL-E12 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-013, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E12.md`, `docs/validation/data/VAL-E12-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E12; this file, convention 5

**Goal.** The owner knows whether neutrality should lead the site's message or stay a policy.

**Steps.**
1. Read out at 1,690 exposures per arm, or 90 days after the start.
2. Per arm: `onward-click` events divided by `exposure` events, with intervals; the relative lift of `neutrality` over `coverage`; a two-proportion z test at 5 percent.
3. Survey: answers per option; `independence` answers divided by all answers. Full sample 72 answers.
4. Decision: pass if the lift is at least 15 percent and significant, or at least 20 percent of answers name independence; fail if there is no lift and under 5 percent of answers; otherwise by the rules of section 5.
5. Write the note with the action: on pass, propose the title and press wording; on fail, propose a correction to the wording of POS-2 ("the main advantage") for the owner.

**Acceptance.**
- [ ] The note states both click-onward rates, the lift, the survey counts and one decision.

**Out of scope.** Changing titles (workstream SEO). POS-5 is not in question whatever the result.

### VAL-026 VAL-E13 read-out

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:validation-social-posts-passed
- Depends on: VAL-015, VAL-006
- Locks: none
- Owned paths: `docs/validation/VAL-E13.md`, `docs/validation/data/VAL-E13-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E13; `docs/validation/VAL-E13/post-sheet.md`; this file, convention 5

**Goal.** The owner knows whether automated posting is worth building, and for which channels.

**Steps.**
1. Read out 7 days after the 28th post.
2. For each post: arrivals counted within 7 days of its date. For each channel: number of posts made, median, quartiles and total arrivals; compare the totals with the `Referer` values of the IIS access log for the period, if the owner has downloaded it from the simply.com control panel for this task (the application itself cannot read it, decision SEO-8), and note any gap above 25 percent; if no downloaded access log is available, write that the cross-check was not possible.
3. Decision per channel: pass at a median of 20 arrivals per post; fail under 5. If every channel is between the thresholds, state "extend four weeks" once; after the extension, between counts as `not passed`.
4. Write the note and list the channels that passed. The capability is provided only if at least one channel passed, and only those channels may be automated.

**Acceptance.**
- [ ] The note has one row per channel with posts made, median and decision.

**Out of scope.** The post generator (workstream GRO, which waits for this capability). Any paid platform.

### VAL-027 Gate C review (rolling)

- Phase: 2
- Size: S
- Model: owner
- Provides: none
- Depends on: VAL-020
- Locks: none
- Owned paths: `docs/validation/gate-c-log.md`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 6, gate C; `docs/validation/gate-c-log.md`; `docs/01-decisions.md` decisions EVD-3 and EVD-6

**Goal.** Each demand-test result becomes a decision by the owner to build, to build the cheapest version, or not to build. Acceptance is the first run; the task then repeats whenever a read-out task finishes. Time: 15 minutes per result. Cost: 0.

**Steps.**
1. Ask an agent to add one row to `docs/validation/gate-c-log.md` (created with a header row on the first run) for each result note that has none: date, experiment, decision, action. Check that the note's thresholds match section 5 of the validation document.
2. Take the action of the gate C table for the note's decision. A `pass` cannot be overruled into a larger build than the specification; a `fail` or `not passed` cannot be overruled into a build without new evidence written into the log.
3. Dictate to an agent the entry for the row's "Owner decision" column: confirmed, date, and the tasks that may now start or are cancelled.
4. For VAL-E11, VAL-E12 and VAL-E15 ask an agent to open the pull request that edits MON-2, POS-2 or MON-4 as the note proposes, and merge or reject it.

**Acceptance.**
- [ ] The first result row in `docs/validation/gate-c-log.md` has a dated owner decision.
- [ ] No result note older than 14 days lacks a row with an owner decision.

**Out of scope.** Changing thresholds after a test has started.

## Phase 3

### VAL-028 VAL-E15 set-up: advertising revenue measurement

- Phase: 3
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-004, feature:advertising-slot-switch, owner:adsense-application, owner:consent-platform
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Configuration/Web.ValidationAdvertising.json`, `docs/validation/VAL-E15/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E15 and VAL-E16; `docs/05-monetisation-plan.md` sections 3.1, 3.3 and 3.6; `docs/01-decisions.md` decisions MON-4, MON-6 and MON-7

**Goal.** Advertising runs on one page type for 30 days so that revenue per thousand sessions is measured before it is switched on everywhere.

**Steps.**
1. `docs/validation/VAL-E15/design.md`: the page type (category and weapon list pages), the slots enabled there, the start date (only once those pages have had 20,000 sessions in a 30-day period according to Google Analytics, which runs together with advertising, MON-020), and the end date 30 days later.
2. Configuration: experiment `val-e15` with one arm and the events `exposure` and `slot-filled`; state the configuration keys of workstream MON that the owner sets to enable slots for that page type only.
3. Record the baseline before the start: Core Web Vitals status of the template and pages per visit.
4. Add the VAL-E16 procedure to the design: which programme reports to export after 60 days and 2,000 outbound clicks.

**Acceptance.**
- [ ] The design file names the page type, both dates, the baseline and the session condition.
- [ ] The fragment defaults to disabled.

**Out of scope.** Slot rendering and consent (workstream MON).

### VAL-029 VAL-E15 and VAL-E16 read-out

- Phase: 3
- Size: S
- Model: standard
- Provides: none
- Depends on: VAL-028
- Locks: none
- Owned paths: `docs/validation/VAL-E15.md`, `docs/validation/VAL-E16.md`, `docs/validation/data/VAL-E15-*.csv`, `docs/validation/data/VAL-E16-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E15 and VAL-E16; `docs/05-monetisation-plan.md` section 2.1; this file, convention 5

**Goal.** The two largest guesses in the revenue model, advertising and affiliate income per thousand sessions, are replaced with measured figures.

**Steps.**
1. VAL-E15: from the network report (the owner exports it) and Google Analytics (MON-020): net revenue, sessions on the test pages, revenue per thousand sessions; the share of exposures with a filled slot; Core Web Vitals and pages per visit against the baseline. Pass at 2 dollars, fail under 1 dollar; a Core Web Vitals status below "Good" is a fail whatever the revenue.
2. VAL-E16: outbound clicks from `affiliate_clicks`, sessions, clicks credited as new users and revenue from the programme reports; credited share (pass 5 percent, fail under 2 percent) and revenue per thousand sessions (pass 1 dollar, fail under 0.25 dollars).
3. Write both notes, each with a restated revenue model row: the measured value beside the low, base and high values of the monetisation plan.

**Acceptance.**
- [ ] Each note states revenue per thousand sessions with its inputs and one decision.

**Out of scope.** Changing the network ladder (the owner, at VAL-027).

## Phase 4

### VAL-030 VAL-E14 set-up: German test of 50 pages

- Phase: 4
- Size: M
- Model: standard
- Provides: none
- Depends on: feature:localisation, VAL-007, VAL-018
- Locks: none
- Owned paths: `docs/validation/VAL-E14/`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E14; `docs/01-decisions.md` decisions URL-6 and TECH-12; `docs/03-search-engine-optimisation-playbook.md` section 4.12

**Goal.** Exactly 50 pages are published in German as a measured test before any full translation (EVD-3).

**Steps.**
1. From the VAL-007 queries list the 50 English pages with the most clicks in the last 90 days, excluding pages with fewer than 4 clicks; write them to `docs/validation/VAL-E14/pages.md` with their clicks and indexed state. If the 50 pages together have under 200 clicks, stop and report: the test cannot be read yet.
2. Write `design.md`: the German URL of each page under `/de/`, the release date, the German cohort and sitemap file name, and the three thresholds.
3. Write `translation-brief.md` for the content task: interface resources and data sentences for these 50 pages only, item names kept in English, reviewed by a second model (PROD-7).
4. Hand the page list to workstream EXP as the configuration of its language cohort; record the English pages' indexed share on the release date as the baseline.

**Acceptance.**
- [ ] `pages.md` lists 50 pages with clicks; `design.md` has the release date and baseline.

**Out of scope.** The localisation mechanism and translated text (workstreams EXP and CNT). Any second language.

### VAL-031 VAL-E14 read-out

- Phase: 4
- Size: S
- Model: standard
- Provides: feature:validation-german-passed
- Depends on: VAL-030
- Locks: none
- Owned paths: `docs/validation/VAL-E14.md`, `docs/validation/data/VAL-E14-*.csv`
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5, VAL-E14; `docs/validation/VAL-E14/design.md`; this file, convention 5

**Goal.** The owner knows whether translation adds visits or only pages.

**Steps.**
1. Read out 90 days after the German pages were released.
2. Compute: clicks on the 50 German pages divided by clicks on their 50 English counterparts in the same 90 days; indexed share of the German pages; the English pages' indexed share against the baseline; German clicks by country.
3. Decision: pass if the click ratio is at least 15 percent, at least 60 percent of German pages are indexed, and the English indexed share fell by no more than 5 points; fail if the ratio is under 5 percent; `not passed` if the English pages had under 200 clicks in the period.
4. Check whether German clicks replaced English clicks: compare the English pages' clicks from Germany, Austria and Switzerland in the 90 days before and after; report the net gain.
5. Write the note.

**Acceptance.**
- [ ] The note states the ratio, both indexed shares, the net gain and one decision.

**Out of scope.** Full translation and further languages (workstream EXP, which waits for this capability).
