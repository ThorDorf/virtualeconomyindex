# 07. Security and secrets

## What went wrong in the legacy repository

According to the code base explanation, the legacy repository contains, in current files or in history: the database password, the SMTP password, the token that starts a trading run, Steam session cookies, a hardcoded Steam session identifier, the Steam identifier, and the owner's billing name and street address. The encrypted Steam Guard file was stored in the same table as its pass key, salt and initialisation vector.

The legacy repository is private, which limits exposure to people and tools with repository access. The values must still be treated as exposed.

## Step 0: rotation checklist for the owner (before anything is deployed)

Only the owner can do these. None requires code.

- [ ] Change the SQL Server database password at simply.com.
- [ ] Change the SMTP account password.
- [ ] Replace the price fetch token in the legacy configuration, or disable the external scheduler if the legacy application is stopped.
- [ ] In Steam: "Deauthorize all other devices" to invalidate every existing session cookie.
- [ ] In CSFloat: sign out all sessions, and create a new API key on the developer tab for the new application. Do not put it anywhere yet. It is entered on the Credentials page after deployment.
- [ ] Decide open decision O6 (re-link the Steam mobile authenticator). If yes, do it when no trades are pending, because Steam may apply a trade hold after an authenticator change (unverified, V14).
- [ ] Keep the legacy repository private. Do not rewrite its history unless it will be shared: after rotation the old values are useless. Its personal data (name, address) is the remaining reason to rewrite or delete it later. If rewriting: `git filter-repo` on a fresh clone, force push, and ask GitHub Support to purge cached pull request references.

## Rules for the new code

1. **Nothing secret in git.** No real value in `appsettings*.json`, `compose.yaml`, `Caddyfile`, tests, fixtures or documentation. `deployment/environment.example` lists variable names with the value `replace-me`.
2. **Never copy from the legacy repository** without reading the file first. `Web.config`, publish profiles and anything under `obj/` or `bin/` are never copied.
3. **Fixtures are scrubbed.** Recorded venue responses have cookies, tokens, Steam identifiers, trade URLs, names and addresses replaced by obvious fakes (`76561190000000000`, `Example Person`).
4. **Secret scanning in continuous integration.** GitHub secret scanning does not cover private personal repositories, so the continuous integration workflow runs `gitleaks` on every pull request and fails on a finding. A pre-commit hook configuration is provided for local use (work package A4).
5. **No secret in logs, emails or pages.** The Credentials page shows only "set on <date>". The HTTP logging handler redacts `Authorization`, `Cookie`, `Set-Cookie`, and query parameters named `key`, `access_token`, `sessionid`.

## Where each secret lives

| Secret | Location | Set by |
|---|---|---|
| Database password | Environment variable `ConnectionStrings__Arbitrage` in the server's `/opt/arbitrage/.env` (file mode 600, owned by root) | Owner, once |
| Administrator user name, password hash, one-time password secret | Environment variables `Administrator__*` | Owner, generated with the `hash-password` command of `Arbitrage.Web` (work package H1) |
| SMTP password | Environment variable `Alerts__SmtpPassword` | Owner |
| Data Protection key ring | Docker volume mounted at `/var/lib/arbitrage/keys`, shared read-write by web and worker | Created on first start |
| CSFloat API key, Steam account name and password, Steam Guard secrets, Steam refresh and access tokens, billing details if required | `VenueCredential` table, encrypted with Data Protection (purpose string `Arbitrage.VenueCredentials.v1`) | Owner, on the Credentials page |
| Container registry and server deploy key | GitHub Actions secrets of this repository, environment `arbitrage-production` | Owner |

Why this split: a copy of the database alone, or of the key volume alone, decrypts nothing. Backups of the two are stored separately ([08-hosting-and-deployment.md](08-hosting-and-deployment.md)).

Local development uses `dotnet user-secrets` for the two host projects and a throwaway database password in `compose.development.yaml`. Development never uses real venue credentials by default: the venue clients are replaced by fixture-backed fakes unless `Venues:UseRealVenues` is set by the developer.

## Administrator access

- One administrator. Cookie authentication without ASP.NET Core Identity: user name and password hash (`PasswordHasher`, PBKDF2) from configuration, plus a time-based one-time password as second factor.
- No registration page. No password reset page (reset means replacing the environment variable).
- Cookie: `HttpOnly`, `Secure`, `SameSite=Strict`, 12-hour sliding expiry, name `__Host-Arbitrage`.
- Login attempts are rate limited: 5 per 15 minutes per address, then HTTP 429. Every attempt is written to `AuditLogEntry`.
- A global authorization policy requires authentication on every page except `/Login` and `/Health`.
- Anti-forgery validation on every POST (Razor Pages default; do not disable it anywhere).
- Response headers: `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, a Content Security Policy that allows only same-origin scripts and styles, and `X-Robots-Tag: noindex, nofollow`. A `robots.txt` that disallows everything.
- All scripts and styles are served from the application. No external content delivery network.

## Server hardening

- SSH with keys only, no password login, no root login. Firewall allows inbound 22, 80, 443 only. The database port is not published outside the Docker network.
- Unattended security upgrades enabled.
- Containers run as a non-root user with a read-only root file system, except the key volume.
- The worker has no inbound port.
- Outbound traffic is not restricted (venue addresses change), but both processes use a fixed, honest user agent string from configuration.

## Threats specific to this application

| Threat | Mitigation |
|---|---|
| Someone switches trading on or changes limits | Authentication with second factor, POST plus anti-forgery, audit log, alert email on every mode or limit change |
| Database copy leaks | Venue credentials encrypted with keys that are not in the database |
| Server compromise | Attacker gets everything on the server. Limit damage with small risk limits, the Steam wallet maximum, CSFloat withdrawal confirmation by email (a CSFloat account setting, owner to enable), and alerts on unknown orders |
| Malicious or mistaken dependency update | Central package versions, lock files (`RestorePackagesWithLockFile`), updates only through reviewed pull requests |
| Venue response injects content into pages | Razor encodes by default. Never use `Html.Raw` on venue data |
