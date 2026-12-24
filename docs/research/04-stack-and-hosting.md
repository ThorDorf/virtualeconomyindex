# 04 — Stack and hosting research for virtualeconomyindex.com

> **Superseded on hosting (2026-12-16).** The owner decided that everything runs on the simply.com Standard Suite with FTP publish and no separate server. `docs/01-decisions.md` sections 0 and 3 are binding; the hosting recommendations below are kept as research only.

Research date: 2026-12-16. Prices exclude VAT unless stated. Conversions assume 1 EUR = 7.46 DKK and 1 USD = about 0.90 EUR (assumption, not a quoted rate).

**Verification legend.** **[V]** = read from the cited page during this session. **[U]** = from prior knowledge (up to mid-2026), not re-checked today because the shared web-fetch budget ran out part-way through. Every [U] number must be re-checked on the vendor page before money is committed. Cost estimates at traffic levels are my own arithmetic, not vendor quotes.

## Headline conclusions

1. The simply.com Standard Suite is shared web hosting. It cannot run the ingestion workers or PostgreSQL, so it is not the production host. Keep it for the domain, email and (optionally) DNS.
2. Run everything on one Linux virtual private server with Docker Compose behind Cloudflare's free plan. ASP.NET Core (Razor Pages) renders pages on demand; Cloudflare caches the HTML.
3. Hetzner's cheap CX and CAX plans could not be ordered between late June and at least October 2026, and Hetzner's own page still shows "Currently not available" today. The realistic Hetzner entry is now about €20 to €36 per month, not €4 to €8. This changes the budget and makes OVHcloud or Contabo worth a look.
4. Target .NET 10 (long-term support). .NET 11 shipped on 10 November 2026 but is a standard-term release whose support ends the same day as .NET 10.
5. PostgreSQL with the TimescaleDB community edition is the one database. Do not keep hourly data for two years: the naive volume is about 26 billion rows.

---

## 1. simply.com Standard Suite

| Item | Finding | Status |
|---|---|---|
| Price | DKK 4.95/month first year, then DKK 129.95/month (DKK 1,559.40/year), including Danish VAT. About €17.40/month at renewal | [V] hosting page; the renewal figure is higher than I expected, confirm in the control panel |
| Platform choice | Each suite is ordered as either PHP (Linux, Apache 2.4) or ASP (Windows, IIS 10) | [V] |
| Resources | 20 GB web space, 2 CPU cores, 1,024 MB memory, 15 PHP threads, 5,000,000 inodes, "unlimited" bandwidth | [V] |
| PHP | 5.6 through 8.6 listed; memory limit 1,024 MB | [V] |
| MySQL | Version 8.4, 5 databases, size listed as unlimited (bounded in practice by fair use) | [V] |
| Microsoft SQL Server | 1 database, 15 GB | [V] |
| PostgreSQL, Redis | Not on Standard. Pro Suite has 2 PostgreSQL databases and 1 Redis instance | [V] |
| Memcached | Not listed on any plan | [V] (absence) |
| SSH | "SSH access" is a row in the feature table; I could not map the value to the Standard column | Partly verified |
| Cron | Two kinds: URL-based from the control panel (HTTP request, normal HTTP timeout, does not follow redirects) and a real `crontab -e` over SSH, PHP hosting only. No minimum interval is documented | [V] |
| Node.js | "Node.js runtime" and "NodeJS / NPM" are listed for PHP suites. This looks like build tooling over SSH, not a hosted long-running Node process | Partly verified |
| Python application hosting | Not mentioned anywhere | [V] (absence) |
| .NET | Windows servers preinstall .NET Framework up to 4.8. Newer .NET "can run through Self-Contained Deployment" under IIS | [V] simply FAQ 842 |
| Subdomains | Unlimited | [V] |
| TLS | Let's Encrypt certificates listed | [V] |
| Email | Unlimited accounts, 8 GB per mailbox | [V] |
| DNS | DNS administration, DNSSEC signing, IPv6 name servers. A DNS API exists at `api.simply.com/2` (the `lego` ACME client ships a "simply" DNS provider) | [V] existence; endpoints not read |
| Use Cloudflare name servers | Standard registrar function; simply.com lets you set external name servers on a domain | [U] confirm in control panel |
| Staging | "WordPress test environments: 1" only | [V] |
| Git deploy | Not mentioned | [V] (absence) |

**Can ASP.NET Core run there?** Technically yes, on the Windows (ASP) variant, as a self-contained deployment under shared IIS. **It should not be our production host**, for four reasons: (a) 1 GB memory and a shared application pool that the host may recycle or idle out (limits not documented); (b) no PostgreSQL or Redis on Standard; (c) deploy is by FTP or IIS Manager, which is poor for command-line agents; (d) choosing ASP means losing the PHP/Linux side.

**Can a long-running background worker run there?** No. There is no supported process manager or container runtime. A hosted service inside an IIS site dies when the application pool recycles. URL cron can trigger short jobs but not a rate-limited poller across 15 markets.

**What it is still good for:**
- Domain registration (already done).
- Mailboxes such as `hello@`, `support@` and `dmarc@` at no extra cost.
- Authoritative DNS, if we choose not to move name servers. I recommend moving name servers to Cloudflare (needed for the free content delivery network and HTML caching) and recreating the mail records (MX, SPF, DKIM) there.
- Optional: a parking page while the real site is built.

**Money note.** If only the domain and DNS are needed after year one, simply.com has an "Only domains" product at DKK 0/month plus the domain fee. Staying on Standard costs about €17/month from year two, which is nearly the price of the server. Decide before renewal; mail could move to a cheaper mailbox provider.

---

## 2. Hosting architectures and cost

### Current limits and prices

**Cloudflare**

| Product | Free | Paid | Status |
|---|---|---|---|
| Pages files per site | 20,000 | 100,000 (needs `PAGES_WRANGLER_MAJOR_VERSION=4`) | [V] |
| Pages builds | 500/month, 1 concurrent, 20-minute timeout | 5,000/month on Pro | [V] |
| Pages max file size | 25 MiB | 25 MiB | [V] |
| Workers static assets | 20,000 files per Worker version | 100,000 files | [V] |
| Workers requests | 100,000/day, 10 ms CPU per request | No daily cap; USD 5/month includes 10 million requests, then USD 0.30 per million | Limits [V]; prices [U] |
| Workers cron triggers | 5 per account | 1,000 | [V] |
| R2 object storage | 10 GB, 1 million class A and 10 million class B operations per month, no egress fee | USD 0.015 per GB-month | [U] |
| D1 (SQLite) | 5 GB total, 5 million rows read and 100,000 rows written per day | 10 GB per database cap | [U] |
| KV | 100,000 reads and 1,000 writes per day | | [U] |
| Cache rules (free plan) | 10 rules; HTML is cached only when a rule says "eligible for cache"; purge by URL, tag or prefix on all plans | | [U] |

**Hetzner Cloud** (Germany/Finland, per month, excluding VAT and IPv4)

| Plan | vCPU / RAM / disk | Before 15 Jun 2026 | From 15 Jun 2026 | Orderable? |
|---|---|---|---|---|
| CX23 (Intel/AMD shared) | 2 / 4 GB / 40 GB | €3.99 | €5.49 | No (checked Sep to Oct 2026) |
| CX33 | 4 / 8 GB / 80 GB | €6.49 | €8.49 (a November article quotes €8.99) | No |
| CX43 | 8 / 16 GB / 160 GB | €11.99 | €15.99 | No |
| CAX11 (Arm) | 2 / 4 GB / 40 GB | €4.49 | €5.99 | No |
| CAX21 | 4 / 8 GB / 80 GB | €7.99 | €10.49 | No |
| CAX31 | 8 / 16 GB / 160 GB | €15.99 | €20.99 | No |
| CPX22 (AMD shared) | 2 / 4 GB / 80 GB | €7.99 | €19.49 | Yes |
| CPX32 | 4 / 8 GB / 160 GB | €13.99 | €35.49 | Yes |
| CPX42 | 8 / 16 GB / 320 GB | €25.49 | €69.49 | Yes |
| CCX13 (dedicated vCPU) | 2 / 8 GB | €15.99 | €42.99 | Yes |

Sources: Hetzner price-adjustment page [V]; availability and add-ons from a third-party tracker dated 20 October 2026 [V, third party]. Add-ons: IPv4 €0.50, volumes €0.0572/GB, snapshots €0.0143/GB, Object Storage €6.49 base plus €0.0087/GB, backups about 20% of server price, 20 TB traffic included.

Today hetzner.com/cloud shows Cost-Optimized "from €5.99, currently not available", Regular Performance "from €5.49" and General Purpose "from €36.99" [V]. The €5.49 Regular Performance entry does not match the June table, so a smaller or new plan may exist. **Check the order form on the day.**

**Alternatives** (Contabo's comparison, 27 November 2026; vendor-authored, so treat as indicative): Contabo Cloud VPS 4 (4 vCPU / 8 GB / 100 GB) €5.24 including VAT on a 24-month term; OVHcloud VPS-2 (4 vCPU / 8 GB / 75 GB NVMe) from USD 8.50; netcup VPS 2000 (8 vCPU / 16 GB) €22.89 including VAT on 24 months. Contabo is known for slower, oversubscribed disks, which matters for a database.

### Architecture comparison

Assumptions: 3 uncached origin requests per page view before caching; with Cloudflare caching 85 to 95% of anonymous HTML is served from the edge. Figures are estimates in euro per month.

| Option | 100 thousand views | 1 million | 10 million | Fit |
|---|---|---|---|---|
| (a) Fully static on Cloudflare Pages / Workers assets + R2 | €0 | €0 to €5 | €5 | **Does not fit.** 20,000 (free) or 100,000 (paid) files is far below 50,000 to 500,000 pages; rebuilding every few minutes is impossible; still needs a server for ingestion and accounts |
| (b) ASP.NET Core on one VPS behind Cloudflare free, HTML cached | €24 to €30 (CPX22 + IPv4 + backups) or about €8 to €12 on OVH/Contabo | €24 to €43 | €43 to €85 (CPX32 or CPX42); split database onto a second server near the top | **Best fit.** One language, one box, predictable bill |
| (c1) Cloudflare Workers + D1/KV/R2 | €5 | €5 | €10 to €25 | Cheap, but TypeScript only, D1 caps at 10 GB so time series does not fit, and .NET workers still need a server |
| (c2) Vercel (Next.js) | €18 (Pro, 1 seat; Hobby forbids commercial use) [U] | €18 to €60 | €150 to €500+ (usage-based, hard to predict) | Poor fit: bill risk with 500,000 crawlable pages, second language |
| (c3) Azure Static Web Apps + Container Apps + managed PostgreSQL | €60 to €110 | €80 to €150 | €250 to €500 | Works with .NET but 3 to 5 times the cost; Azure's managed PostgreSQL offers only the Apache edition of TimescaleDB (no compression) [U] |
| (d) Azure App Service (B1/B2 Linux) + managed PostgreSQL | €45 to €90 | €70 to €130 | €200 to €400 (Premium v3) | Simple deploy, but pricey and workers need "Always On" or a separate plan |

A hybrid is worth keeping in mind: static assets (CSS, JS, images, pre-rendered chart JSON) on R2 or Cloudflare cache, with HTML from the server. That is what option (b) effectively becomes.

**Cloudflare cache design for (b).** Public pages must be identical for every visitor: no per-user HTML and no `Set-Cookie` on public routes. User state (alerts, portfolio, sign-in status) loads through a small script calling `/api/me`. One cache rule marks `GET` requests outside `/account`, `/api` and `/admin` as cacheable; the origin sets `Cache-Control: public, s-maxage=300` on price pages and longer on articles. Purge by tag when an article changes.

---

## 3. Framework for the public site

**.NET status** (Microsoft support policy page, read today) [V]:

| Version | Released | Type | Latest patch | End of support |
|---|---|---|---|---|
| .NET 11 | 10 Nov 2026 | Standard-term | 11.0.1 (8 Dec 2026) | 14 Nov 2028 |
| .NET 10 | 11 Nov 2025 | Long-term | 10.0.16 (8 Dec 2026) | 14 Nov 2028 |
| .NET 9, .NET 8 | | | | Out of support since 10 Nov 2026 |

Yes, .NET 11 has shipped. Both versions end support on the same day. **Recommendation: target `net10.0`.** It has a year of patches behind it, every library supports it, and AI coding models have seen far more .NET 10 material than .NET 11. Plan one upgrade to .NET 12 (long-term, due November 2027).

| Criterion | ASP.NET Core 10 (Razor Pages + output cache) | Astro | Next.js |
|---|---|---|---|
| Pure HTML output | Yes, zero JavaScript unless added | Yes, zero JavaScript by default | Yes, but ships the React runtime and hydration payload |
| Core Web Vitals | Excellent if we keep scripts small; server time hidden by edge cache | Excellent | Good, needs discipline |
| 500,000 pages on demand | Native: render per request, `OutputCache` plus Cloudflare | Needs server mode with Node adapter; static build is not viable at this size | Incremental static regeneration works; best on Vercel |
| Build and deploy | `dotnet publish` to a container; same toolchain as the workers | Separate Node toolchain and container | Separate Node toolchain; self-hosting has caching quirks |
| Shared code with ingestion | Same domain model, same database access code, same tests | None; needs an HTTP API in between | None; needs an HTTP API in between |
| Internationalisation | Built in: `RequestLocalization`, resource files, culture in route (`/da/...`), `hreflang` by hand | Built-in routing helpers | Built-in routing, libraries for strings |
| Command-line testability | `dotnet test`, `WebApplicationFactory` integration tests, Playwright for .NET | Vitest, Playwright | Jest/Vitest, Playwright |
| Fit for a C# operator | Native | Second language to review | Second language to review |

**Recommendation: ASP.NET Core 10 with Razor Pages** for all public pages, Minimal APIs for JSON and the paid API, built-in output caching (in-memory first, Redis later), and response compression left to Cloudflare. Razor Pages over MVC because one page equals one folder entry, which is easier for agents. Razor Pages over Blazor static server rendering because there is no component lifecycle or interactivity mode to get wrong; Blazor is acceptable for the signed-in dashboard only if richer interactivity is wanted later. Use a little vanilla JavaScript or htmx (about 14 kB compressed, BSD licence [U]) for interactive fragments.

**Charts** [U for sizes]:

| Library | Size (min + gzip) | Licence | Notes |
|---|---|---|---|
| TradingView Lightweight Charts 5.x | about 35 kB | Apache 2.0, **requires visible TradingView attribution** (link or the built-in logo option) | Purpose-built for price series, candlesticks, area, volume; best default |
| uPlot | about 20 kB | MIT | Fastest for large line series; plainer look, less built-in interaction |
| Apache ECharts | about 330 kB full, 100 to 150 kB tree-shaken | Apache 2.0 | Use only for heat maps, treemaps and index composition views; lazy-load |

Also render a small inline SVG sparkline and a server-side HTML table of key statistics (current price, 7/30/90-day change, high, low) so crawlers and users without scripts see real data, and load the chart script only when the chart scrolls into view.

---

## 4. Database for price time series

### Storage estimate

100,000 items × 15 markets = 1.5 million series. Hourly for 2 years = 17,520 points each = **26.3 billion rows**.

| Storage approach | Bytes per row (approx.) | Total |
|---|---|---|
| Plain PostgreSQL heap (24-byte tuple header + series id, timestamp, price, volume, listings) | 56 to 60 | about 1.5 TB |
| Plus B-tree index on (series, time) | +25 to 30 | about 2.2 TB |
| TimescaleDB columnar compression (typically 90 to 95%) | 4 to 8 | about 110 to 220 GB |
| ClickHouse MergeTree | 3 to 6 | about 80 to 160 GB |

None of these fits a 40 to 160 GB server disk, and ingest would be about 420 rows per second continuously. So the design must reduce the data, not just compress it:

- **Sparsity.** Most items are not listed on all 15 markets. If 30% of pairs exist, there are about 450,000 series.
- **Write on change.** Skip a snapshot if price and quantity are unchanged since the last one; store a "last seen" timestamp instead.
- **Tiered resolution.** Hot items (top few thousand by volume) every 5 to 15 minutes; the long tail hourly or every few hours.
- **Roll up and drop.**

### Recommended retention and rollup policy

| Tier | Resolution | Keep | Rows at 450,000 series | Compressed size |
|---|---|---|---|---|
| Raw snapshots | As ingested (5 minutes to hourly) | 14 days, compress after 2 days | about 150 to 300 million | 2 to 4 GB |
| Hourly OHLC + volume (continuous aggregate) | 1 hour | 90 days | about 970 million | 6 to 10 GB |
| Daily OHLC + volume (continuous aggregate) | 1 day | Forever | about 164 million per year | 1.5 to 3 GB per year |
| Latest price per series (plain table, updated in place) | Current | Always | 450,000 | under 100 MB |

Total after two years: roughly 15 to 25 GB, comfortable on an 80 GB disk. Daily history kept forever is the durable search and data-product asset; raw ticks are not. Public pages read only the "latest" table and the daily/hourly aggregates, so page queries stay in single-digit milliseconds.

### Engine comparison

| Engine | Verdict |
|---|---|
| **PostgreSQL 17/18 + TimescaleDB community edition** | **Recommended.** One database for users, content, catalogue and time series. Hypertables, columnar compression, continuous aggregates, and retention/compression policies as SQL. Core is Apache 2.0; compression and continuous aggregates are under the Timescale License, free to self-host, forbidden only for reselling as a database service [U]. Use the `timescale/timescaledb` image, not the `-oss` tag. The company is now called TigerData; the extension name is unchanged [U] |
| Plain PostgreSQL + declarative partitioning (+ `pg_partman`) | Viable fallback with zero licence questions. No compression, so 5 to 10 times the disk; rollups by hand with scheduled SQL |
| ClickHouse | Best compression and scan speed, but a second database to operate, wants 8 GB+ of memory, weak at updates. Add only if the paid analytics API outgrows PostgreSQL |
| SQL Server Express | 10 GB per database, about 1.4 GB buffer pool, 4 cores (2022). The 2025 edition reportedly raises the size cap to 50 GB [U]. No native time-series compression at this tier. Not recommended |
| SQLite | Fine for tests and tiny tools; single writer, no concurrent ingestion plus web load. Not for production here |

Use Npgsql with EF Core for relational data (users, items, articles) and raw SQL or Dapper with binary `COPY` for snapshot ingestion.

---

## 5. Background ingestion in .NET

| Concern | Recommendation |
|---|---|
| Host | One **Worker Service** project (`Vei.Ingestion`), generic host, run as its own container. One `BackgroundService` per marketplace so a failing market cannot stall the others |
| Scheduling | **`PeriodicTimer`** inside each service for "poll every N seconds" loops: no dependency, no overlap, trivially testable with `TimeProvider`/`FakeTimeProvider`. Add **Quartz.NET** (Apache 2.0, cron expressions, PostgreSQL job store) only for calendar jobs such as nightly sitemap generation, digest emails and backup verification. **Hangfire** (LGPL core; PostgreSQL storage is a community package) is better for user-triggered queued jobs with a dashboard; not needed at launch |
| Rate limiting | `System.Threading.RateLimiting`: a `TokenBucketRateLimiter` per market (partitioned by host or API key), wrapped in a `DelegatingHandler` on that market's named `HttpClient`. Always honour `Retry-After` and HTTP 429 |
| Resilience | `Microsoft.Extensions.Http.Resilience` (built on Polly 8): `AddStandardResilienceHandler()` gives total timeout, retry with jittered back-off, circuit breaker and per-attempt timeout. Tune per market; do not retry non-idempotent calls |
| Pipeline | Fetch → normalise → `Channel<T>` → batched `COPY` writer. Persist a per-market cursor so restarts resume |
| Local orchestration | **Aspire** (the ".NET" prefix was dropped with version 13.0 in November 2025). Latest verified release: **13.5, 18 August 2026** [V]; a later release may exist. The AppHost starts PostgreSQL, the site, the workers and the dashboard with `aspire run`, and gives agents one command and OpenTelemetry traces locally. Production stays plain Docker Compose; Aspire's Compose publisher can generate a starting file [U] |

---

## 6. Monorepo layout and delivery

```
virtualeconomyindex/
├─ README.md  CLAUDE.md  Directory.Build.props  Directory.Packages.props  global.json
├─ VirtualEconomyIndex.slnx
├─ docs/                      plans, architecture decisions, runbooks, SEO specs
├─ src/
│  ├─ Vei.Web/                public site (Razor Pages + Minimal APIs)
│  ├─ Vei.Ingestion/          worker service, one poller per marketplace
│  ├─ Vei.Domain/             entities, value objects, no dependencies
│  ├─ Vei.Data/               EF Core context, migrations, Timescale SQL
│  ├─ Vei.Markets.*/          one adapter library per marketplace
│  ├─ Vei.ServiceDefaults/    OpenTelemetry, health checks, resilience defaults
│  └─ Vei.AppHost/            Aspire host for local development
├─ apps/
│  └─ other-application/      separately deployed subdomain application
│     ├─ src/  tests/  docs/  own .slnx
├─ tests/                     Vei.*.Tests (xUnit), Vei.Web.E2E (Playwright)
├─ deploy/
│  ├─ compose.yml  compose.staging.yml  Caddyfile
│  └─ scripts/                backup.sh, restore.sh, bootstrap-server.sh
└─ .github/workflows/         ci-web.yml  ci-ingestion.yml  ci-other-application.yml  deploy.yml
```

The other application may reference shared libraries under `src/` but nothing in `src/` may reference `apps/other-application`. Central package management keeps versions aligned.

**GitHub Actions.** One workflow per deployable with `on.push.paths` / `on.pull_request.paths` filters (for example `src/Vei.Web/**`, `src/Vei.Domain/**`, `Directory.Packages.props`). If branch protection requires a check that a path filter skips, use one always-running workflow with `dorny/paths-filter` to gate jobs instead. Steps: restore → build → test (PostgreSQL via Testcontainers or a service container) → `dotnet publish /t:PublishContainer` → push to GitHub Container Registry → SSH to the server → `docker compose pull && docker compose up -d` → smoke-test `/healthz`. Free minutes: 2,000/month for private repositories, unlimited for public [U].

**Reverse proxy.** Caddy over Traefik: a ten-line `Caddyfile`, automatic Let's Encrypt, and easy for agents to reason about. Hosts: `virtualeconomyindex.com`, `www` (redirect), `api.`, `staging.`, and the subdomain of the other application. With Cloudflare proxying, use Cloudflare origin certificates or Caddy's Cloudflare DNS plugin (DNS-01), and firewall the origin to Cloudflare address ranges. If that application is private, put Cloudflare Access (free for up to 50 users [U]) in front of it.

**Preview environments.** Start with one permanent `staging` stack on the same server with its own database. Per-pull-request previews (`pr-123.preview.…` via a wildcard certificate and a Compose project name per pull request) are a later nicety.

**Secrets.** GitHub environment secrets for deploy keys and registry tokens; on the server, a root-only `.env` per stack written by the deploy job; `dotnet user-secrets` or Aspire parameters locally. Never commit keys; add `gitleaks` to continuous integration.

**Backups.** Nightly `pg_dump` (custom format) plus continuous write-ahead-log archiving with pgBackRest or WAL-G to S3-compatible storage. Cloudflare R2 is free up to 10 GB with no egress fee; Hetzner Object Storage has a €6.49 base. Also enable provider snapshots (about 20% surcharge). Run a monthly scripted restore test.

**Monitoring on a budget** [U for tier numbers]: Uptime Kuma self-hosted for uptime and certificate expiry; Grafana Cloud free tier (about 10,000 metric series, 50 GB logs, 50 GB traces, 14-day retention) fed by OpenTelemetry over OTLP straight from .NET; Sentry free Developer plan (about 5,000 errors per month, one user); Cloudflare Web Analytics (free, no cookie) for real-user Core Web Vitals.

---

## 7. Authentication, payments and email

**Authentication.** ASP.NET Core Identity on EF Core/PostgreSQL. Passkey (WebAuthn) support is built into Identity since .NET 10 [U]. Google sign-in with `Microsoft.AspNetCore.Authentication.Google`. Steam uses legacy OpenID 2.0, not OpenID Connect; use `AspNet.Security.OpenId.Steam` from the aspnet-contrib project [U]. Steam returns only a SteamID and no email address, so ask for an email afterwards for alerts. Run Identity on the main domain and keep its cookie off cached public routes.

**Payments from Denmark.**

| Provider | Model | Fees | Notes |
|---|---|---|---|
| **Stripe** | You are the seller | 1.5% + DKK 1.80 standard EEA cards; 2.5% + DKK 1.80 UK cards; Billing 0.7% of subscription volume; Tax Basic 0.5% per transaction [V, stripe.com/dk/pricing] | Lowest cost, best .NET library (`Stripe.net`), hosted Checkout and customer portal. You handle EU VAT (One Stop Shop) yourself, with Stripe Tax calculating |
| Stripe Managed Payments | Stripe is merchant of record | 3.5% per successful transaction [V], on top of processing as I understand it [U] | Removes worldwide sales-tax filing; confirm availability for Danish sellers and for this product category |
| Paddle | Merchant of record | 5% + USD 0.50 [U] | All-in; stricter onboarding |
| Lemon Squeezy | Merchant of record | 5% + USD 0.50 [U] | Owned by Stripe since 2024; direction is toward Stripe Managed Payments, so do not start new here |

Recommendation: Stripe Checkout + Billing + Tax under a Danish CVR-registered business. Consider a merchant of record only if non-EU tax filing becomes a burden. **Risk to check early:** payment providers restrict some businesses adjacent to game-item trading and gambling. A data subscription is normally fine, but describe the business accurately at onboarding and get acceptance before building the paywall.

**Transactional email** [U]: Resend (free 3,000/month, 100/day, official .NET library) for launch; Amazon SES (about USD 0.10 per 1,000) when alert volume grows; Postmark (100/month free, best deliverability reputation, paid from about USD 15); Brevo (300/day free, also marketing). Send from a subdomain such as `mail.virtualeconomyindex.com` with SPF, DKIM and DMARC so alert volume cannot hurt the mailboxes at simply.com.

---

## 8. Site search

| Option | Memory | Typo tolerance | Operations | Verdict |
|---|---|---|---|---|
| PostgreSQL `tsvector` + `pg_trgm` (+ `unaccent`) | None extra | Trigram similarity; adequate for item names | Nothing new to run | **Start here.** 100,000 to 500,000 short names with a GIN trigram index answer in under 20 ms |
| Meilisearch (MIT community edition [U]) | A few hundred MB | Excellent, instant-search feel, facets | One extra container, re-index job | **Upgrade option** when autocomplete quality limits the product |
| Typesense (GPL-3 [U]) | Whole index in memory | Excellent | One extra container | Comparable; less forgiving on a 4 GB server |

---

## Recommended reference architecture

```
                 Visitors, crawlers, API clients
                              │
                   ┌──────────▼───────────┐
                   │  Cloudflare (free)   │  DNS, TLS, CDN, HTML cache rule,
                   │                      │  WAF basics, Web Analytics, R2
                   └──────────┬───────────┘
                              │ origin locked to Cloudflare IP ranges
   ┌──────────────────────────▼───────────────────────────────────┐
   │  One Linux VPS (2-4 vCPU, 4-8 GB, 80-160 GB NVMe)             │
   │  Docker Compose                                               │
   │  ┌────────┐                                                   │
   │  │ Caddy  │─► vei-web        ASP.NET Core 10 Razor Pages +    │
   │  │        │                  Minimal APIs, output cache       │
   │  │        │─► other app      own subdomain, own database      │
   │  │        │─► uptime-kuma    status (behind access control)   │
   │  └────────┘                                                   │
   │   vei-ingestion   Worker Service: per-market pollers,         │
   │                   rate limiter + resilience, COPY writer      │
   │   postgres        PostgreSQL + TimescaleDB (+ pg_trgm)        │
   └───────┬───────────────────────────────┬──────────────────────┘
           │ nightly dump + WAL            │ OTLP
           ▼                               ▼
     Cloudflare R2                Grafana Cloud free, Sentry free

   GitHub monorepo ─► Actions (path filters) ─► GHCR ─► SSH deploy
   simply.com: domain registration + mailboxes
   Stripe (billing)   Resend (alert email)   Google / Steam / passkeys
```

### Monthly cost at launch

| Item | Cost |
|---|---|
| VPS: Hetzner CPX22 €19.49 + IPv4 €0.50 + backups about €3.90 | about €24 (budget alternative: OVHcloud VPS-2 or Contabo, about €8 to €12) |
| Cloudflare free plan, R2 under 10 GB | €0 |
| simply.com Standard Suite | DKK 4.95 (about €0.70) in year one; about €17.40 from year two unless downgraded |
| GitHub, Grafana Cloud, Sentry, Resend free tiers | €0 |
| Stripe | Percentage of revenue only |
| **Total** | **about €25 per month in year one** (as low as €10 on a budget host) |

### Upgrade path

1. **Memory pressure or more than about 1 million views:** resize in place to 8 GB (CPX32, €35.49).
2. **Database contention (ingestion versus page reads):** move PostgreSQL to its own server on a private network; add Redis for a shared output cache.
3. **About 10 million views or an availability requirement:** second web node plus a load balancer, a streaming replica for reads, Cloudflare Pro for better firewall and image handling.
4. **Heavy analytics API:** add ClickHouse fed from PostgreSQL, keeping PostgreSQL as the system of record.
5. **Search quality:** add Meilisearch.

## Open items to verify before committing

- Hetzner plan availability and the "Regular Performance from €5.49" entry on the order form.
- simply.com: renewal price, SSH on Standard, external name servers, and the "Only domains" downgrade.
- Cloudflare Workers, R2, D1 prices and the free-plan cache rule count.
- Whether an Aspire release newer than 13.5 exists.
- Stripe acceptance of the business category; Managed Payments availability in Denmark.
- Free-tier numbers for Resend, Sentry, Grafana Cloud; licence terms of Meilisearch, Typesense and TimescaleDB.

## Sources

Read during this session:
- https://www.simply.com/en/hosting
- https://www.simply.com/en/support/faq/asp/842-mita-net-versioita-tuemme/
- https://www.simply.com/en/support/faq/general/573/
- https://developers.cloudflare.com/pages/platform/limits/index.md
- https://developers.cloudflare.com/workers/platform/limits/index.md
- https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/
- https://www.hetzner.com/cloud
- https://www.bitdoze.com/hetzner-cloud-cost-optimized-plans/ (third party, updated 20 Oct 2026)
- https://contabo.com/blog/hetzner-alternatives/ (vendor comparison, 27 Nov 2026)
- https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- https://devblogs.microsoft.com/aspire/whats-new-aspire-13-5/
- https://stripe.com/dk/pricing

Found by search but not read (budget ran out); use for verification:
- https://www.simply.com/en/docs/api/ and https://api.simply.com/2/doc.json
- https://www.simply.com/en/hosting/prosuite/
- https://www.simply.com/en/support/faq/asp/
- https://developers.cloudflare.com/changelog/post/2026-01-23-pages-file-limit-increase/
- https://github.com/microsoft/aspire/releases
- https://devblogs.microsoft.com/aspire/aspire13/
- https://www.tomshardware.com/tech-industry/hetzner-to-raise-prices-by-up-to-37-percent-from-april-1
- https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/
- https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview
