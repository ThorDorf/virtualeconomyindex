# OPS: Operations

## Purpose

This workstream puts the one application of workstream FND on the one server of decision HOST-1 and keeps it running, with the minimum of section 0 of the decisions file (MIN-1 to MIN-6): Docker Compose with Caddy in front of one `site` container, the database at simply.com (TECH-3, HOST-8), one deploy workflow that runs on every merge to `main` (HOST-5), logs on standard output and a `/health` endpoint (HOST-7), and a nightly local `mysqldump` (HOST-6).

There is no Cloudflare, no staging, no container registry, no Sentry, no Grafana, no OpenTelemetry exporter, no uptime monitor, no off-server backup and no load test. Each of these is an upgrade written down in the architecture document and switched on only when a measured problem appears (MIN-6); a later task adds it then.

**Fast path.** OPS-007 (server setup script) and OPS-010 (deploy script and workflow) need only the repository skeleton of FND-001 and run while workstream FND builds the application. OPS-001 (image, Compose file, Caddyfile) waits for the web host of FND-012. OPS-022 deploys for the first time and provides `milestone:production-live`. OPS-017 adds the nightly backup right after.

Task numbers are kept from the first version of this file, so they have gaps; follow the `Depends on` fields.

## Owned paths

- `infrastructure/` except the local-development paths of workstream FND (`infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`)
- `.github/workflows/deploy.yml`
- `.dockerignore` at the repository root

Reserved for the CS Arbitrage plan (decision REPO-1) and never filled by this plan: the file `infrastructure/caddy/sites/arbitrage.caddy` and an `arbitrage` service in `infrastructure/compose.production.yaml`. This plan leaves clearly marked places for them.

## Fixed names used by every OPS task

| Thing | Value |
|---|---|
| Server folder | `/opt/virtualeconomyindex/` (owner `root`) |
| Repository clone on the server | `/opt/virtualeconomyindex/repository/` (updated only by `deploy.sh`) |
| Secret environment file | `/opt/virtualeconomyindex/.env`, owner `root`, mode `600`; keys `ConnectionStrings__VirtualEconomyIndex` and `Owner__Key`; later features add keys by hand or through the setup run |
| Backups | `/opt/virtualeconomyindex/backups/`, owner `root`, mode `700` |
| Deploy lock file | `/opt/virtualeconomyindex/deploy.lock` |
| Compose file and project | `infrastructure/compose.production.yaml`, project name `virtualeconomyindex` |
| Compose services | `caddy`, `site`; `mysql` only under the profile `database-container` (fallback of TECH-3) |
| Docker network | `virtualeconomyindex` (named, so the arbitrage container can join it) |
| Container port of `site` | `8080`, not published; only Caddy publishes 80 and 443 |
| GitHub secrets | `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`, `DATABASE_CONNECTION_STRING`, `OWNER_KEY` (set by the owner in `owner:server-access` and `owner:database`) |
| Server user | `DEPLOY_USER` is `root` or a user with password-less `sudo`; the scripts re-run themselves with `sudo -n` when not root, because the secret file is root-only |

## Conventions for every OPS task

1. **Shell scripts** start with `#!/usr/bin/env bash` and `set -euo pipefail`, accept `--help`, print what they do, never print a secret, and pass `shellcheck` with no warning.
2. **Script tests** are bash files `infrastructure/tests/test-<script>.sh` that put fake `docker`, `git`, `sudo` and `crontab` commands first on `PATH`, use a temporary folder instead of `/opt/virtualeconomyindex/` (environment variable `VIRTUALECONOMYINDEX_HOME`), compare the recorded commands with the expected list, and exit non-zero on a difference. The pull request workflow of FND-023 runs `shellcheck` and every `infrastructure/tests/test-*.sh`.
3. **Images** are pinned by version tag and digest (`name:tag@sha256:…`); never `latest`.
4. **Secrets** never appear in the repository, in workflow logs or in a completion note. An agent never asks the owner to paste a secret into a chat.
5. **Server access.** An agent has no shell on the server. It acts through the workflow `deploy.yml` (`gh workflow run deploy.yml`, `gh run view --log`). Evidence in a completion note is a workflow run link or output without secrets.
6. **Verify items** are checked on the primary source and recorded under "Verified facts" in the completion note. **Stop rule:** when a step cannot be done as written, change nothing outside the owned paths and report under "Follow-up needed".

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| OPS-001 | Site image, Compose file and Caddyfile | 0 | `operations:production-compose` |
| OPS-007 | Server setup script | 0 | `operations:server-bootstrap` |
| OPS-010 | Deploy script and deploy workflow | 0 | `operations:deploy-script` |
| OPS-017 | Nightly database backup and restore script | 0 | `operations:backups`, `operations:restore-drill` |
| OPS-022 | First deployment and go-live | 0 | `milestone:production-live` |

## Tasks

### OPS-001 Site image, Compose file and Caddyfile

- Phase: 0
- Size: M
- Model: standard
- Provides: operations:production-compose
- Depends on: contract:HealthEndpoints
- Locks: none
- Owned paths: `.dockerignore`, `infrastructure/site.Dockerfile`, `infrastructure/compose.production.yaml`, `infrastructure/caddy/`, `infrastructure/tests/test-compose.sh`
- Read first: `docs/01-decisions.md` section 0, TECH-3, HOST-1 to HOST-5, HOST-8 and REPO-1; `docs/06-architecture.md` section 9; this file, "Fixed names" and "Conventions"

**Goal.** `docker compose -f infrastructure/compose.production.yaml up -d --build` builds the application on the server and serves it over HTTPS through Caddy, with certificates issued automatically.

**Steps.**
1. `.dockerignore`: `.git`, `**/bin`, `**/obj`, `**/TestResults`, `site/.tools`, `site/tests`, `arbitrage`, `docs`, `extension`, `*.env`, `.env`.
2. `infrastructure/site.Dockerfile` (build context: repository root). Stage `build` from `mcr.microsoft.com/dotnet/sdk:10.0` pinned: copy `site/global.json`, `nuget.config`, `Directory.*` files, `site/build/` and the project files and lock files of every source project; `dotnet restore site/src/VirtualEconomyIndex.Web --locked-mode`; copy `site/src/`; `dotnet publish site/src/VirtualEconomyIndex.Web -c Release --no-restore -o /app/publish /p:UseAppHost=false` (runs the Tailwind target; no Node.js). Stage `runtime` from `mcr.microsoft.com/dotnet/aspnet:10.0` pinned: install `curl` only; copy the publish output and `content/` to `/app/content/`; `ARG SOURCE_COMMIT=unknown`, `ENV SOURCE_COMMIT=$SOURCE_COMMIT ASPNETCORE_HTTP_PORTS=8080`; `USER $APP_UID`; `HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=4 CMD curl --fail --silent http://localhost:8080/health || exit 1`; `ENTRYPOINT ["dotnet", "VirtualEconomyIndex.Web.dll"]`.
3. `infrastructure/compose.production.yaml`, project `virtualeconomyindex`, network `virtualeconomyindex`:
   - `site`: built from the Dockerfile with build argument `SOURCE_COMMIT`; `env_file` `${SITE_ENVIRONMENT_FILE:-/opt/virtualeconomyindex/.env}`; `ASPNETCORE_ENVIRONMENT=Production`; `DataProtection__KeysDirectory=/data/data-protection-keys` on the volume `site-data:/data`; `restart: unless-stopped`; memory limit 768 MB; no published port.
   - `caddy`: official `caddy:2.<minor>` image pinned; ports 80 and 443 (TCP) and 443 (UDP); `./caddy:/etc/caddy:ro`; volumes `caddy-data`, `caddy-config`; `restart: unless-stopped`.
   - `mysql` under profile `database-container`: `mysql:8.4.<patch>` pinned; volume `mysql-data`; command flags `--local-infile=1 --character-set-server=utf8mb4 --collation-server=utf8mb4_0900_ai_ci --default-time-zone=+00:00 --ngram-token-size=2 --skip-log-bin`; passwords `MYSQL_ROOT_PASSWORD` and `MYSQL_PASSWORD` from the same environment file. Not started unless the owner switches to the fallback.
   - Every service: `logging` driver `json-file`, `max-size` 20m, `max-file` 5.
   - A comment block where the CS Arbitrage plan adds its `arbitrage` service (REPO-1).
4. `infrastructure/caddy/Caddyfile`: site `{$SITE_HOST:virtualeconomyindex.com}` with `encode zstd gzip`, `reverse_proxy site:8080` and a JSON `log` to standard output; `www.{$SITE_HOST:virtualeconomyindex.com}` with `redir https://virtualeconomyindex.com{uri} 301` (HOST-4); last line `import sites/*.caddy` under a comment reserving `sites/arbitrage.caddy` for the arbitrage plan. `infrastructure/caddy/sites/README.md` states that rule. Verify that an `import` glob with no match is accepted; otherwise add `sites/empty.caddy` with one comment line.
5. `infrastructure/tests/test-compose.sh`: `docker compose config --quiet` with `SITE_ENVIRONMENT_FILE` pointing at a temporary file, and `caddy validate` in the pinned Caddy image.
6. By hand: with `SITE_HOST=localhost`, `SITE_ENVIRONMENT_FILE` pointing at a temporary file that holds the local connection string with host `host.docker.internal`, and an uncommitted override file in a temporary folder that adds `extra_hosts: ["host.docker.internal:host-gateway"]` to `site`, run `up -d --build` against the database of FND-009; `curl -k https://localhost/health` answers 200 and `/` shows the placeholder. Record image size and health status.

**Acceptance.**
- [ ] `bash infrastructure/tests/test-compose.sh` exits 0.
- [ ] `docker run --rm --entrypoint id <built image>` prints a user that is not root.
- [ ] The values of step 6 are in the completion note.

**Out of scope.** Deploying (OPS-010, OPS-022). The arbitrage service and site block (CS Arbitrage plan). Backups (OPS-017).

### OPS-007 Server setup script

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:server-bootstrap
- Depends on: FND-001
- Locks: none
- Owned paths: `infrastructure/setup-server.sh`, `infrastructure/tests/test-setup-server.sh`
- Read first: `docs/01-decisions.md` section 0, HOST-1, HOST-3, HOST-5 and HOST-8; this file, "Fixed names" and "Conventions"

**Goal.** One idempotent script prepares the shared server for the site and writes the secret file, so the owner never logs in to set it up. The deploy workflow runs it automatically the first time (OPS-010).

**Steps.**
1. `infrastructure/setup-server.sh <setup environment file>`. When not root, re-run with `sudo -n`. The setup file (mode 600, deleted by the script when done) may hold `DATABASE_CONNECTION_STRING`, `OWNER_KEY`, `REPOSITORY_URL`, and `REPOSITORY_TOKEN` (the workflow's short-lived token).
2. Check that `docker` and `docker compose` exist; otherwise exit 1 with "Docker with the Compose plugin is required (owner:server-access)". Install nothing.
3. Create `/opt/virtualeconomyindex/` (755) and `backups/` (700).
4. When `repository/.git` is absent, clone `REPOSITORY_URL` branch `main` into `repository/`, passing the token in an `http.extraHeader` for that one command so it is never stored in `.git/config`.
5. Write or update `/opt/virtualeconomyindex/.env` (root, 600): set `ConnectionStrings__VirtualEconomyIndex` and `Owner__Key` from the setup file when given, keep every other line, write atomically.
6. Print a summary without secrets: Docker and Compose versions; whether ports 80 and 443 are already in use and by which container or process; the free disk space; and a database check run with the pinned `mysql:8.4` client image on the network `host`: server version, `@@local_infile`, `@@character_set_server`, the median of 20 round trips of `SELECT 1` in milliseconds, or the connection error text.
7. `infrastructure/tests/test-setup-server.sh`: fake commands; cases for first run (clone, secret file mode 600, other lines kept), second run (no clone, file updated in place), missing Docker (exit 1), and no secret value in the output.

**Acceptance.**
- [ ] `shellcheck` reports nothing and the test exits 0.
- [ ] The script contains no host name, address or secret.

**Out of scope.** Installing Docker or hardening the server (the server is shared and set up by the owner, `owner:server-access`). Running the script (OPS-010 and OPS-022).

### OPS-010 Deploy script and deploy workflow

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:deploy-script
- Depends on: FND-001
- Locks: infrastructure
- Owned paths: `infrastructure/deploy.sh`, `infrastructure/tests/test-deploy.sh`, `.github/workflows/deploy.yml`
- Read first: `docs/01-decisions.md` section 0, HOST-5, HOST-6, REPO-2 and REPO-4; `docs/06-architecture.md` section 9; this file, "Fixed names" and "Conventions"

**Goal.** Every push to `main` is live within minutes: the workflow connects over SSH and runs one script that updates the clone, rebuilds the `site` container and waits for `/health`. A bad deploy is fixed by reverting the commit (MIN-3).

**Steps.**
1. `infrastructure/deploy.sh --commit <sha> [--token-from-stdin]`. When not root, re-run with `sudo -n`. Take `flock` on the deploy lock (wait at most 600 seconds). In `repository/`: fetch `main` (with the token from standard input in an `http.extraHeader`, never stored), `git reset --hard <sha>`, and re-run the new `deploy.sh` once if it changed. Then:
   1. When `infrastructure/compose.production.yaml` does not exist yet, print "Nothing to deploy yet" and exit 0.
   2. Install every file of `infrastructure/cron.d/` into `/etc/cron.d/` (mode 644) and remove `/etc/cron.d/virtualeconomyindex-*` files that no longer exist in the folder.
   3. `SOURCE_COMMIT=<sha> docker compose -f infrastructure/compose.production.yaml up -d --build site`, then `up -d caddy`; when the Caddyfile changed in this deploy, `docker compose exec caddy caddy reload --config /etc/caddy/Caddyfile`.
   4. Poll the health status of the `site` container every 3 seconds for up to `DEPLOY_HEALTH_TIMEOUT_SECONDS` (default 180; migrations run at start). On time-out print the last 100 log lines of `site` and exit 1.
   5. `docker image prune --force`. Print one summary line: commit, seconds taken, result, and the name and age of the newest file in `backups/` when one exists.
2. A comment at the top: rollback is `git revert` on `main`, which deploys again; migrations are never reverted, so they must be expand-only (REPO-4).
3. `.github/workflows/deploy.yml`: on `push` to `main` and `workflow_dispatch` with a boolean input `run_setup`; `concurrency: deploy` without cancelling; `permissions: contents: read`; one job, `ubuntu-24.04`, 20 minutes; the secret `DEPLOY_HOST` is exposed as a job environment variable and every step after checkout has `if: env.DEPLOY_HOST != ''`, so the workflow passes untouched before the owner has set the secrets. Steps: checkout; write `DEPLOY_SSH_KEY` to a mode 600 file; SSH with `BatchMode=yes` and `StrictHostKeyChecking=accept-new`; when `run_setup` is true or `/opt/virtualeconomyindex/repository/.git` is missing on the server, copy `infrastructure/setup-server.sh` and a mode 600 setup file (`DATABASE_CONNECTION_STRING`, `OWNER_KEY`, `REPOSITORY_URL` of this repository, `REPOSITORY_TOKEN` = `github.token`) to a fresh temporary folder on the server and run it; then pipe `github.token` into `/opt/virtualeconomyindex/repository/infrastructure/deploy.sh --commit ${{ github.sha }} --token-from-stdin`. Actions pinned to commit hashes.
4. `infrastructure/tests/test-deploy.sh`: fake `git`, `docker`, `flock`, `sudo`; cases: healthy deploy (fetch, reset, cron install, `up --build site`, `up caddy`, exit 0); never healthy (logs printed, exit 1); no Compose file (exit 0, nothing started); Caddyfile changed (reload); the token never appears in output or arguments.

**Acceptance.**
- [ ] `shellcheck` reports nothing and the test exits 0.
- [ ] `actionlint` (or the GitHub workflow editor) reports no error for `deploy.yml`; the run on the merge of this task is skipped or succeeds.
- [ ] No secret, host name or address is written in either file.

**Out of scope.** The image and Compose file (OPS-001). The first real deployment (OPS-022). Backups (OPS-017).

### OPS-017 Nightly database backup and restore script

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:backups, operations:restore-drill
- Depends on: milestone:production-live
- Locks: none
- Owned paths: `infrastructure/backup-database.sh`, `infrastructure/restore-database.sh`, `infrastructure/cron.d/`, `infrastructure/tests/test-backup-database.sh`
- Read first: `docs/01-decisions.md` HOST-6, TECH-3, MIN-6 and DATA-1; this file, "Fixed names" and "Conventions"

**Goal.** Every night a compressed `mysqldump` of the site's database lands in `/opt/virtualeconomyindex/backups/` and the 14 newest are kept (HOST-6). Price history cannot be backfilled (DATA-1), so this goes live right after the first deployment.

**Steps.**
1. `infrastructure/backup-database.sh` (root): read `ConnectionStrings__VirtualEconomyIndex` from `/opt/virtualeconomyindex/.env`; parse `Server`, `Port`, `Database`, `User ID` (or `Uid`, `User`), `Password` (or `Pwd`); write them to a mode 600 client option file in a temporary folder (removed on exit), so the password is never on a command line; run the pinned `mysql:8.4` image on the network `virtualeconomyindex` with `mysqldump --defaults-extra-file=… --single-transaction --quick --routines --no-tablespaces --set-gtid-purged=OFF <database>`, piped through `gzip` to `backups/virtualeconomyindex-<yyyy-MM-ddTHHmm>Z.sql.gz.partial`, renamed when complete; delete all but the 14 newest; print one line with file name, size and seconds. A failure leaves no `.partial` file and exits 1.
2. `infrastructure/cron.d/virtualeconomyindex-backup`: `CRON_TZ=UTC`, `30 2 * * * root /opt/virtualeconomyindex/repository/infrastructure/backup-database.sh >> /var/log/virtualeconomyindex-backup.log 2>&1`. `deploy.sh` installs it (OPS-010).
3. `infrastructure/restore-database.sh <backup file> <target database>`: same option-file handling; refuses the production database name unless `--overwrite-production` is given; creates the target when absent; loads the dump.
4. `infrastructure/tests/test-backup-database.sh`: fake `docker`; the 15th oldest file is deleted; the password appears in no argument; a failed dump leaves no file; restore refuses the production name.
5. Restore drill against the local database of FND-009: dump, restore into `virtualeconomyindex_restore_test`, compare table counts, drop it. Record the result.

**Acceptance.**
- [ ] `shellcheck` reports nothing and the test exits 0.
- [ ] The deploy summary line in a run of `deploy.yml` on the day after merge shows a backup younger than 26 hours (link in the completion note).
- [ ] The restore drill result is in the completion note.

**Out of scope.** Copying backups off the server (an upgrade, MIN-6). Supervising backup age in the application.

### OPS-022 First deployment and go-live

- Phase: 0
- Size: S
- Model: standard
- Provides: milestone:production-live
- Depends on: OPS-001, OPS-007, OPS-010, owner:server-access, owner:database, owner:dns-records
- Locks: none
- Owned paths: `infrastructure/README.md`
- Read first: `docs/01-decisions.md` section 0, section 3 and TECH-3; this file in full

**Goal.** https://virtualeconomyindex.com is served from the server, `www` redirects, and every merge to `main` deploys.

**Steps.**
1. Run `gh workflow run deploy.yml -f run_setup=true` and read the log. From the setup summary record: Docker version, port use, and the database check. **Stop and report** when: ports 80 or 443 are already used by another container (then the site block must go into the CS Arbitrage plan's Caddy, REPO-1; the owner decides); the database cannot be reached from the server; or `@@local_infile` is `0` (bulk writes need it, TECH-3). In each case name the TECH-3 fallback (the `mysql` container) in "Follow-up needed"; do not switch on your own.
2. When the deploy step succeeds, check from outside: `curl -sI https://virtualeconomyindex.com/health` is 200; `curl -sI https://www.virtualeconomyindex.com/` is 301 to the apex; the certificate is from a public authority; `/` shows the placeholder.
3. Merge a one-line change to `infrastructure/README.md` and confirm the push to `main` deployed it within 10 minutes (run link and duration).
4. `infrastructure/README.md` (at most 60 lines): server folders and files from "Fixed names"; how a deploy happens and how to roll back (`git revert`); how to read logs (`docker compose -f infrastructure/compose.production.yaml logs --tail 200 site`); how to run one job (`docker compose … exec site dotnet VirtualEconomyIndex.Web.dll --run-job <Name>`); how to change a secret (edit `.env` as root, then `up -d site`); how to switch to the `mysql` container fallback; the upgrade paths of MIN-6 with the signal for each.

**Acceptance.**
- [ ] The three checks of step 2 and the run of step 3 are in the completion note.
- [ ] Verified facts: database server version, `local_infile`, median round trip, and the database size limit of the simply.com plan if FND-001 left it open.

**Out of scope.** Search Console (workstream SEO with `owner:search-console`). Real pages (workstreams DES and WEB).
