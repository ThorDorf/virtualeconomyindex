# 08. Hosting and deployment

Depends on open decisions O1 (host) and O2 (where MySQL runs). Written for the recommended options. Prices from web research on 2026-12-16, excluding value added tax.

## Why not simply.com shared hosting

Facts read from simply.com's own support pages on 2026-12-16:

- Only .NET Framework up to 4.8 is installed. Modern .NET runs only as a 32-bit self-contained deployment.
- One application pool per hosting plan. A second ASP.NET Core application must run out of process, and the setting must be redone after each deployment.
- Scheduled tasks exist only for PHP hosting. ASP hosting has a URL-calling scheduler bound by the HTTP timeout.
- Idle timeout and recycling behaviour are not documented.
- 1 GB of memory, shared with the public site.

A worker that runs more than 10 minutes every 15 minutes and must not be interrupted cannot run reliably there. The public site can stay on simply.com. The arbitrage subdomain points elsewhere with a DNS record, which simply.com supports.

## Target

One virtual server, recommended Hetzner Cloud `CX23` (2 virtual processors, 4 GB memory, 40 GB disk, about 6 euro per month with an IPv4 address) in a European location, Ubuntu long-term support release, Docker Engine with the Compose plugin.

```
Internet ──443──> caddy ──> web:8080
                            worker   (no inbound port)
                            mysql:3306 (Docker network only)
volumes: mysql-data, data-protection-keys, caddy-data
```

### deployment/compose.yaml (to be written in work package I2)

| Service | Image | Notes |
|---|---|---|
| `caddy` | `caddy:2` | Ports 80 and 443. Automatic certificates. `Caddyfile` proxies `{$PUBLIC_HOST_NAME}` to `web:8080` and sets the security headers |
| `web` | `ghcr.io/thordorf/virtualeconomyindex-arbitrage-web:<tag>` | Environment from `.env`. Mounts the key volume. Health check `GET /Health` |
| `worker` | `ghcr.io/thordorf/virtualeconomyindex-arbitrage-worker:<tag>` | Same environment and key volume. `stop_grace_period: 90s` |
| `migrate` | Same image as worker, command `migrate` | Runs the Entity Framework Core migration bundle once and exits. `web` and `worker` depend on its successful completion |
| `mysql` | `mysql:8.4` | Volume `mysql-data`. Passwords from `.env`. Not published to the host. Started with `--character-set-server=utf8mb4` and `--default-time-zone=+00:00`. Omitted when O2 selects the simply.com database |

All services: `restart: unless-stopped` (except `migrate`), memory limits (web 512 MB, worker 768 MB, mysql 1 GB), log rotation (`max-size: 20m`, `max-file: 5`).

### Container images

Multi-stage Dockerfiles: build with `mcr.microsoft.com/dotnet/sdk:10.0`, run on `mcr.microsoft.com/dotnet/aspnet:10.0` (web) and `mcr.microsoft.com/dotnet/runtime:10.0` (worker), non-root user, invariant globalization **off** (money parsing needs cultures; install ICU or use the non-chiseled image). The build context is `arbitrage/`.

## Sharing the server with the public site

The site plan (root `docs/`) proposes the same kind of server for the public site. One server can carry both, with these boundaries:

- One MySQL container may serve both, with two databases and two users. The arbitrage user has rights only on the arbitrage database, and the site user has none on it.
- One Caddy instance may serve both host names. The arbitrage host name gets its own site block that proxies only to `web`.
- The site plan owns the root `infrastructure/` folder. If the shared layout is chosen, the arbitrage services and site block are added there by the site's work, copying from `arbitrage/deployment/`, and `arbitrage/deployment/compose.yaml` remains the stand-alone variant.
- The key volume, the `.env` values and the container images of the arbitrage area are never mounted into or readable by site containers.

Trade-off: a shared server is cheaper, but a traffic spike or compromise of the public site then touches the machine that holds trading credentials. Recommended: separate servers once real money is traded at scale; shared is acceptable while limits are small.

## Subdomain

At simply.com DNS for `virtualeconomyindex.com`: one `A` record `arbitrage` pointing to the server's IPv4 address (and `AAAA` if IPv6 is used). Do **not** create the subdomain under Website > Subdomains at simply.com, because that maps it to a folder on the shared host.

Caddy obtains the certificate on first start once the record resolves. Every certificate is listed in public certificate transparency logs, so the host name is discoverable (see open decision O3).

## Continuous integration: `.github/workflows/arbitrage-continuous-integration.yml`

Trigger: pull requests and pushes to `main` with path filter `arbitrage/**` and the workflow file itself. Working directory `arbitrage`.

Steps:

1. `actions/checkout`.
2. `actions/setup-dotnet@v6` with `global-json-file: arbitrage/global.json`.
3. `dotnet restore --locked-mode`.
4. `dotnet build --no-restore --configuration Release` (warnings are errors).
5. `dotnet format --verify-no-changes`.
6. `dotnet test --no-build --configuration Release` (Testcontainers starts MySQL 8.4 on the runner).
7. `gitleaks` scan of the pull request range.
8. Build both Docker images without pushing, to prove the Dockerfiles work.

## Deployment: `.github/workflows/arbitrage-deploy.yml`

Trigger: manual (`workflow_dispatch`) with a required confirmation input, and on tags `arbitrage-v*`. Uses the GitHub environment `arbitrage-production` with the owner as required reviewer, so nothing deploys without approval.

Steps:

1. Run the continuous integration job.
2. Build and push both images to the GitHub container registry, tagged with the commit hash and the version tag.
3. Over SSH (deploy key from environment secrets, host key pinned): copy `compose.yaml` and `Caddyfile` to `/opt/arbitrage/`, write the image tag to `/opt/arbitrage/.image-tag`, run `docker compose pull` and `docker compose up -d --remove-orphans`.
4. Wait for `/Health` to answer and for the worker to log `started`. On failure, redeploy the previous tag and fail the job.

The `.env` file on the server is created by the owner by hand once and is never written by the workflow.

If O2 selects the simply.com database, the connection string in `.env` points there, the `mysql` service and the backup container's source change accordingly, and verification item V19 must be ticked first.

Stopping the worker mid-run is safe by design: orders are persisted before submission and the reconciler resolves anything left `Planned` or `OutcomeUnknown` (see [02-target-architecture.md](02-target-architecture.md)).

## Database migrations

- Created with `dotnet ef migrations add <Name> --project source/Arbitrage.Infrastructure --startup-project source/Arbitrage.Worker`.
- Applied in production only by the `migrate` service. `web` and `worker` never call `Database.Migrate()` at startup.
- Every migration must be backward compatible with the previous application version for one release (add columns as nullable or with defaults, remove in a later release), so a rollback of the images does not need a schema rollback.

## Backups

- Nightly `mysqldump --single-transaction` by a small scheduled container, compressed, encrypted with `age` to a public key whose private key the owner keeps offline, uploaded to object storage (any S3-compatible bucket). Keep 14 daily and 6 monthly.
- The Data Protection key volume is backed up separately, once after creation and after each key rotation (every 90 days by default), to a different location from the database backups.
- Restore is rehearsed once before going live (work package I5): new server, restore both, start in `Observe` mode, confirm credentials decrypt.

## Monitoring

- External uptime check on `https://<host>/Health` (any free monitor).
- The worker writes a `WorkerHeartbeat` row per hosted service. The Overview page shows a warning when one is older than twice its interval. The web process sends an alert email when a heartbeat is older than three times its interval, so a dead worker is noticed.
- Disk usage alert at 80%.

## Local development

`docker compose -f deployment/compose.development.yaml up -d` starts MySQL only. `dotnet run --project source/Arbitrage.Worker` and `dotnet run --project source/Arbitrage.Web` use fixture-backed fake venues by default. `arbitrage/docs` plus a `CONTRIBUTING.md` (work package A1) describe this in five commands.

## Cutover from the legacy application

1. New system runs in `Observe` for at least 3 days, then `DryRun` for at least 7 days, in parallel with the legacy application. The new system writes nothing to a venue in those modes (rule zero in [06-trading-engine.md](06-trading-engine.md)) and adopts the legacy application's activity as `Information`. The two never both trade.
2. Compare dry-run plans with what the legacy application did and with the hand-checked rates.
3. On cutover day: switch the legacy executor off on its Settings page, wait for its open orders to settle, cancel leftover Steam buy orders and CSFloat listings by hand, disable the external scheduler that calls the legacy URL.
4. Run `seed-inventory --resynchronize`, check the Inventory page against Steam by eye.
5. Enter roles, targets and small limits. Switch to `Live`.
6. After 14 days of clean reconciliation: take a final backup of the legacy database for the record (nothing is imported from it), take the legacy site offline, archive the legacy repository (read-only).
