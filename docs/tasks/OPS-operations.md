# OPS: Operations

## Purpose

This workstream takes the three hosts built by workstream FND and makes them run on the one server of decision HOST-1, behind Cloudflare (HOST-2), delivered by GitHub Actions (HOST-5), backed up to Cloudflare R2 (HOST-6) and monitored (HOST-7). It ends phase 0 with `milestone:staging-live` and `milestone:production-live`. The specification is `docs/06-architecture.md` sections 1, 3.5, 9, 10 and 11.

## Owned paths

- `infrastructure/` except the three local-development paths of workstream FND (`infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`) and `infrastructure/update-visual-baselines.sh` (DES-011)
- `.github/workflows/` except `site-pull-request.yaml` (workstream FND): `site-deploy.yaml`, `site-web.yaml`, `site-api.yaml`, `site-worker.yaml`, `infrastructure.yaml`, `operations-check.yaml`, `operations-restore-drill.yaml`
- `.dockerignore` at the repository root

Reserved for the CS Arbitrage plan (decision REPO-1) and never filled by this plan: the file `infrastructure/caddy/sites/arbitrage.caddy` and the service `arbitrage` in `infrastructure/compose.production.yaml`. This plan only leaves clearly marked placeholders for them.

## Fixed names used by every OPS task

| Thing | Value |
|---|---|
| Server directory | `/opt/virtualeconomyindex/` |
| Copy of this repository's `infrastructure/` folder on the server | `/opt/virtualeconomyindex/infrastructure/` (written only by the workflow `infrastructure.yaml`) |
| Secret environment files (written by the owner, never by an agent or a workflow) | `/opt/virtualeconomyindex/production.env`, `/opt/virtualeconomyindex/staging.env`; owner `root`, group `deploy`, mode `640` |
| Image tag files (written by `deploy.sh`) | `/opt/virtualeconomyindex/production.images.env`, `/opt/virtualeconomyindex/staging.images.env`; owner `deploy`, mode `644`; keys `IMAGE_REPOSITORY_PREFIX`, `WEB_IMAGE_TAG`, `API_IMAGE_TAG`, `WORKER_IMAGE_TAG` |
| Cloudflare address ranges file (written by `update-origin-lock.sh`) | `/opt/virtualeconomyindex/cloudflare-address-ranges.env`; key `CLOUDFLARE_ADDRESS_RANGES` |
| Compose projects | `virtualeconomyindex` (production file), `virtualeconomyindex-staging`, `virtualeconomyindex-monitoring` |
| Docker network shared by the three projects | `virtualeconomyindex` |
| Images | `ghcr.io/<owner>/virtualeconomyindex-web`, `-api`, `-worker` (`<owner>` is the repository owner recorded in `docs/tasks/done/OWN-001.md`) |
| Server users | `root` (the owner only), `deploy` (GitHub Actions and scripts; member of the group `docker`) |
| GitHub secrets | `DEPLOY_SSH_PRIVATE_KEY`, `DEPLOY_HOST`, `DEPLOY_USER` (architecture section 9.5) |
| GitHub variable (not secret) | `DEPLOY_HOST_PUBLIC_KEY`: the server's public SSH host key line, printed by the bootstrap script |

## Choices made where the specification is silent or disagrees

| Topic | Documents | Choice used in this file |
|---|---|---|
| How images are built | Architecture section 9.4 says `dotnet publish /t:PublishContainer`; the Web image also needs the Tailwind binary at build time, the `content/` folder, a health check tool and base images pinned by digest (section 11) | One Dockerfile per host (OPS-001) |
| Where image tags are stored | Section 9.4 has `deploy.sh` write `<SERVICE>_IMAGE_TAG` into `<environment>.env`; section 11 and the owner tasks make that file readable by root only | Secrets stay in `<environment>.env` (root, group `deploy`, mode `640`); tags live in `<environment>.images.env`, written by the deploy user (OPS-004, OPS-010) |
| SSH source addresses | Section 11 says SSH only from the owner's addresses; section 9.4 deploys over SSH from GitHub's runners, whose addresses change | SSH is open to all addresses, by key only, with `fail2ban` (OPS-007) |
| Firewall for published ports | Section 1 says "origin firewall"; Docker publishes ports past `ufw` | Rules in the `DOCKER-USER` chain with `ipset` (OPS-008) |
| Server and table metrics | Section 9.7 lists "node metrics", a "MySQL metric" and "SQL metric" but section 9.2 lists no service that collects them | An OpenTelemetry Collector in its own Compose file, `infrastructure/compose.monitoring.yaml` (OPS-020) |
| Extra database users | Section 9.5 lists three MySQL passwords | Two more, least-privilege users for backup and monitoring: `MYSQL_BACKUP_PASSWORD`, `MYSQL_MONITORING_PASSWORD` (OPS-003) |
| Backup encryption without a terminal | Section 9.6 says `age` with `BACKUP_ENCRYPTION_PASSPHRASE`; `age` asks for a passphrase interactively | Verified in OPS-017 step 3, with `gpg` in batch mode as the stated fallback |
| Recording the monthly restore test | Section 9.6 says the result is recorded in `docs/tasks/done/`; a scheduled workflow must not commit to `main` (REPO-2) | First drill in the completion note of OPS-018; later drills in the workflow's job summary |

## Conventions for every OPS task

1. **Shell scripts** start with `#!/usr/bin/env bash` and `set -euo pipefail`, take their inputs as arguments or named environment variables, print what they do, never print a secret value, and pass `shellcheck` with no warning. Every script accepts `--help` and prints its usage. A script that changes the server supports `DRY_RUN=1`, which prints each changing command instead of running it.
2. **Script tests** are plain bash files `infrastructure/scripts/tests/test-<script-name>.sh` that run the script with `DRY_RUN=1` or against fake commands placed first on `PATH`, compare output with expected text, and exit non-zero on a difference. `infrastructure/scripts/tests/run-all.sh` (created by OPS-006) runs every `test-*.sh`. The workflow `infrastructure.yaml` (OPS-011) runs it.
3. **Images** are pinned: third-party images by version tag and digest (`image: name:tag@sha256:…`); never `latest` (architecture section 11, supply chain).
4. **Secrets** never appear in the repository, in workflow logs or in a completion note. Templates hold names and placeholder text only. An agent never asks the owner to paste a secret into a chat (rules at the top of `docs/tasks/OWN-owner-actions.md`).
5. **Who does what on the server.** An agent has no shell on the server. Root-only steps are written as a numbered hand-over list for the owner inside the task's procedure file; everything else happens through a workflow run that the agent starts with `gh workflow run` and reads with `gh run view --log`. Evidence in a completion note is a workflow run link or command output without secrets.
6. **Names.** No abbreviated identifiers in file names, service names, variables or prose (TECH-14). Names imposed by a third party (`MYSQL_ROOT_PASSWORD`, `Sentry__Dsn`) are kept.
7. **Verify items** are confirmed on the primary source and written in the "Verified facts" line of the completion note.
8. **Stop rule.** When a step cannot be done as written, stop, change nothing outside the owned paths, and report under "Follow-up needed".

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| OPS-001 | Container images for Web, Api and Worker | 0 | `operations:container-images` |
| OPS-002 | Caddy image and Caddyfile | 0 | `operations:reverse-proxy` |
| OPS-003 | Production MySQL configuration and database initialisation | 0 | `operations:mysql-configuration` |
| OPS-004 | Production Compose file | 0 | `operations:production-compose` |
| OPS-005 | Staging Compose file | 0 | `operations:staging-compose` |
| OPS-006 | Secrets reference and environment file check | 0 | `operations:secrets` |
| OPS-007 | Server bootstrap and hardening script | 0 | `operations:server-bootstrap` |
| OPS-008 | Origin lock: firewall for Cloudflare address ranges | 0 | `operations:origin-lock` |
| OPS-009 | Log rotation and log retention | 0 | `operations:log-rotation` |
| OPS-010 | Deploy script: migration, health gate, rollback | 0 | `operations:deploy-script`, `operations:rollback`, `operations:migration-at-deploy` |
| OPS-011 | Infrastructure workflow | 0 | `operations:infrastructure-deploy` |
| OPS-012 | Deploy workflow for the Web host | 0 | `operations:deploy-workflow-web` |
| OPS-013 | Deploy workflows for the Api and Worker hosts | 0 | `operations:deploy-workflow-api`, `operations:deploy-workflow-worker` |
| OPS-014 | Cloudflare configuration procedure | 0 | `operations:cloudflare-configuration` |
| OPS-015 | First staging deployment | 0 | `milestone:staging-live`, `operations:staging-deploy` |
| OPS-016 | Staging protection check and staging database refresh | 0 | `operations:staging-protection`, `operations:staging-database-refresh` |
| OPS-017 | Database backup to R2 | 0 | `operations:backups` |
| OPS-018 | Restore script and restore drill | 0 | `operations:restore-drill` |
| OPS-019 | Uptime Kuma monitors and owner alerts | 0 | `operations:uptime-monitoring` |
| OPS-020 | Server, MySQL and data-freshness metrics to Grafana Cloud | 0 | `operations:metrics-collection` |
| OPS-021 | Alert rules in Grafana Cloud and Sentry | 1 | `operations:alerting` |
| OPS-022 | Production go-live | 0 | `milestone:production-live`, `operations:production-deploy` |
| OPS-023 | Load test against staging | 1 | `operations:load-test` |
| OPS-024 | Operations runbook | 1 | `operations:runbook` |

## Tasks

### OPS-001 Container images for Web, Api and Worker

- Phase: 0
- Size: M
- Model: standard
- Provides: operations:container-images
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `infrastructure/docker/web.Dockerfile`, `infrastructure/docker/api.Dockerfile`, `infrastructure/docker/worker.Dockerfile`, `infrastructure/docker/README.md`, `.dockerignore`
- Read first: `docs/06-architecture.md` sections 1, 3.8 (health), 4.2 (row `ContentMetadataImportJob`), 9.2, 9.4 and 11 (supply chain row); `docs/01-decisions.md` HOST-1, HOST-5, TECH-5 and REPO-1; this file, "Fixed names" and "Conventions"

**Goal.** One Dockerfile per host builds a small, non-root image that listens on port 8080 (Web, Api) or has no port (Worker), carries the `content/` folder where the specification expects it, and reports its own health.

**Steps.**
1. `.dockerignore` at the repository root: `.git`, `**/bin`, `**/obj`, `**/TestResults`, `site/.tools`, `arbitrage`, `docs`, `extension`, `infrastructure` (the Dockerfiles are passed with `--file`, so the folder itself is not needed in the context), `*.env`, `site/tests`.
2. `infrastructure/docker/web.Dockerfile`, build context = repository root, two stages:
   - `build`: `FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:<digest>` (the SDK patch of `site/global.json`). Copy `site/global.json`, `site/nuget.config`, `site/Directory.Build.props`, `site/Directory.Build.targets`, `site/Directory.Packages.props`, `site/build/` and, keeping their folders, the project file and `packages.lock.json` of Domain, Data and Web; run `dotnet restore site/src/VirtualEconomyIndex.Web --locked-mode`; then copy `site/src/` and run `dotnet publish site/src/VirtualEconomyIndex.Web --configuration Release --no-restore --output /app/publish /p:UseAppHost=false`. The publish runs the Tailwind target of FND-018, which downloads the pinned binary; no Node.js is installed.
   - `runtime`: `FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:<digest>`; install `curl` only (`apt-get install --yes --no-install-recommends curl`, then remove the package lists); `WORKDIR /app`; copy the publish output; `COPY content/ /app/content/`; `ARG SOURCE_COMMIT=unknown` and `ENV SOURCE_COMMIT=$SOURCE_COMMIT SENTRY_RELEASE=$SOURCE_COMMIT ASPNETCORE_HTTP_PORTS=8080 DOTNET_gcServer=0`; `USER $APP_UID`; `EXPOSE 8080`; `HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=4 CMD curl --fail --silent http://localhost:8080/health/ready || exit 1`; `ENTRYPOINT ["dotnet", "VirtualEconomyIndex.Web.dll"]` (so `docker run <image> --migrate` passes the argument to the host).
3. `api.Dockerfile`: the same for `VirtualEconomyIndex.Api` (restore set: Domain, Data, Api); no `content/` copy.
4. `worker.Dockerfile`: the same for `VirtualEconomyIndex.Worker` (restore set: Domain, Data, Ingestion, Notifications, Worker); runtime base `mcr.microsoft.com/dotnet/aspnet:10.0@sha256:<digest>` (the Data project needs the ASP.NET Core shared framework); `COPY content/ /app/content/`; no `EXPOSE`; no `curl`; `HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 CMD test $(( $(date +%s) - $(stat -c %Y /tmp/worker-heartbeat) )) -lt 120` (the heartbeat file of FND-017).
5. `infrastructure/docker/README.md` (at most 30 lines): the three build commands (`docker build --file infrastructure/docker/web.Dockerfile --build-arg SOURCE_COMMIT=$(git rev-parse HEAD) --tag virtualeconomyindex-web:local .`), how to update a base image digest, and the rule that an image contains no secret and no environment file.
6. Build all three locally. Run Web and Api against the development database of FND-008 (`--network host`, `ConnectionStrings__VirtualEconomyIndex` from `site/src/VirtualEconomyIndex.Web/appsettings.Development.json`, `ASPNETCORE_ENVIRONMENT=Production`) and the Worker the same way; record `docker images` sizes, `docker inspect --format '{{.State.Health.Status}}'` after 90 seconds for each, the output of `docker run --rm virtualeconomyindex-web:local --migrate; echo $?`, and `curl -s localhost:8080/health/version`.
7. Verify that the images build for `linux/amd64`. Record whether `docker buildx build --platform linux/arm64` also succeeds (the owner may choose an Arm server, OWN-004); do not fix an Arm failure here, report it.

**Acceptance.**
- [ ] The three images build from a clean clone with no network access other than nuget.org, the Microsoft container registry, the Debian package mirror and the Tailwind release download.
- [ ] `docker run --rm --entrypoint id virtualeconomyindex-web:local` prints a user that is not root.
- [ ] All three containers reach the health status `healthy` (values of step 6 in the completion note); `/health/version` shows the commit passed as build argument.
- [ ] `docker history` of each image shows no layer containing `.env` files, `arbitrage/` or `docs/`.

**Out of scope.** Pushing images (OPS-012, OPS-013). Compose files (OPS-004, OPS-005). The Caddy and backup images (OPS-002, OPS-017).

### OPS-002 Caddy image and Caddyfile

- Phase: 0
- Size: M
- Model: standard
- Provides: operations:reverse-proxy
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `infrastructure/docker/caddy.Dockerfile`, `infrastructure/caddy/Caddyfile`, `infrastructure/caddy/sites/.gitkeep`, `infrastructure/caddy/sites/README.md`, `infrastructure/caddy/README.md`
- Read first: `docs/06-architecture.md` sections 1, 3.8 (client address) and 9.3; `docs/01-decisions.md` HOST-2, HOST-3, HOST-4 and REPO-1; this file, "Fixed names" and "Conventions"

**Goal.** Caddy terminates TLS for every hostname of HOST-4 with certificates issued through the Cloudflare DNS challenge, proxies to the right container, protects staging, and leaves a marked, empty place for the arbitrage site.

**Steps.**
1. `infrastructure/docker/caddy.Dockerfile`: stage one `FROM caddy:<version>-builder@sha256:<digest>` running `xcaddy build --with github.com/caddy-dns/cloudflare@<pinned version>`; stage two `FROM caddy:<version>@sha256:<digest>` copying `/usr/bin/caddy`. Verify the module path and its newest tagged version on the module's repository.
2. `infrastructure/caddy/Caddyfile`: the content of architecture section 9.3, with these additions, each needed by another section:
   - Global block: `email {$ACME_EMAIL}`; `servers { trusted_proxies static {$CLOUDFLARE_ADDRESS_RANGES}` and `client_ip_headers CF-Connecting-IP }`; `admin localhost:2019`.
   - Snippet `(common)`: the `tls`, `encode zstd gzip` and JSON `log` lines of section 9.3, plus `header -Server`.
   - `virtualeconomyindex.com`: `reverse_proxy web:8080`.
   - `www.virtualeconomyindex.com`: `redir https://virtualeconomyindex.com{uri} 301` (HOST-4).
   - `api.virtualeconomyindex.com`: `reverse_proxy api:8080`.
   - `staging.virtualeconomyindex.com`: `basic_auth { {$STAGING_USER} {$STAGING_PASSWORD_HASH} }`; `header X-Robots-Tag "noindex, nofollow"`; `handle_path /_api/* { reverse_proxy staging-api:8080 }`; `handle { reverse_proxy staging-web:8080 }`. Basic authentication covers every path, including `/health/`.
   - Last line, with this exact comment block above it:
     ```
     # RESERVED FOR THE CS ARBITRAGE PLAN (decision REPO-1).
     # That plan adds infrastructure/caddy/sites/arbitrage.caddy with the site block for
     # arbitrage.virtualeconomyindex.com. No task of the site plan creates or edits that file.
     import sites/*.caddy
     ```
3. `infrastructure/caddy/sites/.gitkeep` (empty) and `infrastructure/caddy/sites/README.md` with the same three sentences and the facts the other plan needs: its block may `import common`; its container must join the Docker network `virtualeconomyindex`; its service placeholder is in `infrastructure/compose.production.yaml`.
4. Verify that an `import` with a glob that matches no file is accepted by the pinned Caddy version (run step 5). If it is an error, keep the line and add an empty file `sites/empty.caddy` containing one comment line; record which was needed.
5. Validate: build the image and run `docker run --rm -e ACME_EMAIL=test@example.com -e CLOUDFLARE_DNS_API_TOKEN=test -e CLOUDFLARE_ADDRESS_RANGES="173.245.48.0/20 2400:cb00::/32" -e STAGING_USER=staging -e STAGING_PASSWORD_HASH='<hash of the word test from caddy hash-password>' -v "$PWD/infrastructure/caddy:/etc/caddy:ro" <image> caddy validate --config /etc/caddy/Caddyfile`. Also run `caddy fmt --diff` and apply its formatting.
6. `infrastructure/caddy/README.md` (at most 40 lines): the environment variables the Caddyfile reads and which file supplies each; the command that produces `STAGING_PASSWORD_HASH` (`docker run --rm caddy:<version> caddy hash-password --plaintext '<password>'`, run by the owner; because the hash contains `$` characters, it is written in the environment file inside single quotes); the fallback of HOST-3 when DNS is not at Cloudflare (remove the `tls` line from `(common)` so Caddy uses the HTTP challenge; the origin lock of OPS-008 must then admit all addresses) and the fallback of section 9.3 (a Cloudflare origin certificate mounted as files, `tls /certificates/origin.pem /certificates/origin.key`).

**Acceptance.**
- [ ] `caddy validate` of step 5 prints "Valid configuration".
- [ ] `grep -c "arbitrage" infrastructure/caddy/Caddyfile` is at least 2 and no site block for `arbitrage.virtualeconomyindex.com` exists.
- [ ] `infrastructure/caddy/sites/` holds only `.gitkeep`, `README.md` and, if step 4 required it, `empty.caddy`.
- [ ] The `www` block answers with status 301 (shown by `caddy adapt` output containing `"status_code": 301`).

**Out of scope.** The arbitrage site block (the CS Arbitrage plan). Cloudflare settings (OPS-014). The firewall (OPS-008). Application security headers (FND-013).

### OPS-003 Production MySQL configuration and database initialisation

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:mysql-configuration
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `infrastructure/mysql/conf.d/virtualeconomyindex.cnf`, `infrastructure/mysql/initialise/`, `infrastructure/mysql/README.md`, `infrastructure/scripts/tests/test-mysql-initialise.sh`
- Read first: `docs/06-architecture.md` sections 2.4 (bulk copy needs `local_infile`), 9.2 (MySQL settings), 9.5 and 10 (memory split); `docs/01-decisions.md` TECH-3 and HOST-1; this file, "Fixed names" and "Conventions"

**Goal.** The production MySQL 8.4 container starts with the settings of architecture section 9.2 and, on its first start, creates the production and staging databases and their users with least privilege.

**Steps.**
1. `infrastructure/mysql/conf.d/virtualeconomyindex.cnf`, section `[mysqld]`, exactly the settings of section 9.2: `innodb_buffer_pool_size=3G`, `innodb_redo_log_capacity=1G`, `innodb_flush_log_at_trx_commit=2`, `innodb_flush_method=O_DIRECT`, `local_infile=ON`, `max_connections=150`, `default-time-zone='+00:00'`, `character-set-server=utf8mb4`, `collation-server=utf8mb4_0900_ai_ci`, `skip-log-bin`, `ngram_token_size=2`. Add a comment above the buffer pool line with the rule of section 10 (40 percent of memory while the server is shared; 8G on a 16 GB server).
2. `infrastructure/mysql/initialise/01-create-databases.sh` (run by the image's entrypoint on first start only; it reads the passwords from the container environment and pipes SQL to the `mysql` client as root, so no password is written to a file):
   - databases `virtualeconomyindex` and `virtualeconomyindex_staging`, both `CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci`;
   - user `virtualeconomyindex` with password `$MYSQL_APPLICATION_PASSWORD`: all privileges on `virtualeconomyindex.*` and on the pattern `virtualeconomyindex\_restore\_%`.* (for the restore drill);
   - user `virtualeconomyindex_staging` with password `$MYSQL_STAGING_PASSWORD`: all privileges on `virtualeconomyindex_staging.*` only;
   - user `virtualeconomyindex_backup` with password `$MYSQL_BACKUP_PASSWORD`: `SELECT, SHOW VIEW, TRIGGER, EVENT, LOCK TABLES` on `virtualeconomyindex.*` and global `PROCESS` (the `INSERT` privilege on `virtualeconomyindex.job_runs` is granted later by OPS-017, because the table does not exist yet);
   - user `virtualeconomyindex_monitoring` with password `$MYSQL_MONITORING_PASSWORD`: global `PROCESS, REPLICATION CLIENT` and `SELECT` on `virtualeconomyindex.*`.
   Every user is created for host `%` (MySQL is reachable only on the Docker network). The script fails when one of the four password variables is empty.
3. `infrastructure/mysql/README.md` (at most 30 lines): the four users and what each may do; that the initialise script runs only on an empty data volume and how to apply a later change by hand; the two new secret names `MYSQL_BACKUP_PASSWORD` and `MYSQL_MONITORING_PASSWORD` (they extend the list of architecture section 9.5; OPS-006 adds them to the secrets reference).
4. `infrastructure/scripts/tests/test-mysql-initialise.sh`: start `mysql:8.4.<patch>` (the pinned patch of `infrastructure/compose.development.yaml`) with a temporary volume, both folders mounted and four test passwords; wait for health; assert: `SELECT @@local_infile, @@time_zone, @@collation_server, @@max_connections, @@ngram_token_size` gives `1`, `+00:00`, `utf8mb4_0900_ai_ci`, `150`, `2`; both databases exist; the staging user cannot `SELECT` from `virtualeconomyindex`; the application user can create and drop `virtualeconomyindex_restore_test`; the monitoring user cannot create a table. Remove the container and volume at the end. For the test only, override the buffer pool with the command argument `--innodb-buffer-pool-size=256M`.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/test-mysql-initialise.sh` exits 0 and its output is in the completion note.
- [ ] No password appears in any file of this task.
- [ ] `shellcheck` reports nothing for the two scripts.

**Out of scope.** The Compose service (OPS-004). Schema and migrations (workstream DAT; the hosts run `--migrate`). Backup and restore (OPS-017, OPS-018).

### OPS-004 Production Compose file

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:production-compose
- Depends on: OPS-001, OPS-002, OPS-003
- Locks: infrastructure
- Owned paths: `infrastructure/compose.production.yaml`, `infrastructure/production.env.example`, `infrastructure/production.images.env.example`, `infrastructure/scripts/compose.sh`, `infrastructure/scripts/tests/test-compose.sh`
- Read first: `docs/06-architecture.md` sections 1, 7 (data protection keys), 9.2, 9.5, 9.7 (last paragraph) and 10; `docs/01-decisions.md` HOST-1, HOST-4, REPO-1 and TECH-13; this file, "Fixed names" and "Conventions"

**Goal.** One Compose file describes the production stack of architecture section 9.2 with memory limits, health checks, log limits and volumes, and one wrapper script is the only way any other script or workflow calls `docker compose`.

**Steps.**
1. `infrastructure/compose.production.yaml`, `name: virtualeconomyindex`. Network `virtualeconomyindex` with the fixed `name: virtualeconomyindex`. A YAML anchor `x-logging` with driver `json-file`, `max-size: "50m"`, `max-file: "5"` (section 9.7), used by every service. Every service has `restart: unless-stopped`.
2. Services:
   - `caddy`: `build` with context `.` and `dockerfile: docker/caddy.Dockerfile`; ports `80:80`, `443:443` and `443:443/udp`; volumes `./caddy/Caddyfile:/etc/caddy/Caddyfile:ro`, `./caddy/sites:/etc/caddy/sites:ro`, `caddy-data:/data`, `caddy-configuration:/config`; environment `ACME_EMAIL`, `CLOUDFLARE_DNS_API_TOKEN`, `STAGING_USER`, `STAGING_PASSWORD_HASH`, `CLOUDFLARE_ADDRESS_RANGES`; memory limit 256 MB.
   - `web`: image `${IMAGE_REPOSITORY_PREFIX}/virtualeconomyindex-web:${WEB_IMAGE_TAG}`; `env_file` the production secret file (path from the variable `SECRET_ENVIRONMENT_FILE` that `compose.sh` sets); environment `ASPNETCORE_ENVIRONMENT=Production`, `DataProtection__KeysDirectory=/data-protection-keys`; volume `data-protection-keys:/data-protection-keys`; `depends_on` `mysql` healthy; memory limit 512 MB.
   - `api`: image `…-api:${API_IMAGE_TAG}`; same environment file; `ASPNETCORE_ENVIRONMENT=Production`; memory limit 256 MB.
   - `worker`: image `…-worker:${WORKER_IMAGE_TAG}`; same environment file; `DOTNET_ENVIRONMENT=Production`; volume `catalogue-data:/data/catalogue` (architecture section 5.4); memory limit 768 MB.
   - `mysql`: the pinned `mysql:8.4.<patch>` image with digest; environment `MYSQL_ROOT_PASSWORD`, `MYSQL_APPLICATION_PASSWORD`, `MYSQL_STAGING_PASSWORD`, `MYSQL_BACKUP_PASSWORD`, `MYSQL_MONITORING_PASSWORD`; volumes `mysql-data:/var/lib/mysql`, `./mysql/conf.d:/etc/mysql/conf.d:ro`, `./mysql/initialise:/docker-entrypoint-initdb.d:ro`; **no `ports`** (MySQL listens only on the internal network); health check `mysqladmin ping`; memory limit 4500 MB; `stop_grace_period: 2m`.
   - `backup` and `uptime-kuma`: write each as a commented block headed `# Added by OPS-017` and `# Added by OPS-019`; those tasks replace the comment with the service.
   - The arbitrage placeholder, exactly:
     ```yaml
     # RESERVED FOR THE CS ARBITRAGE PLAN (decision REPO-1).
     # That plan adds the service "arbitrage" here: memory limit 1 GB (architecture section 9.2),
     # network "virtualeconomyindex", no published port, its own database and database user.
     # No task of the site plan creates or edits that service.
     ```
3. `web`, `api` and `worker` each get `stop_grace_period: 30s` and no `ports` (only Caddy publishes ports).
4. `infrastructure/production.env.example`: every server secret name of architecture section 9.5 that production needs, one per line as `NAME=<description of the value>`, grouped under comment headings (database, Cloudflare, backups, Caddy, monitoring, connectors, sign-in, notifications, billing, search engines), plus `MYSQL_BACKUP_PASSWORD` and `MYSQL_MONITORING_PASSWORD`. `ConnectionStrings__VirtualEconomyIndex` is written as the full template `Server=mysql;Port=3306;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=<MYSQL_APPLICATION_PASSWORD>;AllowLoadLocalInfile=true`. Names that later workstreams define (`Notifications__Channels__…`, `Billing__…`) appear as comment lines only.
5. `infrastructure/production.images.env.example`: `IMAGE_REPOSITORY_PREFIX=ghcr.io/<owner>`, `WEB_IMAGE_TAG=`, `API_IMAGE_TAG=`, `WORKER_IMAGE_TAG=`.
6. `infrastructure/scripts/compose.sh <environment> <docker compose arguments…>`, where environment is `production`, `staging` or `monitoring`: it runs `docker compose --project-directory /opt/virtualeconomyindex/infrastructure --file compose.<environment>.yaml --env-file <secret file> --env-file <images file> --env-file /opt/virtualeconomyindex/cloudflare-address-ranges.env <arguments>` with `SECRET_ENVIRONMENT_FILE` exported. `monitoring` uses the production secret file and no images file. The base directory can be overridden with `VIRTUALECONOMYINDEX_HOME` (used by tests and by local validation). An unknown environment or a missing file is an error that names the file.
7. `infrastructure/scripts/tests/test-compose.sh`: with `VIRTUALECONOMYINDEX_HOME` pointing at a temporary folder that holds copies of the example files with dummy values, `compose.sh production config --quiet` exits 0; the rendered configuration has no `ports` on `mysql`, `web`, `api` or `worker`; every service has the logging options; the memory limits equal step 2; an unknown environment exits non-zero.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/test-compose.sh` exits 0.
- [ ] `grep -c "RESERVED FOR THE CS ARBITRAGE PLAN" infrastructure/compose.production.yaml` prints 1 and no service named `arbitrage` exists.
- [ ] Every name in architecture section 9.5 "Server environment files" appears in `production.env.example` (as a line or a comment line).
- [ ] No value in the example files is a real secret; `shellcheck infrastructure/scripts/compose.sh` reports nothing.

**Out of scope.** Staging services (OPS-005). The `backup` and `uptime-kuma` services (OPS-017, OPS-019). The metrics collector (OPS-020). The arbitrage service (the CS Arbitrage plan).

### OPS-005 Staging Compose file

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:staging-compose
- Depends on: OPS-004
- Locks: infrastructure
- Owned paths: `infrastructure/compose.staging.yaml`, `infrastructure/staging.env.example`, `infrastructure/staging.images.env.example`, `infrastructure/scripts/tests/test-compose-staging.sh`
- Read first: `docs/06-architecture.md` sections 9.2 and 9.3; `docs/01-decisions.md` HOST-4, HOST-5 and DATA-4; `docs/tasks/SEO-search-plumbing.md` task SEO-001 step 6 (`Seo:ForceNoIndex`, `Seo:PublicOrigin`); this file, "Fixed names" and "Conventions"

**Goal.** Staging runs beside production on the same server and the same MySQL container, with its own database, small memory limits, every connector off and every page marked `noindex`.

**Steps.**
1. `infrastructure/compose.staging.yaml`, `name: virtualeconomyindex-staging`; network `virtualeconomyindex` declared `external: true`; the same `x-logging` anchor as production.
2. Services `staging-web`, `staging-api`, `staging-worker`: images `${IMAGE_REPOSITORY_PREFIX}/virtualeconomyindex-web:${WEB_IMAGE_TAG}` and so on (tags from `staging.images.env`); `env_file` the staging secret file; memory limit 256 MB each (section 9.2); `restart: unless-stopped`; no `ports`; environment for all three: `ASPNETCORE_ENVIRONMENT=Staging`, `DOTNET_ENVIRONMENT=Staging`; for `staging-web` also `Seo__ForceNoIndex=true`, `Seo__PublicOrigin=https://staging.virtualeconomyindex.com`, `StyleGuide__Enabled=true`, `DataProtection__KeysDirectory=/data-protection-keys` with the volume `staging-data-protection-keys`; for `staging-worker` the volume `staging-catalogue-data:/data/catalogue`.
3. Connectors: no `Connectors__<Name>__Enabled` variable is set anywhere for staging. Every connector fragment ships with `Enabled: false` (architecture section 5.3), so staging never polls a marketplace and source limits are not consumed twice (section 9.2). Write this as a comment at the top of the file, together with: "Never copy Connectors__*__Enabled=true lines from production.env into staging.env."
4. `infrastructure/staging.env.example`: `ConnectionStrings__VirtualEconomyIndex=Server=mysql;Port=3306;Database=virtualeconomyindex_staging;User ID=virtualeconomyindex_staging;Password=<MYSQL_STAGING_PASSWORD>;AllowLoadLocalInfile=true`, `Sentry__Dsn`, `OpenTelemetry__Endpoint`, `OpenTelemetry__Headers`, and as comments the optional names staging may need later. `infrastructure/staging.images.env.example` with the four keys of the production one.
5. `infrastructure/scripts/tests/test-compose-staging.sh`: as in OPS-004 step 7 for `compose.sh staging config --quiet`; assert the three service names, the 256 MB limits, `Seo__ForceNoIndex=true` on `staging-web`, the database name `virtualeconomyindex_staging` in the rendered connection string of the dummy file, and that the text `Connectors__` does not occur in the rendered configuration.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/test-compose-staging.sh` exits 0.
- [ ] The staging file defines no `mysql` and no `caddy` service.
- [ ] The service names equal the upstream names in `infrastructure/caddy/Caddyfile` (`staging-web`, `staging-api`).

**Out of scope.** Basic authentication and the `X-Robots-Tag` header (they are in the Caddyfile, OPS-002; checked on the live site by OPS-016). Copying data into the staging database (OPS-016).

### OPS-006 Secrets reference and environment file check

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:secrets
- Depends on: OPS-005
- Locks: infrastructure
- Owned paths: `infrastructure/secrets.md`, `infrastructure/production.env.example`, `infrastructure/staging.env.example`, `infrastructure/scripts/check-environment-file.sh`, `infrastructure/scripts/tests/test-check-environment-file.sh`, `infrastructure/scripts/tests/run-all.sh`
- Read first: `docs/06-architecture.md` sections 9.5 and 11 (leaked secrets row); `docs/01-decisions.md` TECH-13; `docs/tasks/OWN-owner-actions.md` (the rules at the top, and tasks OWN-003, OWN-004, OWN-006, OWN-007, OWN-008); this file, "Fixed names" and "Conventions"

**Goal.** One document says where every secret lives, who creates it and who reads it, and one script tells the owner which names are still missing from an environment file without ever showing a value.

**Steps.**
1. `infrastructure/secrets.md`: a table with one row per name of architecture section 9.5 plus `MYSQL_BACKUP_PASSWORD`, `MYSQL_MONITORING_PASSWORD` and the GitHub variable `DEPLOY_HOST_PUBLIC_KEY`. Columns: name; where it is stored (GitHub secret, GitHub variable, `production.env`, `staging.env`); created by (owner task identifier from `docs/tasks/OWN-owner-actions.md`, or "generated by the owner, random, 32 characters or more"); read by (service or script); needed for (`milestone:staging-live`, `milestone:production-live`, or the later capability); how to rotate it (one line). Below the table: the file permission rule (owner `root`, group `deploy`, mode `640`; the deploy user reads but cannot change secrets, and image tags therefore live in the separate `*.images.env` files), the rule that secrets never enter chat, pull requests or logs, and the rotation order for the database passwords (change in MySQL, change in the environment file, `compose.sh <environment> up -d`).
2. `infrastructure/scripts/check-environment-file.sh <environment> [--required-for <milestone-name>]`: reads the names from `infrastructure/<environment>.env.example` (lines that are not comments) and from the real file under `/opt/virtualeconomyindex/` (base overridable with `VIRTUALECONOMYINDEX_HOME`); prints `present`, `MISSING` or `EMPTY` per name and never a value; checks owner, group and mode of the real file; checks that `ConnectionStrings__VirtualEconomyIndex` contains `AllowLoadLocalInfile=true` and, for staging, the database `virtualeconomyindex_staging`; exits 1 when a name marked required is missing. Required names are marked in the example files with a trailing comment `# required: staging-live` or `# required: production-live`; this task adds those markers to `infrastructure/production.env.example` and `infrastructure/staging.env.example` (database, Caddy and Cloudflare names for `staging-live`; additionally the R2, backup, Sentry and OpenTelemetry names for `production-live`) and changes nothing else in them.
3. `infrastructure/scripts/tests/test-check-environment-file.sh`: temporary home with a complete file (exit 0), a file missing a required name (exit 1, the name printed, no value printed), a file with mode 644 (reported), a staging file pointing at the production database (reported).
4. `infrastructure/scripts/tests/run-all.sh`: runs every `test-*.sh` in the folder, prints a pass or fail line per file, exits non-zero when one failed. Tests that need Docker are skipped with a printed reason when the `docker` command is absent.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/run-all.sh` exits 0.
- [ ] Every name of architecture section 9.5 has a row in `infrastructure/secrets.md` with an owner task or a generation rule.
- [ ] Running the check script against a fixture prints no character of any value (the test greps for a marker value and expects no match).

**Out of scope.** Creating or storing any secret (the owner). The GitHub secrets themselves (OWN-004).

### OPS-007 Server bootstrap and hardening script

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:server-bootstrap
- Depends on: OPS-006
- Locks: none
- Owned paths: `infrastructure/scripts/bootstrap-server.sh`, `infrastructure/scripts/tests/test-bootstrap-server.sh`, `infrastructure/procedures/01-bootstrap-server.md`
- Read first: `docs/06-architecture.md` sections 1, 9.4, 9.5 and 11 (threat table); `docs/01-decisions.md` HOST-1 and HOST-5; `docs/tasks/OWN-owner-actions.md` task OWN-004; this file, "Fixed names" and "Conventions"

**Goal.** The owner runs one script as root on the fresh Ubuntu 24.04 server of OWN-004 and gets a hardened host with Docker, the directory layout and the `deploy` user ready for the workflows. Running it again changes nothing.

**Steps.**
1. `infrastructure/scripts/bootstrap-server.sh` (must be run as root; refuses any distribution other than Ubuntu 24.04; idempotent; supports `DRY_RUN=1`). In order:
   1. `apt-get update`, full upgrade, install `ca-certificates curl ufw fail2ban unattended-upgrades ipset chrony jq`.
   2. Install Docker Engine and the Compose plugin from Docker's official apt repository (key under `/etc/apt/keyrings/`). Verify the current repository instructions on docs.docker.com.
   3. Write `/etc/docker/daemon.json`: `{"log-driver":"json-file","log-opts":{"max-size":"50m","max-file":"5"},"live-restore":true,"userland-proxy":false}` and restart Docker only when the file changed.
   4. Add the user `deploy` (created in OWN-004) to the group `docker`. Create `/opt/virtualeconomyindex/` (owner `deploy`) with the subfolder `infrastructure/`. Create `production.images.env` and `staging.images.env` (owner `deploy`, mode `644`) when absent. For each existing secret file `production.env` and `staging.env` set owner `root`, group `deploy`, mode `640`; create an empty `staging.env` with those permissions when absent.
   5. SSH: write `/etc/ssh/sshd_config.d/60-virtualeconomyindex.conf` with `PasswordAuthentication no`, `KbdInteractiveAuthentication no`, `PermitRootLogin prohibit-password`, `AllowUsers root deploy`, `MaxAuthTries 3`; validate with `sshd -t` before reloading. SSH stays open to every address, by key only: architecture section 11 says "from the owner's addresses", but the deploy workflows connect from GitHub's changing addresses (section 9.4); `fail2ban` with the `sshd` jail (5 failures, ban 1 hour) limits guessing.
   6. `ufw`: default deny incoming, allow outgoing, allow `22/tcp`. Ports 80 and 443 are **not** opened here; containers publish them through Docker, which bypasses `ufw`, and OPS-008 restricts them to Cloudflare.
   7. Unattended upgrades for security updates with automatic reboot at 04:15 Coordinated Universal Time only when required. Set the time zone to `Etc/UTC`. Enable `chrony`.
   8. A 2 GB swap file with `vm.swappiness=10` when the machine has no swap.
   9. Kernel settings in `/etc/sysctl.d/60-virtualeconomyindex.conf`: `net.ipv4.conf.all.rp_filter=1`, `net.ipv4.tcp_syncookies=1`, `fs.inotify.max_user_instances=1024`.
   10. Print a summary: Docker and Compose versions, `ufw status`, and the line the owner stores as the GitHub variable `DEPLOY_HOST_PUBLIC_KEY`: `<server address> <content of /etc/ssh/ssh_host_ed25519_key.pub>`.
2. `infrastructure/procedures/01-bootstrap-server.md`: the hand-over list for the owner: copy the script to the server (`scp`), run it as root, store the printed host key line as the repository variable `DEPLOY_HOST_PUBLIC_KEY` (Settings, Secrets and variables, Actions, Variables), confirm `ssh deploy@<server> docker ps` works, and keep a second root session open while testing SSH after the change.
3. `infrastructure/scripts/tests/test-bootstrap-server.sh`: run the script with `DRY_RUN=1` inside `docker run ubuntu:24.04` and assert that the printed plan contains each numbered step in order and that nothing was changed (`/etc/docker/daemon.json` absent); run it in `ubuntu:22.04` and assert the refusal message.

**Acceptance.**
- [ ] `shellcheck infrastructure/scripts/bootstrap-server.sh` reports nothing and the test of step 3 exits 0.
- [ ] The script contains no secret, no address of a real server and no `curl … | sh`.
- [ ] The procedure names every value the owner must hand back (only the host key line, which is not secret).

**Out of scope.** Running the script on the real server (the owner, during OPS-015). The Cloudflare firewall rules for ports 80 and 443 (OPS-008). Environment file content (the owner, guided by OPS-006).

### OPS-008 Origin lock: firewall for Cloudflare address ranges

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:origin-lock
- Depends on: OPS-007
- Locks: none
- Owned paths: `infrastructure/scripts/update-origin-lock.sh`, `infrastructure/scripts/tests/test-update-origin-lock.sh`, `infrastructure/systemd/virtualeconomyindex-origin-lock.service`, `infrastructure/systemd/virtualeconomyindex-origin-lock.timer`, `infrastructure/procedures/02-origin-lock.md`
- Read first: `docs/06-architecture.md` sections 1 (origin firewall), 3.8 (client address), 9.3 and 11 (row "Direct attack on the origin"); `docs/01-decisions.md` HOST-2 and HOST-3; this file, "Fixed names" and "Conventions"

**Goal.** Ports 80 and 443 of the server answer only to Cloudflare's published address ranges (HOST-2), the same ranges are what Caddy trusts for the client address header, and the list refreshes itself weekly.

**Steps.**
1. `infrastructure/scripts/update-origin-lock.sh` (root; idempotent; `DRY_RUN=1` supported):
   1. Download `https://www.cloudflare.com/ips-v4` and `https://www.cloudflare.com/ips-v6`. Validate: every line is a network in CIDR form; at least 10 IPv4 and 5 IPv6 ranges; otherwise keep the current rules and exit 1 (a broken download must never open or close the origin).
   2. Fill two `ipset` sets with an atomic swap: `cloudflare-ipv4` (`hash:net`) and `cloudflare-ipv6` (`hash:net family inet6`).
   3. Because Docker publishes container ports through its own chains and `ufw` rules do not apply to them, install the rules in the chain `DOCKER-USER` (`iptables` and `ip6tables`), once: accept established connections; for new TCP and UDP connections whose original destination port is 80 or 443 (`-m conntrack --ctorigdstport`), arriving on the public interface (detected from the default route), `DROP` when the source is not in the matching set. Rules carry the comment `virtualeconomyindex-origin-lock` so the script finds and replaces only its own rules.
   4. Write `/opt/virtualeconomyindex/cloudflare-address-ranges.env` with one line `CLOUDFLARE_ADDRESS_RANGES=<all ranges separated by spaces>` (owner `deploy`, mode `644`). When the content changed and the `caddy` container is running, recreate it with `infrastructure/scripts/compose.sh production up -d caddy`.
   5. Option `--open`: remove the script's rules (for the fallback of HOST-3 without Cloudflare, and for emergencies). Option `--status`: print the rule count, the set sizes and the file's age.
2. `infrastructure/systemd/virtualeconomyindex-origin-lock.service` (one-shot, `After=docker.service network-online.target`, runs the script from `/opt/virtualeconomyindex/infrastructure/scripts/`) and `.timer` (`OnBootSec=30s`, `OnCalendar=Mon 03:45 UTC`, `Persistent=true`). Rules are not persisted another way: the unit rebuilds them at every boot.
3. `infrastructure/procedures/02-origin-lock.md`: hand-over list for the owner (copy the two unit files to `/etc/systemd/system/`, `systemctl daemon-reload`, `systemctl enable --now virtualeconomyindex-origin-lock.timer`, run the service once, run `--status`); the check from outside (`curl --max-time 5 --resolve virtualeconomyindex.com:443:<SERVER_IPV4> https://virtualeconomyindex.com/health/live` from a machine that is not Cloudflare must time out, while the same URL through Cloudflare answers); the emergency command `--open`.
4. `infrastructure/scripts/tests/test-update-origin-lock.sh`: fake `curl`, `ipset`, `iptables`, `ip6tables` and `docker` on `PATH` that record their arguments. Cases: a valid download creates both sets, the rules for ports 80 and 443 in both address families and the environment file with all ranges on one line; a second run adds no duplicate rule; an empty download and a download with an HTML error page change nothing and exit 1; `--open` removes only rules with the script's comment.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/test-update-origin-lock.sh` exits 0; `shellcheck` reports nothing.
- [ ] The script never flushes `DOCKER-USER` or any chain it does not own.
- [ ] `systemd-analyze verify` accepts both unit files (run in an Ubuntu 24.04 container; record the output).

**Out of scope.** Cloudflare dashboard settings (OPS-014). SSH and `ufw` (OPS-007). Authenticated origin pulls (not planned; the firewall is the origin lock).

### OPS-009 Log rotation and log retention

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:log-rotation
- Depends on: OPS-008
- Locks: none
- Owned paths: `infrastructure/scripts/check-log-rotation.sh`, `infrastructure/scripts/tests/test-check-log-rotation.sh`, `infrastructure/systemd/journald-virtualeconomyindex.conf`, `infrastructure/procedures/03-logs.md`
- Read first: `docs/06-architecture.md` sections 9.7 (last paragraph) and 11 (personal data table, row "Client address"); `docs/01-decisions.md` HOST-7; this file, "Fixed names" and "Conventions"

**Goal.** No log can fill the disk and no log that holds client addresses is kept longer than 30 days. The limits are checked by a script instead of trusted.

**Steps.**
1. Rules this task enforces: every container keeps at most 5 files of 50 MB (set in the Compose files by the `x-logging` anchor and as the Docker default by OPS-007); the host journal keeps at most 500 MB and 30 days; Caddy's access log goes to standard output only (so it falls under the container limit) and is the only log with full client addresses (30 days at most, section 11).
2. `infrastructure/systemd/journald-virtualeconomyindex.conf`: `[Journal]`, `SystemMaxUse=500M`, `MaxRetentionSec=30day`. The procedure tells the owner to copy it to `/etc/systemd/journald.conf.d/` and restart `systemd-journald`.
3. `infrastructure/scripts/check-log-rotation.sh` (runs as `deploy`): for every running container print name, log driver, `max-size` and `max-file` from `docker inspect` and the current size of its log files; exit 1 when a container of the three Compose projects has another driver or other limits than `json-file`, `50m`, `5`; print the modification time of the oldest Caddy log file and exit 1 when it is older than 30 days (then the procedure's manual step applies: `compose.sh production up -d --force-recreate caddy` drops the old files); print disk use of `/var/lib/docker/containers` and of the journal.
4. `infrastructure/procedures/03-logs.md`: where each log is (`compose.sh production logs --since 1h web`), the field names of the application logs (architecture section 9.7), the retention rules of step 1, how to follow one job (`… logs worker | jq 'select(.jobName=="HourlyRollupJob")'`), and the rule that logs are not copied off the server except into Grafana Cloud through OpenTelemetry (application logs carry no email addresses, tokens, keys or full client addresses).
5. `infrastructure/scripts/tests/test-check-log-rotation.sh`: a fake `docker` on `PATH` returning inspect JSON for three containers; cases: all correct (exit 0); one container with `max-file` 10 (exit 1, name printed); one with driver `journald` (exit 1).

**Acceptance.**
- [ ] The test exits 0; `shellcheck` reports nothing.
- [ ] `grep -c "x-logging" infrastructure/compose.production.yaml infrastructure/compose.staging.yaml` shows the anchor in both files (if a file lacks it, report under "Follow-up needed"; do not edit the Compose files here).
- [ ] The procedure states the three limits and the 30-day rule.

**Out of scope.** Shipping logs to R2 (not planned). Alerting on disk use (OPS-020, OPS-021). Application log format (FND-010).

### OPS-010 Deploy script: migration, health gate, rollback

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:deploy-script, operations:rollback, operations:migration-at-deploy
- Depends on: OPS-009
- Locks: none
- Owned paths: `infrastructure/scripts/deploy.sh`, `infrastructure/scripts/purge-cloudflare-cache.sh`, `infrastructure/scripts/tests/test-deploy.sh`, `infrastructure/procedures/04-deploy-and-rollback.md`
- Read first: `docs/06-architecture.md` sections 3.4 (last bullet), 9.2, 9.4 (deploy script, migrations at deploy, rollback) and 9.5; `docs/07-data-model.md` section 6; `docs/01-decisions.md` HOST-5; this file, "Fixed names" and "Conventions"

**Goal.** One script deploys one service of one environment to one image tag: it migrates the database, starts the new container, waits for health, and puts the previous tag back when the new one does not become healthy. The same script is the rollback.

**Steps.**
1. `infrastructure/scripts/deploy.sh <environment> <service> <image-tag>`; environment `production` or `staging`; service `web`, `api` or `worker`. The Compose service is the service name in production and `staging-<service>` in staging. The script runs as `deploy`, takes an exclusive `flock` on `/opt/virtualeconomyindex/deploy-<environment>.lock` (waiting at most 600 seconds), and does, in order (architecture section 9.4):
   1. Read the current value of `<SERVICE>_IMAGE_TAG` from `<environment>.images.env` as the previous tag (may be empty on the first deploy). Write the new tag to the file (atomic replace). The secret file `<environment>.env` is never written (it belongs to root; this is why tags live in their own file, unlike the single file named in section 9.4).
   2. `compose.sh <environment> pull <compose-service>`.
   3. `compose.sh <environment> run --rm --no-deps <compose-service> --migrate`. The host takes the MySQL lock `<database name>:migrations` for up to 120 seconds (FND-009), so two deploys never migrate at once. A non-zero exit restores the previous tag in the file and exits 1 without touching the running container.
   4. `compose.sh <environment> up -d --no-deps <compose-service>`.
   5. Poll `docker inspect --format '{{.State.Health.Status}}'` of the service's container every 3 seconds for at most 60 seconds (override: `DEPLOY_HEALTH_TIMEOUT_SECONDS`). The image health checks are `/health/ready` for Web and Api and the heartbeat file for the Worker (OPS-001). On `healthy` continue. On time-out: print the last 50 log lines of the container, write the previous tag back, `up -d --no-deps` again, wait for health once more, and exit 1 (exit 2 when the previous tag was empty or also fails).
   6. For `production` `web` only: run `purge-cloudflare-cache.sh`. A failed purge prints a warning and does not fail the deploy.
   7. Print one summary line: environment, service, previous tag, new tag, seconds taken, result.
2. Migrations are never reverted, by this script or by a rollback: they are expand-only within a release (section 9.4), so the previous image works on the newer schema. Write this as a comment at the top of the script.
3. `infrastructure/scripts/purge-cloudflare-cache.sh`: reads `Cloudflare__ZoneIdentifier` and `Cloudflare__ApiToken` from the production secret file without printing them and sends `POST https://api.cloudflare.com/client/v4/zones/<zone>/purge_cache` with the body `{"purge_everything":true}`; succeeds when the answer has `"success":true`.
4. `infrastructure/procedures/04-deploy-and-rollback.md`: normal delivery (merge to `main` deploys staging; a tag `v<major>.<minor>.<patch>` deploys production, HOST-5); manual deploy and rollback through the workflow's manual trigger (OPS-012) or, on the server, `infrastructure/scripts/deploy.sh production web <previous-tag>`; how to find the previous tag (the summary line of the last run, or the package list of the container registry); what "expand-only" means for someone writing a migration; what to do when step 3 fails (the old container is still serving; read the migration error; fix forward).
5. `infrastructure/scripts/tests/test-deploy.sh`: fake `docker` and `curl` on `PATH`, temporary `VIRTUALECONOMYINDEX_HOME`. Cases: healthy deploy (commands in the order pull, run `--migrate`, up; file holds the new tag; exit 0); staging maps to `staging-web`; migration failure (no `up`, file holds the previous tag, exit 1); never healthy (second `up` with the previous tag, exit 1); never healthy with an empty previous tag (exit 2); purge called only for production `web`; wrong arguments print usage and exit 64; the script output contains no value from the fixture secret file.

**Acceptance.**
- [ ] `bash infrastructure/scripts/tests/test-deploy.sh` exits 0 with all eight cases; `shellcheck` reports nothing for both scripts.
- [ ] The script holds no host name, no image owner and no secret; all come from the files under `/opt/virtualeconomyindex/`.
- [ ] The procedure contains the exact rollback command.

**Out of scope.** Building and pushing images and calling this script over SSH (OPS-012, OPS-013). Copying `infrastructure/` to the server (OPS-011). Purging single tags (`job:CacheInvalidationJob`, workstream ING).

### OPS-011 Infrastructure workflow

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:infrastructure-deploy
- Depends on: OPS-010
- Locks: infrastructure
- Owned paths: `.github/workflows/infrastructure.yaml`, `infrastructure/scripts/apply-infrastructure.sh`, `infrastructure/scripts/tests/test-apply-infrastructure.sh`
- Read first: `docs/06-architecture.md` sections 9.3, 9.4 (table row `infrastructure.yaml`) and 9.5; `docs/01-decisions.md` HOST-5 and REPO-1; this file, "Fixed names" and "Conventions"

**Goal.** A change under `infrastructure/` is validated on every pull request and, once merged, copied to the server and applied without a person logging in.

**Steps.**
1. `.github/workflows/infrastructure.yaml`: triggers `pull_request` and `push` to `main`, both with `paths: infrastructure/**` and the workflow file itself, plus `workflow_dispatch`. `permissions: contents: read`. Actions pinned to commit hashes.
2. Job `validate` (always): `shellcheck` on every `infrastructure/scripts/**/*.sh`; `bash infrastructure/scripts/tests/run-all.sh`; `docker compose config --quiet` for the production, staging and (when present) monitoring files using the example environment files copied to a temporary home; build `infrastructure/docker/caddy.Dockerfile` and run `caddy validate` with dummy values exactly as in OPS-002 step 5; fail when `infrastructure/caddy/sites/arbitrage.caddy` or a Compose service named `arbitrage` was added or changed by a branch whose name starts with `task/` (those belong to the CS Arbitrage plan, REPO-1).
3. Job `apply` (`push` to `main` and `workflow_dispatch` only; `needs: validate`; `environment: production`; `concurrency: deploy-infrastructure`): write the key from `DEPLOY_SSH_PRIVATE_KEY`, write `known_hosts` from the variable `DEPLOY_HOST_PUBLIC_KEY` (strict host key checking; fail with a clear message when the variable is empty), `rsync --archive --delete --exclude 'caddy/sites/arbitrage.caddy' --exclude '*.env' infrastructure/ <DEPLOY_USER>@<DEPLOY_HOST>:/opt/virtualeconomyindex/infrastructure/` (the two excludes keep the other plan's site file and any environment file on the server untouched), then run `infrastructure/scripts/apply-infrastructure.sh` over SSH.
4. `infrastructure/scripts/apply-infrastructure.sh` (runs as `deploy` on the server; `DRY_RUN=1` supported): `compose.sh production config --quiet`; `compose.sh production build caddy` (and `backup` when that service exists); validate the new Caddyfile inside a temporary container of the new image with the real environment; when valid: `compose.sh production up -d --no-deps caddy` if the image changed, otherwise `compose.sh production exec caddy caddy reload --config /etc/caddy/Caddyfile`; `compose.sh production up -d --no-deps` for `mysql`, `backup` and `uptime-kuma` only when their definition changed (compare `docker compose config --hash` before and after; a changed `mysql` definition is **not** applied automatically: print "MySQL definition changed; restart by hand in a quiet hour" and continue); never touch `web`, `api`, `worker` or the staging services (those move only through `deploy.sh`); print a summary of what changed. When the Caddyfile is invalid, exit 1 and leave the running Caddy as it is.
5. `infrastructure/scripts/tests/test-apply-infrastructure.sh`: fake `docker` on `PATH`; cases: nothing changed (only a reload); Caddy image changed (`up -d --no-deps caddy`); invalid Caddyfile (exit 1, no reload, no `up`); changed MySQL definition (the message, no restart).

**Acceptance.**
- [ ] The `validate` job is green on this task's pull request.
- [ ] The test of step 5 exits 0; `shellcheck` reports nothing.
- [ ] The workflow file contains no secret value and no host name; `rsync` uses both excludes.

**Out of scope.** The first run of `apply` on the real server (OPS-015). Application deploys (OPS-012, OPS-013).

### OPS-012 Deploy workflow for the Web host

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:deploy-workflow-web
- Depends on: OPS-011
- Locks: infrastructure
- Owned paths: `.github/workflows/site-deploy.yaml`, `.github/workflows/site-web.yaml`
- Read first: `docs/06-architecture.md` sections 9.4 and 9.5; `docs/01-decisions.md` HOST-5 and TECH-8; `docs/tasks/done/OWN-001.md` (repository owner); this file, "Fixed names", "Conventions" and task OPS-010

**Goal.** A merge to `main` that touches the Web host builds its image, pushes it to the GitHub Container Registry and deploys it to staging; a version tag does the same for production (HOST-5). The steps live in one reusable workflow so the three hosts cannot drift apart.

**Steps.**
1. `.github/workflows/site-deploy.yaml`, trigger `workflow_call` with inputs `service` (`web`, `api` or `worker`), `dockerfile`, `target-environment` (`staging` or `production`) and `image-tag`; secrets are inherited. Jobs:
   - `test`: checkout; setup-dotnet from `site/global.json`; `dotnet restore --locked-mode`; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror`; `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
   - `image` (`needs: test`; `permissions: contents: read, packages: write`): log in to `ghcr.io` with the workflow token; `docker buildx build --file <dockerfile> --platform linux/amd64 --build-arg SOURCE_COMMIT=${{ github.sha }} --tag ghcr.io/<lower-case repository owner>/virtualeconomyindex-<service>:<image-tag> --tag …:<commit hash> --push .` with the registry build cache.
   - `deploy` (`needs: image`; `environment: <target-environment>`; `concurrency: deploy-<target-environment>` with `cancel-in-progress: false`, so deploys run one at a time): SSH set-up as in OPS-011 step 3; on the server log Docker in to `ghcr.io` with the workflow token passed on standard input (the token is valid only for this run); make sure `IMAGE_REPOSITORY_PREFIX` in `<environment>.images.env` equals `ghcr.io/<owner>`; run `/opt/virtualeconomyindex/infrastructure/scripts/deploy.sh <target-environment> <service> <image-tag>`; print its summary line into the job summary; `docker logout ghcr.io` in an `always()` step.
2. `.github/workflows/site-web.yaml`: triggers `push` to `main` with the paths of section 9.4 (`site/src/VirtualEconomyIndex.Web/**`, `site/src/VirtualEconomyIndex.Domain/**`, `site/src/VirtualEconomyIndex.Data/**`, `site/Directory.*`, `site/global.json`, `site/build/**`, `content/**`, `infrastructure/docker/web.Dockerfile`), `push` of tags `v*.*.*`, and `workflow_dispatch` with inputs `target-environment` and `image-tag` (an existing tag: this is the manual rollback; the `test` and `image` jobs are skipped and only `deploy` runs). It calls `site-deploy.yaml` with `service: web`. Push to `main` → `staging`, image tag = the commit hash. Tag push → `production`, image tag = the tag name; a tag that does not match `^v\d+\.\d+\.\d+$` or does not point at a commit on `main` fails before building.
3. Path filters do not apply to tag pushes, so a version tag always builds and deploys the Web host; state this in a comment in the file.
4. Verify on GitHub's documentation: that `GITHUB_TOKEN` may push to the registry for a repository-owned package with "Read and write permissions" (set in OWN-001), and how a reusable workflow receives `secrets: inherit` and environment protection rules. Record both.

**Acceptance.**
- [ ] `actionlint` (run with its container image, pinned) reports nothing for the two files.
- [ ] A dry reading of `site-web.yaml` shows: staging on `main`, production on `v*.*.*`, manual run with an existing tag, `concurrency: deploy-<environment>`.
- [ ] No step echoes a secret; the SSH key file is created with mode 600 and removed in an `always()` step.

**Out of scope.** The first real run (OPS-015 for staging, OPS-022 for production). The Api and Worker callers (OPS-013). Pull request checks (FND-023).

### OPS-013 Deploy workflows for the Api and Worker hosts

- Phase: 0
- Size: S
- Model: standard
- Provides: operations:deploy-workflow-api, operations:deploy-workflow-worker
- Depends on: OPS-012
- Locks: infrastructure
- Owned paths: `.github/workflows/site-api.yaml`, `.github/workflows/site-worker.yaml`
- Read first: `docs/06-architecture.md` section 9.4; `.github/workflows/site-web.yaml` and `.github/workflows/site-deploy.yaml` (the pattern to copy); this file, "Fixed names" and "Conventions"

**Goal.** The Api and Worker hosts are delivered exactly like the Web host, each from its own workflow file with its own path filter (one workflow file per deployable unit, decisions section 4).

**Steps.**
1. `.github/workflows/site-api.yaml`: a copy of `site-web.yaml` with `service: api`, `dockerfile: infrastructure/docker/api.Dockerfile` and the `main` paths `site/src/VirtualEconomyIndex.Api/**`, `site/src/VirtualEconomyIndex.Domain/**`, `site/src/VirtualEconomyIndex.Data/**`, `site/Directory.*`, `site/global.json`, `infrastructure/docker/api.Dockerfile`.
2. `.github/workflows/site-worker.yaml`: the same with `service: worker`, `dockerfile: infrastructure/docker/worker.Dockerfile` and the paths `site/src/VirtualEconomyIndex.Worker/**`, `site/src/VirtualEconomyIndex.Ingestion/**`, `site/src/VirtualEconomyIndex.Notifications/**`, `site/src/VirtualEconomyIndex.Domain/**`, `site/src/VirtualEconomyIndex.Data/**`, `site/Directory.*`, `site/global.json`, `content/**`, `infrastructure/docker/worker.Dockerfile`.
3. All three workflows share `concurrency: deploy-<environment>` through the reusable workflow, so a change to the Data project (which triggers all three) deploys the three services one after another; each runs `--migrate`, and the first one to run applies the migration (architecture section 9.4, "any service may run the migration first"). Write this as a comment at the top of both files.
4. A version tag triggers all three workflows; the three images get the same tag (section 9.4).

**Acceptance.**
- [ ] `actionlint` reports nothing for the two files.
- [ ] `diff` between `site-web.yaml` and each new file shows only the service name, the Dockerfile and the path list.
- [ ] The path lists equal section 9.4 plus the Dockerfile and `site/global.json`.

**Out of scope.** Changing `site-deploy.yaml` (OPS-012). First real runs (OPS-015, OPS-022).

### OPS-014 Cloudflare configuration procedure

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:cloudflare-configuration
- Depends on: OPS-002, owner:cloudflare-account
- Locks: none
- Owned paths: `infrastructure/cloudflare/README.md`, `infrastructure/cloudflare/check-cloudflare.sh`, `infrastructure/scripts/tests/test-check-cloudflare.sh`
- Read first: `docs/06-architecture.md` sections 1, 3.3, 3.4, 3.5, 3.6 and 11; `docs/01-decisions.md` HOST-2, HOST-3, HOST-4 and HOST-7; `docs/tasks/OWN-owner-actions.md` tasks OWN-003 and OWN-005; this file, "Conventions"

**Goal.** A written procedure with exact values for every Cloudflare setting the plan relies on, which the owner clicks once (the API tokens of OWN-003 can only edit DNS and purge the cache), and a script that checks from outside that the settings behave as specified.

**Steps.**
1. `infrastructure/cloudflare/README.md`, one numbered section per setting, each with: where it is in the dashboard ("verify the current screen wording" where the research did not see the screen), the exact value, why (decision or architecture section), and how the check script proves it:
   1. **SSL/TLS mode** Full (strict); **Always Use HTTPS** on; **minimum TLS version** 1.2; **HSTS** left off at Cloudflare (the origin sends the header, FND-013).
   2. **Cache rule 1 "site HTML"** (architecture section 3.5): expression: hostname equals `virtualeconomyindex.com` and request method is GET or HEAD and the path does not start with `/account/`, `/search/`, `/health/`, `/go/` or `/webhooks/`; action: eligible for cache; edge time to live: use the cache-control header from the origin ("respect origin"); browser time to live: respect origin; cache key: ignore cookies, keep the full query string (page numbers and calculator inputs are part of the URL, URL-4); serve stale content while revalidating: on if the plan offers it (Verify how the free plan treats `stale-while-revalidate`, section 3.5).
   3. **Cache rule 2 "embeds"**: hostname equals `api.virtualeconomyindex.com` and path starts with `/embed/`; same action and time to live.
   4. **Cache rule 3 "bypass"**, ordered first: hostname equals `staging.virtualeconomyindex.com`, or path starts with one of the five prefixes of rule 1 → bypass cache.
   5. **Redirects**: none at Cloudflare. `www` to the root host (301) and path normalisation are done at the origin (Caddy, OPS-002; workstream SEO), so there is one place for redirects. "Always Use HTTPS" is the only edge redirect.
   6. **Origin lock**: no dashboard setting; it is the server firewall of OPS-008. Cloudflare must proxy every hostname of HOST-4 (orange cloud), otherwise the firewall drops the traffic. The `arbitrage` record follows the CS Arbitrage plan.
   7. **Security**: Bot Fight Mode **off** (it challenges the search and assistant crawlers that SEO-6 allows; Verify the current behaviour and the wording); Security Level medium; one custom firewall rule: block requests to `virtualeconomyindex.com` whose path starts with `/wp-`, `/.env`, `/.git` or ends with `.php`; one rate limiting rule if the free plan offers one: 300 requests per 10 seconds per address to `virtualeconomyindex.com` → block for 10 seconds (the origin limiter of FND-014 is the precise one).
   8. **Speed**: Brotli on; Rocket Loader **off**; Auto Minify off; email address obfuscation **off**; Automatic Signed Exchanges off (each of these rewrites HTML or injects inline script, which the content security policy without inline script forbids, architecture section 3.8); Early Hints on.
   9. **Web Analytics** (HOST-7): enable for `virtualeconomyindex.com` with automatic injection through the proxy; the script comes from `static.cloudflareinsights.com`, which the content security policy already allows. No cookie is set.
   10. **Purge by cache tag**: Verify whether the free plan offers it and its rate limit (section 3.4); record the answer for `job:CacheInvalidationJob` (workstream ING), which otherwise purges by URL.
   11. **Network**: HTTP/3 on; IPv6 on; WebSockets on; **Cloudflare Tunnel is not used**.
2. `infrastructure/cloudflare/check-cloudflare.sh <site-origin> [--staging-user <name> --staging-password-file <path>]` using only `curl` and `dig`. Checks, one `PASS` or `FAIL` line each: `http://` answers 301 to `https://`; `https://www.…/x` answers 301 to the root host with the path kept; the home page answers with a `cf-cache-status` header and, on a second request, `HIT` (skipped with a note when the page sends no `s-maxage` yet); `/health/live` answers `cf-cache-status: BYPASS` or `DYNAMIC`; a public page response has no `Set-Cookie`; the response body contains no `cdn-cgi/scripts/…/email-decode` and no `rocket-loader`; TLS 1.1 is refused; the staging host answers 401 without credentials; the DNS answers for the root, `api` and `staging` names are not the server address given with `--server-address`. Exit 1 when a check fails.
3. `infrastructure/scripts/tests/test-check-cloudflare.sh`: fake `curl` and `dig` returning canned headers; one all-pass case and one case per failing check.
4. Ask the owner to apply sections 1 to 11 (the hand-over list is the numbered README itself) once DNS is active (`owner:dns-moved`); this may happen during OPS-015. Record in the completion note which sections are applied and every "Verify" answer.

**Acceptance.**
- [ ] Every setting has an exact value or an exact expression; none says "as appropriate".
- [ ] The path prefixes of rule 1 equal architecture section 3.5 character for character.
- [ ] The test of step 3 exits 0; `shellcheck` reports nothing.

**Out of scope.** DNS records and name servers (OWN-005). R2 (OWN-006). Running the check against the live site (OPS-015 and OPS-022). The purge call at deploy (OPS-010).

### OPS-015 First staging deployment

- Phase: 0
- Size: M
- Model: senior
- Provides: milestone:staging-live, operations:staging-deploy
- Depends on: OPS-013, OPS-014, owner:server-ordered, owner:dns-moved, owner:cloudflare-account, owner:github-settings
- Locks: infrastructure
- Owned paths: `infrastructure/procedures/05-first-staging-deployment.md`, `infrastructure/scripts/check-server.sh`, `infrastructure/scripts/tests/test-check-server.sh`, `.github/workflows/operations-check.yaml`
- Read first: `docs/06-architecture.md` sections 9.2 to 9.5; `docs/01-decisions.md` HOST-4, HOST-5 and section 10 (phase 0 exit); `docs/tasks/README.md` (fixed milestones); every file under `infrastructure/procedures/`; this file, "Fixed names" and "Conventions"

**Goal.** `https://staging.virtualeconomyindex.com` answers from the server, behind basic authentication, and every merge to `main` deploys there by itself. This is `milestone:staging-live`.

**Steps.**
1. `infrastructure/scripts/check-server.sh <environment>` (runs as `deploy`; prints `PASS` or `FAIL` lines; no secret values): Docker and Compose versions; `check-environment-file.sh <environment> --required-for <environment>-live`; `update-origin-lock.sh --status` shows rules and a ranges file younger than 8 days; `compose.sh production ps` shows `caddy` and `mysql` healthy; for the environment's `web`, `api` and `worker` containers: running, healthy, image tag equal to the images file; `SELECT 1` through the environment's database user succeeds from inside the `mysql` container network (run with `docker run --rm --network virtualeconomyindex` and the pinned MySQL image as client, the password passed by environment variable); the migrations history table exists in the environment's database; free disk above 30 percent; `check-log-rotation.sh` passes.
2. `.github/workflows/operations-check.yaml`: `workflow_dispatch` with input `environment`; it runs `check-server.sh` over SSH (set-up as in OPS-011 step 3) and, from the runner, `infrastructure/cloudflare/check-cloudflare.sh` for that environment's origin (staging credentials from the environment secrets `STAGING_USER` and `STAGING_PASSWORD` of the GitHub environment `staging`, which the owner adds for this purpose); the job fails when a line is `FAIL`.
3. `infrastructure/procedures/05-first-staging-deployment.md`, the ordered hand-over list. Owner steps: run `bootstrap-server.sh` (procedure 01) and store `DEPLOY_HOST_PUBLIC_KEY`; fill `/opt/virtualeconomyindex/production.env` and `staging.env` from the example files (the MySQL, Caddy and Cloudflare names are enough for this milestone); produce `STAGING_PASSWORD_HASH`; add the GitHub environment secrets `STAGING_USER` and `STAGING_PASSWORD`; apply the Cloudflare sections of OPS-014. Agent steps, each a workflow run: (a) `gh workflow run infrastructure.yaml` (copies `infrastructure/`, builds Caddy, starts `caddy` and `mysql`; MySQL creates both databases on its first start); (b) owner installs the origin lock (procedure 02), which needs the copied files; (c) `gh workflow run site-web.yaml -f target-environment=staging` and the same for `site-api.yaml` and `site-worker.yaml` with the current commit of `main` (the first deploy has no previous tag; exit 2 of `deploy.sh` means the new image never became healthy); (d) `gh workflow run operations-check.yaml -f environment=staging`.
4. Do the steps with the owner. When a step fails, do not repair it by hand on the server: report the failing file and the task that owns it under "Follow-up needed", and continue only after that file has been corrected through a pull request.
5. Prove automatic delivery: after the next merge to `main` that touches `site/src/VirtualEconomyIndex.Web/`, the run of `site-web.yaml` deploys staging and `https://staging.virtualeconomyindex.com/health/version` (with credentials) shows the new commit. Record the run link.
6. `infrastructure/scripts/tests/test-check-server.sh`: fake `docker` and helper scripts on `PATH`; an all-pass case; one case each for an unhealthy container, a tag mismatch and a stale ranges file.

**Acceptance.**
- [ ] The `operations-check` run for `staging` is green; its link is in the completion note.
- [ ] `curl -s -o /dev/null -w '%{http_code}' https://staging.virtualeconomyindex.com/` prints 401; with credentials `/health/ready` prints 200 and the response carries `X-Robots-Tag: noindex, nofollow`.
- [ ] The run link of step 5 shows an automatic deploy from a merge.
- [ ] Certificates for all four hostnames of the Caddyfile were issued (Caddy log line or `openssl s_client` output through Cloudflare in Full (strict) mode without error).

**Out of scope.** Production application containers (OPS-022). Backups and monitoring (OPS-017 to OPS-021). Staging data (OPS-016).

### OPS-016 Staging protection check and staging database refresh

- Phase: 0
- Size: M
- Model: standard
- Provides: operations:staging-protection, operations:staging-database-refresh
- Depends on: milestone:staging-live, milestone:launch-schema
- Locks: none
- Owned paths: `infrastructure/scripts/check-staging-protection.sh`, `infrastructure/scripts/refresh-staging-database.sh`, `infrastructure/scripts/tests/test-check-staging-protection.sh`, `infrastructure/scripts/tests/test-refresh-staging-database.sh`, `infrastructure/procedures/06-staging.md`
- Read first: `docs/06-architecture.md` sections 9.2 (staging paragraph) and 9.3; `docs/07-data-model.md` sections 1 (entity overview), 2.5 (table names only) and 3; `docs/01-decisions.md` HOST-4 and SEO-2; this file, "Fixed names" and "Conventions"

**Goal.** Staging can never be read or indexed by the public (HOST-4), and it can be filled with realistic catalogue and price history from production without copying any personal data.

**Steps.**
1. `infrastructure/scripts/check-staging-protection.sh <staging-origin> --user <name> --password-file <path>` (`curl` only). `PASS` or `FAIL` per line: without credentials `/`, `/health/live`, `/robots.txt`, `/sitemap.xml`, `/_api/health/live` and `/style-guide/` all answer 401; with wrong credentials 401; with credentials `/health/live` is 200; every authenticated response carries `X-Robots-Tag` containing `noindex`; when the home page exists, its HTML contains a robots meta tag with `noindex` (the application-level switch `Seo:ForceNoIndex`, skipped with a note while the page is 404); `/robots.txt` with credentials disallows everything (skipped with a note until workstream SEO delivers `seo:robots-txt`); the response has no `cf-cache-status: HIT`.
2. The script is not wired into `operations-check.yaml` (that file belongs to OPS-015). The procedure of step 4 tells the operator to run it from any machine, and the runbook (OPS-024) lists it in the weekly routine.
3. `infrastructure/scripts/refresh-staging-database.sh` (runs as `deploy` on the server; `DRY_RUN=1` supported; refuses to run when its target is not exactly `virtualeconomyindex_staging`): stop `staging-worker`; with the pinned MySQL image as client on the Docker network, copy from `virtualeconomyindex` to `virtualeconomyindex_staging`: all catalogue, marketplace, index, movers, capitalisation, URL, indexation, search and content tables in full; `price_rollups_daily`, `reference_price_daily`, `price_rollups_hourly` and `reference_price_hourly` for the last 7 days only (`mysqldump --where`); `price_observations` structure only. **Never copied**: every table of data model section 2.5 (accounts and retention features) and section 2.6 (money, API, operations) except `job_runs` structure; the script holds an explicit allow list of table names, and a table that exists in production but is in neither the allow list nor the deny list makes the script stop with the table's name (so a new table is classified deliberately). Afterwards run `compose.sh staging run --rm staging-worker --migrate`, start `staging-worker`, and print row counts of `items` and `price_rollups_daily` in both databases.
4. `infrastructure/procedures/06-staging.md`: what staging is for; how it differs from production (connectors off, `noindex`, basic authentication, 256 MB containers, style guide on); how to refresh its data; how to rotate the staging password; the rule that staging never holds personal data.
5. Tests: `test-check-staging-protection.sh` (fake `curl`; all-pass; one case per failing line); `test-refresh-staging-database.sh` (fake `docker`; the dump commands name only allow-listed tables; an unknown table stops the script; a target other than the staging database is refused; `DRY_RUN=1` runs nothing).
6. Run the protection check against live staging and the refresh once; record both outputs.

**Acceptance.**
- [ ] Both tests exit 0; `shellcheck` reports nothing.
- [ ] The live protection check prints no `FAIL` (output in the completion note).
- [ ] After the refresh, `SELECT COUNT(*) FROM users` in the staging database is 0 and `items` has the production count.

**Out of scope.** The Caddy block and the Compose environment that implement the protection (OPS-002, OPS-005). The `noindex` logic in the application (SEO-001, SEO-010).

### OPS-017 Database backup to R2

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:backups
- Depends on: milestone:staging-live, milestone:launch-schema, owner:r2-bucket
- Locks: infrastructure
- Owned paths: `infrastructure/docker/backup.Dockerfile`, `infrastructure/scripts/backup-database.sh`, `infrastructure/scripts/backup-scheduler.sh`, `infrastructure/scripts/tests/test-backup-database.sh`, `infrastructure/compose.production.yaml`, `infrastructure/procedures/07-backups.md`
- Read first: `docs/06-architecture.md` sections 4.2 (row `BackupSupervisionJob` and the sentence below the table), 9.5 and 9.6; `docs/07-data-model.md` section 2.6 (table `job_runs` only); `docs/01-decisions.md` HOST-6; `docs/tasks/OWN-owner-actions.md` task OWN-006; this file, "Fixed names" and "Conventions"

**Goal.** Every night an encrypted dump of the production database lands in the R2 bucket, old copies are pruned to 30 daily and 12 monthly (HOST-6), and a `job_runs` row lets `BackupSupervisionJob` raise the alarm when a night is missed.

**Steps.**
1. `infrastructure/docker/backup.Dockerfile`: `FROM` the pinned `mysql:8.4.<patch>` image of the Compose file (so `mysqldump` matches the server); install `rclone`, `zstd`, `age` and `gnupg` at pinned versions; copy `backup-database.sh` and `backup-scheduler.sh`; run as a non-root user; entrypoint `backup-scheduler.sh`.
2. `infrastructure/scripts/backup-scheduler.sh`: a loop that sleeps until the next `BACKUP_DAILY_AT_UTC` (default `02:30`, section 9.6) and runs `backup-database.sh`; a failed run is logged and the loop continues. `backup-scheduler.sh --now` runs one backup and exits with its code.
3. `infrastructure/scripts/backup-database.sh`, following section 9.6 exactly:
   1. Dump the data: `mysqldump --single-transaction --quick --routines --no-tablespaces --ignore-table=virtualeconomyindex.price_observations virtualeconomyindex` as the user `virtualeconomyindex_backup`, followed in the same stream by `mysqldump --no-data --no-tablespaces virtualeconomyindex price_observations` (structure only; raw observations are a 14-day cache, DATA-2).
   2. Pipe through `zstd -10` and encryption into `rclone rcat` to `r2:<R2_BUCKET_NAME>/daily/<yyyy-MM-dd>.sql.zst.age`, with nothing written to the local disk. `rclone` is configured only through environment variables built from `R2_ACCESS_KEY_IDENTIFIER`, `R2_SECRET_ACCESS_KEY` and `R2_ENDPOINT` (S3 provider `Cloudflare`).
   3. Encryption: Verify whether the packaged `age` version can take the passphrase `BACKUP_ENCRYPTION_PASSPHRASE` without a terminal (the `age-plugin-batchpass` plugin and the `AGE_PASSPHRASE` variable). If it can, use it. If it cannot, use `gpg --batch --symmetric --cipher-algo AES256 --passphrase-fd 3` and the suffix `.sql.zst.gpg`, and record the choice in the completion note and in the procedure. The passphrase is never a command argument.
   4. Fail when any stage of the pipe fails (`set -o pipefail`) or the uploaded object is smaller than `BACKUP_MINIMUM_BYTES` (default 10240).
   5. On the first day of a month, copy the object to `monthly/<yyyy-MM>` with the same suffix (`rclone copyto`).
   6. Prune: delete objects in `daily/` older than 30 days and in `monthly/` older than 12 months (`rclone delete --min-age`), never anything else.
   7. Insert the `job_runs` row with a parameterised statement through the `mysql` client: `job_name` `DatabaseBackup`, `started_at_utc`, `finished_at_utc`, `status` `Succeeded` or `Failed`, `processed_count` 1, `failed_count` 0 or 1, `summary` "<object name>, <bytes> bytes", `error_text` on failure, `host_name`, `created_at_utc`. On failure the row is still written.
4. In `infrastructure/compose.production.yaml` replace the comment block `# Added by OPS-017` with the service `backup`: `build` with `dockerfile: docker/backup.Dockerfile`; environment `MYSQL_BACKUP_PASSWORD`, the four `R2_*` names, `BACKUP_ENCRYPTION_PASSPHRASE`, `BACKUP_DAILY_AT_UTC`; `depends_on` `mysql` healthy; memory limit 256 MB; the logging anchor; no ports; no Docker socket.
5. `infrastructure/procedures/07-backups.md`: what is and is not in a dump; the object naming; the retention; the one-time grant the owner runs as MySQL root after the launch schema exists (`GRANT INSERT ON virtualeconomyindex.job_runs TO 'virtualeconomyindex_backup'@'%'`); how to run a backup now (`compose.sh production run --rm backup --now`); the warning that without `BACKUP_ENCRYPTION_PASSPHRASE` no backup can be restored; the expected R2 cost once past the free 10 GB (section 9.6).
6. `infrastructure/scripts/tests/test-backup-database.sh`: fake `mysqldump`, `mysql`, `rclone` and the encryption tool on `PATH`, fixed date through `BACKUP_DATE_OVERRIDE`. Cases: a normal day (one upload to `daily/`, prune commands for both folders, a `Succeeded` row); the first of a month (also the `monthly/` copy); a failing dump (exit 1, no prune, a `Failed` row); a too-small object (exit 1); the passphrase and the R2 secret appear in no argument and no output line.
7. After merge, the infrastructure workflow builds and starts the `backup` service. Ask the owner to run the grant of step 5 and then one backup with the `--now` command of the procedure on the server. Confirm with the owner that an object exists under `daily/` in the bucket and that a `DatabaseBackup` row exists in `job_runs`.

**Acceptance.**
- [ ] The test of step 6 exits 0; `shellcheck` reports nothing for the two scripts.
- [ ] `compose.sh production config --quiet` passes and the `backup` service mounts no Docker socket and publishes no port.
- [ ] The completion note records the object name and size of the first real backup, the encryption tool chosen in step 3, and the `job_runs` row.

**Out of scope.** Restoring (OPS-018). `BackupSupervisionJob` itself (ING-027). Backups of the staging database (none; staging is refreshed from production). The arbitrage database (the CS Arbitrage plan).

### OPS-018 Restore script and restore drill

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:restore-drill
- Depends on: operations:backups
- Locks: infrastructure
- Owned paths: `infrastructure/docker/backup.Dockerfile`, `infrastructure/scripts/restore-database.sh`, `infrastructure/scripts/restore-drill.sh`, `infrastructure/scripts/tests/test-restore-database.sh`, `.github/workflows/operations-restore-drill.yaml`, `infrastructure/procedures/08-restore.md`
- Read first: `docs/06-architecture.md` sections 4.2 (row `PartitionMaintenanceJob`), 9.1 (`--migrate`, `--run-job`) and 9.6; `docs/01-decisions.md` HOST-6; this file, "Fixed names", "Conventions" and task OPS-017

**Goal.** A backup that has never been restored is not a backup. One script restores a dump into any database, and a monthly drill proves it on the newest dump and leaves a written result (HOST-6: "restore tested monthly").

**Steps.**
1. `infrastructure/scripts/restore-database.sh <object> <target-database>` (runs in the `backup` image: `compose.sh production run --rm --entrypoint restore-database.sh backup <object> <target-database>`; add one `COPY` line for the script to `infrastructure/docker/backup.Dockerfile`). Steps of section 9.6: refuse the target `virtualeconomyindex` unless `--allow-production-target` is given and the environment variable `CONFIRM_RESTORE_INTO_PRODUCTION` equals the object name; the target must match `virtualeconomyindex` or `virtualeconomyindex_restore_<name>`; create the target database when absent (`utf8mb4`, `utf8mb4_0900_ai_ci`); stream `rclone cat` through decryption (the tool recorded by OPS-017) and `zstd -d` into the `mysql` client as the user `virtualeconomyindex`; print the row counts of `items`, `price_rollups_daily` and `users`. It does not run the application; the next two steps of section 9.6 (`--migrate` and one run of `PartitionMaintenanceJob`) are done by the caller with `compose.sh production run --rm -e ConnectionStrings__VirtualEconomyIndex=<target connection string> worker --migrate` and `… worker --run-job PartitionMaintenanceJob`, written out in the procedure.
2. `infrastructure/scripts/restore-drill.sh` (runs as `deploy`): find the newest object under `daily/`; restore it into `virtualeconomyindex_restore_test`; run `--migrate` and `PartitionMaintenanceJob` against it as above; compare the row counts of `items`, `price_rollups_daily` and `users` with production: the restored count must be at most the production count and at least the production count minus that table's growth in one day (computed from production with `created_at_utc` or the newest `bucket_date`); drop `virtualeconomyindex_restore_test`; print a result block: date, object name, object size, restore duration in seconds, the three count pairs, `RESULT: PASS` or `RESULT: FAIL <reason>`; exit 1 on failure. The scratch database is dropped in every case.
3. `.github/workflows/operations-restore-drill.yaml`: `schedule` on the 2nd day of each month at 04:30 Coordinated Universal Time and `workflow_dispatch`; runs `restore-drill.sh` over SSH (set-up as in OPS-011 step 3); writes the result block to the job summary; on failure the job fails (GitHub then emails the owner).
4. Section 9.6 says the result is recorded in `docs/tasks/done/`. The first drill is recorded in this task's completion note. Later monthly drills are recorded by the workflow's job summary; the runbook (OPS-024) tells the owner to paste a failed result into a new issue. No workflow commits to `main`.
5. `infrastructure/procedures/08-restore.md`: the drill; a full disaster restore onto a new server in order (bootstrap, environment files, infrastructure workflow, restore into `virtualeconomyindex` with the confirmation variable, `--migrate`, `PartitionMaintenanceJob`, deploy the three services, origin lock, DNS); what is lost (at most 24 hours of rollups and account changes, and the raw observations); expected duration, filled in from the first drill.
6. `infrastructure/scripts/tests/test-restore-database.sh`: fakes on `PATH`. Cases: restore into the scratch name (commands in order download, decrypt, decompress, load); production target without confirmation refused; a target such as `mysql` refused; the drill passes with equal counts, fails when the restored `items` count is 0, and drops the scratch database in both cases.
7. Run the drill once through the workflow on the real server.

**Acceptance.**
- [ ] The test of step 6 exits 0; `shellcheck` reports nothing.
- [ ] The first drill's result block with `RESULT: PASS` is in `docs/tasks/done/OPS-018.md`, with the workflow run link.
- [ ] After the drill, `SHOW DATABASES LIKE 'virtualeconomyindex_restore%'` returns no row.

**Out of scope.** Point-in-time recovery and binary logs (not planned; `skip-log-bin`). Restoring the arbitrage database.

### OPS-019 Uptime Kuma monitors and owner alerts

- Phase: 0
- Size: M
- Model: standard
- Provides: operations:uptime-monitoring
- Depends on: milestone:staging-live, owner:telegram-bot-token, owner:mailboxes
- Locks: infrastructure
- Owned paths: `infrastructure/compose.production.yaml`, `infrastructure/monitoring/uptime-kuma/README.md`, `infrastructure/monitoring/uptime-kuma/monitors.md`
- Read first: `docs/06-architecture.md` sections 1 (the `uptime-kuma` line), 9.2 and 9.7; `docs/01-decisions.md` HOST-7; `docs/tasks/OWN-owner-actions.md` task OWN-011; this file, "Fixed names" and "Conventions"

**Goal.** Uptime Kuma runs on the server, reachable only through an SSH tunnel, with the monitors and thresholds of architecture section 9.7 and alerts to the owner by Telegram and email.

**Steps.**
1. In `infrastructure/compose.production.yaml` replace the comment block `# Added by OPS-019` with the service `uptime-kuma`: pinned image with digest (`louislam/uptime-kuma`, newest stable major version; Verify the image name and version); volume `uptime-kuma-data:/app/data`; port `127.0.0.1:3001:3001` (loopback only, so the only way in is `ssh -L 3001:127.0.0.1:3001 deploy@<server>`); memory limit 256 MB; the logging anchor; network `virtualeconomyindex`.
2. `infrastructure/monitoring/uptime-kuma/monitors.md`: the exact monitor list for the owner to create (Uptime Kuma is configured in its interface; Verify whether the chosen version can import monitors from a file and, if so, also provide the file `monitors.json` in this folder). For each: name, type, URL, interval, retries, what counts as failure, alert level.

   | Monitor | URL or target | Interval | Warning | Critical |
   |---|---|---|---|---|
   | Site home | `https://virtualeconomyindex.com/` (keyword check: the site name) | 60 s | 1 failure | 3 failures |
   | Site item page | one fixed released item page, for example `/cs2/items/ak-47-redline/` (added once the page exists; until then `/health/version`) | 60 s | 1 | 3 |
   | Site ready | `https://virtualeconomyindex.com/health/ready` | 60 s | 1 | 3 |
   | API ready | `https://api.virtualeconomyindex.com/health/ready` | 60 s | 1 | 3 |
   | Origin web, inside the network | `http://web:8080/health/ready` (tells an origin fault from a Cloudflare fault) | 60 s | 1 | 3 |
   | Staging ready | `https://staging.virtualeconomyindex.com/health/ready` with basic authentication | 300 s | 3 | none |
   | Certificate expiry | on the three public HTTPS monitors | daily | 14 days | 5 days |
   | Worker heartbeat | Docker container monitor is not used (no Docker socket is mounted); instead a push monitor that the deploy user's cron calls every minute when `docker inspect` reports the `worker` container healthy | 60 s | 2 missed | 5 missed |

   Warning = notification to Telegram only; critical = Telegram and email (section 9.7: "alerts go to the owner by Telegram and email"). Implement the two levels as two notification set-ups and, where a level needs a different retry count, two monitors on the same URL named `… (warning)` and `… (critical)`.
3. `infrastructure/monitoring/uptime-kuma/README.md`: first start (open the tunnel, create the administrator account with a password from the password manager, enable two-factor authentication); the two notification channels (Telegram with the operations bot token and chat identifier of OWN-011, entered in the interface and stored nowhere else; email through the mailbox of `owner:mailboxes` with its SMTP settings); the cron line for the push monitor and where the push URL comes from; how to pause monitors during planned work; that the Uptime Kuma data volume is not backed up (monitors can be recreated from `monitors.md`).
4. After the infrastructure workflow has started the service, walk the owner through steps 2 and 3, then prove one alert end to end by pointing a temporary monitor at `https://virtualeconomyindex.com/health/does-not-exist` and confirming the Telegram message and the email; delete the temporary monitor.

**Acceptance.**
- [ ] `compose.sh production config` shows the port bound to `127.0.0.1` only; from another machine `curl --max-time 5 http://<server>:3001` fails.
- [ ] Every row of the first three signal rows of architecture section 9.7 (pages and health, certificate expiry) has a monitor with the stated thresholds.
- [ ] The completion note records the date and time of the test alert on both channels.

**Out of scope.** Server, MySQL and application metrics (OPS-020). Alert rules on metrics (OPS-021). The public status page feature of Uptime Kuma (not used).

### OPS-020 Server, MySQL and data-freshness metrics to Grafana Cloud

- Phase: 0
- Size: M
- Model: senior
- Provides: operations:metrics-collection
- Depends on: milestone:staging-live, milestone:launch-schema, owner:grafana-account
- Locks: none
- Owned paths: `infrastructure/compose.monitoring.yaml`, `infrastructure/monitoring/collector/`, `infrastructure/scripts/tests/test-compose-monitoring.sh`, `infrastructure/monitoring/README.md`
- Read first: `docs/06-architecture.md` sections 4.1, 8 (keys `OpenTelemetry:*`, `Freshness:*`), 9.5 and 9.7; `docs/07-data-model.md` sections 2.2 (tables `marketplace_listing_summaries` and `connector_health` only), 2.5 (table `notification_outbox` only) and 2.6 (table `job_runs` only); `docs/01-decisions.md` HOST-7; `docs/tasks/OWN-owner-actions.md` task OWN-008; this file, "Fixed names" and "Conventions"

**Goal.** Every signal of architecture section 9.7 that the three hosts do not export themselves (disk, memory, MySQL connections, and the four signals read from tables) reaches Grafana Cloud, so OPS-021 can put thresholds on them. The hosts already export traces and request metrics (FND-010) once `OpenTelemetry__Endpoint` is set.

**Steps.**
1. `infrastructure/compose.monitoring.yaml`, `name: virtualeconomyindex-monitoring`, network `virtualeconomyindex` external, one service `telemetry-collector`: the OpenTelemetry Collector "contrib" image pinned by version and digest; read-only mounts `/proc:/hostfs/proc`, `/sys:/hostfs/sys`, `/:/hostfs` and `./monitoring/collector/configuration.yaml`; environment `OpenTelemetry__Endpoint`, `OpenTelemetry__Headers`, `MYSQL_MONITORING_PASSWORD` from the production secret file (map them to the names `OTLP_ENDPOINT`, `OTLP_HEADERS`, `MYSQL_MONITORING_PASSWORD` inside the container); memory limit 200 MB; the logging options of 50 MB and 5 files; no ports; no Docker socket.
2. `infrastructure/monitoring/collector/configuration.yaml`:
   - `hostmetrics` receiver (root path `/hostfs`, interval 60 s): `filesystem` (only the root mount and the Docker data mount), `memory`, `cpu`, `load`, `network`.
   - `mysql` receiver (endpoint `mysql:3306`, user `virtualeconomyindex_monitoring`, interval 60 s): connection count and the maximum, buffer pool use, slow queries.
   - `sqlquery` receiver (driver `mysql`, database `virtualeconomyindex`, interval 300 s), one query per signal of section 9.7, each producing one gauge with the stated attributes:
     - `virtualeconomyindex.connector.seconds_since_success` per `connector_name`, with `virtualeconomyindex.connector.polling_interval_seconds` when the interval is stored; otherwise only the age (OPS-021 then uses fixed seconds);
     - `virtualeconomyindex.summaries.fresh_percent`: the share of `marketplace_listing_summaries` rows with `last_seen_at_utc` within the last 360 minutes (`Freshness:StaleAfterMinutes`), 100 when the table is empty;
     - `virtualeconomyindex.job.consecutive_failures` per `job_name`: the number of rows with status `Failed` since the newest `Succeeded` row, among the newest 10 rows of each job;
     - `virtualeconomyindex.notification_outbox.oldest_pending_seconds`: age of the oldest row waiting to be sent, 0 when none (use the status value the data model names for a waiting row);
     - `virtualeconomyindex.backup.newest_success_age_seconds`: from the newest `Succeeded` `job_runs` row named `DatabaseBackup`.
     Every statement is a single indexed `SELECT`; run `EXPLAIN` for each against a database with the launch schema and record that none scans `price_observations` or a rollup table.
   - Processors `resourcedetection` (host name), `resource` (set `service.name` to `virtualeconomyindex-server`, `deployment.environment` to `production`), `batch`.
   - Exporter `otlphttp` to `${env:OTLP_ENDPOINT}` with the header from `${env:OTLP_HEADERS}` (Verify the header syntax Grafana Cloud shows, OWN-008 step 4, and how the collector takes it).
3. `infrastructure/monitoring/README.md`: the map from each row of section 9.7 to its source (Uptime Kuma monitor, host metric name, application metric name from FND-010 and FND-016, or SQL gauge), the start command (`compose.sh monitoring up -d`), how to see the collector's own errors, and the free-tier limits of Grafana Cloud to stay under (Verify the current limits; record the number of active series this configuration creates).
4. `infrastructure/scripts/tests/test-compose-monitoring.sh`: `compose.sh monitoring config --quiet` with dummy values; then start the collector image with the configuration, a dummy exporter endpoint and the option that validates the configuration without running (`validate` subcommand; Verify its name for the pinned version) and assert exit 0.
5. After merge: the infrastructure workflow copies the files; the owner starts the stack on the server with the command in the README; confirm in Grafana Cloud's Explore view (with the owner) that `system.filesystem.utilization`, a MySQL connection metric, the five SQL gauges and the application metric `http.server.request.duration` from the service `virtualeconomyindex-web` arrive.

**Acceptance.**
- [ ] The test of step 4 exits 0.
- [ ] Every row of the table in architecture section 9.7 appears in `infrastructure/monitoring/README.md` with a named source.
- [ ] The completion note lists the metric names seen in Grafana Cloud and the `EXPLAIN` result of each SQL statement.

**Out of scope.** Thresholds and notifications (OPS-021). Application instrumentation (FND-010; job metrics FND-016; connector metrics workstream ING). Log shipping.

### OPS-021 Alert rules in Grafana Cloud and Sentry

- Phase: 1
- Size: M
- Model: standard
- Provides: operations:alerting
- Depends on: operations:metrics-collection, operations:uptime-monitoring, owner:sentry-account, owner:grafana-account, owner:telegram-bot-token
- Locks: none
- Owned paths: `infrastructure/monitoring/grafana/alert-rules.yaml`, `infrastructure/monitoring/grafana/dashboard-overview.json`, `infrastructure/monitoring/grafana/README.md`, `infrastructure/monitoring/sentry/README.md`, `infrastructure/scripts/tests/test-alert-rules.sh`
- Read first: `docs/06-architecture.md` sections 4.1, 9.7 and 10; `docs/01-decisions.md` HOST-7; `infrastructure/monitoring/README.md` (metric names); `docs/tasks/OWN-owner-actions.md` tasks OWN-007, OWN-008 and OWN-011; this file, "Conventions"

**Goal.** Every threshold of architecture section 9.7 is an alert rule that reaches the owner by Telegram (warning and critical) and email (critical), and unhandled exceptions reach the owner through Sentry.

**Steps.**
1. `infrastructure/monitoring/grafana/alert-rules.yaml` in Grafana's alert rule provisioning format (Verify the current format and whether Grafana Cloud's free tier imports it through the interface or only through its API; describe the path that works in the README). One rule pair (warning, critical) per row, with exactly these thresholds:

   | Signal | Warning | Critical |
   |---|---|---|
   | Disk used | 70 percent | 85 percent |
   | Memory available | under 15 percent for 10 minutes | under 5 percent |
   | HTTP 5xx share at origin, over 5 minutes (Web and Api) | 1 percent | 5 percent |
   | Origin time to first byte, 95th percentile, over 5 minutes | 800 ms | 2,000 ms |
   | Connector without success | 3 polling intervals | 12 polling intervals |
   | Fresh summaries | under 80 percent | under 50 percent |
   | Job consecutive failures | 2 | 3 |
   | Notification outbox oldest pending | 5 minutes | 30 minutes |
   | MySQL connections | 70 percent of `max_connections` | 90 percent |
   | Newest backup age | none | 26 hours |

   Add one rule "no data from the collector for 10 minutes" (critical) and one "no data from service virtualeconomyindex-web for 10 minutes" (critical). Each rule carries the labels `severity` and `signal` and an annotation with the runbook section name (OPS-024 uses the same names).
2. Contact points and policy, described step by step in `infrastructure/monitoring/grafana/README.md` for the owner (tokens are typed into Grafana, never into a file): Telegram contact point with the operations bot (OWN-011); email contact point to the owner's mailbox; notification policy: `severity=warning` → Telegram, `severity=critical` → Telegram and email; grouping by `signal`; repeat interval 4 hours for critical and 24 hours for warning.
3. `infrastructure/monitoring/grafana/dashboard-overview.json`: one dashboard with a panel per signal of step 1 plus request rate and the job duration histogram of FND-016, importable through the interface.
4. `infrastructure/monitoring/sentry/README.md` for the owner: one alert rule "a new issue is created in environment Production" → email and, when the free tier offers it, Telegram or a webhook (Verify what the free tier offers); one rule "an issue is seen more than 50 times in 1 hour"; how releases are named (the commit hash, set as `SENTRY_RELEASE` by the images of OPS-001); the scrubbing settings of OWN-007 step 6 must stay on; how to send a test event from staging (`compose.sh staging run --rm staging-worker --run-job NoSuchJob` produces an error log line; confirm the event shows `service: worker` and `environment: Staging`).
5. `infrastructure/scripts/tests/test-alert-rules.sh`: parse the YAML with the pinned `mikefarah/yq` container image and assert: 21 rules exist (nine pairs, the backup rule and the two no-data rules); every rule has `severity` `warning` or `critical`, a `signal` label and a runbook annotation; the threshold values equal the table (compare against a list in the test).
6. With the owner: import the rules and the dashboard, create the contact points, and trigger one test notification per contact point. Record the results.

**Acceptance.**
- [ ] The test of step 5 exits 0.
- [ ] Every row of the section 9.7 table that is not an Uptime Kuma monitor has a warning and a critical rule (the backup row has only critical).
- [ ] The completion note records a received test notification on Telegram and by email, and a Sentry test event from staging.

**Out of scope.** Uptime monitors (OPS-019). The `Critical` log lines of the job runner and of `BackupSupervisionJob` (they reach Sentry through FND-010 with no rule needed beyond step 4). Paging services (not planned).

### OPS-022 Production go-live

- Phase: 0
- Size: M
- Model: senior
- Provides: milestone:production-live, operations:production-deploy
- Depends on: milestone:staging-live, operations:cloudflare-configuration, operations:origin-lock, operations:backups, operations:restore-drill, operations:uptime-monitoring, operations:metrics-collection, owner:dns-moved, owner:sentry-account, owner:grafana-account, owner:r2-bucket
- Locks: infrastructure
- Owned paths: `infrastructure/procedures/09-production-go-live.md`
- Read first: `docs/06-architecture.md` sections 3.5, 9.2 to 9.7 and 11; `docs/01-decisions.md` HOST-1 to HOST-7 and section 10 (phase 0 exit); every file under `infrastructure/procedures/`; this file, "Fixed names" and "Conventions"

**Goal.** `https://virtualeconomyindex.com` and `https://api.virtualeconomyindex.com` answer from production containers deployed by a version tag, behind Cloudflare with the origin locked, backed up and monitored. This is `milestone:production-live`; the domain starts ageing (SEO-3).

**Steps.**
1. `infrastructure/procedures/09-production-go-live.md`: the go-live checklist, each line with the command or workflow that proves it:
   1. `gh workflow run operations-check.yaml -f environment=staging` is green.
   2. `check-environment-file.sh production --required-for production-live` reports nothing missing (run through the check workflow after the tag deploy; before it, the owner runs it on the server).
   3. The owner creates the tag on the current `main`: `git tag v0.1.0 && git push origin v0.1.0`. The three workflows build the images with that tag and deploy `web`, `api` and `worker` to production one after another (HOST-5).
   4. `gh workflow run operations-check.yaml -f environment=production` is green, including the Cloudflare checks.
   5. `www.virtualeconomyindex.com/x` redirects with 301 to `https://virtualeconomyindex.com/x`; `http://` redirects to `https://`.
   6. From a machine that is not Cloudflare, the server address does not answer on ports 80 and 443 (procedure 02).
   7. All connectors are still disabled unless workstream ING has completed its switch-on task; the worker log shows the scheduler started and no job failed.
   8. A backup made after go-live exists in R2 and a restore drill has passed (OPS-018).
   9. The Uptime Kuma monitors of OPS-019 are green and the production services appear in Grafana Cloud.
   10. Rollback rehearsal: deploy the previous image tag of `web` (on the very first go-live: redeploy `v0.1.0` through the manual trigger) and confirm the summary line and `/health/version`.
2. Carry out the checklist with the owner. Root-only and account-only steps are the owner's; every other step is a workflow run. Record the link of each run.
3. Record in the completion note: the tag, the three image digests, the time the site first answered 200 on `/health/ready` through Cloudflare, and what the home page shows at this moment (a real page if workstreams DES and WEB have delivered one, otherwise the 404 page; phase 0 only requires the skeleton to be deployed, decisions section 10).
4. If the fallback of HOST-3 was taken in OWN-005 (DNS not at Cloudflare), stop before step 3 of the checklist and report: the Caddyfile and the origin lock then need the changes described in `infrastructure/caddy/README.md`, in their own task.

**Acceptance.**
- [ ] The `operations-check` run for `production` is green; its link is in the completion note.
- [ ] `curl -s https://virtualeconomyindex.com/health/version` shows `"environmentName":"Production"` and the commit of tag `v0.1.0`; `https://api.virtualeconomyindex.com/health/ready` answers 200.
- [ ] All ten checklist lines are ticked with their evidence.

**Out of scope.** Submitting the site to Search Console and Bing (the owner, OWN-014 and OWN-015; workstream SEO's launch checklist). Switching connectors on (workstream ING). The arbitrage hostname (the CS Arbitrage plan).

### OPS-023 Load test against staging

- Phase: 1
- Size: M
- Model: standard
- Provides: operations:load-test
- Depends on: milestone:staging-live, operations:staging-database-refresh, page:cs2-item
- Locks: none
- Owned paths: `infrastructure/load-test/`, `infrastructure/scripts/tests/test-load-test.sh`
- Read first: `docs/06-architecture.md` sections 3.2, 3.3, 3.8 (limiter `Pages`) and 10; `docs/01-decisions.md` HOST-1 and TECH-6; this file, "Fixed names" and "Conventions"

**Goal.** Measured proof that the origin meets the budgets of architecture section 10 at the peak load of the 10 million page views row, on the real server, before traffic arrives; and a script that can repeat the measurement after any large change.

**Steps.**
1. `infrastructure/load-test/load-test.js` for k6 (run from the pinned `grafana/k6` container image on the server, attached to the Docker network `virtualeconomyindex`, target `http://staging-web:8080`; this measures the origin without Cloudflare and without Caddy's basic authentication). The request header `X-Forwarded-For` carries a different private test address per virtual user so the `Pages` limiter (120 per minute per address) is not what is measured; the staging container must run with `RateLimiting__Pages__PermitLimit=100000` for the duration of the test (the procedure says how to set and remove it).
2. `infrastructure/load-test/paths.txt`: built by `infrastructure/load-test/build-paths.sh`, which reads 200 released item paths, 20 list paths, 10 case paths, the home page, the game hub and the tool pages from the staging database (`page_index_states` rows that are `Indexable` or `NoIndex`); when a page type has no row yet it is skipped and reported.
3. Scenarios, each with thresholds that fail the run:
   - `cache-hit`: 12 requests per second for 3 minutes over 20 paths (repeated, so the output cache answers): 95th percentile at most 20 ms measured at the origin plus network on the same host (threshold 30 ms), error rate 0.
   - `cache-miss-item`: 2 requests per second for 5 minutes, each to a different real item path, so that every request is an output-cache miss (the scenario stops when the paths run out): 95th percentile at most 200 ms.
   - `cache-miss-list`: 1 request per second for 3 minutes over list paths with different `page` values: 95th percentile at most 400 ms.
   - `peak-mixed`: 12 requests per second for 10 minutes, 90 percent hits and 10 percent misses (the peak origin rate of the 10 million page views row): error rate under 0.1 percent, no 5xx.
   - `html-size`: every sampled HTML response is at most 60 KB compressed (request with `Accept-Encoding: gzip` and read `Content-Length`, or compress in the script).
4. `infrastructure/load-test/run-load-test.sh` (runs as `deploy`): refuses any target other than the staging service; records before and after: `docker stats --no-stream` for `staging-web` and `mysql`, MySQL `Threads_connected`, and the slow query count; prints the k6 summary and those numbers as one Markdown block on standard output (the operator pastes it into the completion note; the script writes nothing into the repository).
5. `infrastructure/load-test/README.md`: when to run (before production traffic matters; after a change to the query layer or the server size), how to read the result, the budgets table copied from section 10, and the rule never to point the test at production or at a marketplace.
6. `infrastructure/scripts/tests/test-load-test.sh`: `k6 inspect` (through the container) accepts the script; `run-load-test.sh` with a production target exits non-zero; `build-paths.sh` with a fake `docker` writes the expected file.
7. Run the test on the server after a staging database refresh. Record the results. A missed budget does not fail this task: write the scenario, the measured value and the slowest paths under "Follow-up needed" for the workstream that owns the page or query.

**Acceptance.**
- [ ] The test of step 6 exits 0; `shellcheck` reports nothing.
- [ ] The completion note has the measured 95th percentile for each scenario beside its budget, the error rates, and the memory use of `staging-web` and `mysql` during `peak-mixed`.
- [ ] The staging rate limit override was removed after the run (the check: `compose.sh staging config | grep -c PermitLimit` prints 0).

**Out of scope.** Edge cache behaviour and browser metrics (largest contentful paint and the others are build targets checked by workstream DES). Load on the Api host (a later task of workstream API). Fixing a slow query.

### OPS-024 Operations runbook

- Phase: 1
- Size: M
- Model: senior
- Provides: operations:runbook
- Depends on: milestone:production-live, operations:alerting, operations:staging-protection, operations:log-rotation, operations:secrets
- Locks: none
- Owned paths: `infrastructure/RUNBOOK.md`
- Read first: `docs/06-architecture.md` sections 4.1, 5.2 (step 1, the kill switch), 9, 10 (upgrade path) and 11; `docs/01-decisions.md` sections 3 and 6 (DATA-4); every file under `infrastructure/procedures/`, `infrastructure/monitoring/` and `infrastructure/cloudflare/`; `infrastructure/secrets.md`; this file, "Fixed names"

**Goal.** One document the owner opens when something is wrong or when a routine is due. It is written for one person who did not write the scripts, and every instruction is a command that exists.

**Steps.**
1. `infrastructure/RUNBOOK.md` with these sections, in this order. Each command is copied from a script or procedure that exists; link the procedure instead of repeating it when it is longer than five lines.
   1. **Map**: the diagram of architecture section 1; the fixed names table of this file; where each secret lives (link to `secrets.md`); how to reach the server, Uptime Kuma (SSH tunnel), Grafana Cloud, Sentry and the Cloudflare dashboard.
   2. **Routines**: daily (nothing by hand; what the automatic checks are); weekly (read the dashboard; `check-staging-protection.sh`; `update-origin-lock.sh --status`; review Dependabot pull requests); monthly (read the restore drill result; paste a failed result into an issue; check R2 size and cost; check Grafana Cloud and Sentry quota use; apply pending reboots); quarterly (rotate the staging password and the deploy key; re-read the Cloudflare settings against `infrastructure/cloudflare/README.md`).
   3. **Deploy and rollback**: link to procedure 04 with the two commands inline.
   4. **Alerts**: one subsection per `signal` label of OPS-021 and per Uptime Kuma monitor, with the same name as the alert's runbook annotation. Each has: what it means, first three commands to run, likely causes in order, the fix, when to roll back. Include at least: site down (tell origin from Cloudflare with the inside-network monitor); 5xx share; slow origin; disk used (find the largest directory, check partitions of `price_observations` were dropped by `PartitionMaintenanceJob`, `docker system prune` rules); memory; MySQL connections; connector without success; fresh summaries low; job consecutive failures (`--run-job <Name>` by hand, read `job_runs.error_text`); outbox pending; backup too old; certificate expiry; collector silent.
   5. **Kill switches**: switching off one connector (`Connectors__<ConnectorName>__Enabled=false` in `production.env`, then `compose.sh production up -d worker`, architecture section 5.2); hiding one marketplace from pages (`Connectors__<ConnectorName>__DisplayEnabled=false`, then `web` and `api`); switching off Steam Community Market first on a complaint (DATA-4); pausing the indexation gate (`IndexationGate__Paused=true`); switching off a job (`Jobs__<Name>__Enabled=false`); maintenance mode (what exists today and what does not).
   6. **Incidents**: a secret leaked (rotation order per secret, from `secrets.md`); the server is lost (procedure 08, full restore); the database is corrupt; Cloudflare is down (the `--open` option of the origin lock and DNS-only records, and how to put the lock back); GitHub Actions is down (manual `deploy.sh` on the server with an image already in the registry); a bad migration reached production (fix forward; never edit a merged migration, REPO-4).
   7. **Capacity**: the upgrade path of architecture section 10 in order, with the signal that triggers each step and the setting to change (`innodb_buffer_pool_size` after a resize, with the 40 percent rule).
   8. **Contacts and accounts**: provider consoles and which owner task created each account (identifiers of `docs/tasks/OWN-owner-actions.md`); no passwords, no tokens.
2. Check every command in the document by running it (read-only commands on the server through the check workflow or with the owner; changing commands with `DRY_RUN=1` where the script supports it). List in the completion note any command that could not be run and why.
3. Add a first line to the document: the date it was last checked against the scripts, and the rule that a pull request changing a script under `infrastructure/scripts/` also updates the runbook section that names it.

**Acceptance.**
- [ ] Every `signal` label in `infrastructure/monitoring/grafana/alert-rules.yaml` and every monitor name in `monitors.md` has a subsection with the same name in section 4 of the runbook (a `grep` loop in the completion note shows no missing name).
- [ ] Every script under `infrastructure/scripts/` (tests excluded) is mentioned at least once.
- [ ] The document contains no secret value, no real address and no step that says "as appropriate".

**Out of scope.** The owner checklist `docs/13-owner-checklist.md` and the agent runbook `docs/12-agent-runbook.md` (planning documents). Procedures for the arbitrage application (the CS Arbitrage plan).
