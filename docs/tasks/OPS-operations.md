# OPS: Operations

## Purpose

This workstream puts the one application of workstream FND on the owner's simply.com Standard Suite (decision HOST-1) and keeps it publishing, with the minimum of section 0 of the decisions file (MIN-1 to MIN-6). There is no server of our own, no Docker in production, no SSH and no Caddy.

How it works, in one paragraph: on every merge to `main`, a GitHub Actions workflow builds the site for Windows (`win-x86`, self-contained), puts the secrets into the published `web.config` as environment variables, and uploads the files to the suite by FTP over TLS. It uploads `app_offline.htm` first so IIS lets go of the old files, and deletes it last. Then it calls `/health`; if the site does not answer, the run fails and GitHub emails the owner. This is the same thing the owner does today with "Publish" in Visual Studio, done automatically.

There is no Cloudflare, no staging, no Sentry, no uptime monitor and no off-site backup. Each is an upgrade in `docs/06-architecture.md` section 13, switched on only when a measured problem appears (MIN-6).

**Fast path.** OPS-001 (publish settings) and OPS-010 (publish workflow) need only the repository skeleton of FND-001 and run while workstream FND builds the application. OPS-021 (hosting probe page) needs the web host of FND-012. OPS-022 publishes for the first time and provides `milestone:production-live`.

Task numbers are kept from the first version of this file, so they have gaps; follow the `Depends on` fields.

## Owned paths

- `infrastructure/` except the local-development paths of workstream FND (`infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`)
- `.github/workflows/deploy.yml`
- `site/src/VirtualEconomyIndex.Web/Features/HostingProbe/` and its tests (OPS-021 only)

Reserved for the CS Arbitrage plan (decision REPO-1) and never touched by this plan: `.github/workflows/arbitrage-*.yml`, the subdomain folder on the suite, and every GitHub secret whose name starts with `ARBITRAGE_`.

## Fixed names used by every OPS task

| Thing | Value |
|---|---|
| Host | simply.com Standard Suite, ASP variant (Windows, IIS 10), one application pool; the site runs in process, the arbitrage application out of process (HOST-1) |
| Site folder on the suite | the folder FTP opens for `virtualeconomyindex.com` (OPS-022 records the exact path; verify it in the FTP listing, usually `/public_html/` or the domain's own folder) |
| Folders never deleted by a publish | `App_Data/` (data protection keys and other files the application writes, architecture section 9.2) and the arbitrage subdomain folder |
| Publish command | `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained true -o publish/` |
| GitHub secrets (set by the owner in OWN-036) | `FTP_HOST`, `FTP_USER`, `FTP_PASSWORD`, `DATABASE_USER`, `DATABASE_PASSWORD`, `OWNER_KEY` |
| Values that are not secret (in `infrastructure/publish/production.environment`) | database host `mysql46.unoeuro.com`, database name `virtualeconomyindex_com_db`, `ASPNETCORE_ENVIRONMENT=Production` |
| Environment variables written into `web.config` | `ASPNETCORE_ENVIRONMENT`, `ConnectionStrings__VirtualEconomyIndex` (built from host, name, user and password), `Owner__Key`, every line of `production.environment`, and every GitHub secret whose name contains a double underscore, for example `CONNECTORS__CSFLOAT__APIKEY` (.NET configuration keys ignore case, so the upper-case secret name works as `Connectors:CsFloat:ApiKey`). This is how every later key reaches the site: the owner adds a secret, the next publish delivers it |
| Scheduled call (set by the owner in OWN-005) | `https://virtualeconomyindex.com/jobs/run?key=<OWNER_KEY>` every 5 minutes, simply.com control panel, URL cron |

## Conventions for every OPS task

1. **Scripts** are Python 3 standard library only (the GitHub runner has it) or plain bash with `set -euo pipefail`. They print what they do and never print a secret.
2. **Script tests** live in `infrastructure/tests/` and run with `python3 -m unittest` or as `test-*.sh`; the pull request workflow of FND-023 runs them.
3. **Actions** are pinned to commit hashes.
4. **Secrets** never appear in the repository, in workflow logs or in a completion note. An agent never asks the owner to paste a secret into a chat; the owner types secrets only into GitHub.
5. **Access.** An agent has no access to the suite. It acts through the workflow (`gh workflow run deploy.yml`, `gh run view --log`) and through public URLs. Evidence in a completion note is a workflow run link or output without secrets.
6. **Verify items** are checked on the primary source and recorded under "Verified facts" in the completion note. **Stop rule:** when a step cannot be done as written, change nothing outside the owned paths and report under "Follow-up needed".

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| OPS-001 | Publish settings and `web.config` completion script | 0 | `operations:publish-configuration` |
| OPS-010 | Publish workflow | 0 | `operations:deploy-script` |
| OPS-021 | Hosting probe page | 0 | `operations:hosting-probe` |
| OPS-022 | First publish and go-live | 0 | `milestone:production-live` |
| OPS-028 | Checks of the site before and after a publish | 1 | `operations:site-check` |

## Tasks

### OPS-001 Publish settings and `web.config` completion script

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:publish-configuration
- Depends on: FND-001
- Locks: none
- Owned paths: `infrastructure/publish/`, `infrastructure/tests/test_complete_web_config.py`
- Read first: `docs/01-decisions.md` section 0, TECH-3, TECH-13, HOST-1 to HOST-5, HOST-8 and REPO-1; `docs/06-architecture.md` sections 9.2 to 9.5; this file, "Fixed names" and "Conventions"

**Goal.** One script turns the `web.config` that `dotnet publish` writes into the one the suite needs: secrets as environment variables, the `www` redirect, and in-process hosting.

**Steps.**
1. `infrastructure/publish/production.environment`: one `NAME=value` per line for the values that are not secret (see "Fixed names"). A comment line on top says secrets never go in this file.
2. `infrastructure/publish/complete_web_config.py <path to web.config>`: reads the environment variables `DATABASE_USER`, `DATABASE_PASSWORD`, `OWNER_KEY`, the lines of `production.environment`, and the JSON object in the environment variable `ALL_SECRETS` (the workflow passes `toJSON(secrets)`), from which it takes every name containing `__`; builds `ConnectionStrings__VirtualEconomyIndex` as `Server=<host>;Database=<name>;User ID=<user>;Password=<password>;SslMode=Preferred;CharSet=utf8mb4`; inside `<aspNetCore>` sets `hostingModel="inprocess"` and writes one `<environmentVariable name="…" value="…" />` per variable under `<environmentVariables>` (replacing any with the same name); adds under `<system.webServer>` a `<rewrite>` rule that redirects host `www.virtualeconomyindex.com` to `https://virtualeconomyindex.com{R:1}` with status 301 (HOST-4). Uses `xml.etree.ElementTree`, writes atomically, prints the names it set and never the values. Exits 1 with a clear message naming any missing variable.
3. `infrastructure/publish/app_offline.htm`: a short HTML page, "Updating, back in a minute", under 1 KB, no script.
4. `infrastructure/publish/README.md` (at most 40 lines): what each file is for, and how the owner publishes by hand from Visual Studio if GitHub Actions is down (Publish, FTP or Web Deploy with the login details from the simply.com control panel, Deployment Mode "Self-contained", Target Runtime `win-x86`; then add the environment variables by editing `web.config` on the suite, or run the script locally first).
5. `infrastructure/tests/test_complete_web_config.py`: a sample `web.config` as `dotnet publish` writes it; after the script: the variables exist with the right values, `hostingModel` is `inprocess`, the rewrite rule exists once after running twice, a secret `CONNECTORS__EXAMPLE__APIKEY` in `ALL_SECRETS` becomes an environment variable while `FTP_PASSWORD` does not, a missing `OWNER_KEY` exits 1, and no secret value appears in standard output.

**Acceptance.**
- [ ] `python3 -m unittest infrastructure/tests/test_complete_web_config.py` passes.
- [ ] No host name of the FTP server, password or key is in any file.

**Out of scope.** The workflow (OPS-010). Publishing for real (OPS-022).

### OPS-010 Publish workflow

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:deploy-script
- Depends on: OPS-001
- Locks: infrastructure
- Owned paths: `.github/workflows/deploy.yml`
- Read first: `docs/01-decisions.md` section 0, HOST-5, REPO-2 and REPO-4; `docs/06-architecture.md` section 9.4; this file, "Fixed names" and "Conventions"

**Goal.** Every merge to `main` is live on the suite within about 10 minutes, without anyone opening Visual Studio. A bad publish is fixed by reverting the commit, which publishes again (MIN-3).

**Steps.**
1. Triggers: `push` to `main` and `workflow_dispatch`. `concurrency: deploy` without cancelling. `permissions: contents: read`. One job on `ubuntu-24.04`, 25 minutes.
2. The secret `FTP_HOST` is exposed as a job environment variable, and every step after checkout has `if: env.FTP_HOST != ''`, so the workflow passes untouched before the owner has set the secrets (OWN-036).
3. Steps: checkout; set up .NET from `site/global.json`; when `site/src/VirtualEconomyIndex.Web` does not exist yet, print "Nothing to publish yet" and stop with success; run the publish command of "Fixed names"; copy `content/` into `publish/content/`; run `complete_web_config.py publish/web.config` with `DATABASE_USER`, `DATABASE_PASSWORD` and `OWNER_KEY` from secrets and `ALL_SECRETS: ${{ toJSON(secrets) }}` (only in that one step's environment).
4. Upload with `lftp` (installed with `apt-get`) over explicit FTP over TLS (`set ftp:ssl-force true; set ssl:verify-certificate true`), credentials passed through environment variables, never on the command line: (a) `put infrastructure/publish/app_offline.htm` into the site folder; (b) wait 5 seconds; (c) `mirror --reverse --only-newer --parallel=4 --exclude-glob App_Data/ publish/ <site folder>` (never `--delete` at launch: stale files are harmless, a deleted `App_Data/` is not); (d) `rm app_offline.htm`. If (c) fails, retry it once; the step that removes `app_offline.htm` runs `if: always()` so a failed upload never leaves the site offline. Verify that the simply.com FTP server accepts explicit TLS; if it does not, stop and report (plain FTP would send the password unencrypted).
5. Health check: call `https://virtualeconomyindex.com/health` every 10 seconds for up to 2 minutes (the first request starts the application and runs migrations); fail the run with the last response body if it never answers 200. A failed run makes GitHub email the owner.
6. Print one summary line: commit, seconds taken, number of files uploaded, health result.
7. A comment at the top: rollback is `git revert` on `main`; migrations are never reverted, so they must be expand-only (REPO-4).

**Acceptance.**
- [ ] `actionlint` reports no error for `deploy.yml`.
- [ ] The run on the merge of this task is skipped cleanly (no secrets yet) or succeeds.
- [ ] No secret, host name or password is written in the file.

**Out of scope.** The first real publish (OPS-022).

### OPS-021 Hosting probe page

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:hosting-probe
- Depends on: FND-005, FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/HostingProbe/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/HostingProbe/`
- Read first: `docs/01-decisions.md` TECH-3, TECH-4, HOST-1 and HOST-7; `docs/06-architecture.md` sections 2.3 (feature modules), 4.1 and 9; this file, "Conventions"

**Goal.** One protected page answers the questions about the shared hosting that research could not, so the first publish proves them instead of guessing.

**Steps.**
1. A self-registering feature module (no edit to `Program.cs`) that maps `GET /owner/hosting-probe?key=<Owner:Key>` (constant-time key comparison as in architecture section 4.1; wrong or missing key gives 404). Not cached, `noindex`, plain text.
2. It prints, one line each: process bitness and runtime version; hosting model (in process or not); working set in MB; the writable check of `App_Data/` (create and delete a file); MySQL `SELECT VERSION(), @@local_infile, @@max_connections, @@max_user_connections, @@max_allowed_packet, @@time_zone`; the size of the site's database from `information_schema.tables`; the median of 20 `SELECT 1` round trips in milliseconds; whether a multi-row `INSERT ... ON DUPLICATE KEY UPDATE` of 1,000 rows into a temporary table succeeds and how long it takes; outbound HTTPS to `https://api.github.com/zen` and `https://steamcommunity.com/` (status code and milliseconds, or the error text); the client address the application sees for this request.
3. Tests: wrong key gives 404; right key gives 200 and contains every line label; the database lines show an error text instead of failing when the database is closed.

**Acceptance.**
- [ ] Rule 9 commands pass.

**Out of scope.** The owner status page (WEB-058). Acting on the results (OPS-022 reports them).

### OPS-022 First publish and go-live

- Phase: 0
- Size: S
- Model: standard
- Provides: milestone:production-live
- Depends on: OPS-010, OPS-021, FND-016, owner:hosting-ready, owner:github-secrets
- Locks: none
- Owned paths: `infrastructure/README.md`
- Read first: `docs/01-decisions.md` section 0, section 3 and TECH-3, TECH-4; this file in full; `docs/13-owner-checklist.md` stage 2

**Goal.** https://virtualeconomyindex.com is served from the suite, `www` redirects, every merge to `main` publishes, and the hosting facts are measured.

**Steps.**
1. Run `gh workflow run deploy.yml` and read the log. Record the site folder path and upload time.
2. Check from outside: `curl -sI https://virtualeconomyindex.com/health` is 200; `curl -sI https://www.virtualeconomyindex.com/` is 301 to the apex; the certificate is from a public authority; `/` shows the placeholder.
3. Open `/owner/hosting-probe` with the key. You do not have the key: ask the owner in the pull request to open `https://virtualeconomyindex.com/owner/hosting-probe?key=<the owner key>` and paste the output there (it contains no secret). Record every line under "Verified facts".
4. Call `/jobs/run` the same way (ask the owner, or wait for OWN-005) and record its summary.
5. **Stop and report** under "Follow-up needed", naming the upgrade path of `docs/06-architecture.md` section 13 that would fix it, when: the process is not running in process or is not 32-bit as expected; the database cannot be reached; outbound HTTPS fails (then no source can be polled); `App_Data/` is not writable; or the 1,000-row upsert takes longer than 5 seconds. Do not switch anything on your own.
6. Merge a one-line change to `infrastructure/README.md` and confirm the merge published it within 15 minutes (run link and duration).
7. `infrastructure/README.md` (at most 60 lines), written for the owner in plain words: what happens on a merge; how to roll back (revert the commit in GitHub); how to publish by hand from Visual Studio; where errors show (`/owner/status`, and GitHub's email when a publish fails); how to change a secret (GitHub, Settings, Secrets and variables, Actions, then re-run the publish workflow); how to run one job by hand (`/jobs/run?key=…&job=<Name>`); the upgrade paths of MIN-6 with the signal for each.

**Acceptance.**
- [ ] The checks of step 2 and the run of step 6 are in the completion note.
- [ ] Verified facts: every line of the hosting probe, and the shortest interval the simply.com URL cron allows if the owner has set it up.

**Out of scope.** Search Console (OWN-014 and workstream SEO). Real pages (workstreams DES and WEB).

### OPS-023 Skip the .NET build for content-only and docs-only pull requests

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:content-only-fast-path
- Depends on: OPS-010
- Locks: infrastructure
- Owned paths: `.github/workflows/build-and-test.yml`
- Read first: `docs/01-decisions.md` HOST-5, TECH-8; `.github/workflows/build-and-test.yml`; `docs/06-architecture.md` section 9.4

**Goal.** A pull request that changes only `content/` or `docs/` is checked in a few minutes instead of 12 to 23, so planning and content batches merge faster.

**Steps.**
1. Add a first job `changes` that lists the changed files against the base (`git diff --name-only origin/$BASE...HEAD`) and outputs `code_changed` = false when every path starts with `content/` or `docs/`.
2. When `code_changed` is false, skip the restore, build and full test steps, but still run the owned-path job and the content validation tests (`dotnet test` filtered to the content validation test class, or the existing content check step if one exists; if content validation needs the full build, build only that test project).
3. `build-and-test-result` stays the one required check and passes when every job that ran passed and the skipped ones were skipped by this rule.
4. Prove it on the pull request itself: one commit touching only `docs/` (skips) and one touching `site/` (full run); paste both run links in the completion note.

**Acceptance.**
- [ ] A docs-only pull request finishes `build-and-test-result` green without running the .NET build (run link).
- [ ] A pull request touching `site/` still runs everything.

**Out of scope.** Changes to `deploy.yml` (OPS-025, OPS-026).

### OPS-024 Run unit and integration tests as parallel jobs

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:parallel-test-jobs
- Depends on: OPS-023
- Locks: infrastructure
- Owned paths: `.github/workflows/build-and-test.yml`
- Read first: `.github/workflows/build-and-test.yml`; `CLAUDE.md` commands section

**Goal.** Unit tests and integration tests (Testcontainers) run at the same time, so a pull request is checked in about the time of the slower half.

**Steps.**
1. Split the test step into two jobs that each restore and build: `unit-tests` (`--filter "Category!=Integration&Category!=EndToEnd"`) and `integration-tests` (`--filter "Category=Integration"`), both after the format check.
2. Cache NuGet packages keyed on the `packages.lock.json` files in both jobs.
3. `build-and-test-result` needs both.
4. Record before and after durations (median of 3 runs each) in the completion note.

**Acceptance.**
- [ ] Both jobs run in parallel and the required check depends on both.

**Out of scope.** End-to-end tests.

### OPS-025 Build and test every push to main before deploy

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:main-verified-before-deploy
- Depends on: OPS-024
- Locks: infrastructure
- Owned paths: `.github/workflows/build-and-test.yml`, `.github/workflows/deploy.yml`
- Read first: `docs/01-decisions.md` MIN-3, HOST-5; both workflows

**State on 2026-12-22.** The deploy workflow runs the unit tests before it publishes. Missing: the integration tests on `main` and the start after that workflow (`workflow_run`). GitHub Actions is off at the moment.

**Goal.** Two pull requests that pass alone but break `main` together are caught before the broken build is published.

**Steps.**
1. `build-and-test.yml` also runs on `push` to `main` (the owned-path job is skipped on push).
2. `deploy.yml` runs on `workflow_run` of `build-and-test` with `branches: [main]` and `conclusion == 'success'`, checking out `github.event.workflow_run.head_sha`; keep `workflow_dispatch`. Concurrency stays `deploy`, no cancel.
3. Document in the workflow header that a red `main` publishes nothing until a fix or revert is merged.

**Acceptance.**
- [ ] A merge to `main` publishes only after `build-and-test` passed on that commit (run links in the completion note).

**Out of scope.** The offline window (OPS-026).

### OPS-026 Shorten the publish offline window

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:short-offline-window
- Depends on: OPS-025, OPS-028
- Locks: infrastructure
- Owned paths: `.github/workflows/deploy.yml`, `infrastructure/publish/`
- Read first: `.github/workflows/deploy.yml`; `docs/06-architecture.md` section 9.4; `docs/tasks/done/OPS-010.md`

**State on 2026-12-22.** The deploy workflow uploads changed files only and goes offline only when code changed. Missing: static files first while the site is online, and the measured gap under 60 seconds.

**Goal.** The site is offline for seconds instead of about 2.5 minutes per publish, so cron calls and crawlers stop getting 503 during publishes.

**Steps.**
1. Upload everything except the application binaries (`*.dll`, `*.exe`, `*.pdb`, `runtimes/`) and `web.config` while the site is online (static files, `wwwroot/`, configuration fragments, content).
2. Then upload `app_offline.htm`, upload only the binaries and `web.config`, and remove `app_offline.htm`, keeping the existing health check after it.
3. Keep `--no-perms` and never `--only-newer` (`docs/tasks/done/OPS-010.md` notes).
4. Measure the time between raising and removing `app_offline.htm` on two publishes and record it in the completion note.

**Acceptance.**
- [ ] The offline window is under 60 seconds on a measured publish.

**Out of scope.** Zero-downtime publishing with two folders (an upgrade, MIN-6).

### OPS-027 Run-job workflow: rerun production jobs without the owner

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:run-job-workflow
- Depends on: OPS-010
- Locks: infrastructure
- Owned paths: `.github/workflows/run-job.yml`, `infrastructure/run-job-requests.txt`
- Read first: `docs/01-decisions.md` SEO-2 (point 4), TECH-4; `docs/06-architecture.md` section 4.1 (`job=` parameter of `/jobs/run`); `.github/workflows/deploy.yml` (how the secrets are read)

**State on 2026-12-22.** Built on branch `task/OPS-027-run-job-workflow`, not merged on purpose: it needs GitHub Actions, which is off.

**Goal.** An agent can rerun any production job (for example `IndexStateEvaluationJob`, `SitemapAssignmentJob`, `CatalogueImportJob`) by merging a one-line change, with the `OWNER_KEY` secret, so no owner command or browser call is needed (decision SEO-2 of 2026-12-20).

**Steps.**
1. `infrastructure/run-job-requests.txt`: one job name per line, comments with `#`; ships with only a comment explaining the file.
2. `.github/workflows/run-job.yml`, triggers: `push` to `main` with `paths: [infrastructure/run-job-requests.txt]`, `workflow_run` of `deploy` on `main` when `conclusion == 'success'` and the request file changed in that commit, and `workflow_dispatch` with an input `job`. For each requested job: `curl --fail --silent` `"$SITE_URL/jobs/run?key=$OWNER_KEY&job=<name>"` with the key from the secret (masked, never echoed), print the plain-text answer, and repeat while the answer reports remaining work, at most `RUN_JOB_MAXIMUM_CALLS` (60) calls with `RUN_JOB_PAUSE_SECONDS` (20) between them. Fail the run when a call fails or the limit is reached with work left.
3. Concurrency group `run-job`, no cancel; it must not overlap a publish (`needs` or a `workflow_run` order that runs after `deploy`).
4. Prove it in the pull request: a dispatch run of `ContentMetadataImportJob` (harmless) with its log link in the completion note.

**Acceptance.**
- [ ] The owner key never appears in a log (check the run log).
- [ ] A merged one-line change of the request file reruns that job after the publish (run link).

**Out of scope.** Any change to `deploy.yml` or `build-and-test.yml` (OPS-023 to OPS-026).

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### OPS-028 Checks of the site before and after a publish

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:site-check
- Depends on: OPS-001
- Locks: none
- Owned paths: `infrastructure/publish/check_site.py`, `infrastructure/publish/smoke_test.py`, `infrastructure/tests/test_check_site.py`, `infrastructure/tests/test_smoke_test.py`
- Read first: `infrastructure/publish/README.md`

**Goal.** Added 2026-12-22 (project manager), after it was built. A broken page is found before visitors find it.

**Steps.**
1. `check_site.py` walks the site like a visitor and reports dead links, empty pages, "$0.00" and prices far from their own offers.
2. `smoke_test.py` asks for a few pages right after a publish.

**Acceptance.**
- [ ] The check ends with an error when it found something.
- [ ] `python3 -m unittest discover -s infrastructure/tests` passes.

**Out of scope.** The publish kit: the package made by hand while GitHub Actions is off is not in the repository.
