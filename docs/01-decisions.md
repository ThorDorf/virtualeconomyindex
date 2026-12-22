# Binding decisions

Date: 2026-12-16. Status: proposed by the planning thread, to be confirmed by the owner in the pull request. Revised the same day after the owner's instructions: "We are 1 person and Claude trying to get some traffic" (keep infrastructure minimal, move fast, break quickly, fix quickly), and "Everything exists under the virtualeconomyindex Standard simply suite I just bought; I just FTP publish" (no separate server). Section 0 governs every other section.

Every other document and every task in this repository must agree with this file. When a document disagrees with this file, this file wins and the document is corrected. A decision is changed only by editing this file in its own pull request.

Each decision has an identifier so tasks can cite it. "Verify" marks a fact that research could not confirm on a primary source; the task that first depends on it must confirm it.

## 0. Minimal first (overrides everything below)

| Id | Decision |
|---|---|
| MIN-1 | Nothing is set up before it is needed by something that already works. No account, service, server, key or payment integration is created "for later". A task that needs an outside service is scheduled in the phase where its feature ships, not before. |
| MIN-2 | One host, one application, one database, one deploy. Everything (this site and the CS Arbitrage application) runs on the owner's simply.com Standard Suite (ASP variant: Windows, IIS). There is no other server, no Docker in production, no SSH, no content delivery network, no staging environment and no separate monitoring service. The site is one ASP.NET Core application that serves pages and `/api/`, and does its background work in short steps when a scheduled URL is called (TECH-4). |
| MIN-3 | Production is the only environment. Unfinished features are hidden behind configuration switches. Every merge to `main` is published to simply.com by FTP within minutes (HOST-5); a bad publish is fixed by reverting the commit, which publishes again. |
| MIN-4 | Launch data sources are those that need no account and no key: the ByMykel catalogue data set, Skinport, White.market and the Steam Community Market at a low request rate (phase 0); Waxpeer, BitSkins and Market.CSGO in phase 1 if their price lists are confirmed keyless. Sources that need a key (CSFloat, DMarket) are added in phase 2, one at a time, when the owner has created the key. Keyless history endpoints are launch sources whatever the phase of the source's price feed (DATA-10): CSFloat's public history graph is imported before the CSFloat key exists. |
| MIN-5 | The owner's work before the first agent starts is about 30 minutes and needs only the simply.com control panel and GitHub: check the suite is the ASP variant and HTTPS is on, change the two leaked passwords, and put six values into GitHub secrets (FTP host, FTP user, FTP password, database user, database password, owner key). After the site answers: one scheduled URL in the simply.com control panel and Search Console. Everything else the owner does comes later, when the feature that needs it is being built. The owner checklist (`docs/13-owner-checklist.md`) says, step by step, when to start agents and on which tasks. |
| MIN-6 | Upgrade paths (Cloudflare, a small separate server for background work, staging, error tracking, uptime monitoring, external backups) are written down in the architecture document and switched on only when a measured problem appears: real traffic, an outage, jobs that no longer fit the scheduled steps, an attack or data loss risk. |

## 1. Positioning

| Id | Decision |
|---|---|
| POS-1 | virtualeconomyindex.com is the neutral index of virtual economies: prices, price history, marketplace comparison and named indexes for virtual items and game currencies, across marketplaces and across games. The structural model is CoinGecko, applied to game items. |
| POS-2 | The site sells nothing and owns no marketplace. Neutrality is the intended difference from the marketplaces that dominate Counter-Strike 2 search results today; whether visitors value it is untested (grade D) and is measured by an experiment. |
| POS-3 | A family of named, documented indexes with a daily close at 00:00 Coordinated Universal Time (first: "VEI CS2 100", "VEI CS2 Case Index", "CS2 listed market capitalisation", which is based on listed supply because no permitted source gives total supply). The reference price of an item is the median of the lowest asks across marketplaces with a current price. Single-game indexes already exist elsewhere (Pricempire, CSMarketCap), so ours must differ by open methodology, free data under an open licence (PROD-6) and, later, the cross-game composite, which nobody publishes. Evidence that an index earns press citations is weak (estimated 30 to 50 percent chance of one citation in 18 months), so indexes are built because they are cheap once prices exist, not as the growth plan. |
| POS-4 | Search is the main source of visits for a neutral data site: comparable neutral databases get 50 to 85 percent of visits from search (csgoskins.gg about 62 percent), and total visits are 1.2 to 2 times organic visits. Only products with strong daily-use features reach 2.5 to 4 times. Retention features are therefore built in the order the validation experiments justify (section 10), not all at once. |
| POS-5 | No money from gambling, case-opening or skin-betting sites: no advertising, no affiliate links, no sponsored content. Promoting unlicensed gambling is a criminal risk in Denmark and endangers advertising networks, payment processors and search trust. |
| POS-6 | Launch vertical is Counter-Strike 2, because the owner knows it and data access is best. It is a small, shrinking and contested market (reachable demand about 4 million searches a month, players down about 23 percent in a year, market value down about 41 percent), so the site must not depend on it. A second vertical is piloted before the end of phase 1 with 300 to 500 pages: trading cards (Magic through Scryfall, subject to its terms), with Old School RuneScape as the fallback. Owner decision of 2026-12-18: further economies are built beside the Counter-Strike 2 core, not after it (breadth and depth at the same time, in one shared task queue in which Counter-Strike 2 phase 0 and 1 work keeps priority). Order of delivery: Old School RuneScape and RuneScape 3, Guild Wars 2, EVE Online, Rust, Dota 2 and Team Fortress 2, then Final Fantasy XIV, Warframe, the full Magic catalogue after the pilot, Path of Exile and Pokémon cards, then the game-currency board. Each economy releases when its pages pass their data-quality rule, in its own cohort, so checkpoint B still measures each vertical separately. The owner may reorder after checkpoint B. |

## 2. Technology

| Id | Decision |
|---|---|
| TECH-1 | Language and runtime: C# on .NET 10 (long-term support, supported until November 2028). Target framework `net10.0`. Nullable reference types enabled, warnings as errors. |
| TECH-2 | Public site: ASP.NET Core Razor Pages, rendered on the server. Every page is complete and usable without JavaScript. No single-page-application framework. No Blazor. |
| TECH-3 | Database: MySQL 8.4 at simply.com, starting from an empty database: `virtualeconomyindex_com_db` on `mysql46.unoeuro.com`, which already exists in the owner's suite. The site reaches it from the same hosting, so no remote access is needed in production. The CS Arbitrage application uses its own database in the same suite (the suite has 5); the two share no tables. Entity Framework Core 10 with Oracle's `MySql.EntityFrameworkCore` provider (version 10.x supports Entity Framework Core 10; Pomelo's latest stable release on 2026-12-16 supported only Entity Framework Core 9; re-verify in the first foundation task). No table partitioning: retention is a batched delete by date. Bulk writes are multi-row `INSERT ... ON DUPLICATE KEY UPDATE` statements of at most 1,000 rows (shared hosting usually disables `LOAD DATA LOCAL INFILE`, which `MySqlBulkCopy` needs; the first data task checks, and `MySqlBulkCopy` may be used only if it works). All times in Coordinated Universal Time. Character set `utf8mb4`, collation `utf8mb4_0900_ai_ci`. Verify the database size and connection limits of the plan in the first foundation task; at launch volume (DATA-2) the data stays under 2 GB. |
| TECH-4 | Background work runs in **steps**, because shared IIS hosting cannot keep a process running: the host stops an idle application and recycles it at times it chooses. Every job (price polling, daily index close, sitemap, retention delete) implements one interface that does a bounded amount of work and saves where it stopped in a `job_state` table. A scheduled URL, `GET /jobs/run?key=<Owner:Key>` (the simply.com URL cron makes a plain GET request), is called every 5 minutes by the simply.com control panel's URL cron (verify the shortest interval it allows; if it is longer, the interval in configuration follows it). Each call takes a database lock (`GET_LOCK`) so two calls never overlap, runs the jobs that are due, stops when `Jobs:StepBudgetSeconds` of the call are used (240, so that a call ends before the next one starts; owner decision of 2026-12-21; it was 45 before, which left all jobs about 9 minutes an hour), and returns a short text summary. Work that is not finished continues at the next call. Consequences, accepted: prices refresh every 5 to 15 minutes, not every few seconds; a recycle in the middle of a step loses at most that step, which the next call repeats, so every write is idempotent; a job that would need more than a few minutes per hour (for example a large backfill) is split into many steps. No `BackgroundService` timers, no Hangfire, no Quartz. `VirtualEconomyIndex.Worker` is a class library of jobs that the web application loads. `System.Threading.RateLimiting` for per-source limits and `Microsoft.Extensions.Http.Resilience` for retries. |
| TECH-5 | Styling: Tailwind CSS 4 built with the Tailwind standalone command-line binary (no Node.js in the build). Design tokens are CSS custom properties. Owner decision of 2026-12-20 (adopting the approved interface concepts, "look like the Apple of this world"): the page follows the visitor's device setting (`data-theme="system"`) unless the visitor chose dark or light; without JavaScript it still follows the device, because the choice is made by a CSS media query, not by script. Both themes are complete and equal. |
| TECH-15 | Visual direction (owner decision of 2026-12-20: "luxurious, professional, clean and perfect data ... it can't look AI"). The site looks like a premium consumer product that presents financial data, in the manner of Apple's own pages, not like a developer dashboard. Rules, each kept because it serves speed, readability or trust: (1) neutral greys with one blue accent; green and red only for gain and loss, always with a sign and an arrow; (2) one self-hosted typeface (Inter, already shipped and close to Apple's own San Francisco; the device system font would show Segoe UI to Windows visitors, nearly the whole audience according to Steam's hardware survey, and would break the metric-matched fallback), set with large, tight headings (display 64 px, page title 48 px on desktop) and 17 px body text, while data tables stay at 14 px with tabular figures; (3) generous white space between sections and a clear hierarchy of one headline, one lead line and one primary action per view; (4) fills instead of outlines: cards are a slightly darker or lighter surface with 12 to 18 px radius and no border or shadow, buttons are pills; (5) a translucent sticky header (backdrop blur, solid fallback where unsupported) with the wordmark set as live text, never as an image whose colour cannot follow the theme; (6) no gradients, glows, textures, stock illustrations, game artwork as decoration or emoji. Everything else stays: every page complete without JavaScript (TECH-2), the CSS budget of 30 KB (TECH-6), the content security policy, contrast of at least 4.5:1 for text and 3:1 for controls in both themes, and principle tests of `docs/09-interface-design-system.md` section 1.1. Token values are in that document, section 2. |
| TECH-6 | Client script: plain ECMAScript modules, one small file per feature, no bundler, no framework. Budget: at most 100 KB compressed first-party script and 30 KB compressed CSS per page. |
| TECH-7 | Charts: sparklines and the default chart are SVG drawn on the server. The interactive chart is TradingView Lightweight Charts (Apache 2.0, attribution kept), vendored into the repository and loaded only when the chart nears the viewport. |
| TECH-8 | Tests: xUnit for unit and integration tests; integration tests use MySQL through Testcontainers or a shared MySQL services container per continuous integration job. A small set of Playwright end-to-end smoke tests (home, one item page, one tool) runs in continuous integration; page tasks add one smoke test each, not a full end-to-end suite. Owner decision of 2026-12-20 ("seriously reconsider the build, tests and CI pipeline ... if everything that is taking our time is absolutely necessary at this stage"): a task ends with build, format check and unit tests passing locally; integration and end-to-end tests run in continuous integration only, and the pull request merges when they pass there. An agent runs an integration test locally only to debug a failure that continuous integration reported. Tests are still written with the code (CLAUDE.md rule 8). |
| TECH-9 | Local development only: Docker Compose (`infrastructure/compose.development.yaml`) starts MySQL on a developer or agent machine, and Testcontainers uses Docker in continuous integration. Docker is never used in production. Aspire is not used. |
| TECH-10 | Site search: a MySQL `FULLTEXT` index with the `ngram` parser on a search-document table, plus prefix matching on names. A dedicated search engine (Meilisearch) is an upgrade path only. |
| TECH-11 | Authentication (phase 2, not before): ASP.NET Core Identity with cookie sessions. Sign-in by email magic link first; Steam OpenID and Google only when their features ship. Passwords are not offered. |
| TECH-12 | All interface text goes through `IStringLocalizer` resource files from the first page, so languages can be added without touching templates. English is the only language for the first six months. |
| TECH-13 | Configuration: every fee, rate limit, threshold, polling interval and feature flag lives in configuration (`appsettings.json` plus environment variables), never in code. Secrets come from environment variables only and are never committed. |
| TECH-14 | Naming: no abbreviated identifiers in code, file names, database objects or prose. Write `marketplaceIdentifier`, not `mktId`. Standard technical acronyms (URL, HTML, CSS, API, JSON, SQL, HTTP, DNS, TLS, SVG) are allowed. In prose, write a term in full the first time it appears in a document. |

## 3. Hosting and domains

| Id | Decision |
|---|---|
| HOST-1 | The host is the owner's simply.com Standard Suite, ASP variant (Windows Server, IIS 10): 2 cores, 1 GB memory, 20 GB web space, 5 MySQL 8.4 databases, Let's Encrypt certificates, URL cron. ASP.NET Core runs there as a self-contained `win-x86` publish (simply.com supports only that runtime identifier) with the default in-process hosting model. The suite has one application pool, and only one application in it may run in process: that is the site. The CS Arbitrage application, in its subdomain folder, runs out of process (its plan, `arbitrage/docs/08-hosting-and-deployment.md`). The whole suite has 1 GB of memory; the arbitrage application targets under 200 MB, so the site keeps its working set under about 600 MB. If the suite turns out to be the PHP variant, the owner asks simply.com support to switch it to ASP before any agent starts (OWN-004). |
| HOST-2 | No Cloudflare at launch (MIN-6). IIS serves the site directly with HTTPS from the control panel's Let's Encrypt certificate. Speed comes from ASP.NET Core output caching in the process (the cache is lost on a recycle, which only costs a slower first request). Public HTML is identical for every visitor so that it can be cached: the session cookie is scoped to `/account`, personal elements load by script from uncached endpoints, and theme and currency are applied on the client (an inline head script prevents a flash; no stored choice means the dark theme and United States dollars). This keeps the Cloudflare upgrade a configuration change later. |
| HOST-3 | Domain, DNS and mailboxes stay at simply.com, where the domain already points at the suite, so the owner adds no DNS records at launch. Search Console is verified with one TXT record in the simply.com DNS panel (OWN-014). |
| HOST-4 | Hostnames: `virtualeconomyindex.com` serves everything public, including the data interface under `/api/` and embeds under `/embed/`; `www` redirects to it with status 301 (a rewrite rule in the site's `web.config`); `arbitrage.virtualeconomyindex.com` is the private CS Arbitrage application, a subdomain of the same suite (planned in `arbitrage/docs/`). No `api` or `staging` subdomains. |
| HOST-5 | Publishing: one GitHub Actions workflow builds and tests every pull request. On every merge to `main` a second workflow runs `dotnet publish -c Release -r win-x86 --self-contained`, writes the secrets from GitHub into the published `web.config` as environment variables, and uploads the result to the suite by FTP over TLS: first `app_offline.htm` (IIS stops the application so its files can be replaced), then the changed files, then deletes `app_offline.htm`. Finally it calls `/health` and fails (GitHub then emails the owner) if the site does not answer within two minutes. The FTP host, user and password are GitHub secrets. Rollback: revert the commit on `main`. Database migrations run at application start. The owner can still publish by hand from Visual Studio (FTP or Web Deploy, self-contained, `win-x86`) if GitHub Actions is down. |
| HOST-6 | Backups: simply.com's own backups of web space and databases (verify how often and for how long in the first operations task and write it in `docs/06-architecture.md`). Price history is the asset; the code is in GitHub. A weekly export of the price history to GitHub or another store is an upgrade (MIN-6). |
| HOST-7 | Monitoring at launch: a health endpoint (`/health`); errors and warnings written to an `application_log` table (there is no console to read on shared hosting; kept 14 days); and a page `/owner/status` behind a configured owner key that shows the last `/jobs/run` call, the last run and backlog of each job, connector health and the latest errors. Measurement: Google Search Console (the only outside account needed at launch) and a first-party page-view counter in the database (no cookies, no third-party script). Sentry, Grafana, uptime monitoring and Bing Webmaster Tools are upgrades (MIN-6). Google Analytics only together with advertising, behind consent. |
| HOST-8 | Two databases in the same suite: the arbitrage application and the public site each have their own MySQL database and user. The site's is `virtualeconomyindex_com_db`. |

## 4. Repository layout and ownership

```
/README.md                     owner-facing entry point
/CLAUDE.md                     rules every coding agent must follow
/docs/                         all planning documents (this folder)
/docs/tasks/                   task backlog, one file per workstream
/docs/tasks/done/              one completion note per finished task
/docs/research/                research reports behind the plans
/site/                         public site solution (this plan)
  VirtualEconomyIndex.slnx
  Directory.Build.props, Directory.Packages.props, .editorconfig
  src/VirtualEconomyIndex.Domain/         entities, value objects, fee and index mathematics; no dependencies
  src/VirtualEconomyIndex.Data/           Entity Framework Core context, migrations, queries
  src/VirtualEconomyIndex.Ingestion/      one folder per data source connector
  src/VirtualEconomyIndex.Worker/         background jobs (class library, run inside the web process)
  src/VirtualEconomyIndex.Web/            the one deployable application: Razor Pages, /api/ endpoints, hosted jobs
  src/VirtualEconomyIndex.Api/            public data endpoints under /api/ (class library mapped by the web host)
  src/VirtualEconomyIndex.Notifications/  email, Telegram, Discord, web push senders
  tests/<Project>.Tests/                  one test project per source project
  tests/VirtualEconomyIndex.EndToEnd/     Playwright tests
/content/                      editorial Markdown: articles, glossary, methodology, marketplace profiles
/infrastructure/               the development Compose file (MySQL for local work), the web.config template, publish notes
/extension/                    browser extension (later phase)
/arbitrage/                    CS Arbitrage application; owned by its own plan; nothing in this plan edits it
/.github/workflows/            build-and-test.yml and deploy.yml
```

| Id | Decision |
|---|---|
| REPO-1 | The top-level folder `arbitrage/` belongs to the CS Arbitrage plan. Tasks in this plan never read or edit it. Both applications are published to the same simply.com suite: the site to the main domain's folder, the arbitrage application to its subdomain's folder, each by its own workflow (`.github/workflows/deploy.yml` for the site, `.github/workflows/arbitrage-*.yml` for arbitrage). The site runs in process and the arbitrage application out of process (HOST-1). simply.com gives one MySQL user for all databases of the suite, so site code never names the arbitrage database. GitHub secret names starting with `ARBITRAGE_` belong to the arbitrage plan. The only other contact point is an optional read-only price export described in the architecture document. |
| REPO-2 | Default branch is `main`. One task is one branch named `task/<task-id>-<short-name>` and one pull request. A pull request merges as soon as continuous integration is green; only tasks marked `Model: senior` also need a review first. Nobody pushes to `main` directly. |
| REPO-3 | Features register themselves. Each feature folder exposes one `IServiceCollection` extension method that the host discovers by assembly scanning, so parallel tasks never edit `Program.cs`. Razor Pages are discovered by file path. Navigation entries, sitemap sections and background jobs are discovered through interfaces, not through a central list. |
| REPO-4 | Database schema changes are serialised. A task that adds an Entity Framework Core migration is marked `schema: yes`, and only one such task may be in progress at a time. The full launch schema is created in the foundation wave so later feature tasks rarely need a migration. |
| REPO-5 | Central package management (`Directory.Packages.props`). A task that needs a new package is marked `packages: yes` and is serialised the same way as schema tasks. |

## 5. URL scheme

Lowercase, hyphenated, trailing slash, no file extensions, no query parameters on indexable pages.

```
/                                              home, all economies
/cs2/                                          game hub
/cs2/{category}/                               item list, for example /cs2/rifles/
/cs2/{category}/{weapon}/                      item list, for example /cs2/rifles/ak-47/
/cs2/items/{item}/                             item page (canonical), for example /cs2/items/ak-47-redline/
/cs2/items/{item}/{variant}/                   variant page, for example /cs2/items/ak-47-redline/stattrak-field-tested/
/cs2/cases/  /cs2/cases/{case}/                container list and detail with expected value
/cs2/collections/  /cs2/collections/{collection}/
/cs2/stickers/  /cs2/agents/  /cs2/charms/ ...  further item classes on the same templates
/cs2/movers/gainers/  /cs2/movers/losers/
/cs2/updates/                                  list of game updates and releases
/cs2/updates/{slug}/                           release pages for new cases, collections and game updates
/cs2/tools/{tool}/                             calculators
/marketplaces/  /marketplaces/{marketplace}/  /marketplaces/{a}-vs-{b}/   (alphabetical order is canonical)
/indexes/  /indexes/{index}/
/currencies/  /currencies/{currency}/          game currencies in real money (later phase)
/statistics/{topic}/                           citation-ready statistics pages
/learn/  /learn/{slug}/                        articles
/glossary/  /glossary/{term}/
/play/{game}/                                  games with market prices, for example /play/higher-or-lower/; rounds use query parameters and are noindex
/methodology/  /methodology/{metric}/
/pricing/  /about/  /press/  /contact/  /authors/{name}/
/legal/{privacy|terms|cookies|affiliate-disclosure|accessibility}/
/cs2/all-items/                                HTML sitemap of released item pages
/methodology/data-sources/                     sources and attribution
/profiles/{name}/                              opt-in public profile (later phase)
/share/{token}/                                public inventory value card, noindex
/go/{marketplace}/                             outbound affiliate redirect with click logging, disallowed in robots.txt
/style-guide/                                  component reference, only when `StyleGuide:Enabled` is true (local development), noindex
/sitemaps/...                                  XML sitemap files
/account/...  /account/sign-in/                noindex
/search/                                       noindex
```

| Id | Decision |
|---|---|
| URL-1 | Game slug for Counter-Strike 2 is `cs2`, because that is what people search for. New games reuse every template under `/{game}/`. |
| URL-2 | One canonical item page per skin lists every variant (exterior, StatTrak, Souvenir). Variant pages exist at their own path from the start but are `noindex, follow` and absent from sitemaps until released by the indexation gate (SEO-2). |
| URL-3 | Prices in HTML and structured data are in United States dollars. The currency selector converts on the client from a cookie and never changes the URL. |
| URL-4 | Sorting, filtering and paging use query parameters; such URLs canonicalise to the bare URL (page numbers self-canonicalise). Filter combinations with no results return status 404. |
| URL-5 | A URL never changes once released. Slugs are stored in the database with a redirect table for renamed items. Items that disappear keep their page with the last known price and history. |
| URL-6 | Languages added later use a path prefix (`/de/`, `/pl/`, `/pt-br/`, `/tr/`, `/ru/`) with `hreflang`; English stays at the root. |

## 6. Data

| Id | Decision |
|---|---|
| DATA-1 | Archive prices from the first day ingestion runs, before most pages exist, and backfill history from every source that publishes it, so that pages are full on launch day and nothing waits for our own archive to grow (owner decision, 2026-12-20: "We want to backfill as much data as possible. We want everything to be ready on launch day. We do not want empty sites and we do not want to wait 30 days."). Backfilled history is stored per source (DATA-10) and labelled by source wherever it is shown (DATA-3). Our own archive takes over day by day from its first daily close. History is what both the paid tier and the indexes are made of. |
| DATA-2 | Storage policy: write an observation only when the price or quantity changed; keep raw observations 14 days, hourly rollups 90 days, daily rollups forever. Expected size: 1 to 2 GB with the launch sources; about 40 GB only at full scale (100,000 items, 15 marketplaces), which is the measured trigger for moving the database to a larger plan or a separate database server (an upgrade, MIN-6). |
| DATA-3 | Every displayed number carries its source marketplace and the time it was observed. Every derived metric has a methodology page. |
| DATA-4 | Source policy: use public data that any visitor can see without logging in, at a request rate the source tolerates, with a descriptive User-Agent: documented endpoints, undocumented public endpoints and data embedded in public pages alike (owner decision on backfill, 2026-12-20: "We want to backfill as much data as possible. We want everything to be ready on launch day. We do not want empty sites and we do not want to wait 30 days."). A source with no licence agreement may be used (owner, 2026-12-20). Not used: endpoints that need a logged-in session or cookie, and Buff163 or YouPin (both need an account). Each connector has a kill switch in configuration and is switched off the same day on a complaint or refusal (DATA-6). The Steam Community Market is the first thing to switch off on a complaint. |
| DATA-5 | The paid tier sells our own derived data: indexes, history, spreads, liquidity scores, alerts and exports. It never resells a third party's raw feed: exports and the API serve our own archive and our derived values, never a source's imported series as such (DATA-10). |
| DATA-6 | The owner emails each marketplace for permission to display prices and for affiliate terms in the first week (templates in section 7 of the data sources and compliance document). Launch does not wait for replies; a complaint or a refusal switches that connector off the same day (DATA-4). |
| DATA-7 | Exchange rates come from the European Central Bank daily reference rates (no key). The connector is switched on at launch and its full history file (`eurofxref-hist.xml`) is imported once, because backfilled series published in euro (the Steam Community Market seen from the host) are converted to United States dollars at the rate of their own day (DATA-10). Prices are stored and shown in United States dollars until the currency selector ships. |
| DATA-8 | Catalogue records that share one `market_hash_name` become one variant, because every launch price source keys on that name (owner decision, 2026-12-17). The first record in source file order owns the variant; later records with the same name add no variant. Finish phases that share a name (Doppler phases) and legacy-model twins therefore share one price page. Separate phase pages may come later. |
| DATA-9 | A connector whose complete snapshot cannot be fetched and read within one `/jobs/run` step (TECH-4) prepares it over several steps (owner decision, 2026-12-19: "Extend the connector contract"). It downloads the source file into its own folder under `App_Data/` and reads it there, saving its position as its resume cursor after every step. While the snapshot is in preparation the polling job writes no observation, delists nothing and records neither a success nor a failure. Only when the preparation reports the snapshot complete does the job apply it as one complete snapshot, delisting included (architecture sections 5.1 and 5.2; task ING-060). The first user is the Scryfall pilot, whose `default_cards` file is about 77 MB gzipped and 594 MB decompressed (EXP-042). |
| DATA-10 | History backfill (owner decision, 2026-12-20: "We want to backfill as much data as possible. We want everything to be ready on launch day. We do not want empty sites and we do not want to wait 30 days."). (1) Sources, in this order, each at its tolerated rate: Skinport `GET /v1/sales/history` (24-hour, 7-day, 30-day and 90-day minimum, maximum, average, median and volume of real sales for every item in one call); the full daily median sale price and volume that the Steam Community Market embeds in each public listing page; CSFloat's public `/api/v1/history/<name>/graph` (about one year of daily average sale price and count); and, for other economies, each game's own history (RuneScape wiki `/timeseries`, EVE ESI market history, Universalis history, warframe.market statistics, MTGJSON price history), plus any further source found or bought later. (2) Storage: daily series in `source_price_daily` and window statistics in `source_sales_statistics`, one row per source, never mixed into `price_observations`. (3) Backcast: for each variant, every day before our archive's first daily close gets a `reference_price_daily` row with `history_basis` `Backcast`, taken from the best imported daily series (Steam median sale, then CSFloat average sale, converted to United States dollars by DATA-7); our own closes have `history_basis` `Archive` and are never overwritten. Charts, changes, highs and lows, liquidity and index values therefore work from launch day, and the chart marks the backcast part with its source ("before {date}: Steam Community Market median sale"). (4) Imported history counts as history for PROD-5 and specification section 2.7. (5) Order of work: the variants of the open and next cohort first, then the rest of the catalogue by market capitalisation. The import runs in 45-second steps (TECH-4); a paid source that the owner buys is a configuration change, not a new design. |

## 7. Search engine optimisation

| Id | Decision |
|---|---|
| SEO-1 | Every programmatic page must show something a visitor cannot get from one marketplace: cross-market comparison, history, spread, liquidity, index membership, or a calculation. Pages that only restate one source's price are not released to the index. |
| SEO-2 | Indexation gate. Every programmatic page has an index state: `Hidden` (404), `NoIndex` (served, `noindex, follow`, not in sitemaps) or `Indexable`. Owner decision of 2026-12-20 ("Everything doesn't have to be complete to work. If we have 6000, why don't we show them already?"): (1) **Visible now.** A page is `Hidden` only when its entity has no data at all (no current price and no daily close of either basis, DATA-10); every other item, variant, container and collection page is served as `NoIndex` from its first evaluation. (2) **Indexable now.** A page becomes `Indexable` as soon as it passes the data-quality rule for its type (PROD-5, with backfilled history counting) and a cohort is open. There is no weekly schedule: cohort 1 opens at the first evaluation after the launch check passes, and each next cohort opens as soon as the previous one is full (`Cohorts:RequireIndexationThreshold` stays available, `false` by default). Cohort sizes are pages added: 300, then 1,500, then 5,000, then 10,000, then 20,000 (cumulative 300, 1,800, 6,800, 16,800, 36,800); the cohorts stay as the measuring instrument for the checkpoints and limit the damage of a bad template. (3) **No waiting for completeness.** A page goes live as soon as its own template and data work; a section whose feature is not built yet is left out, never shown as a placeholder. (4) **No owner commands.** Cohort opening, job reruns and launch checks run from the job runner or a workflow with the repository secrets, never by hand on the owner's machine. Hand-written pages (articles, glossary, methodology, tools, hubs) are an ungated cohort 0. Release-day pages for a new case or collection skip the queue, up to 60 pages per release. Google states that gradual release has no search benefit in itself, so the data-quality rule is the part that matters. Realistic year-one total: 20,000 to 50,000 indexable pages. |
| SEO-3 | The site goes live with a small set of excellent pages as early as possible so the domain starts ageing and measurement starts. Evidence-based expectation: 25 to 45 percent chance of 3,000 organic visits a month by month 9. Artificial intelligence overviews now appear on roughly 80 percent of non-branded queries, and click-through at positions 3 to 8 is about 1 to 3 percent; every traffic estimate uses the click-through table in the evidence document. |
| SEO-4 | Structured data: `BreadcrumbList`, `Organization`, `WebSite`, `Article`, and `Product` with `AggregateOffer` on variant pages only (one product per page; Google does not allow one `AggregateOffer` across variants, so the multi-variant item page carries no `Product` markup); `ItemList`, `DefinedTerm`, `Dataset` and `ProfilePage` where the search playbook specifies them. Test `Product` on cases with a small batch first, because Google's restricted list for product snippets names gambling-related products and weapons, and a price rich result is a bonus that no forecast may depend on. No `FAQPage` markup (rich result retired in May 2026). |
| SEO-5 | Sitemaps: at most 10,000 URLs per file, one file set per page type and cohort, accurate `lastmod`. IndexNow pings for Bing and others on publish and significant change. |
| SEO-6 | Retrieval crawlers and training crawlers of artificial intelligence assistants are allowed in `robots.txt`. No `llms.txt` work. |
| SEO-7 | Page classes that stay click-heavy under artificial intelligence answers get priority: live prices, tools and calculators, indexes, release pages. Pure informational articles support them and earn links; they are not the traffic plan. |
| SEO-8 | Crawler statistics are recorded inside the application (owner decision, 2026-12-19: "Record crawler hits in the app"). simply.com lets the owner view or download the web server log files only from the control panel, never from the web space (simply.com support article "PHP error messages, logs and log files", https://www.simply.com/en/support/faq/php/333-php-error-messages-logs-and-log-files/, verified 2026-12-19), so the application cannot read IIS access logs and `CrawlerLogAnalysisJob` is removed. A request whose user agent names a crawler of the one shared list `CrawlerLogs:Crawlers` is verified off the request path (reverse DNS or published address ranges, cached) and added to the daily counts of `crawler_hits_daily` and to `page_index_states.last_crawled_at_utc`, buffered in memory and flushed in the background so that no page request waits on the database (architecture section 9.7; tasks DAT-087, SEO-038 and SEO-039). The same list is the one the crawler request log (SEO-036), the page-view counter (WEB-057) and the validation counter use. |

## 8. Product tiers and money

| Id | Decision |
|---|---|
| MON-1 | Free tier: all current prices, all tools, all indexes, 90 days of history, 50 alerts on every channel, one watchlist of 200 entries, three portfolios, advertising shown. A competitor gives alerts and portfolios away without limit, so these are acquisition features, not paid features. |
| MON-2 | Plus: 5.99 euro or 6.99 United States dollars per month, 49 euro or 59 dollars per year: no advertising, full history, 500 alerts, unlimited portfolios, CSV export. Pro: 24 euro or 29 dollars per month, 228 euro or 279 dollars per year: everything in Plus, 5,000 alerts, commercial API access, webhooks, bulk export. Metered API plans above Pro at 49, 199 and 499 euro (59, 229 and 579 dollars), with hard limits and no overage billing at launch. No free trial; 14-day refund. All prices and the split of features between tiers are hypotheses: comparable data access sells for 120 to 240 dollars a month elsewhere, so Pro may be underpriced and Plus may be too weak. The pricing experiment measures this in parallel; billing is built in phase 3 at the prices above unless the owner changes this row first. Plan and price identifiers live in configuration so they can change without code. |
| MON-3 | Payments go through a merchant of record so that the provider handles value added tax. Provider: Polar, with Paddle as the fallback (terms to verify before integration; see the monetisation plan). |
| MON-4 | Advertising slots are reserved in every template from the first release with fixed heights, but stay empty until traffic justifies a network. Order: no advertising until the first cohorts are indexed, then Google AdSense, then NitroPay at 100,000 monthly page views, then a split test against Playwire and Venatus. No advertising on account, pricing, legal or checkout pages, inside tables, or above a calculator on mobile. |
| MON-5 | Affiliate links to marketplaces are labelled at the link and never change the ordering of a comparison table. Ordering is by price unless the visitor sorts otherwise. |
| MON-6 | A consent management platform certified by Google, with Consent Mode version 2, is in place before any advertising or Google Analytics tag loads. Choice: Google Privacy and messaging, with CookieYes as the fallback. |
| MON-7 | An advertising slot is rendered by the server only when it is enabled in configuration for that page type. A disabled slot takes no space. Because public HTML is identical for every visitor (HOST-2), subscribers are handled on the client without a layout shift: sign-in sets a readable marker cookie `advertising-free=1` for Plus and Pro accounts, and the inline head script turns it into an attribute on the root element that hides every slot with CSS before first paint. An enabled slot always reserves its fixed height and shows a house promotion when no network fills it, so layout never shifts. |

## 9. Product rules that several documents share

| Id | Decision |
|---|---|
| PROD-1 | The marketplace comparison table is ordered by total buyer price (lowest ask plus that marketplace's buyer fee from configuration), ascending. It shows both the listed ask and the total. Affiliate status never affects order (MON-5). |
| PROD-2 | Steam Community Market prices count in the reference price whenever the Steam connector is enabled for display. |
| PROD-3 | Reference prices are recalculated every 5 minutes. Index values are calculated hourly and closed daily at 00:00 Coordinated Universal Time, to two decimals, base 1,000. |
| PROD-4 | Two separate outlier rules: at ingestion an observation more than 10 times away from the last reference price is rejected and logged; in the reference price calculation an ask more than 2 times away from the median is excluded. |
| PROD-5 | An item or variant page needs at least 3 marketplaces with a current price and at least 30 days of history to be eligible for the index. "Current" means observed within 6 hours; a price older than 72 hours is expired and not shown as a price. History is our own archive, backfilled history (DATA-10), or both: a `reference_price_daily` row of either basis counts as a day, and a source's published 30-day window statistics count as 30 days for a variant that has no daily series yet (owner decision, 2026-12-20). |
| PROD-6 | Index values, daily closes and a monthly open dataset of daily aggregates are free to quote and embed with attribution (Creative Commons Attribution 4.0). What is sold is depth and convenience: full intraday history, bulk export, commercial API volume, webhooks and custom reports (DATA-5). |
| PROD-7 | Text drafted by a model may be published as soon as the automated content validation passes (owner decision of 2026-12-20: "Publish all now, review after"). The senior-model review against the content checklist (CNT-066) and, for legal pages, the owner's legal review (CNT-009, OWN-018) follow after publication and land as edits; a page found wrong in review is corrected or set back to draft the same day. The owner approves each batch by its merge. |
| PROD-8 | Query-string range values are written in full (`7-days`, `30-days`, `24-hours`). The label "UTC" and the API key prefix `vei_` are allowed exceptions to TECH-14. API limits are counted per day. |
| PROD-9 | Transactional email (magic links, alerts) is sent through Resend, with Amazon Simple Email Service as the fallback (verify free-tier limits before integration). |
| PROD-10 | Upgrade prompt placements are defined only in section 6.4 of the monetisation plan. |

## 10. Phases

| Phase | Name | Target window | Exit condition |
|---|---|---|---|
| 0 | Live | weeks 1 to 2 | Within the first days: the domain serves a first page from simply.com and every merge publishes. By the end of week 2: the domain serves the site; prices from the keyless launch sources are archiving; a first set of Counter-Strike 2 item pages and the Steam Market fee calculator are live; sitemap submitted to Search Console |
| 1 | Counter-Strike 2 core and early breadth | weeks 2 to 6 | Item, variant, case, collection, list, marketplace, index, movers, tool, article and glossary pages live; cohorts opening weekly; second-vertical pilot of 300 to 500 pages released. Beside it (owner decision of 2026-12-18, POS-6): source verification, connectors, game rows and archiving of further economies, each released when its data-quality rule passes; these do not hold up the phase 1 exit |
| 2 | Retention and distribution | weeks 7 to 14 | Email sign-in, watchlists, alerts, inventory tracking with the value card, newsletter, weekly email, automated social posts, bots, statistics pages; keyed data sources added one at a time; game-currency board and cross-game composite index |
| 3 | Money and reach | months 4 to 6 | Consent platform and advertising once traffic justifies it, subscriptions, public data interface tiers, embeddable widgets, browser extension |
| 4 | Languages and remaining economies | months 7 to 9 | First translated languages; any economy of POS-6 not yet released |
| 5 | Scale | months 10 to 18 | Further economies beyond POS-6, annual report, Russian; infrastructure upgrades as measured problems require |

## 11. Evidence, forecast and validation gates

The first forecast in this plan was a guess. An evidence review (documents `docs/research/08` to `10`, summarised in `docs/14-assumptions-evidence-and-validation.md`) replaced it. These decisions follow from it.

| Id | Decision |
|---|---|
| EVD-1 | Planning forecast, monthly visits, as 10th percentile / median / 90th percentile of a bottom-up model: month 6: 1,800 / 7,000 / 19,900; month 12: 5,400 / 20,200 / 51,800; month 18: 12,700 / 46,600 / 112,900; month 24: 20,800 / 77,600 / 193,000. The model rests on only 16 measured keyword volumes and on judgement for ranking share, so its first inputs are replaced with measured data at gate A. No document may state a higher expectation without citing new evidence. |
| EVD-2 | Every assumption the plan depends on is listed in the assumption register with an evidence grade (A official or measured, B large study, C case studies or vendor data, D judgement), a probability range and, for grades C and D, the cheapest experiment that would settle it with a numeric pass or fail threshold. |
| EVD-3 | Owner decision of 2026-12-16: build everything as planned. No feature waits for an experiment. Alert channels, inventory tracking, the browser extension, bots, automated social posting, the paid tiers, translation and the full Counter-Strike 2 catalogue are built in their phases regardless of test results. The experiments still run, as measurement only: they tell the owner what is working and where to put effort next. Wherever another document says a feature is "conditional on its demand test", read it as "built in its phase; the test is informational". |
| EVD-4 | Checkpoint A (optional, owner's choice): one month of a keyword tool, the export listed in the evidence document, and a model re-run. It does not block anything. |
| EVD-5 | Checkpoint B (90 days after the first release, and again at 180 days): measured indexation share, share of indexed pages with impressions, median position and click-through by page type and by vertical, compared with the thresholds in the validation document. It is a review, not a stop: the owner uses it to choose which vertical gets the next effort. |
| EVD-6 | Checkpoint C (rolling): each retention and revenue feature has a demand measurement with a threshold in the validation document. The result is recorded in the register and does not block the feature (EVD-3). |
| EVD-7 | Workstream VAL owns the experiments, the measurement queries and the register. Its tasks run before or alongside the features they test. |

## 12. Workstreams

Each task belongs to one workstream. A workstream owns paths; a task may edit only its own files inside those paths.

| Code | Workstream | Owns |
|---|---|---|
| FND | Foundation | `site/` skeleton files, `.github/`, `CLAUDE.md`, build configuration |
| DAT | Data platform | `site/src/VirtualEconomyIndex.Domain/`, `site/src/VirtualEconomyIndex.Data/` |
| ING | Ingestion and calculation | `site/src/VirtualEconomyIndex.Ingestion/`, `site/src/VirtualEconomyIndex.Worker/` |
| DES | Design system | `site/src/VirtualEconomyIndex.Web/Styles/`, `.../Pages/Shared/`, `.../Components/`, `.../wwwroot/` |
| WEB | Pages | `site/src/VirtualEconomyIndex.Web/Pages/<area>/`, one area per task |
| TLS | Tools (calculators) | `site/src/VirtualEconomyIndex.Web/Pages/Tools/`, `site/src/VirtualEconomyIndex.Domain/Calculators/` |
| SEO | Search engine optimisation plumbing | `site/src/VirtualEconomyIndex.Web/Seo/` |
| ACC | Accounts and retention | `site/src/VirtualEconomyIndex.Web/Pages/Account/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/`, `site/src/VirtualEconomyIndex.Notifications/` |
| MON | Monetisation | `site/src/VirtualEconomyIndex.Web/Features/Advertising/`, `.../Features/Consent/`, `.../Features/Billing/`, `.../Features/Affiliates/` |
| API | Public API and embeds | `site/src/VirtualEconomyIndex.Api/` |
| CNT | Content | `content/` |
| GRO | Growth and distribution | `site/src/VirtualEconomyIndex.Worker/Distribution/`, `extension/`, `content/press/` |
| OPS | Operations | `infrastructure/`, `.github/workflows/` |
| EXP | Expansion to new economies | new connector and content folders per game |
| VAL | Validation experiments and the assumption register | `docs/14-assumptions-evidence-and-validation.md`, `docs/validation/`, `site/src/VirtualEconomyIndex.Web/Features/Validation/` |
| OWN | Owner actions | nothing in the repository; things only the owner can do |

Task identifiers are `<code>-<three digits>`, for example `ING-014`. The task format is in `docs/tasks/README.md`. The rules for running tasks in parallel are in `docs/11-parallel-work-plan.md`.
