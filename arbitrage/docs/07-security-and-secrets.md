# 07. Security and secrets

## What went wrong in the legacy repository

According to the code base explanation, the legacy repository contains, in current files or in history: the database password, the SMTP password, the token that starts a trading run, Steam session cookies, a hardcoded Steam session identifier, the Steam identifier, and the owner's billing name and street address. The encrypted Steam Guard file was stored in the same table as its pass key, salt and initialisation vector.

The legacy repository is private, which limits exposure to people and tools with repository access. The values must still be treated as exposed.

## Step 0: rotation checklist for the owner (before anything is deployed)

Only the owner can do these. None requires code.

- [ ] Change the legacy SQL Server database password at simply.com (UnoEuro).
- [ ] Change the SMTP account password.
- [ ] Replace the price fetch token in the legacy configuration, or disable the external scheduler if the legacy application is stopped.
- [ ] In Steam: "Deauthorize all other devices" to invalidate every existing session cookie.
- [ ] In CSFloat: sign out all sessions, and create a new API key on the developer tab for the new application. Do not put it anywhere yet. It is entered on the Credentials page after deployment.
- [ ] Decide open decision O6 (re-link the Steam mobile authenticator). If yes, do it when no trades are pending, because Steam may apply a trade hold after an authenticator change (unverified, V14).
- [ ] Keep the legacy repository private. Do not rewrite its history unless it will be shared: after rotation the old values are useless. Its personal data (name, address) is the remaining reason to rewrite or delete it later. If rewriting: `git filter-repo` on a fresh clone, force push, and ask GitHub Support to purge cached pull request references.

## Rules for the new code

1. **Nothing secret in git.** No real value in `appsettings*.json`, `web.config.template`, workflow files, tests, fixtures or documentation. `appsettings.Production.json` exists only on simply.com, written by the deployment workflow from GitHub secrets.
2. **Never copy from the legacy repository** without reading the file first. `Web.config`, publish profiles and anything under `obj/` or `bin/` are never copied.
3. **Fixtures are scrubbed.** Recorded venue responses have cookies, tokens, Steam identifiers, trade URLs, names and addresses replaced by obvious fakes (`76561190000000000`, `Example Person`).
4. **Secret scanning in continuous integration.** GitHub secret scanning does not cover private personal repositories, so the continuous integration workflow runs `gitleaks` on every pull request and fails on a finding. A pre-commit hook configuration is provided for local use (work package A4).
5. **No secret in logs, emails or pages.** The Credentials page shows only "set on <date>". The HTTP logging handler redacts `Authorization`, `Cookie`, `Set-Cookie`, and query parameters named `key`, `access_token`, `sessionid`. The tick key never appears in a log line, page or e-mail.

## Where each secret lives

| Secret | Location | Set by |
|---|---|---|
| FTP host, user, password and folder | GitHub repository secrets `ARBITRAGE_FTP_*`, environment `arbitrage-production` | Owner, once |
| Database connection string (includes the plan's MySQL password) | GitHub secret `ARBITRAGE_DATABASE_CONNECTION_STRING`, written to `appsettings.Production.json` on simply.com at each deployment | Owner, once |
| Tick key | GitHub secret `ARBITRAGE_TICK_KEY`, same file; also in the simply.com scheduler URL | Owner, once (a long random string) |
| Setup code | GitHub secret `ARBITRAGE_SETUP_CODE`, same file. Useless once the administrator exists | Owner, once |
| Administrator password and one-time password secret | `Administrator` table: password hashed, one-time secret encrypted with Data Protection | Owner, on the setup page |
| Data Protection key ring | `App_Data/keys/` in the application folder on simply.com; never deployed or deleted by the workflow; one offline copy kept by the owner | Created on first start |
| CSFloat API key, Steam account name and password, Steam Guard secrets, Steam refresh and access tokens, billing details if required, SMTP password | `VenueCredential` table, encrypted with Data Protection (purpose string `Arbitrage.VenueCredentials.v1`) | Owner, on the Credentials page |

What this protects against: a copy of the database alone decrypts nothing, and GitHub alone holds no venue credential. What it does not protect against: anyone with the FTP password (or the simply.com Control Panel login) can read both the key ring and the connection string, and so decrypt the venue credentials. Protect the simply.com login with two-factor authentication if simply.com offers it, use a long unique FTP password, and keep risk limits small. This is the price of running on shared hosting.

Local development uses `dotnet user-secrets` for `Arbitrage.Web` and a throwaway database password in `compose.development.yaml`. Development never uses real venue credentials by default: the venue clients are replaced by fixture-backed fakes unless `Venues:UseRealVenues` is set by the developer.

## Administrator access

- One administrator. Cookie authentication without ASP.NET Core Identity: user name and password hash (`PasswordHasher`, PBKDF2) in the `Administrator` table, plus a time-based one-time password (authenticator app) as second factor.
- The login is created on `/Setup`, which works only while no administrator exists and only after the setup code is entered. The page shows a QR code for the authenticator app once.
- No registration page. No password reset page. Reset means deleting the `Administrator` row in the Control Panel's database tool, after which `/Setup` works again with the setup code.
- Cookie: `HttpOnly`, `Secure`, `SameSite=Strict`, 12-hour sliding expiry, name `__Host-Arbitrage`.
- Login and setup attempts are rate limited: 5 per 15 minutes per address, then HTTP 429. Every attempt is written to `AuditLogEntry`.
- A global authorization policy requires authentication on every page except `/Setup`, `/Login`, `/health`, and the two key-protected `/internal/*` addresses.
- Anti-forgery validation on every POST (Razor Pages default; do not disable it anywhere).
- Response headers: `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, a Content Security Policy that allows only same-origin scripts and styles, and `X-Robots-Tag: noindex, nofollow`. A `robots.txt` that disallows everything.
- All scripts and styles are served from the application. No external content delivery network.

## Shared hosting

- The application runs as the plan's application pool identity. It cannot be hardened beyond what simply.com provides; the controls above are what this design adds.
- The tick address is protected only by its key, which travels in the URL because the scheduler cannot send headers. HTTPS hides it in transit, but it may appear in simply.com's own access logs. Someone who learns it can only make ticks run earlier; the lock and the job intervals keep that harmless. Replace the key (GitHub secret plus scheduler URL) if it leaks.
- Outbound requests use a fixed, honest user agent string from configuration.

## Threats specific to this application

| Threat | Mitigation |
|---|---|
| Someone switches trading on or changes limits | Authentication with second factor, POST plus anti-forgery, audit log, alert email on every mode or limit change |
| Database copy leaks | Venue credentials encrypted with keys that are not in the database |
| simply.com account or FTP compromise | Attacker gets the application folder and database, so everything. Limit damage with small risk limits, the Steam wallet maximum, CSFloat withdrawal confirmation by email (a CSFloat account setting, owner to enable), and alerts on unknown orders |
| Malicious or mistaken dependency update | Central package versions, lock files (`RestorePackagesWithLockFile`), updates only through reviewed pull requests |
| Venue response injects content into pages | Razor encodes by default. Never use `Html.Raw` on venue data |
