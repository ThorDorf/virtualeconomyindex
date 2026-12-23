# ACC: Accounts and retention

## Purpose

This workstream builds everything a signed-in visitor uses: sign-in without passwords (decision TECH-11), the session that never touches public pages (HOST-2), the personal-state endpoint and script, the watchlist, price alerts with their evaluation and delivery, the notification outbox and its senders, the Steam inventory import, portfolios with daily valuation and the shareable value card, the account pages, data export, account deletion and the retention emails. The specification is `docs/02-product-specification.md` sections 3.22, 5.5 and 6, `docs/06-architecture.md` sections 3.6, 3.8, 3.9, 4.2 and 7, `docs/07-data-model.md` sections 2.5 and 7, `docs/04-traffic-growth-and-retention-playbook.md` section 4 and `docs/08-data-sources-and-compliance.md` section 8. Binding decisions are in `docs/01-decisions.md`; where another document disagrees with it, the decisions file wins.

**Validation gate (decisions EVD-3 and EVD-6, gate C).** Email sign-in, Steam and Google sign-in, the watchlist, email alerts and a basic inventory import are unconditional. Everything else that is expensive waits for its demand test, expressed as a dependency that workstream VAL provides when the test passes:

| Dependency | Tasks that wait for it |
|---|---|
| `feature:validation-alert-channels-passed` | ACC-047 (link tokens), ACC-048 (Telegram), ACC-049 (Discord), ACC-050 (web push) |
| `feature:validation-inventory-tracking-passed` | ACC-042 (daily re-import), ACC-043 (value card), ACC-044 (daily valuation), ACC-045 (manual holdings) |
| `feature:validation-weekly-email-passed` | ACC-051 (weekly personal summary), ACC-052 (welcome series), ACC-053 (re-engagement) |

A task whose test failed is not built; the register records the result.

## Owned paths

| Path | Use |
|---|---|
| `site/src/VirtualEconomyIndex.Web/Pages/Account/` | Razor Pages under `/account/`, one sub-folder per area |
| `site/src/VirtualEconomyIndex.Web/Features/Accounts/` | Services, endpoints and options, one sub-folder per feature |
| `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/` | Interface text, mirrored paths |
| `site/src/VirtualEconomyIndex.Web/Configuration/Web.Accounts*.json` | Configuration fragments of this workstream |
| `site/src/VirtualEconomyIndex.Notifications/` | The whole Notifications project: `Shared/`, `Channels/<ChannelName>/`, `Templates/<TemplateName>/`, `Configuration/` |
| `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Notifications/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Portfolios/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/` | Background jobs, one sub-folder per job or rule set |
| `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<JobName>.json` | One fragment per job of this workstream (the folder belongs to ING; only the files named in a task are ours) |
| `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Notifications/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Portfolios/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/` | Tests, mirrored |

Named exceptions outside these folders, each owned by exactly one task:

| Path | Task | Why |
|---|---|---|
| `site/src/VirtualEconomyIndex.Data/AccountServices/` and `site/tests/VirtualEconomyIndex.Data.Tests/AccountServices/` | ACC-005, ACC-031, ACC-036 (one sub-folder each) | Code that both `web` and `worker` must call. `Web` may not reference `Notifications` or `Worker` (architecture section 2.1), so the outbox writer, the deletion service and the inventory request service live in the one project both reference |
| `site/src/VirtualEconomyIndex.Ingestion/SteamInventory/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamInventory.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/SteamInventory/` | ACC-035 | Architecture section 4.2 places the Steam inventory client in the Ingestion project |
| `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/account-state.js`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_AccountStateScript.cshtml` | ACC-016 | The script the design system delegates to this workstream (`DES-021`) |
| `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/account-push.js` | ACC-050 | Web push subscription script |
| `site/src/VirtualEconomyIndex.Web/Pages/Share/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Share/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Share/` | ACC-043 | The public value card page of decisions section 5 |
| `site/Directory.Packages.props` and the project files named in the task | ACC-001, ACC-050 | Under the `packages` lock |

Not covered here: `/account/billing/` and the subscription-backed entitlement service (workstream MON), the Pro webhook channel (MON), `/account/owner/` review pages (the workstreams whose data they show), the weekly newsletter issue, its confirmation email and the daily digest (workstream GRO), the inventory value tool page (`TLS-016`).

## Conventions for every ACC task

Every task lists this section under "Read first" and states only what is specific to it.

1. **Folders and names.** One feature is one folder; one public type per file; file name equals type name; no abbreviated identifiers (TECH-14). Namespaces equal the project name plus the folder path. Tests mirror the source folder in the matching test project.
2. **Registration (REPO-3).** Each feature folder has `<FeatureName>ServiceCollectionExtensions.cs` with `Add<FeatureName>(this IServiceCollection services, IConfiguration configuration)` and `<FeatureName>Module.cs` (an `IFeatureModule`). Endpoints that are not Razor Pages are mapped by an `IEndpointModule` in the same folder. No task edits `Program.cs`, a layout, `appsettings.json` or another task's files.
3. **Jobs.** A job lives in its own folder with `<JobName>.cs` (`IBackgroundJob`, `Name` equals the class name), `<JobName>Options.cs` when it has settings, the extension method calling `services.AddBackgroundJob<<JobName>>()`, the module, and the fragment `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<JobName>.json` holding `Jobs:<JobName>` (`Enabled`, one of `IntervalSeconds` or `DailyAtUtc`, and `TimeoutSeconds` only when the task names it) with the schedule of architecture section 4.2. Jobs run only inside the scheduled `/jobs/run` calls, every 5 minutes (TECH-4): an interval shorter than 300 seconds means "at every call", and each `RunStepAsync` finishes before `context.DeadlineUtc`. A job with more work than one step returns `JobStepResult.Continue(...)` with its position in `SavedState` and resumes from that saved state at the next call. Every job is idempotent (architecture section 4.1) and logs the counts its row in section 4.2 names.
4. **Account pages.** Every page under `/account/` inherits `AccountPageModel` or `AnonymousAccountPageModel` (ACC-003), which give: `noindex, nofollow`, `Cache-Control: private, no-store`, no advertising slot, anti-forgery validation on every POST, the `AccountWrite` rate limit on every POST, and Post/Redirect/Get with the result shown as a `Notice`. Every page works with JavaScript disabled (TECH-2; web push is the one exemption). All text comes from the page's `.resx` file (TECH-12). A page whose feature flag `Features:<FeatureName>` (architecture section 8) is false answers status 404; a job whose flag is false returns `JobStepResult.Completed(0, 0, "feature disabled")`.
5. **Public pages stay identical (HOST-2).** No task here adds a `Set-Cookie`, a POST form or personal content to a response outside `/account/` and `/share/`. Cookies of this workstream have `Path=/account`, except the two readable marker cookies of ACC-015.
6. **Limits.** Every limit is read from `IEntitlementService` (ACC-004) on the server at the write it protects (architecture section 7). The free limits are those of decision MON-1: 50 alerts, one watchlist of 200 entries, three portfolios.
7. **Database.** Use the read models named in "Depends on" for reads that pages show; otherwise `VirtualEconomyIndexDbContext` with `context.Set<TEntity>()` and the entity classes of `VirtualEconomyIndex.Domain.Accounts`. No task adds a migration. If a table, column or entity named in `docs/07-data-model.md` is missing, stop and report.
8. **Tokens.** A secret token is 32 random bytes from `RandomNumberGenerator`, sent in Base64 URL form; only its SHA-256 (64 hexadecimal characters) is stored; comparison is by the stored hash; it is single use and expires. Share and result tokens are 22 random base-62 characters (data model section 2.5).
9. **Notifications.** Code that wants to notify adds one row through `INotificationOutboxWriter` (ACC-005) in the same transaction as its business change, with a deduplication key. Nothing sends directly. Every message that states a price states its source and observation time (DATA-3) and never gives advice to buy or sell.
10. **Time and privacy.** Time comes from `TimeProvider`; tests use `FakeTimeProvider`; all stored times are Coordinated Universal Time. Logs, metrics and error reports never contain an email address, a token, a Steam identifier, a chat identifier or a webhook URL (architecture section 9.7).
11. **Tests.** Unit tests need no database and no network. Integration tests carry `[Trait("Category", "Integration")]` and use `DatabaseFixture` or `WebApplicationFactory`. HTTP calls to providers are tested with a fake `HttpMessageHandler` and JSON fixture files beside the test; no test calls a real service (README rule 6). Playwright tests carry `[Trait("Category", "EndToEnd")]` and live in `site/tests/VirtualEconomyIndex.EndToEnd/Account/`.
12. **Verify and stop.** A step marked "Verify" is confirmed on the primary source and written in the completion note. If a step cannot be done as written, or seems to need a file outside the owned paths, stop and report in the completion note; do not redesign.

## Capabilities requested from other workstreams

These names are needed here and are not yet provided by a task in another file. Each must become a task in the workstream shown.

| Capability | Workstream | What this file needs from it |
|---|---|---|
| `table:accounts-and-retention-additions` | DAT | `docs/tasks/DAT-data-platform.md` (DAT-008, DAT-013) predates the current data model. Needed: the tables `alert_notification_channels`, `notification_throttle_counters`, `inventory_imports`, `account_deletions`, their entities `AlertNotificationChannel`, `NotificationThrottleCounter`, `InventoryImport`, `AccountDeletion` in `VirtualEconomyIndex.Domain.Accounts`, and every column of data model section 2.5 on `users`, `notification_channels`, `watchlist_items`, `alerts` and `portfolios` |
| `read-model:AlertNotificationHistoryQuery`, `read-model:InventoryImportResultQuery`, `read-model:SharedPortfolioCardQuery` | DAT | The read models of data model section 7 with these names |
| `contract:ISvgRasteriser` | DAT (`Data/Imaging/`) | The rasteriser of architecture section 3.9 |
| `feature:validation-alert-channels-passed`, `feature:validation-inventory-tracking-passed`, `feature:validation-weekly-email-passed` | VAL | Provided when the demand test of the feature passes (gate C) |

## Choices made where the documents disagree or are silent

| Topic | Documents | Choice used in this file |
|---|---|---|
| Free and paid limits | MON-1 and MON-2 say 50, 500 and 5,000 alerts, a watchlist of 200 entries and three portfolios on Free. The product specification, architecture section 8 (`Plans:*` defaults), the playbook and the AlertForm example now state the same numbers | ACC-004 ships the MON-1 values |
| Sign-in phases | TECH-11 lists Steam, email, Google in order of delivery; product specification section 6.1 puts Google in phase 3 | Email and Steam in phase 2, Google in phase 3 |
| Action started while signed out | Product specification section 6.1 says it completes after sign-in; public pages carry no POST form (HOST-2) | The action is a link to a confirmation page under `/account/`; sign-in returns to that page, and one press completes it |
| Percentage alert in either direction | Product specification section 6.3 offers "either"; `alerts.condition_type` has one value per direction | "Either" is stored as two alerts and counts as two |
| Call to `/account/state.json` on every public page view | Architecture section 3.6 | ACC-015 also sets a readable cookie `account-hint=1`; `account-state.js` asks the endpoint only when it is present (binding addition) |
| Newsletter table and confirmation email | Data model section 2.5 and architecture section 7 differ from the schema and flow in `docs/tasks/GRO-growth-and-distribution.md` (column names, plain or hashed unsubscribe token, who sends the confirmation) | ACC-033 writes the row that `GRO-026` reads and sends no email itself; confirmation happens on a POST, as the architecture says |
| Weekly email | The playbook and `GRO-027` send "The VEI Weekly" and build its personal block from tables | One email only: `GRO-027` sends it; ACC-051 supplies the personal block as a contract for that job to call |
| Re-engagement | Playbook section 4.2; `GRO-056` also names newsletter re-engagement | ACC-053 builds it; `GRO-056` keeps only the sponsorship slot |
| `PortfolioValuationJob` | The task list of `docs/tasks/ING-ingestion-and-calculation.md` names `ING-050` for it; the job belongs to the portfolio feature | ACC-044 builds it; `ING-050` must be removed |
| Whose inventory may be read | Data sources section 2.10 says "the visitor's own public inventory only"; product specification section 5.5 accepts any public profile | The product specification is followed; ACC-035 records the question for the legal review |
| Later loops | Playbook section 4 puts public profiles, leaderboards and the prediction game in phase 4 | All four later loops are coarse phase 5 tasks, built only after daily use exists |
| Email processor row | Data sources section 8.5 says the provider is "not yet chosen"; PROD-9 chose Resend | ACC-007 follows PROD-9 and reports the stale row |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| ACC-001 | Package references for accounts and notifications | 2 | none |
| ACC-002 | Identity registration and session cookie | 2 | `contract:ISignInCompletionService` |
| ACC-003 | Account page base model, response rules and account navigation | 2 | `contract:AccountPageModel` |
| ACC-004 | Entitlement service contract with the free tier | 2 | `contract:IEntitlementService` |
| ACC-005 | Notification outbox writer | 2 | `contract:INotificationOutboxWriter` |
| ACC-006 | Notification contracts and template registry | 2 | `contract:INotificationSender`, `contract:INotificationTemplate` |
| ACC-007 | Email sender and transports | 2 | `contract:IEmailTransport` |
| ACC-008 | Notification dispatch job | 2 | `job:NotificationDispatchJob`, `contract:INotificationDispatchFilter` |
| ACC-009 | Service email templates | 2 | none |
| ACC-010 | Sign-in page and return path | 2 | `page:account-sign-in` |
| ACC-011 | Sign-in by email magic link | 2 | `feature:sign-in-email` |
| ACC-012 | Sign-in through Steam OpenID | 2 | `feature:sign-in-steam` |
| ACC-013 | Sign-in through Google | 3 | `feature:sign-in-google` |
| ACC-014 | Sign-out | 2 | `feature:sign-out` |
| ACC-015 | Personal-state endpoint and marker cookies | 2 | `feature:account-state-endpoint`, `feature:advertising-free-marker-cookie` |
| ACC-016 | Account state script for cached pages | 2 | `feature:account-state-script` |
| ACC-017 | Watchlist service and endpoints | 2 | `contract:IWatchlistService` |
| ACC-018 | Watchlist page | 2 | `feature:watchlist`, `page:account-watchlist` |
| ACC-019 | Notification channels and email verification | 2 | `contract:INotificationChannelService` |
| ACC-020 | Alert service with entitlement limits | 2 | `contract:IAlertService` |
| ACC-021 | Alert pages: create, edit, list and history | 2 | `page:account-alerts` |
| ACC-022 | Alert evaluation job and trigger state machine | 2 | `job:AlertEvaluationJob`, `contract:IAlertConditionEvaluator` |
| ACC-023 | Alert evaluator: price above and below | 2 | `feature:alert-type-price-threshold` |
| ACC-024 | Alert evaluator: percent change | 2 | `feature:alert-type-percent-change` |
| ACC-025 | Alert evaluator: new all-time high and low | 2 | `feature:alert-type-all-time-extreme` |
| ACC-026 | Alert evaluator: index move | 2 | `feature:alert-type-index-move` |
| ACC-027 | Dispatch rules: daily limit, quiet hours and channel failures | 2 | `feature:alert-throttling` |
| ACC-028 | Alert notification templates | 2 | `feature:alerts-email` |
| ACC-029 | Account settings page | 2 | `page:account-settings` |
| ACC-030 | Data export | 2 | `feature:account-data-export`, `contract:IAccountDataExportSection` |
| ACC-031 | Account deletion | 2 | `feature:account-deletion`, `contract:IAccountDeletionService` |
| ACC-032 | Inactive account deletion job | 2 | `job:InactiveAccountDeletionJob` |
| ACC-033 | Newsletter sign-up form, confirmation and unsubscribe | 2 | `feature:newsletter-sign-up-form`, `contract:INewsletterSignUpService` |
| ACC-034 | Account dashboard | 2 | `page:account-dashboard` |
| ACC-035 | Steam inventory fetch client with rate limiting | 2 | `connector:SteamInventory` |
| ACC-036 | Inventory fetch request service | 2 | `contract:IInventoryFetchRequestService` |
| ACC-037 | Inventory import job | 2 | `job:InventoryImportJob`, `feature:steam-inventory-fetch` |
| ACC-038 | Portfolio service with entitlement limits | 2 | `contract:IPortfolioService` |
| ACC-039 | Portfolio pages | 2 | `page:account-portfolios` |
| ACC-040 | Portfolio import from an inventory result | 2 | `feature:portfolio-inventory-import` |
| ACC-041 | Privacy controls | 2 | `feature:account-privacy-controls` |
| ACC-042 | Linked Steam inventory with daily re-import | 2 | `job:PortfolioInventoryRefreshJob`, `feature:inventory-tracking` |
| ACC-043 | Shareable value card and `/share/{token}/` | 2 | `page:share-value-card`, `feature:value-card` |
| ACC-044 | Portfolio valuation job and value history | 2 | `job:PortfolioValuationJob` |
| ACC-045 | Manual holdings with profit and loss | 2 | `feature:portfolio-manual-holdings` |
| ACC-046 | Accounts milestone verification | 2 | `milestone:accounts` |
| ACC-047 | Channel link tokens and redeemer | 2 | `contract:IChannelLinkTokenRedeemer` |
| ACC-048 | Telegram alert channel | 2 | `feature:alerts-telegram` |
| ACC-049 | Discord alert channel | 2 | `feature:alerts-discord` |
| ACC-050 | Web push alert channel | 2 | `feature:alerts-web-push` |
| ACC-051 | Weekly personal summary for the weekly email | 2 | `contract:IWeeklyPersonalSummaryBuilder`, `feature:weekly-personal-summary` |
| ACC-052 | Welcome email series | 2 | `job:WelcomeSeriesJob`, `feature:welcome-email-series` |
| ACC-053 | Re-engagement emails | 2 | `job:NewsletterReEngagementJob`, `feature:newsletter-re-engagement` |
| ACC-054 | Public profiles and leaderboards (coarse) | 5 | `page:profiles`, `feature:leaderboards` |
| ACC-055 | Prediction game, streaks and badges (coarse) | 5 | `feature:prediction-game`, `feature:streaks` |

Parallel work: after ACC-010 the sign-in tasks ACC-011 to ACC-013 own separate folders and can run together; so can the evaluators ACC-023 to ACC-026 and the channel senders ACC-048 to ACC-050. The pages of one area (alerts, portfolios) are serial through their dependencies. ACC-021 and ACC-040 depend on ACC-033, which has a higher number, because the numbers cited by other files had to be kept. The numbers ACC-035, ACC-036, ACC-037, ACC-040 and ACC-043 are cited by `docs/tasks/TLS-tools.md` and must not change.

## Tasks

### ACC-001 Package references for accounts and notifications

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: milestone:skeleton, DES-001
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/src/VirtualEconomyIndex.Notifications/VirtualEconomyIndex.Notifications.csproj`
- Read first: `docs/06-architecture.md` sections 2.1, 2.4 and 7 (Identity, flows table); `docs/tasks/FND-foundation.md` task FND-009 (step 5, Identity stores); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The packages every later ACC task needs exist in central package management, so no other ACC task before ACC-050 holds the `packages` lock.

**Steps.**
1. Add to `site/Directory.Packages.props`, newest stable version that supports `net10.0`: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (skip when present), `AspNet.Security.OpenId.Steam`, `Microsoft.AspNetCore.Authentication.Google`, `Microsoft.Extensions.Http.Resilience` (skip when present).
2. Reference the first three from the Web project file and `Microsoft.Extensions.Http.Resilience` from the Notifications project file. Add no other reference.
3. Verify that `AspNet.Security.OpenId.Steam` has a release for .NET 10. If it has none, leave it out, and write in "Follow-up needed" that ACC-012 must implement the OpenID 2.0 check itself (a `check_authentication` POST to `https://steamcommunity.com/openid/login`).
4. Write the chosen versions in the completion note.

**Acceptance.**
- [ ] `dotnet restore site/VirtualEconomyIndex.slnx` succeeds and `packages.lock.json` files are updated.
- [ ] The architecture test for forbidden references still passes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Web push package (ACC-050). Any code.

### ACC-002 Identity registration and session cookie

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:ISignInCompletionService
- Depends on: ACC-001, table:accounts-and-retention-features
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Identity/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsIdentity.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Identity/`
- Read first: `docs/06-architecture.md` sections 3.6, 3.8 (anti-forgery) and 7 (Identity, Session); `docs/07-data-model.md` section 2.5 (`users`, `user_external_logins`); decisions TECH-11, HOST-2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** ASP.NET Core Identity runs on the launch schema with a session cookie that is never sent with a public page request.

**Steps.**
1. `AddAccountsIdentity`: `AddIdentityCore<ApplicationUser>()` with roles of key type `long`, the Entity Framework stores on `VirtualEconomyIndexDbContext`, `AddSignInManager()` and default token providers. No password is ever set; lockout and two-factor stay off.
2. Application cookie from `Accounts:Session` (fragment): `CookieName` `__Secure-virtualeconomyindex-session`, `Path=/account`, `HttpOnly`, `Secure`, `SameSite=Lax`, `ExpirationDays` 30 sliding, `LoginPath` `/account/sign-in/`, return parameter name `return`. The external sign-in cookie and the anti-forgery cookie (`__Secure-virtualeconomyindex-antiforgery`) also use `Path=/account`. Security stamp validation every `SecurityStampValidationMinutes` (30).
3. Data protection keys persist in `DataProtection:KeysDirectory` (default `App_Data/data-protection-keys` in the simply.com web space, kept across publishes; architecture section 8) with application name `VirtualEconomyIndex`. If the web host of the foundation already configures this, only check it in a test and say so in the completion note.
4. `ISignInCompletionService.SignInAsync(ApplicationUser user, string methodName, CancellationToken)`: sets `last_signed_in_at_utc`, clears `inactivity_warning_sent_at_utc`, signs in persistently with the claim `auth_time`, then calls every registered `ISignInEventHandler.OnSignedInAsync(long userIdentifier, HttpContext)`. `SignOutAsync` signs out and calls `OnSignedOutAsync(HttpContext)`.
5. The fragment also holds `Features:Accounts` false. While it is false no authentication middleware challenge is reachable and `/account/` pages answer 404 (convention 4).
6. Tests (`WebApplicationFactory`, `DatabaseFixture`): cookie attributes; a signed-in request to `/` receives no `Set-Cookie` and its HTML equals the anonymous HTML; a changed security stamp ends the session after the interval; handlers are called.

**Acceptance.**
- [ ] The session, external and anti-forgery cookies all carry `Path=/account`, `Secure` and `HttpOnly`.
- [ ] A test proves a public page response has no `Set-Cookie` header for a signed-in visitor.
- [ ] No code path writes `password_hash`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sign-in pages and flows (ACC-010 to ACC-013). The marker cookies (ACC-015). The Identity tables (workstream DAT).

### ACC-003 Account page base model, response rules and account navigation

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:AccountPageModel
- Depends on: ACC-002, contract:PublicPageModel, component:Tabs, component:Notice
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Pages/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Shared/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/_ViewStart.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/Pages/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Shared/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Pages/`
- Read first: `docs/02-product-specification.md` section 3.22; `docs/06-architecture.md` sections 2.3 (navigation entry), 3.6, 3.8 and 7 (Session); `docs/09-interface-design-system.md` sections 3.4 and 4.5 (Tabs); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** One place defines what every `/account/` page has in common, so page tasks contain only their own content.

**Steps.**
1. `AccountPageModel : PublicPageModel` with `[Authorize]`: sets `Metadata.RobotsDirectiveOverride` to `noindex, nofollow`, exposes `long UserIdentifier`, and offers `RedirectWithNotice(string pagePath, string resourceKey, NoticeVariant variant)` storing the message in `TempData` (cookie `Path=/account`). `AnonymousAccountPageModel` is the same with `[AllowAnonymous]`.
2. `AccountResponseFilter` (`IAsyncResultFilter`, applied by a folder convention to `/Account`): `Cache-Control: private, no-store`, `X-Robots-Tag: noindex, nofollow`. `AccountFeatureFlagFilter`: 404 when `Features:Accounts` is false, and when the page model carries `[RequiresFeature("<FeatureName>")]` and that flag is false.
3. `AccountPageConventions` (`IConfigureOptions<RazorPagesOptions>`): for the folder `/Account` add `AutoValidateAntiforgeryTokenAttribute` and the rate-limit policy `AccountWrite` for POST handlers.
4. `Pages/Account/Shared/_AccountLayout.cshtml` (nested in `_Layout`): a `<vc:tabs>` built from `INavigationEntryProvider` entries of area `AccountMenu`, the `TempData` notice as `<vc:notice>`, then the page body. `_ViewStart.cshtml` selects it. No advertising slot is rendered.
5. `AccountNavigationEntryProvider`: entries Dashboard `/account/` (order 10), Watchlist (20), Alerts (30), Portfolios (40), Settings (50), each only when its feature flag is true.
6. Tests with a test-only page: headers; 404 behind a false flag; a POST without a token is rejected with 400; the redirect notice appears once.

**Acceptance.**
- [ ] A page that inherits `AccountPageModel` and does nothing else answers with `private, no-store`, `noindex, nofollow` and no advertising slot.
- [ ] An anonymous request to such a page redirects to `/account/sign-in/?return=<path>`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any concrete page. The header account link (ACC-016).

### ACC-004 Entitlement service contract with the free tier

- Phase: 2
- Size: S
- Model: standard
- Provides: contract:IEntitlementService
- Depends on: ACC-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Entitlements/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsEntitlements.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Entitlements/`
- Read first: `docs/06-architecture.md` section 7 (Entitlements) and section 8 (`Plans:*` rows); `docs/07-data-model.md` section 2.6 (`entitlements`); decisions MON-1, MON-2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Every limit check in this workstream calls one interface. Here it returns the free tier for everyone; workstream MON later supplies the implementation that reads subscriptions (`milestone:billing`).

**Steps.**
1. `IEntitlementService` with `Task<Entitlements> GetAsync(long userIdentifier, CancellationToken cancellationToken)` and the record `Entitlements(PlanName, MaximumAlerts, MaximumPortfolios, HistoryDays, ShowAdvertising, CanExportCsv, ApiTierName, MaximumWatchlists, MaximumWatchlistEntries, CsvExportsPerDay, CanBulkExport, CanUseWebhooks, HourlyHistoryDays, MaximumNotificationsPerChannelPerDay, ApiRequestsPerDay)`; `HistoryDays` null means full history; "unlimited" is `int.MaxValue`.
2. `PlanOptions` bound from `Plans:<PlanName>`. The fragment holds only `Plans:Free` with the MON-1 values: `MaximumAlerts` 50, `MaximumPortfolios` 3, `HistoryDays` 90, `ShowAdvertising` true, `CanExportCsv` false, `ApiTierName` `Free`, `MaximumWatchlists` 1, `MaximumWatchlistEntries` 200, `CsvExportsPerDay` 0, `CanBulkExport` false, `CanUseWebhooks` false, `HourlyHistoryDays` 0, `MaximumNotificationsPerChannelPerDay` 20, `ApiRequestsPerDay` 0.
3. `FreeTierEntitlementService` returns the `Plans:Free` values for every user. The module registers it only while `Features:Billing` is false, so the MON implementation replaces it without an edit here.
4. Tests: the values above; the registration switch.

**Acceptance.**
- [ ] `GetAsync` returns 50 alerts, 200 watchlist entries and 3 portfolios with the shipped fragment.
- [ ] No number of the plan appears in C# code.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading `entitlements` and `subscriptions`, the 60-second cache, Plus and Pro values, pausing alerts on downgrade (workstream MON).

### ACC-005 Notification outbox writer

- Phase: 2
- Size: S
- Model: standard
- Provides: contract:INotificationOutboxWriter
- Depends on: milestone:launch-schema, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/AccountServices/NotificationOutbox/`, `site/tests/VirtualEconomyIndex.Data.Tests/AccountServices/NotificationOutbox/`
- Read first: `docs/06-architecture.md` section 7 (Notification outbox); `docs/07-data-model.md` section 2.5 (`notification_outbox`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** One small service, callable from `web` and `worker`, that queues a notification in the caller's transaction.

**Steps.**
1. `INotificationOutboxWriter.Add(NotificationOutboxRequest request)`: adds one `NotificationOutboxMessage` to the scoped context without saving, so the caller's `SaveChangesAsync` commits it with the business change. `Task<bool> ExistsAsync(string deduplicationKey, CancellationToken)` lets a caller skip a duplicate before adding.
2. `NotificationOutboxRequest(long? UserIdentifier, NotificationChannelType ChannelType, string RecipientAddress, string TemplateName, object Payload, string DeduplicationKey, DateTime? NotBeforeUtc)`. The payload is serialised with `System.Text.Json` in camel case; status `Pending`, `attempt_count` 0, `next_attempt_at_utc` = `NotBeforeUtc` or now.
3. `NotificationTemplateNames`: constants `MagicLink`, `EmailVerification`, `ChannelTest`, `ChannelDisabled`, `AccountDeleted`, `InactivityWarning`, `AlertTriggered`, `AlertDailySummary`, `WelcomeSeries`, `ReEngagement`. A name longer than 64 or a key longer than 190 characters throws.
4. Module and extension method `AddNotificationOutbox`.
5. Integration tests: the row is written only when the caller saves; a rolled-back transaction leaves no row; a duplicate key is detected by `ExistsAsync`; the payload is camel case.

**Acceptance.**
- [ ] The writer never calls `SaveChangesAsync`.
- [ ] The folder has no reference to the Notifications or Web project.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sending (ACC-008). Templates (ACC-009, ACC-028).

### ACC-006 Notification contracts and template registry

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:INotificationSender, contract:INotificationTemplate
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Shared/`, `site/src/VirtualEconomyIndex.Notifications/Configuration/Notifications.Shared.json`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Shared/`
- Read first: `docs/06-architecture.md` sections 2.1, 2.2 and 7 (Notification outbox, Email); `docs/02-product-specification.md` section 6.3 (Wording); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The types every sender and every template implements, so channel and template tasks can run in parallel.

**Steps.**
1. `INotificationSender` exactly as in architecture section 7, `NotificationMessage(NotificationChannelType ChannelType, string RecipientAddress, string? Subject, string TextBody, string? HtmlBody, string? Url, bool IsMarketing, string? UnsubscribeUrl)` and `NotificationSendResult(NotificationSendStatus Status, string? Error)` with `Sent`, `TransientFailure`, `PermanentFailure`.
2. `INotificationTemplate`: `string TemplateName`, `NotificationChannelType ChannelType`, `NotificationMessage Render(string recipientAddress, JsonElement payload)`. `INotificationTemplateRegistry.Find(string templateName, NotificationChannelType channelType)` over all registered templates; a duplicate pair stops the host at start.
3. `NotificationsOptions` from the fragment: `Notifications:SiteBaseUrl` (`https://virtualeconomyindex.com`), `Notifications:Channels:<ChannelName>:Enabled` (all false). `NotificationLinkBuilder.Build(string path)` returns an absolute URL.
4. `EmailLayout.Wrap(string heading, string bodyHtml, IReadOnlyList<(string Text, string Url)> links, string footerText)`: one table-based HTML frame with inline styles, no images, plus the plain-text twin. `NotificationValueFormatter`: money `$1,234.56`, percent with one decimal, sign and arrow, short dates and "4 min ago" (product specification section 2.2).
5. Unit tests: registry lookup and duplicate detection; formatter examples of product specification section 6.3; the layout escapes HTML in every value.

**Acceptance.**
- [ ] Every payload value written into HTML passes through an encoder.
- [ ] The project references only Domain and the composition contracts of Data.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any sender (ACC-007, ACC-048 to ACC-050) or concrete template.

### ACC-007 Email sender and transports

- Phase: 2
- Size: L
- Model: senior
- Provides: contract:IEmailTransport
- Depends on: ACC-006, owner:email-provider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Channels/Email/`, `site/src/VirtualEconomyIndex.Notifications/Configuration/Notifications.Email.json`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Channels/Email/`
- Read first: `docs/06-architecture.md` section 7 (Email) and section 8 (`Email:*` rows); `docs/08-data-sources-and-compliance.md` section 8.5; decision PROD-9; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The `Email` channel sends through Resend, with Amazon Simple Email Service as the fallback and a logging transport for development and tests.

**Steps.**
1. `IEmailTransport.SendAsync(EmailMessage message, CancellationToken)` with `EmailMessage(FromAddress, FromName, ReplyToAddress, ToAddress, Subject, TextBody, HtmlBody, Headers)`.
2. `ResendEmailTransport`: POST `https://api.resend.com/emails` with the bearer key `Email:Resend:ApiKey` through a named `HttpClient` with the standard resilience handler. Verify the request shape and the free-tier limits on the provider's documentation.
3. `AmazonSimpleEmailServiceEmailTransport`: the version 2 `SendEmail` HTTPS call, signed by `AwsSignatureVersion4Signer` (own class, no package), which has a unit test against a published signing example. Verify the endpoint form for `Email:AmazonSimpleEmailService:Region`.
4. `LogEmailTransport`: logs template-free metadata (subject length, no address) and keeps the last 50 messages in memory for tests. `Email:Provider` (`Log` by default) selects the transport.
5. `EmailNotificationSender`: transactional mail from `Email:FromAddress`; a message with `IsMarketing` from `Email:MarketingFromAddress` with the headers `List-Unsubscribe` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click`. HTTP 429 and 5xx are `TransientFailure`; a rejected address is `PermanentFailure`.
6. Tests with fake handlers and fixtures: each transport's request; status mapping; marketing headers; no key in any log line. The completion note reports that the processor row of data sources section 8.5 must name the provider.

**Acceptance.**
- [ ] With `Email:Provider` = `Log` no HTTP request is made.
- [ ] A marketing message without an unsubscribe URL is refused with `PermanentFailure`.
- [ ] The free-tier limits of both providers are in the completion note.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Templates (ACC-009, ACC-028). Sender-authentication DNS records (owner task `owner:email-provider`).

### ACC-008 Notification dispatch job

- Phase: 2
- Size: M
- Model: senior
- Provides: job:NotificationDispatchJob, contract:INotificationDispatchFilter
- Depends on: ACC-005, ACC-006, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Notifications/NotificationDispatchJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.NotificationDispatchJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Notifications/NotificationDispatchJob/`
- Read first: `docs/06-architecture.md` sections 4.1, 4.2 (row `NotificationDispatchJob`) and 7 (Notification outbox); `docs/07-data-model.md` section 2.5 (`notification_outbox`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Queued notifications are rendered and sent, each at most once per attempt, with backoff and a final failed state.

**Steps.**
1. Schedule: `IntervalSeconds` 15, which in practice means every `/jobs/run` call, so a queued message, including a sign-in link, leaves within about 5 minutes (TECH-4). Each step claims and sends batches until `context.DeadlineUtc`. Options `Notifications:Dispatch`: `BatchSize` 50, `BackoffSeconds` [60, 300, 1800, 7200], `MaximumAttempts` 5, `StuckSendingMinutes` 10.
2. Claim: in one transaction select `Pending` rows with `next_attempt_at_utc` not after now, ordered by identifier, `FOR UPDATE SKIP LOCKED`, limit `BatchSize`; set `Sending`; commit. Rows left in `Sending` longer than `StuckSendingMinutes` return to `Pending`.
3. Per row: run every `INotificationDispatchFilter.BeforeSendAsync(row)` (result `Proceed`, `HoldUntil(DateTime)` which sets `next_attempt_at_utc` and `Pending` without counting an attempt, or `Cancel(reason)`); find the template for `(template_name, channel_type)` and the sender for the channel; a missing template is `Failed` with `last_error`; a channel whose switch is off stays `Pending` for 300 seconds without counting an attempt.
4. Result: `Sent` sets `sent_at_utc`; `TransientFailure` increases `attempt_count` and applies the backoff, `Failed` after `MaximumAttempts`; `PermanentFailure` is `Failed` at once. Then call `AfterSendAsync(row, result)` on every filter.
5. Tests with fake senders: two concurrent runs never send one row twice; the backoff sequence; the fifth failure is `Failed`; hold and cancel results; stuck rows recover; `last_error` holds no address.

**Acceptance.**
- [ ] A test with two parallel job instances sends each row exactly once.
- [ ] The job logs claimed, sent, failed and held counts and no recipient address.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Throttling, quiet hours and channel failure rules (ACC-027). Senders and templates.

### ACC-009 Service email templates

- Phase: 2
- Size: M
- Model: fast
- Provides: none
- Depends on: ACC-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Templates/MagicLink/`, `site/src/VirtualEconomyIndex.Notifications/Templates/EmailVerification/`, `site/src/VirtualEconomyIndex.Notifications/Templates/ChannelTest/`, `site/src/VirtualEconomyIndex.Notifications/Templates/ChannelDisabled/`, `site/src/VirtualEconomyIndex.Notifications/Templates/AccountDeleted/`, `site/src/VirtualEconomyIndex.Notifications/Templates/InactivityWarning/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/Service/`
- Read first: `docs/02-product-specification.md` sections 6.1 and 6.3 (Throttling); `docs/08-data-sources-and-compliance.md` sections 8.1 and 8.4; `docs/09-interface-design-system.md` section 12.1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The transactional messages that are not price alerts, each one folder with one template class per channel and one `.resx` file.

**Steps.**
1. `MagicLink` (Email; payload `confirmUrl`, `expiresMinutes`): subject "Your sign-in link for Virtual Economy Index"; one button; the sentences "This link works once and expires in 15 minutes." and "If you did not ask for it, ignore this email."
2. `EmailVerification` (Email; `confirmUrl`): subject "Confirm your email address".
3. `ChannelTest` (Email, Telegram, Discord, WebPush; no payload): "This is a test message from Virtual Economy Index. Your alerts will arrive here."
4. `ChannelDisabled` (Email; `channelName`, `settingsUrl`): says that three deliveries failed, the channel was switched off and its alerts are paused, with a link to settings.
5. `AccountDeleted` (Email; no payload): confirms deletion, states that backups expire within 12 months (data sources section 8.1) and gives `privacy@virtualeconomyindex.com`.
6. `InactivityWarning` (Email; `deletionDate`, `signInUrl`): the account is unused for 23 months and will be deleted on the date unless the visitor signs in.
7. Tests per template: required payload fields (a missing field throws `NotificationPayloadException`), subject, both bodies, HTML encoding, no advice wording.

**Acceptance.**
- [ ] Every string is in a `.resx` file.
- [ ] Each template is found by the registry under its constant name of `NotificationTemplateNames`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Alert messages (ACC-028). Welcome and re-engagement emails (ACC-052, ACC-053).

### ACC-010 Sign-in page and return path

- Phase: 2
- Size: M
- Model: standard
- Provides: page:account-sign-in
- Depends on: ACC-003, component:SignInDialog
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/SignIn/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/SignIn/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/SignIn/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/SignIn/Index.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/SignIn/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/SignIn/Index/`
- Read first: `docs/02-product-specification.md` sections 3.22 (row `/account/sign-in/`) and 6.1; `docs/09-interface-design-system.md` section 4.9 (SignInDialog); `docs/tasks/DES-design-system.md` task DES-067; `docs/08-data-sources-and-compliance.md` section 8.2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/sign-in/` shows the sign-in panel as a page (and, fetched by `dialog.js`, as a dialog) and remembers where to return.

**Steps.**
1. `IReturnPathValidator.Normalise(string? returnPath)`: accept only a local path that starts with one `/` and contains no `//`, backslash or scheme; anything else becomes `/account/`.
2. `Index` (`AnonymousAccountPageModel`): GET with `return`; a signed-in visitor is redirected to the normalised path at once. Renders `_SignInDialog` with `SignInDialogModel(ReturnPath, GoogleEnabled, SteamActionUrl, EmailActionUrl, FormFields)`: `SteamActionUrl` `/account/sign-in/steam/`, `EmailActionUrl` `/account/sign-in/email/`, `GoogleEnabled` from `Authentication:Google:Enabled`, `FormFields` = the anti-forgery field plus a hidden `return` field.
3. Below the panel: "Accounts are for people aged 16 or over." and links to Terms and Privacy. A method whose task is not merged yet answers 404 on its action URL; the page hides the Steam button while `Authentication:Steam:Enabled` is false.
4. `ISignInRedirector.RedirectAfterSignIn(string? returnPath)` for the method tasks: local redirect to the normalised path. This is how an action started while signed out completes: its link points at a confirmation page under `/account/`, which is the return path.
5. Tests: the validator table (`//evil.example`, `https://…`, `/\\evil`, `/cs2/items/ak-47-redline/`, empty); page markup; signed-in redirect.

**Acceptance.**
- [ ] An absolute or protocol-relative `return` value never produces a redirect off the site.
- [ ] The page contains the Steam form before the email form (TECH-11).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The handlers behind the forms (ACC-011 to ACC-013). The dialog markup and `dialog.js` (`DES-067`).

### ACC-011 Sign-in by email magic link

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:sign-in-email
- Depends on: ACC-005, ACC-009, ACC-010, contract:RateLimitingPolicyNames
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/MagicLink/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/SignIn/Email/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/SignIn/Email/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/MagicLink/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/MagicLinkSignInTests.cs`
- Read first: `docs/06-architecture.md` sections 3.8 (limiters `SignIn`, `MagicLink`) and 7 (flow "Magic link"); `docs/07-data-model.md` section 2.5 (`magic_link_tokens`); `docs/02-product-specification.md` section 6.1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A visitor signs in by pressing a button on a page opened from a single-use link sent by email.

**Steps.**
1. `Email/Index` POST (`/account/sign-in/email/`, policy `SignIn`): validate the address; ask `IRateLimitGate` for limiter `MagicLink` with the normalised address; when allowed, insert a `magic_link_tokens` row (convention 8, expiry `Accounts:MagicLink:ExpiryMinutes` 15) and one outbox row `MagicLink` with `confirmUrl` `/account/sign-in/confirm/?token=…&return=…` in the same transaction. Always redirect to `/account/sign-in/email/sent/`: the response is identical whether the address is known, unknown, invalid in domain or rate limited.
2. `Email/Confirm` GET (`/account/sign-in/confirm/`) shows only a "Sign in" button (link scanners must not consume the token). Its POST consumes the token with one conditional `UPDATE … WHERE consumed_at_utc IS NULL AND expires_at_utc > now`; zero rows changed shows "This link has expired or was already used." with a link back.
3. On success find the user by normalised email or create one (`email_confirmed` true, `display_name` = the part before `@`, at most 60 characters), make sure a verified `Email` row exists in `notification_channels`, call `ISignInCompletionService.SignInAsync(user, "Email")`, then `ISignInRedirector`.
4. Tests: single use under two parallel POSTs; expiry at 15 minutes; identical responses; the rate limit of 3 per hour per address; only the hash is stored. Playwright: request a link, read the URL from the `Log` transport, confirm, reach `/account/`.

**Acceptance.**
- [ ] The token never appears in a log line or in the database.
- [ ] Two parallel confirmations create exactly one session.
- [ ] The Playwright sign-in passes with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Changing the email address of an existing account (ACC-019).

### ACC-012 Sign-in through Steam OpenID

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:sign-in-steam
- Depends on: ACC-010, owner:steam-web-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/SteamSignIn/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsSteamSignIn.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/SteamSignIn/`
- Read first: `docs/06-architecture.md` section 7 (flow "Steam OpenID"); `docs/07-data-model.md` section 2.5 (`user_external_logins`); `docs/08-data-sources-and-compliance.md` sections 2.10 (paragraph "Steam Web API key") and 8.1; decision TECH-11; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A visitor signs in with a Steam account; we keep the Steam identifier, display name and avatar URL and nothing else.

**Steps.**
1. Register the Steam handler of `AspNet.Security.OpenId.Steam` (callback `/account/sign-in/steam/callback/`, key `Authentication:Steam:ApplicationKey` from the environment). Fragment: `Authentication:Steam:Enabled` false. If ACC-001 reported that the package has no .NET 10 release, stop and report.
2. Endpoints (`IEndpointModule`): `POST /account/sign-in/steam/` (anti-forgery, policy `SignIn`) challenges with the validated `return`; the callback reads the 17-digit identifier from the claimed identifier `https://steamcommunity.com/openid/id/<digits>` and rejects any other form.
3. Find the user by login `(Steam, identifier)`; otherwise create one (`display_name` from Steam, no email). On every sign-in refresh `provider_display_name` and `provider_avatar_url`; with an empty key both stay null. Then `ISignInCompletionService.SignInAsync(user, "Steam")` and `ISignInRedirector`.
4. Linking: when the visitor is already signed in, the callback adds the login to the current user; a login that belongs to another user gives the notice "This Steam account is connected to another account."
5. Tests with a fake remote handler: create, return visit, refresh of name and avatar, linking, the conflict, a malformed claimed identifier.

**Acceptance.**
- [ ] Only the three Steam fields of data sources section 8.1 are stored.
- [ ] No inventory or profile request is made during sign-in beyond the handler's own.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Asking a Steam-only account for an email address (ACC-019, ACC-034). Inventory reads (ACC-035).

### ACC-013 Sign-in through Google

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:sign-in-google
- Depends on: ACC-010, owner:google-sign-in-credentials
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/GoogleSignIn/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsGoogleSignIn.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/GoogleSignIn/`
- Read first: `docs/06-architecture.md` section 7 (flow "Google"); `docs/02-product-specification.md` section 6.1; `docs/08-data-sources-and-compliance.md` section 8.1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The third sign-in method (phase 3), linked to an existing account by verified email.

**Steps.**
1. Register `Microsoft.AspNetCore.Authentication.Google` with `Authentication:Google:ClientId` and `ClientSecret` from the environment, callback `/account/sign-in/google/callback/`, scopes `openid email` only. Fragment: `Authentication:Google:Enabled` false.
2. `POST /account/sign-in/google/` (anti-forgery, policy `SignIn`) challenges; the callback requires the claim `email_verified` to be true, otherwise it shows "Google did not confirm this email address."
3. Find the user by login `(Google, subject)`; else by confirmed normalised email and add the login; else create a user with that confirmed email. Then complete as in ACC-011 step 3.
4. Tests with a fake remote handler: the three branches, the unverified email, linking while signed in.

**Acceptance.**
- [ ] The Google button appears on `/account/sign-in/` only when `Authentication:Google:Enabled` is true.
- [ ] An unverified Google email never links to an existing account.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Google Analytics and advertising (workstream MON).

### ACC-014 Sign-out

- Phase: 2
- Size: S
- Model: fast
- Provides: feature:sign-out
- Depends on: ACC-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/SignOut/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/SignOut/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/SignOut/`
- Read first: `docs/06-architecture.md` sections 3.6 and 7 (Session); `docs/09-interface-design-system.md` section 12.2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A visitor can end this session or every session.

**Steps.**
1. `SignOut/Index` at `/account/sign-out/`: GET shows two buttons; POST handler `OnPostAsync` calls `ISignInCompletionService.SignOutAsync` and redirects to `/`.
2. POST handler `OnPostEverywhereAsync`: `UserManager.UpdateSecurityStampAsync`, then sign out. Other browsers lose their session within the validation interval of ACC-002.
3. Tests: the session cookie is deleted with `Path=/account`; `ISignInEventHandler.OnSignedOutAsync` is called; a second browser's session ends after the interval; GET changes nothing.

**Acceptance.**
- [ ] Signing out is possible with JavaScript disabled.
- [ ] A GET request never signs anyone out.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Deleting the marker cookies (the handler of ACC-015 does it).

### ACC-015 Personal-state endpoint and marker cookies

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:account-state-endpoint, feature:advertising-free-marker-cookie
- Depends on: ACC-002, ACC-004, read-model:AccountStateQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/AccountState/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsAccountState.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/AccountState/`
- Read first: `docs/06-architecture.md` sections 3.6 and 3.8 (anti-forgery); decisions HOST-2 and MON-7; `docs/tasks/DES-design-system.md` tasks DES-009 and DES-068; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The one uncached endpoint that tells a cached public page who is looking at it, and the readable cookies that let the page decide before first paint.

**Steps.**
1. `GET /account/state.json` (`IEndpointModule`, anonymous allowed, `Cache-Control: private, no-store`). Signed out, or `Features:Accounts` false: `{ "isSignedIn": false, "displayName": null, "planName": null, "showAdvertising": true, "watchedItemIdentifiers": [], "watchedVariantIdentifiers": [], "watchedIndexIdentifiers": [], "antiForgeryToken": null }`.
2. Signed in: the same properties from `IAccountStateQuery`, `IEntitlementService` (`planName`, `showAdvertising`) and `IAntiforgery.GetAndStoreTokens` (request token).
3. `MarkerCookieWriter` (also an `ISignInEventHandler`): on sign-in and on every signed-in `state.json` response set `advertising-free=1` (name from `Advertising:MarkerCookieName`; `Path=/`, `Secure`, `SameSite=Lax`, not `HttpOnly`, 30 days) when `ShowAdvertising` is false, and delete it otherwise; set `account-hint=1` with the same attributes (name from `Accounts:HintCookieName`). On sign-out, and on a `state.json` response for a signed-out visitor who sent either cookie, delete both.
4. The server never reads either cookie to decide anything; a test asserts no public page handler references the names.
5. Tests: both documents; headers; cookie attributes; with the free tier the advertising cookie is deleted; a fake entitlement with `ShowAdvertising` false sets it; the token validates on a following POST.

**Acceptance.**
- [ ] The JSON property names equal those of architecture section 3.6 exactly.
- [ ] Only responses under `/account/` carry `Set-Cookie`.
- [ ] `advertising-free` is never set for a free-tier user.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The script (ACC-016). Hiding slots with CSS (`DES-009`, `DES-024`). Entitlement-gated data endpoints under `/account/data/` (workstream MON).

### ACC-016 Account state script for cached pages

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:account-state-script
- Depends on: ACC-015, milestone:design-foundation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/account-state.js`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_AccountStateScript.cshtml`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/AccountStateScriptTests.cs`
- Read first: `docs/06-architecture.md` section 3.6; `docs/tasks/DES-design-system.md` section "Component task conventions" (C4) and tasks DES-021 and DES-068; decision TECH-6; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Cached public pages show the signed-in state: the header link changes and other scripts can read the state once.

**Steps.**
1. `account-state.js`: an ECMAScript module, first line `/* size-budget-bytes: 2048 */`. When the cookie `account-hint` is absent it resolves the shared promise with the signed-out document without any request. Otherwise it fetches `/account/state.json` once with `credentials: "same-origin"`.
2. The promise is stored as `window.virtualEconomyIndexAccountState` and reused when another script created it first (`watch-button.js` of `DES-068` does the same; if that script uses another property name, stop and report).
3. When signed in: inside every `[data-account-region]` replace the `[data-sign-in-link]` with a link to `/account/` whose text is `displayName` (set with `textContent`), keeping the button classes; then dispatch the event `account-state-ready` on `document` with the state as `detail`.
4. Any failure leaves the page as rendered and never throws. `_AccountStateScript.cshtml` is the one line `<require-script name="account-state" />`.
5. Playwright (routes fulfil `state.json`): signed out without the hint cookie makes no request; signed in swaps the link; a 500 answer leaves the sign-in link; JavaScript off leaves the sign-in link.

**Acceptance.**
- [ ] No request to `/account/state.json` is made for a visitor without the `account-hint` cookie.
- [ ] `ScriptBudgetTests` passes for the file.
- [ ] The display name is never written with `innerHTML`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Marking watched items (`watch-button.js`, `DES-068`). Hiding advertising (`DES-009`).

### ACC-017 Watchlist service and endpoints

> 2026-12-22: `/account/watchlist/` and the star already work without an account, from a list in the browser (product specification section 6.2). Extend `Pages/Account/Watchlist/` and `Components/WatchButton/`; turn the addresses into identifiers with `IWatchedItemsQuery`.

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IWatchlistService
- Depends on: ACC-003, ACC-004, ACC-015, component:WatchButton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Watchlists/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Watchlist/Add.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Watchlist/Add.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Watchlist/Add.resx`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/Watchlists/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Watchlists/`
- Read first: `docs/02-product-specification.md` section 6.2; `docs/07-data-model.md` section 2.5 (`watchlists`, `watchlist_items`); `docs/09-interface-design-system.md` section 4.9 (WatchButton); `docs/tasks/DES-design-system.md` task DES-068; decision MON-1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The server side of the Watch button: add and remove entries within the entitlement limit, from a script or from a plain form.

**Steps.**
1. `IWatchlistService`: `ToggleAsync`, `AddAsync`, `RemoveAsync(long userIdentifier, WatchTarget target, CancellationToken)` with `WatchTarget(WatchTargetType Type, int Identifier)` (`Item`, `Variant`, `Index`). Results: `Added`, `Removed`, `AlreadyWatching`, `TargetNotFound`, `LimitReached(int Limit)`.
2. The default watchlist (`is_default` 1, name "Watchlist") is created on first use. `AddAsync` counts the rows of the list against `Entitlements.MaximumWatchlistEntries` (200 on Free) inside the transaction, and stores `value_when_added`: the reference price of the variant, of the item's default variant, or `indexes.current_value`; null when there is none.
3. `POST /account/watchlist/toggle/` (`IEndpointModule`, authenticated, anti-forgery from the form field or the header `RequestVerificationToken`, policy `AccountWrite`), form fields `item`, `variant` or `index` (exactly one) and optional `return`. With `Accept: application/json` answer `{ "watching": bool, "limitReached": bool, "limit": int }` (status 200, or 409 at the limit); otherwise redirect to the validated `return` or `/account/watchlist/` with a notice.
4. `Add` page at `/account/watchlist/add/?item=` (also `variant=`, `index=`): shows the target's name and current price and `<vc:watch-button render-form="true">` posting to the toggle endpoint. This is the page the public Watch link opens; a signed-out visitor passes through sign-in and lands here (ACC-010 step 4).
5. Tests: each result; the limit at 200 with a fake entitlement of 2; two parallel adds of one target create one row; JSON and redirect answers; a missing token is rejected.

**Acceptance.**
- [ ] The 201st entry on the free tier is refused with the limit in the message and no row is written.
- [ ] The endpoint path, field names and JSON match `DES-068`.
- [ ] Unknown or `Hidden` targets give `TargetNotFound`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The watchlist page (ACC-018). Several named watchlists for Plus and Pro (workstream MON). The Watch button markup and script (`DES-068`); placing the button on public pages (page tasks of workstream WEB).

### ACC-018 Watchlist page

> 2026-12-22: `/account/watchlist/` and the star already work without an account, from a list in the browser (product specification section 6.2). Extend `Pages/Account/Watchlist/` and `Components/WatchButton/`; turn the addresses into identifiers with `IWatchedItemsQuery`.

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:watchlist, page:account-watchlist
- Depends on: ACC-017, read-model:WatchlistQuery, component:DataTable, component:EmptyState, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Watchlist/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Watchlist/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Watchlist/Index.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsWatchlists.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Watchlist/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/WatchlistTests.cs`
- Read first: `docs/02-product-specification.md` sections 3.22 (row `/account/watchlist/`) and 6.2; `docs/09-interface-design-system.md` sections 4.3 (DataTable) and 4.10 (EmptyState); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/watchlist/` lists what the visitor watches with the change since each entry was added; with it the watchlist feature is complete.

**Steps.**
1. `Index` page with `[RequiresFeature("Watchlists")]`; the fragment holds `Features:Watchlists` false. Data from `IWatchlistQuery`.
2. `<vc:data-table>` columns: item (link to its public page, with the target type for indexes), reference price, 24 hour, 7 day and 30 day change, price when added, change since added, an "Alert" link to `/account/alerts/create/?variant=…` or `?index=…`, and a "Remove" button (a form posting to `/account/watchlist/toggle/` with `return=/account/watchlist/`). Default order: 24 hour change, descending; sorting through the query parameter `sort`.
3. Above the table: "{0} of {1} entries used". Empty: `<vc:empty-state>` with the text "Press Watch on any item, case or index to follow it here." and a link to `/cs2/`. Entries without a price show the missing-value dash.
4. Tests: rows and order from sample data; empty state; remove round trip. Playwright: sign in, open the add page for `ak-47-redline`, confirm, see the row, see the identifier in `state.json`, remove it; once with JavaScript off.

**Acceptance.**
- [ ] Change since added is computed from `value_when_added` and shows a dash when that is null.
- [ ] The Playwright journey passes with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** "My movers" on the dashboard (ACC-034). Notes on entries and named lists (later, workstream MON).

### ACC-019 Notification channels and email verification

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:INotificationChannelService
- Depends on: ACC-003, ACC-005, ACC-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/NotificationChannels/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Email/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Email/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/NotificationChannels/`
- Read first: `docs/07-data-model.md` section 2.5 (`notification_channels`); `docs/02-product-specification.md` section 6.3 (Channels); `docs/06-architecture.md` section 7 (flow "Steam OpenID", last sentence); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** One service owns the visitor's delivery addresses; an account created through Steam can add and confirm an email address.

**Steps.**
1. `INotificationChannelService`: `ListAsync(userIdentifier)`; `GetVerifiedAsync(userIdentifier, channelType)`; `EnsureEmailChannelAsync(userIdentifier)` (creates the verified `Email` row for a user with a confirmed email); `SetEnabledAsync(channelIdentifier, bool)` (enabling clears `consecutive_failure_count` and `disabled_reason`; disabling sets `User`); `RemoveAsync`; `SendTestAsync` (one outbox row `ChannelTest`, deduplication key `channel-test:<channel>:<minute>`). Every method checks that the row belongs to the user.
2. `Settings/Email/Index` at `/account/settings/email/`: a form with one email field. POST stores an unverified `Email` channel row with `verification_token_hash` (convention 8) and `verification_expires_at_utc` = now + 24 hours, and queues `EmailVerification` to the new address with `confirmUrl` `/account/settings/email/confirm/?token=…`.
3. `Settings/Email/Confirm`: GET shows a button; POST consumes the token, marks the channel verified, sets `users.email`, `normalized_email` and `email_confirmed`, and removes the user's older `Email` channel rows. An address that is the confirmed email of another user shows "This address belongs to another account." and changes nothing.
4. Tests: ownership checks; expiry; single use; the conflict; test message deduplication.

**Acceptance.**
- [ ] An unverified channel is never returned by `GetVerifiedAsync`.
- [ ] Changing the address requires a press on the confirm page, not only a GET.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Telegram, Discord and web push channels (ACC-047 to ACC-050). The settings page that lists channels (ACC-029).

### ACC-020 Alert service with entitlement limits

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IAlertService
- Depends on: ACC-004, ACC-019, table:accounts-and-retention-additions
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Alerts/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsAlerts.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Alerts/`
- Read first: `docs/02-product-specification.md` section 6.3 (types, States, Throttling, Limits); `docs/07-data-model.md` section 2.5 (`alerts`, `alert_notification_channels`); decisions MON-1, MON-2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts are created, changed, paused and deleted through one service that validates every rule and enforces the alert limit on the server.

**Steps.**
1. `IAlertService`: `CreateAsync(userIdentifier, AlertDraft)`, `UpdateAsync`, `PauseAsync`, `ResumeAsync`, `DeleteAsync`, `GetQuotaAsync` returning `AlertQuota(Used, Limit)`. `Used` counts the user's alerts in state `Active` or `CoolingDown`; `Limit` is `Entitlements.MaximumAlerts`.
2. `AlertDraft`: target (variant, or index), `ConditionType`, `PriceBasis`, optional marketplace, threshold, `WindowKey` (`24-hours`, `7-days`), direction (`Up`, `Down`, `Either`), `IsRepeating`, channel identifiers. A case is addressed by the variant of its container item.
3. Validation (result `Invalid` with field keys): money threshold 0.01 to 1,000,000; percent 1 to 90; index change 0.5 to 20 percent; `LowestAsk` only for variants; all-time conditions need at least 90 rows in `reference_price_daily`; at least one channel, each verified, enabled and owned by the user; `BackInStock` is refused.
4. Create inside one transaction: check the quota (`LimitReached(limit)` when full; "Either" needs two free places and writes two rows), insert `alerts` with state `Active`, `is_enabled` 1, `is_armed` 1, `cooldown_minutes` from `Alerts:DefaultCooldownMinutes` (1440), `last_observed_value` = the current value of the basis, and one `alert_notification_channels` row per channel.
5. `PauseAsync` sets `Paused` with reason `User`; `ResumeAsync` re-checks the quota and re-arms. The fragment holds `Features:Alerts` false.
6. Tests: every validation rule; the limit at 50 and with a fake limit of 1; parallel creates cannot exceed the limit; triggered one-time alerts do not count; ownership.

**Acceptance.**
- [ ] The 51st active alert on the free tier is refused and nothing is written.
- [ ] An alert never references a channel of another user.
- [ ] No limit number appears in code.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Pages (ACC-021). Evaluation (ACC-022 to ACC-026). Pausing alerts on downgrade (workstream MON).

### ACC-021 Alert pages: create, edit, list and history

- Phase: 2
- Size: L
- Model: standard
- Provides: page:account-alerts
- Depends on: ACC-020, ACC-033, read-model:AlertListQuery, read-model:AlertNotificationHistoryQuery, component:AlertForm, component:DataTable, component:EmptyState, component:Badge
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Alerts/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Alerts/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Alerts/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/AlertTests.cs`
- Read first: `docs/02-product-specification.md` sections 3.22 (row `/account/alerts/`) and 6.3; `docs/04-traffic-growth-and-retention-playbook.md` section 4.1 (First alert); `docs/09-interface-design-system.md` section 4.9 (AlertForm); `docs/tasks/DES-design-system.md` task DES-069; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The visitor creates an alert from an item, case or index, and manages all alerts on `/account/alerts/`.

**Steps.**
1. All pages carry `[RequiresFeature("Alerts")]`. `Create` at `/account/alerts/create/?variant=` or `?index=`: `<vc:alert-form>` with `Item`, `Quota` from `GetQuotaAsync`, `AvailableChannels` from `INotificationChannelService` (only `Email` until other channels exist; an unconnected channel links to settings) and `ActionUrl`. Map "Price changes by more than" to direction `Either`. The form also offers basis (reference price or lowest ask) and "Repeat" as plain fields below the component.
2. POST calls `IAlertService`; field errors re-render the form; at the limit the component shows its upgrade panel. A visitor without a verified email channel is sent to `/account/settings/email/` first, with `return`.
3. After saving, redirect to `/account/alerts/` with the notice "Alert saved. {0} of {1} alerts left." and a "Send a test message" button (`SendTestAsync`). The create form shows the unticked newsletter box of ACC-033 and passes it to `INewsletterSignUpService` with source `AlertForm`.
4. `Index`: table with target, condition, channels, state (`<vc:badge>`), last triggered; row actions Edit, Pause or Resume, Delete (forms). Below it the last 50 notifications from `IAlertNotificationHistoryQuery`: time, alert, value, status per channel. Empty state with a link to `/cs2/`.
5. `Edit` at `/account/alerts/{identifier}/edit/`: the same form with `Alert` set; another user's identifier gives 404.
6. Tests per page model. Playwright: sign in, create a "falls below" alert for the sample variant, see it listed, pause, delete; JavaScript on and off.

**Acceptance.**
- [ ] The quota line and the limit come from the service, not from the page.
- [ ] Another user's alert cannot be read, edited or deleted (404).
- [ ] The Playwright journey passes with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Offering Telegram or browser notifications after the first alert (ACC-048, ACC-050). The alert button on public item pages (workstream WEB links to the create page).

### ACC-022 Alert evaluation job and trigger state machine

- Phase: 2
- Size: L
- Model: senior
- Provides: job:AlertEvaluationJob, contract:IAlertConditionEvaluator
- Depends on: ACC-005, table:accounts-and-retention-additions, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/AlertEvaluationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.AlertEvaluationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/AlertEvaluationJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `AlertEvaluationJob`) and 7 (Alerts); `docs/07-data-model.md` section 2.5 (`alerts`, `alert_events`, `alert_notification_channels`); `docs/02-product-specification.md` section 6.3 (Evaluation, States, Throttling); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The job that turns a met condition into one event and one queued message per channel, exactly once, and keeps the throttle state of each alert. The conditions themselves are plug-ins (ACC-023 to ACC-026).

**Steps.**
1. `IAlertConditionEvaluator`: `IReadOnlyCollection<AlertConditionType> ConditionTypes`, `bool HandlesIndexAlerts`, `Task<IReadOnlyList<AlertEvaluation>> EvaluateAsync(IReadOnlyList<Alert> alerts, AlertEvaluationContext context, CancellationToken)`. `AlertEvaluation(long AlertIdentifier, decimal? ObservedValue, bool IsConditionMet, bool HasMovedBack, DateTime TriggerBucketUtc, IReadOnlyDictionary<string, object?> PayloadValues)`; a null value means "no current data" and changes nothing.
2. Job, `IntervalSeconds` 300: read alerts with `is_enabled` 1 and state `Active` or `CoolingDown` in pages of 1,000 by identifier, group them by evaluator, and pass each result to `AlertTriggerProcessor`. Alerts without an evaluator are counted and skipped.
3. `AlertTriggerProcessor`, one transaction per alert: (a) `CoolingDown` past `cooldown_ends_at_utc` becomes `Active`; (b) a disarmed alert is armed again when `HasMovedBack` (the evaluator applies `Alerts:RearmPercent`, 2); (c) armed, met and `Active`: insert `alert_events` (a duplicate `(alert, bucket)` ends the step silently), add one outbox row `AlertTriggered` per verified, enabled channel of `alert_notification_channels` with key `alert:<alert>:<bucket>:<channel>` and the payload values plus `triggerCount`; a one-time alert becomes `Triggered`; a repeating alert is disarmed, `CoolingDown`, with `cooldown_ends_at_utc` = now + `cooldown_minutes`; (d) always store `last_observed_value`. An alert with no usable channel becomes `ChannelFailed`.
4. Fragment: the job section, `Alerts:DefaultCooldownMinutes` 1440, `Alerts:RearmPercent` 2. The job is skipped while `Features:Alerts` is false.
5. Tests with a fake evaluator: one event and one outbox row per channel when run twice; one-time stops; repeating waits for the cooldown and the move back; paused and triggered alerts are not read; counts are logged.

**Acceptance.**
- [ ] Running the job twice on the same data writes the same rows (a test proves it).
- [ ] A repeating alert never fires twice inside its cooldown.
- [ ] The job folder contains no price query; all values come from evaluators.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The evaluators (ACC-023 to ACC-026). Daily message limits and quiet hours (ACC-027). Message text (ACC-028).

### ACC-023 Alert evaluator: price above and below

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:alert-type-price-threshold
- Depends on: ACC-022, job:ReferencePriceJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/PriceThresholdEvaluator/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/PriceThresholdEvaluator/`
- Read first: `docs/02-product-specification.md` section 6.3 (table row "Price above / below", Evaluation, Wording); `docs/07-data-model.md` sections 2.2 (`reference_prices`, `marketplace_listing_summaries`) and 2.5 (`alerts`); decision PROD-5; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts of type `PriceAbove` and `PriceBelow` on a variant or case fire when the chosen basis crosses the threshold.

**Steps.**
1. `PriceThresholdEvaluator` handles `PriceAbove` and `PriceBelow` for alerts with a variant; `HandlesIndexAlerts` is false.
2. Basis `ReferencePrice`: `reference_prices` of the variant. Basis `LowestAsk`: the lowest ask among current rows of `marketplace_listing_summaries` (observed within 6 hours, PROD-5) across displayed marketplaces, or of `marketplace_identifier` when set. Read all values for a page of alerts in at most two statements. No current value gives a null observed value.
3. Crossing: `PriceAbove` is met when the value is at or above the threshold and `last_observed_value` was below it; `PriceBelow` is the mirror. `HasMovedBack`: the value is on the far side of the threshold by at least `Alerts:RearmPercent` percent of the threshold. Bucket: the evaluation time floored to `cooldown_minutes`.
4. Payload values: `variantName`, `itemPath`, `conditionType`, `thresholdValue`, `basis`, `referencePrice`, `changePercent24Hours`, `lowestAsk`, `lowestAskMarketplaceName`, `lowestAskObservedAtUtc`, `alertCreatedOnDate`.
5. Tests on sample data: crossing up and down; already beyond the threshold at creation does not fire; an expired price changes nothing; one marketplace only; the worked wording example (29.84 below 30.00).

**Acceptance.**
- [ ] An alert created while the price is already past the threshold fires only after the price returns and crosses again.
- [ ] A price older than 6 hours never fires an alert.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index level alerts (ACC-026).

### ACC-024 Alert evaluator: percent change

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:alert-type-percent-change
- Depends on: ACC-022, job:ReferencePriceJob-changes
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/PercentChangeEvaluator/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/PercentChangeEvaluator/`
- Read first: `docs/02-product-specification.md` sections 4 (change metric) and 6.3 (table row "Percent change", Wording); `docs/07-data-model.md` sections 2.2 (`reference_prices`) and 2.5 (`alerts`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts of type `ChangePercentAbove` and `ChangePercentBelow` on a variant fire when the 24 hour or 7 day change reaches the threshold.

**Steps.**
1. `PercentChangeEvaluator` handles both types for alerts with a variant; `HandlesIndexAlerts` is false. The observed value is the stored change percentage of `reference_prices` for the alert's `window_key` (`24-hours` or `7-days`); a null change gives a null observed value.
2. `ChangePercentAbove` is met when the change is at or above `threshold_value` and `last_observed_value` was below it; `ChangePercentBelow` when the change is at or below minus the threshold and the last value was above that. `HasMovedBack`: the change has returned inside the threshold by `Alerts:RearmPercent` percentage points.
3. Bucket as in ACC-023. Payload values: `variantName`, `itemPath`, `conditionType`, `windowKey`, `thresholdValue`, `changePercent`, `referencePrice`, `referencePriceObservedAtUtc`.
4. Tests: both directions, both windows, the null change, the re-arm rule, the push wording example (+12.4 percent in 24 hours).

**Acceptance.**
- [ ] A threshold of 10 with a change of +9.9 does not fire; +10.0 fires once.
- [ ] Alerts with `index_identifier` set are ignored by this evaluator.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index daily change alerts (ACC-026).

### ACC-025 Alert evaluator: new all-time high and low

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:alert-type-all-time-extreme
- Depends on: ACC-022, job:DailyRollupJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/AllTimeExtremeEvaluator/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/AllTimeExtremeEvaluator/`
- Read first: `docs/02-product-specification.md` section 6.3 (table row "New all-time high / low", Wording); `docs/07-data-model.md` sections 2.2 (`reference_price_daily`) and 2.5 (`alerts`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts of type `AllTimeHigh` and `AllTimeLow` fire when a daily close sets a new extreme for the variant.

**Steps.**
1. `AllTimeExtremeEvaluator` handles both types. It evaluates a variant only when `reference_price_daily` holds the close of yesterday (Coordinated Universal Time) and at least 90 daily rows; otherwise the observed value is null.
2. Met when yesterday's close is above (below) every earlier close. Find the earlier extreme and its date with one grouped statement per page of alerts. The bucket is the close date at 00:00, so a day fires at most once whatever the cooldown; `HasMovedBack` is always true.
3. Payload values: `variantName`, `itemPath`, `conditionType`, `closeValue`, `closeDate`, `previousExtremeValue`, `previousExtremeDate`.
4. Tests: new high, new low, equal to the extreme (no trigger), 89 days of history (no evaluation), a second run on the same day (no second event), the wording example (4.12, previous 4.20 on 3 Nov 2026).

**Acceptance.**
- [ ] A close equal to the previous extreme does not fire.
- [ ] The same close never produces two events.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Intraday extremes (not offered).

### ACC-026 Alert evaluator: index move

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:alert-type-index-move
- Depends on: ACC-022, job:IndexDailyCloseJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Alerts/IndexMoveEvaluator/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/IndexMoveEvaluator/`
- Read first: `docs/02-product-specification.md` section 6.3 (table row "Index move", Wording); `docs/07-data-model.md` sections 2.3 (`index_values`) and 2.5 (`alerts`); decision PROD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts on an index fire at the daily close: on a daily change of the chosen size, or on the level passing a value.

**Steps.**
1. `IndexMoveEvaluator` has `HandlesIndexAlerts` true and handles the four types `ChangePercentAbove`, `ChangePercentBelow`, `PriceAbove`, `PriceBelow` for alerts with `index_identifier` set. The job routes index alerts only to this evaluator.
2. It evaluates an index only when the newest daily `index_values` row is final (`is_final` 1) and newer than the alert's last bucket; a provisional close gives a null observed value.
3. Change types: the close against the previous final close, in percent, compared with the threshold as in ACC-024. Level types: the close against the threshold, with the crossing rule of ACC-023. Bucket: the close date at 00:00. `HasMovedBack` as in the matching variant evaluator.
4. Payload values: `indexName`, `indexPath`, `conditionType`, `thresholdValue`, `closeValue` (two decimals), `changePercent`, `closeDate`.
5. Tests: change up and down, level crossing, provisional close, one event per close, the wording example (1,042.37, −2.6 percent).

**Acceptance.**
- [ ] Nothing fires from an hourly indicative value or a provisional close.
- [ ] Index values are passed on with two decimals.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Alerts on game currencies (workstream EXP follow-up).

### ACC-027 Dispatch rules: daily limit, quiet hours and channel failures

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:alert-throttling
- Depends on: ACC-008, ACC-009, table:accounts-and-retention-additions
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Notifications/DispatchRules/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.NotificationDispatchRules.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Notifications/DispatchRules/`
- Read first: `docs/02-product-specification.md` section 6.3 (Throttling); `docs/06-architecture.md` section 7 (Alerts, from "`NotificationDispatchJob` counts"); `docs/07-data-model.md` section 2.5 (`notification_throttle_counters`, `notification_channels`, `users`) and 2.6 (`entitlements`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alert messages respect the daily limit per channel, the visitor's quiet hours, and a channel that keeps failing is switched off with one email.

**Steps.**
1. Three `INotificationDispatchFilter` classes; they act only on the templates `AlertTriggered` and `AlertDailySummary`, never on sign-in or service messages.
2. `QuietHoursFilter`: with both `quiet_hours_*_local` set, convert now to `users.time_zone_name` (null is Coordinated Universal Time; a window may pass midnight) and answer `HoldUntil` the end of the window.
3. `DailyLimitFilter`: the limit is `Plans:<PlanName>:MaximumNotificationsPerChannelPerDay` for the user's `entitlements.plan_name` (no row is `Free`); the fragment holds `Plans:Free` 20. Upsert the counter row of `(user, channel, today)`; below the limit increase `sent_count` after a successful send; at the limit answer `Cancel("daily limit")` and increase `suppressed_count`.
4. `DailySummaryStep` (called by the filter once per job run): for counters of an earlier date with `suppressed_count` above 0 and no `summary_sent_at_utc`, add one outbox row `AlertDailySummary` (key `alert-summary:<user>:<channel>:<date>`, payload `suppressedCount`, `date`) and set the time.
5. `ChannelFailureFilter.AfterSendAsync`: a sent message resets `consecutive_failure_count`; a row that ends `Failed` increases it; at `Alerts:ChannelFailureLimit` (3) set `is_enabled` 0 and `disabled_reason` `DeliveryFailures`, set alerts whose channels are all disabled to `ChannelFailed`, and queue one `ChannelDisabled` email (key `channel-disabled:<channel>`). A permanent failure of a `WebPush` channel deletes its row (data sources section 8.1).
6. Tests: the 21st message of a day is cancelled and summarised once; quiet hours across midnight and in `Europe/Copenhagen`; three failures disable the channel and send one email.

**Acceptance.**
- [ ] A magic-link email is never held or counted.
- [ ] At most one summary per user, channel and day.
- [ ] A disabled channel produces exactly one `ChannelDisabled` email.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Pro limit of 200 (configuration added by workstream MON). Re-enabling a channel (ACC-019).

### ACC-028 Alert notification templates

- Phase: 2
- Size: L
- Model: standard
- Provides: feature:alerts-email
- Depends on: ACC-007, ACC-008, ACC-021, ACC-023, ACC-024, ACC-025, ACC-026, ACC-027
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Templates/AlertTriggered/`, `site/src/VirtualEconomyIndex.Notifications/Templates/AlertDailySummary/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/AlertTriggered/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/AlertDailySummary/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Alerts/EmailAlertEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` section 6.3 (Wording; reproduce it exactly); `docs/04-traffic-growth-and-retention-playbook.md` sections 4 (loop 1) and 4.1 (First alert); `docs/09-interface-design-system.md` section 12.1; decision DATA-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The text of every alert message for every channel. With it an alert travels from a price change to an email, which completes email alerts.

**Steps.**
1. `AlertTriggered`, one template class per channel (`Email`, `Telegram`, `Discord`, `WebPush`), each switching on the payload's `conditionType` and using the payload values listed in ACC-023 to ACC-026. Wording and examples exactly as product specification section 6.3: email subject and body for price alerts; the one-line form for Telegram and Discord with the short exterior (`FT`); the push title; the index line; the all-time line.
2. Every message names the source and observation time (DATA-3), links to the item or index page with `utm_source=alert&utm_medium=<channel>`, and email adds "View item" and "Manage alerts" (`/account/alerts/`). No sentence advises buying or selling.
3. When `triggerCount` is 1, the email ends with one line suggesting an alert on the opposite side, linking to the create page.
4. `AlertDailySummary` (all four channels): "{0} more alerts fired today and were not sent one by one. See them all on your alerts page."
5. Tests: each wording example of the specification is reproduced character for character from a fixture payload; missing optional values (no lowest ask) drop their sentence; HTML encoding of item names.
6. `EmailAlertEndToEndTests` (integration): sample data, an alert on the pinned variant, a changed reference price, then `AlertEvaluationJob` and `NotificationDispatchJob` with the `Log` transport produce one email with the expected subject.

**Acceptance.**
- [ ] The six wording examples of product specification section 6.3 are passing tests.
- [ ] The integration test sends exactly one email for one crossing.
- [ ] No template contains the words "buy", "sell" or "should".
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Senders for Telegram, Discord and web push (ACC-048 to ACC-050); their templates exist here so those tasks add no text.

### ACC-029 Account settings page

- Phase: 2
- Size: M
- Model: standard
- Provides: page:account-settings
- Depends on: ACC-014, ACC-019, component:FormField, component:Select, component:Toggle
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/Settings/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Index.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Settings/Index/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Settings/`
- Read first: `docs/02-product-specification.md` sections 3.22 (row `/account/settings/`), 6.1 and 6.3 (quiet hours); `docs/07-data-model.md` section 2.5 (`users`, `user_external_logins`, `notification_channels`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/settings/` is where the visitor manages profile values, sign-in methods and delivery channels.

**Steps.**
1. Sections, each its own form and POST handler: (1) display name (1 to 60 characters); (2) email, read-only with a link to `/account/settings/email/`; (3) connected sign-ins: Steam and Google, each shown only while its `Authentication:<Method>:Enabled` is true, with "Connect" (posts to the method's sign-in endpoint of ACC-012 or ACC-013) or "Disconnect"; (4) channels: every row of `INotificationChannelService.ListAsync` with state, "Send test", enable or disable, remove; (5) currency (`preferred_currency_code`, the selectable currencies of configuration); (6) time zone (`TimeZoneInfo` identifiers of the time zone database) and quiet hours start and end; (7) links: newsletter (`/account/settings/newsletter/`), privacy (`/account/privacy/`), export, delete, sign out.
2. `IAccountSettingsService` performs the writes. Disconnecting is refused when it would leave the account without any sign-in method (no confirmed email and no other login): "Add an email address before you disconnect Steam."
3. Quiet hours need both values or neither; equal values are refused.
4. Tests: each handler; the last-method rule; an invalid time zone; another user's channel identifier gives 404.

**Acceptance.**
- [ ] An account always keeps at least one way to sign in.
- [ ] Each section saves independently and returns to the page with a notice.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The billing section (workstream MON). Connecting Telegram, Discord or browser notifications (ACC-048 to ACC-050 add their own pages, linked from the channel list when their flag is on).

### ACC-030 Data export

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:account-data-export, contract:IAccountDataExportSection
- Depends on: ACC-003, milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/DataExport/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Export/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Export/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/DataExport/`
- Read first: `docs/06-architecture.md` section 11 (personal data table and the paragraph after it); `docs/08-data-sources-and-compliance.md` sections 8.1 and 8.4; `docs/07-data-model.md` sections 2.5 and 2.6; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** "Download my data": one JSON file with every row that references the signed-in user.

**Steps.**
1. `IAccountDataExportSection`: `string SectionName`, `Task WriteAsync(long userIdentifier, Utf8JsonWriter writer, CancellationToken)`. The export collects all registered sections in ordinal name order, so other workstreams add theirs without an edit here.
2. Sections in this task, one class each: `account` (`users` columns except stamps and lockout fields), `signInMethods`, `notificationChannels` (no token hashes), `watchlists` with entries, `alerts` with channels and events, `notifications` (outbox rows: template, channel, status, times, payload), `portfolios` with holdings and valuations, `inventoryImports`, `newsletterSubscriptions` (no token values), `plan` (`entitlements` and `subscriptions` rows without provider payloads).
3. `Export/Index` at `/account/export/`: GET explains the content; POST streams `virtualeconomyindex-account-<date>.json` with `Content-Disposition: attachment`, at most one export per user per minute.
4. Tests on sample data: every section present; another user's rows never appear; no hash, stamp or token in the output (assert by column name list); the file parses as JSON.

**Acceptance.**
- [ ] A reflection test fails when an entity of `VirtualEconomyIndex.Domain.Accounts` with a `UserIdentifier` property has no section.
- [ ] The response is `private, no-store` and is produced only by POST.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** CSV export of portfolios and history (workstream MON). The request log of data sources section 8.4 (owner process).

### ACC-031 Account deletion

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:account-deletion, contract:IAccountDeletionService
- Depends on: ACC-003, ACC-005, ACC-009, table:accounts-and-retention-additions
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/AccountServices/AccountDeletion/`, `site/tests/VirtualEconomyIndex.Data.Tests/AccountServices/AccountDeletion/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Delete/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Delete/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsDeletion.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Delete/`
- Read first: `docs/06-architecture.md` sections 9.6 (restore) and 11 (paragraph on `/account/delete/`); `docs/07-data-model.md` section 2.6 (`account_deletions`); `docs/08-data-sources-and-compliance.md` sections 8.1 and 8.4; `docs/02-product-specification.md` section 6.1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A visitor deletes the account and all personal data at once; the same service is used by the inactivity job.

**Steps.**
1. `IAccountDeletionService.DeleteAsync(long userIdentifier, AccountDeletionReason reason, CancellationToken)` in the Data folder (callable from `web` and `worker`). One transaction: read the confirmed email; cancel the user's `Pending` outbox rows; delete the user (foreign keys cascade to channels, watchlists, alerts, portfolios, imports; `subscriptions`, `newsletter_subscriptions` and outbox rows keep a null user); insert the `account_deletions` row; queue `AccountDeleted` to the email with a null user.
2. A test lists every table with a `user_identifier` column from the model and asserts that no row of the deleted user remains except the set-null tables and the deletion log.
3. `Delete/Index` at `/account/delete/`: GET lists what is removed, that value cards stop working at once, that backups expire within 12 months, and warns when a `subscriptions` row is `Active` ("Cancel your subscription first; deleting the account does not cancel billing.").
4. POST requires a tick box and a fresh sign-in: the claim `auth_time` must be younger than `Accounts:Deletion:FreshSignInMinutes` (10), otherwise redirect to `/account/sign-in/?return=/account/delete/` after signing out. Then delete, sign out, and show a static confirmation page.
5. Tests: cascade completeness; the log row; the email; the stale session path; `/share/<token>/` of the user answers 404 afterwards (query level).

**Acceptance.**
- [ ] After deletion no table except `account_deletions` holds the user's identifier.
- [ ] Deletion without a fresh sign-in is impossible.
- [ ] The service has no reference to the Web or Notifications project.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Re-applying the deletion log after a restore from simply.com's backups (HOST-6). Cancelling a subscription at the merchant of record (workstream MON).

### ACC-032 Inactive account deletion job

- Phase: 2
- Size: S
- Model: standard
- Provides: job:InactiveAccountDeletionJob
- Depends on: ACC-031
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/InactiveAccountDeletionJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.InactiveAccountDeletionJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/InactiveAccountDeletionJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `InactiveAccountDeletionJob`) and section 8 (`Accounts:*`); `docs/08-data-sources-and-compliance.md` section 8.1 (row "Account record"); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Accounts unused for 24 months are deleted after a warning email 30 days before.

**Steps.**
1. Schedule `DailyAtUtc` 04:00. Options `Accounts:InactiveAfterMonths` 24 and `Accounts:InactivityWarningDays` 30.
2. Warn: users whose `last_signed_in_at_utc` is older than 24 months minus 30 days, with no `inactivity_warning_sent_at_utc`, a confirmed email, and no `subscriptions` row in `Active`, `PastDue` or `Paused`: queue `InactivityWarning` (key `inactivity-warning:<user>:<date>`) and set the column in the same transaction. Users without an email get the column set and no message.
3. Delete: users whose warning is at least 30 days old and who have not signed in since: `IAccountDeletionService.DeleteAsync(user, Inactivity)`, one transaction per user, at most 500 per run.
4. Tests with `FakeTimeProvider`: warning at the right day; no second warning; sign-in clears the warning (ACC-002) and prevents deletion; a subscriber is skipped; a user without a 30-day-old warning is never deleted.

**Acceptance.**
- [ ] No user is deleted without a warning that is at least 30 days old.
- [ ] The job logs warned, deleted and skipped-for-subscription counts.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The deletion itself (ACC-031).

### ACC-033 Newsletter sign-up form, confirmation and unsubscribe

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:newsletter-sign-up-form, contract:INewsletterSignUpService
- Depends on: ACC-003, table:growth-and-distribution, component:Checkbox
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/Newsletter/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsNewsletter.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Newsletter/`
- Read first: `docs/07-data-model.md` section 2.5 (table `newsletter_subscriptions`); `docs/tasks/GRO-growth-and-distribution.md` sections "Schema requested from DAT" (row `newsletter_subscriptions`: the derived unsubscribe token) and "Capabilities requested from other workstreams", and task GRO-026; `docs/06-architecture.md` section 7 (Newsletter); `docs/02-product-specification.md` section 6.5; `docs/08-data-sources-and-compliance.md` section 8.1 (row "Email address for the newsletter"); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The site half of the double opt-in: the unticked box that requests a subscription, and the pages a subscriber reaches from the emails.

**Steps.**
1. `INewsletterSignUpService.RequestAsync(string email, long? userIdentifier, string sourceName, CancellationToken)`: insert a `newsletter_subscriptions` row with `list_name` `Weekly`, status `PendingConfirmation`, `email` and `normalized_email`, `consent_text_version` from `Newsletter:ConsentTextVersion`, and `unsubscribe_token_hash` = SHA-256 of the derived unsubscribe token (HMAC-SHA-256 with `Newsletter:UnsubscribeTokenSecret`, as the GRO file states), or do nothing when the address already has a `PendingConfirmation` or `Confirmed` row for that list; an `Unsubscribed` row returns to `PendingConfirmation` with `confirmation_sent_at_utc` cleared. It sends nothing: the confirmation email is sent by `NewsletterConfirmationJob` (`GRO-026`). Column names and values are those of data model section 2.5.
2. `_NewsletterOptIn.cshtml` partial and `NewsletterOptInInput`: an unticked `<vc:checkbox>` with the consent sentence (resource; wording confirmed by the legal review) for the alert form, the import page and onboarding.
3. `Newsletter/Confirm` at `/account/newsletter/confirm/?token=` (`AnonymousAccountPageModel`): GET shows a button; POST hashes the token, finds `confirmation_token_hash`, sets the confirmed state and time. Unknown tokens show "This link is no longer valid."
4. `Newsletter/Unsubscribe` at `/account/newsletter/unsubscribe/?token=`: GET shows a button; POST hashes the token, finds `unsubscribe_token_hash` and sets `Unsubscribed` with its time. The POST is the one-click unsubscribe of `List-Unsubscribe-Post` and is exempt from anti-forgery, because the token is the proof.
5. `Settings/Newsletter/Index` at `/account/settings/newsletter/`: the signed-in visitor's state with subscribe (source `Settings`) and unsubscribe buttons. The fragment holds `Features:Newsletter` false.
6. Tests: one row per address; no email queued; confirm and unsubscribe by POST only; GET changes nothing; the exempt POST works without a token cookie.

**Acceptance.**
- [ ] A GET request never confirms or unsubscribes.
- [ ] The box is unticked by default everywhere it is rendered.
- [ ] Neither public page needs a session.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sending any newsletter email, expiry of pending rows, the weekly issue (workstream GRO). The footer sign-up form (not specified).

### ACC-034 Account dashboard

- Phase: 2
- Size: M
- Model: standard
- Provides: page:account-dashboard
- Depends on: ACC-018, ACC-021, read-model:PortfolioQuery, read-model:WatchlistQuery, read-model:AlertNotificationHistoryQuery, read-model:MoversQuery, component:StatisticTile, component:MoversList, component:Callout
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/Dashboard/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Index.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Index/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Dashboard/`
- Read first: `docs/02-product-specification.md` section 3.22 (row `/account/` dashboard); `docs/04-traffic-growth-and-retention-playbook.md` sections 4 (loops 2 and 4) and 4.1 (First sign-in); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/` gives a returning visitor one screen: what the inventory is worth, what moved on the watchlist, which alerts fired, and for a new account the three first steps.

**Steps.**
1. Sections in order: (1) portfolio value tile of the first portfolio (current value, 24 hour change; a 30 day chart partial `_PortfolioValueHistory` rendered with `<partial optional="true">`, supplied later by ACC-044) or, without a portfolio, a call to action linking to `/cs2/tools/inventory-value/`; (2) "My movers": watchlist entries by absolute 24 hour change, top 10; (3) the 5 newest alert notifications with a link to `/account/alerts/`.
2. `FirstRunStepsBuilder`: three steps with done or open state: import inventory (done when a portfolio exists); add 5 suggested watchlist items (the top five 24 hour gainers from `IMoversQuery`, each a form posting to `/account/watchlist/toggle/`; done at 3 or more entries); create one alert (link to the create page for the first watchlist entry; done when any alert exists). The block disappears when all three are done.
3. A user without a confirmed email sees a `<vc:callout>`: "Add an email address to receive alerts" linking to `/account/settings/email/`, and a second link "Get the weekly report" to `/account/settings/newsletter/` when `Features:Newsletter` is true.
4. Each section is hidden when its feature flag is false. Tests: new account, account with data, flags off; no query runs for a hidden section.

**Acceptance.**
- [ ] A new account sees the three first-run steps and no empty tables.
- [ ] The page renders with every optional partial absent.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The value history chart (ACC-044). Suggested alerts from the most valuable inventory items (ACC-042, with inventory tracking).

### ACC-035 Steam inventory fetch client with rate limiting

- Phase: 2
- Size: M
- Model: senior
- Provides: connector:SteamInventory
- Depends on: milestone:skeleton, contract:RecordedResponseHandler, owner:steam-web-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/SteamInventory/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamInventory.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/SteamInventory/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.10 (paragraph "Steam Web API key" and row "Endpoints not used") and 8.1; `docs/06-architecture.md` section 4.2 (row `InventoryImportJob`); `docs/02-product-specification.md` section 5.5; decision DATA-4; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A client that reads one public Steam inventory and resolves a profile name, slowly and politely, without any logged-in endpoint.

**Steps.**
1. `ISteamInventoryClient`: `Task<SteamInventoryFetchResult> FetchAsync(string steamIdentifier, int applicationIdentifier, CancellationToken)` and `Task<string?> ResolveProfileNameAsync(string profileName, CancellationToken)`.
2. Fetch: the public inventory endpoint `/inventory/<steamIdentifier>/<applicationIdentifier>/2` on `SteamInventory:BaseAddress` (`https://steamcommunity.com`), paged with the cursor the response returns, at most `SteamInventory:MaximumPages` (5). Verify the path, page size, cursor field and status codes on the day; never send a cookie. Result: status `Done`, `PrivateInventory` (403), `NotFound` or `SourceUnavailable` (429, 5xx, timeout), and items grouped by `market_hash_name` with a summed quantity; assets without a market name are dropped.
3. Resolve: Steam Web API `ISteamUser/ResolveVanityURL/v1` with `Authentication:Steam:ApplicationKey`; null when not found or the key is empty.
4. One shared token-bucket limiter for both calls: `SteamInventory:RateLimit:TokensPerPeriod` 1, `PeriodSeconds` 6; `MaximumRequestsPerDay` 10,000 (the key allows 100,000); after HTTP 429 pause all calls for `ResumeAfterTooManyRequestsSeconds` (900). `SteamInventory:Enabled` false is the kill switch: every call returns `SourceUnavailable`.
5. The descriptive User-Agent of data sources section 1.2. Tests with recorded fixtures: one page, two pages, private, not found, 429 then pause, grouping, kill switch, no `Cookie` header in any request. Write in "Follow-up needed" the open question whether reading a profile other than the visitor's own is covered by the Steam Web API terms (legal review).

**Acceptance.**
- [ ] No request carries a cookie or a session parameter.
- [ ] The limiter allows at most one request per 6 seconds in a test with a fake clock.
- [ ] The four "Verify" results are in the completion note.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Queueing, storage and matching (ACC-036, ACC-037). Steam Community Market prices (`ING-014`).

### ACC-036 Inventory fetch request service

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IInventoryFetchRequestService
- Depends on: table:accounts-and-retention-additions, read-model:InventoryImportResultQuery, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/AccountServices/InventoryRequests/`, `site/tests/VirtualEconomyIndex.Data.Tests/AccountServices/InventoryRequests/`
- Read first: `docs/02-product-specification.md` section 5.5; `docs/07-data-model.md` sections 2.5 (`inventory_imports`) and 7 (`InventoryImportResult`); `docs/06-architecture.md` sections 7 (Inventory value and value card) and 8 (`Inventory:*`); `docs/tasks/TLS-tools.md` task TLS-016; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The contract the inventory value tool, the Discord bot and the portfolio pages call to queue an inventory read and to fetch its result. It only reads and writes rows; `InventoryImportJob` does the fetching.

**Steps.**
1. `IInventoryFetchRequestService`: `Task<InventoryFetchRequestResult> RequestAsync(string profileText, string clientAddressHash, CancellationToken)`; `RequestForUserAsync(string steamIdentifier, long userIdentifier, long? portfolioIdentifier, CancellationToken)`; `Task<InventoryFetchResult?> GetAsync(string resultToken, CancellationToken)`.
2. `InventoryFetchRequestResult(InventoryFetchRequestStatus Status, string? ResultToken)` with `Accepted`, `ProfileInvalid`, `VisitorLimitReached`, `FeatureDisabled` (flag `Features:InventoryValue`).
3. `SteamProfileTextParser`: accepts `steamcommunity.com/profiles/<17 digits>` and `steamcommunity.com/id/<name>` with or without scheme, `www` and trailing slash, or 17 digits; anything else is `ProfileInvalid`.
4. `RequestAsync`: refuse when 5 rows with this `requester_address_hash` were requested in the last hour. For a known identifier, reuse the newest row of that profile and game younger than `Inventory:CacheMinutes` (60) by returning its token. Otherwise insert a `Queued` row with a new 22-character token, the game `cs2`, and `expires_at_utc` = now + `Inventory:AnonymousResultHours` (24). A profile name is stored as `steam_identifier` `pending` with `result` = `{ "profileName": … }`; the job resolves it.
5. `GetAsync`: null for an unknown or expired token; otherwise `InventoryFetchResult(State, CompletedAtUtc, Holdings, PreviousResult)` from `IInventoryImportResultQuery`, mapping the stored status `SourceUnavailable` to the state `SteamUnavailable` and attaching the newest earlier `Done` result of the same profile in that case. `Holdings` carry name, category, quantity, current reference price and the prices 24 hours and 7 days ago, ready for `InventoryValueCalculator` (`TLS-015`).
6. Tests: parser table; the visitor limit; cache reuse; expiry; state mapping; the profile text is stored nowhere except the pending row.

**Acceptance.**
- [ ] Method names, parameters and states match what `TLS-016` and `GRO-019` call.
- [ ] A sixth profile in one hour from one address hash is refused.
- [ ] The folder contains no HTTP call.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calling Steam (ACC-035, ACC-037). The tool page (`TLS-016`). Deleting expired rows (`DataRetentionJob`, `ING-026`).

### ACC-037 Inventory import job

- Phase: 2
- Size: M
- Model: senior
- Provides: job:InventoryImportJob, feature:steam-inventory-fetch
- Depends on: ACC-035, ACC-036, contract:IVariantMatcher, job:ReferencePriceJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Portfolios/InventoryImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.InventoryImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Portfolios/InventoryImportJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `InventoryImportJob`) and section 8 (`Inventory:*`); `docs/07-data-model.md` section 2.5 (`inventory_imports`, `portfolio_holdings` and the paragraph between them); `docs/02-product-specification.md` section 5.5 (Process, States); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Queued inventory reads are fetched, matched to variants and valued; with this job the inventory fetch works end to end.

**Changed on 2026-12-23 (project manager).** The public tool "Inventory value" (TLS-016) no longer waits for this job: it reads Steam while its visitor waits, one inventory at a time, with the limit `SteamInventory:MaximumReadSeconds`. TECH-4 is about background work and stays as it is. This job is needed only for reads that belong to a portfolio (step 5); it must claim only rows with a `portfolio_identifier`.

**Steps.**
1. Schedule `IntervalSeconds` 5, which in practice means every `/jobs/run` call (TECH-4), so a queued fetch starts within about 5 minutes; skipped while `Features:InventoryValue` is false. Each step claims up to 5 `Queued` rows with `FOR UPDATE SKIP LOCKED` and set `Fetching`.
2. A row with `steam_identifier` `pending`: resolve the profile name with `ISteamInventoryClient`; not found ends the row as `NotFound`. If a `Done` row of the same identifier and game younger than `Inventory:CacheMinutes` exists, copy its result instead of fetching.
3. Fetch with `ISteamInventoryClient.FetchAsync(identifier, 730)`. Map names to variants with `IVariantMatcher`; read the reference prices in one statement. Write `result` (the array of data model section 2.5, at most `Inventory:MaximumHoldings` 5,000 entries, largest value first), `item_count`, `priced_item_count`, `unpriced_item_count`, `total_value`, the status and `completed_at_utc`.
4. `SourceUnavailable` from the client: return the row to `Queued` with an attempt counter kept in `result`; after 3 attempts end it as `SourceUnavailable`. The previous good import stays in use.
5. A row with `portfolio_identifier`: in the same transaction replace that portfolio's holdings with `source_name` `InventoryImport` (matched variants only) and set `last_inventory_import_identifier`; manual holdings are untouched. A failed import changes no holding.
6. Tests with a fake client: done with the worked example of section 5.5 (33.00, 4, 3, 1); private; not found; three failures; cache copy; portfolio replacement keeps manual holdings; a finished row is never fetched again.

**Acceptance.**
- [ ] The worked example of product specification section 5.5 is a passing test.
- [ ] Two parallel runs never fetch the same row.
- [ ] The job logs fetched, private and failed counts and no Steam identifier.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Daily re-import of linked portfolios (ACC-042). Valuation history (ACC-044).

### ACC-038 Portfolio service with entitlement limits

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IPortfolioService
- Depends on: ACC-004, ACC-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/Portfolios/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AccountsPortfolios.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Portfolios/`
- Read first: `docs/02-product-specification.md` section 6.4 (Model, Limits, States); `docs/07-data-model.md` section 2.5 (`portfolios`, `portfolio_holdings`); decisions MON-1, MON-2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Portfolios are created, renamed, filled from an inventory result and deleted through one service that enforces the portfolio limit.

**Steps.**
1. `IPortfolioService`: `CreateAsync(userIdentifier, name)`, `RenameAsync`, `DeleteAsync`, `CreateFromImportAsync(userIdentifier, resultToken, name)`, `GetQuotaAsync`. Names are 1 to 60 characters; `display_currency_code` is the user's preferred currency or `USD`.
2. Limit: the count of the user's portfolios against `Entitlements.MaximumPortfolios` (3 on Free), checked inside the transaction; result `LimitReached(limit)`.
3. `CreateFromImportAsync`: read the result with `IInventoryFetchRequestService.GetAsync`; it must be `Done`. Create the portfolio and copy every matched holding as a `portfolio_holdings` row with `source_name` `InventoryImport` and no purchase price; unmatched names are not copied and their count is returned. This is the basic import: the portfolio is not linked (`steam_identifier` stays null) and is not refreshed.
4. Every method checks ownership. The fragment holds `Features:Portfolios` false.
5. Tests: the limit at 3 and with a fake limit of 1; parallel creates; import of the worked example (3 holdings copied, 1 unmatched reported); a result that is not `Done` is refused; ownership.

**Acceptance.**
- [ ] The fourth portfolio on the free tier is refused.
- [ ] An imported portfolio has `steam_identifier` null.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Linking a portfolio to Steam for daily re-import (ACC-042). Manual holdings (ACC-045).

### ACC-039 Portfolio pages

- Phase: 2
- Size: M
- Model: standard
- Provides: page:account-portfolios
- Depends on: ACC-038, read-model:PortfolioQuery, calculator:InventoryValue, component:PortfolioTable, component:StatisticTile, component:EmptyState, component:DataTable
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Detail.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Detail.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Index.resx`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Detail.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Portfolios/Index/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Portfolios/Detail/`
- Read first: `docs/02-product-specification.md` sections 3.22 and 6.4 (Valuation, Page sections, States); `docs/09-interface-design-system.md` section 4.3 (PortfolioTable); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/portfolios/` lists the visitor's portfolios and `/account/portfolios/{identifier}/` shows one with its holdings valued at current reference prices.

**Steps.**
1. Both pages carry `[RequiresFeature("Portfolios")]`. `Index`: one row per portfolio (name, holdings, current value), "{0} of {1} portfolios used", a create form (name), and a link to `/cs2/tools/inventory-value/` labelled "Import a Steam inventory". Empty: `<vc:empty-state>` offering import.
2. `Detail` (`{identifier:long}`; another user's portfolio gives 404), from `IPortfolioQuery`: a value tile (Σ quantity × reference price; unpriced holdings are excluded and their count is shown as "{0} not priced"); `<vc:portfolio-table>` with `CanExport` false; allocation by category as a table with share percentages; rename and delete forms.
3. Extension points, each `<partial name="…" optional="true" />` so later tasks add a file and never edit this page: `_PortfolioInventoryLink` (ACC-042), `_PortfolioValueCard` (ACC-043), `_PortfolioValueHistory` (ACC-044), `_PortfolioHoldingEditor` (ACC-045). Each receives the portfolio read model.
4. Tests: totals of the worked example; not-priced count; 404 for another user; the page renders with all four partials absent.

**Acceptance.**
- [ ] Unpriced holdings never enter a total.
- [ ] The detail page works when none of the optional partials exists.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The value chart and 24 hour, 7 day and 30 day changes (ACC-044). CSV export (workstream MON). The value card button (ACC-043).

### ACC-040 Portfolio import from an inventory result

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:portfolio-inventory-import
- Depends on: ACC-012, ACC-033, ACC-037, ACC-039
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Import/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Import/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Portfolios/Import/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/PortfolioImportTests.cs`
- Read first: `docs/02-product-specification.md` sections 5.5 (Inputs, Outputs) and 6.4; `docs/tasks/TLS-tools.md` task TLS-016 (step 4 and "Out of scope"); `docs/04-traffic-growth-and-retention-playbook.md` section 4.1 (First sign-in); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The two bridges between the public inventory tool and the account: "Track this daily" turns a result into a portfolio, and "Use my Steam account" values the signed-in visitor's own inventory.

**Steps.**
1. `Import/Index` at `/account/portfolios/import/?result={token}` (and `&card=1`): requires sign-in (the sign-in return path keeps the query). GET shows the result's total, item count and not-priced count from `IInventoryFetchRequestService.GetAsync`, a name field (default "My inventory"), the portfolio quota and the newsletter box of ACC-033 (source `InventoryResult`). A token that is unknown, expired or not `Done` shows a message and a link back to the tool.
2. POST: `IPortfolioService.CreateFromImportAsync`; on success redirect to the portfolio, or with `card=1` to `/account/portfolios/{identifier}/card/` when `Features:ShareCards` is true. At the limit show the notice with the limit.
3. `Import/Steam` at `/account/portfolios/import/steam/`: GET shows a "Value my Steam inventory" button, or, for an account without a Steam login, a link to connect Steam in settings. POST calls `RequestForUserAsync(steamIdentifier, userIdentifier, null)` and redirects to `/cs2/tools/inventory-value/?result={token}`.
4. Tests with a fake service: each token state; quota; both redirects. Playwright with a fake Steam client in the test host: paste a profile on the tool page, press "Track this daily", sign in, confirm, see the portfolio with its holdings.

**Acceptance.**
- [ ] The profile or Steam identifier never appears in a URL of this flow.
- [ ] The Playwright journey passes with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The tool page and its buttons (`TLS-016`). Creating the card (ACC-043).

### ACC-041 Privacy controls

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:account-privacy-controls
- Depends on: ACC-029, ACC-030, ACC-031, ACC-038
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Privacy/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/Privacy/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Privacy/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Privacy/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Privacy/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 8.1, 8.3, 8.4 and 8.7; `docs/02-product-specification.md` sections 6.1 and 6.4 (Value card); `docs/07-data-model.md` section 2.5 (`portfolios`, `inventory_imports`, `users`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** `/account/privacy/` shows the visitor exactly what is stored and gives one-press controls for everything that is optional.

**Steps.**
1. Section "What we store": the visitor's own values for each row of data sources section 8.1 that applies (sign-in methods; the three Steam fields; email; counts of watchlist entries, alerts, portfolios, imports and channels), each with its retention sentence.
2. Controls, each a POST handler through `IPrivacyControlService`: (a) "Disconnect my Steam inventory": clear `steam_identifier` and `last_inventory_import_identifier` on every portfolio and delete the user's `inventory_imports` rows; holdings stay as they are; (b) "Remove all value cards": set `is_share_enabled` 0 and clear `share_token` and `share_card_snapshot` on every portfolio; (c) "Remove all delivery channels except email"; (d) "Stop marketing email": clear `marketing_consent_at_utc` and link to the newsletter page.
3. Links to export (ACC-030), delete (ACC-031), sign out everywhere (ACC-014), the privacy policy and `privacy@virtualeconomyindex.com`.
4. Nothing here makes anything public: there is no switch that publishes a profile (data sources section 8.3; public profiles are ACC-054).
5. Tests: each control changes only the signed-in user's rows; a revoked card's token no longer resolves; the stored-data section shows no value of another user.

**Acceptance.**
- [ ] After "Remove all value cards" every `/share/<token>/` of the user answers 404.
- [ ] Every control works with JavaScript disabled and needs one confirmation press.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Public profile switches (ACC-054). Advertising and analytics consent (workstream MON).

### ACC-042 Linked Steam inventory with daily re-import

- Phase: 2
- Size: M
- Model: standard
- Provides: job:PortfolioInventoryRefreshJob, feature:inventory-tracking
- Depends on: ACC-039, ACC-040
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Portfolios/PortfolioInventoryRefreshJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.PortfolioInventoryRefreshJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Portfolios/PortfolioInventoryRefreshJob/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/PortfolioInventoryLink/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/_PortfolioInventoryLink.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Refresh.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Refresh.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Refresh.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/PortfolioInventoryLink/`
- Read first: `docs/02-product-specification.md` section 6.4 (Model, States); `docs/06-architecture.md` section 4.2 (row `PortfolioInventoryRefreshJob`) and section 8 (`Inventory:*`); `docs/07-data-model.md` section 2.5 (`portfolios`); decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Inventory tracking beyond the basic import, built only after its demand test passed (gate C, `feature:validation-inventory-tracking-passed`): a portfolio linked to the visitor's Steam account is re-imported every day and on request.

**Steps.**
1. `IPortfolioInventoryLinkService`: `LinkAsync(portfolio, user)` sets `steam_identifier` from the user's Steam login and `game_identifier` `cs2`, and queues a first import with `RequestForUserAsync(…, portfolioIdentifier)`; `UnlinkAsync`; `RefreshAsync` refuses when `last_import_requested_at_utc` is younger than `Inventory:ManualRefreshMinutes` (60).
2. `_PortfolioInventoryLink.cshtml` (the optional partial of ACC-039): link state, last import time, the states of section 6.4 (importing, private inventory with instructions, import failed with the date of the last good data) and buttons posting to `Refresh` at `/account/portfolios/{identifier}/refresh/` (handlers link, unlink, refresh).
3. `PortfolioInventoryRefreshJob`, `DailyAtUtc` 03:00: for every portfolio with a `steam_identifier`, insert one `Queued` `inventory_imports` row unless one was requested today; `InventoryImportJob` does the rest.
4. Tests: one queued row per portfolio per day; manual refresh limit; linking needs a Steam login; a failed import keeps holdings and shows the failed state.

**Acceptance.**
- [ ] Running the job twice in one day queues nothing new.
- [ ] A manual refresh within 60 minutes is refused with the time of the next allowed one.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The fetch itself (ACC-037). Daily value history (ACC-044).

### ACC-043 Shareable value card and `/share/{token}/`

- Phase: 2
- Size: L
- Model: senior
- Provides: page:share-value-card, feature:value-card
- Depends on: ACC-039, read-model:SharedPortfolioCardQuery, contract:ISvgRasteriser, component:ShareCard
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/ValueCards/`, `site/src/VirtualEconomyIndex.Web/Pages/Share/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Card.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Card.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/_PortfolioValueCard.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Share/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Card.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/ValueCards/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Share/`
- Read first: `docs/02-product-specification.md` section 6.4 (Value card); `docs/06-architecture.md` sections 3.9 and 7 (Inventory value and value card); `docs/09-interface-design-system.md` section 4.11; `docs/07-data-model.md` sections 2.5 (`portfolios`) and 7 (`SharedPortfolioCard`); `docs/08-data-sources-and-compliance.md` section 8.3; decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The opt-in public card of an inventory's value, built only after the inventory tracking demand test passed (gate C, `feature:validation-inventory-tracking-passed`). Nothing is public until the owner creates a card, and revoking it works at once.

**Steps.**
1. `IValueCardService`: `CreateAsync(portfolio, user, bool showSteamName)` writes `share_card_snapshot` (total value, item count, most valuable item, 30 day change or null, date, and the Steam name only when ticked), a new 22-character base-62 `share_token`, `is_share_enabled` 1, `is_steam_name_shown` and `share_card_created_at_utc`; `RevokeAsync` sets `is_share_enabled` 0 and clears token and snapshot.
2. `Card` at `/account/portfolios/{identifier}/card/`: explains what the card shows and that anyone with the link can see it; the unticked box "Show my Steam name"; "Create card" and, when one exists, its link, "Copy link" and "Revoke". `_PortfolioValueCard.cshtml` is the button on the portfolio page.
3. `Pages/Share/Index` at `/share/{shareToken}/` (public, outside `/account/`): from `ISharedPortfolioCardQuery`; null gives 404. Shows the card image, the figures as text and the button "Value your own inventory" to `/cs2/tools/inventory-value/`. `noindex, nofollow`, `Cache-Control: no-store`, no advertising, `og:image` = the card URL. No Steam identifier or avatar ever appears.
4. `GET /share/{shareToken}/card.png` (`IEndpointModule`): build the SVG from the share card template of `component:ShareCard` (inventory layout of design system section 4.11) and render it with `ISvgRasteriser` at 1200 by 630; `no-store`; 404 when disabled; at most `ShareCards:MaximumConcurrentRenders` at once. Both routes answer 404 while `Features:ShareCards` is false.
5. Tests: snapshot content with and without the name; a new token on each creation; revoke gives 404 on both routes at once; deleting the account gives 404; the PNG has the right size; the page carries the robots directive.

**Acceptance.**
- [ ] A portfolio has no public address until its owner presses "Create card".
- [ ] After revoking, the page and the image answer 404 on the next request.
- [ ] The card never contains a Steam identifier, and a Steam name only when the box was ticked.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Share cards of items, cases and indexes (workstream SEO). Public profiles (ACC-054).

### ACC-044 Portfolio valuation job and value history

- Phase: 2
- Size: M
- Model: standard
- Provides: job:PortfolioValuationJob
- Depends on: ACC-039, job:DailyRollupJob, read-model:PortfolioQuery, component:PriceChart, ACC-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Portfolios/PortfolioValuationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.PortfolioValuationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Portfolios/PortfolioValuationJob/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/PortfolioValueHistory/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/_PortfolioValueHistory.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Shared/_PortfolioValueHistory.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/PortfolioValueHistory/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/PortfolioValueHistory/`
- Read first: `docs/06-architecture.md` section 4.2 (row `PortfolioValuationJob`); `docs/02-product-specification.md` section 6.4 (Valuation, Page sections); `docs/07-data-model.md` section 2.5 (`portfolio_valuation_daily`); decisions EVD-3, MON-1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** A snapshot of every portfolio at each daily close and the value chart that makes a visitor come back, built only after the inventory tracking demand test passed (gate C, `feature:validation-inventory-tracking-passed`).

**Steps.**
1. `PortfolioValuationJob`, `DailyAtUtc` 00:30: for each portfolio and for yesterday, upsert `portfolio_valuation_daily` with `total_value` = Σ quantity × the close of `reference_price_daily`, `total_cost` (Σ quantity × purchase price, null when no holding has one), `holding_count` and `priced_holding_count`. Set-based SQL, pages of 1,000 portfolios. It also fills missing days of the last 7 using today's holdings.
2. `IPortfolioValueHistoryReader.GetAsync(portfolioIdentifier, userIdentifier)`: daily points limited to `Entitlements.HistoryDays` (90 on Free), plus the 24 hour, 7 day and 30 day change.
3. `Pages/Account/Portfolios/_PortfolioValueHistory.cshtml` (the optional partial of ACC-039): the three change figures and `<vc:price-chart>`; `Pages/Account/Shared/_PortfolioValueHistory.cshtml` is the small 30 day version for the dashboard (ACC-034). Fewer than two points show "The chart starts after the next daily close."
4. Tests: totals with unpriced holdings excluded; rerun leaves the same rows; a 7 day gap is filled, an 8 day gap is not; the history limit of the tier; the reader refuses another user's portfolio.

**Acceptance.**
- [ ] Running the job twice for one day leaves one row per portfolio.
- [ ] A free-tier visitor never receives more than 90 days of points.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The removal of `ING-050` from the ING file (reported in this file's introduction). CSV export of the history (workstream MON).

### ACC-045 Manual holdings with profit and loss

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:portfolio-manual-holdings
- Depends on: ACC-039, read-model:SearchQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/PortfolioHoldings/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Holding.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/Holding.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Portfolios/_PortfolioHoldingEditor.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Portfolios/Holding.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/PortfolioHoldings/`
- Read first: `docs/02-product-specification.md` section 6.4 (Stories, Model, Page sections, Limits); `docs/07-data-model.md` section 2.5 (`portfolio_holdings`); decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The visitor adds holdings by hand with quantity and purchase price and sees profit and loss; built only after the inventory tracking demand test passed (gate C, `feature:validation-inventory-tracking-passed`).

**Steps.**
1. `IPortfolioHoldingService`: `AddAsync`, `UpdateAsync`, `RemoveAsync` for holdings with `source_name` `Manual`: variant, quantity (above 0, at most 1,000,000), optional cost per unit (0.01 to 1,000,000), optional purchase date (not in the future), optional note (200 characters). At most `Inventory:MaximumHoldings` (5,000) holdings per portfolio. Imported holdings accept only cost, date and note.
2. `Holding` at `/account/portfolios/{identifier}/holdings/add/` and `/holdings/{holdingIdentifier}/edit/`: the item is chosen in two steps without JavaScript: a search field (results from `ISearchQuery`, variants only) and then the form for the chosen variant.
3. `_PortfolioHoldingEditor.cshtml` (the optional partial of ACC-039): the "Add holding" link and per-row edit and remove links; the portfolio table then shows cost and profit and loss from the read model.
4. Tests: validation; the cap; an import that follows does not touch manual holdings (ACC-037 rule); profit and loss of 2 units bought at 10.00 and now 12.50 is +5.00 and +25.0 percent.

**Acceptance.**
- [ ] A manual holding survives a re-import of the same portfolio.
- [ ] Profit and loss is shown only for holdings with a purchase price.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Transactions, sales and realised profit (not specified).

### ACC-046 Accounts milestone verification

- Phase: 2
- Size: S
- Model: senior
- Provides: milestone:accounts
- Depends on: ACC-011, ACC-012, ACC-014, ACC-016, ACC-018, ACC-021, ACC-028, ACC-029, ACC-030, ACC-031, ACC-032, ACC-034, ACC-041
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Accounts/README.md`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/AccountsMilestoneTests.cs`
- Read first: `docs/tasks/README.md` (fixed milestones); `docs/06-architecture.md` sections 3.6, 7, 8 (`Features:*`) and 12; decisions HOST-2, TECH-11, MON-1; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Proof that sign-in works and the account area exists, so workstreams MON, GRO and API can build on `milestone:accounts`.

**Steps.**
1. `AccountsMilestoneTests` (Playwright, flags `Accounts`, `Watchlists`, `Alerts` on in the test host): sign in by magic link; the header shows the account link on a cached public page; watch an item; create an alert; open the dashboard, settings and privacy pages; export data; sign out; the header shows "Sign in" again. Run once with JavaScript off (without the header assertion).
2. In the same class: fetch five public page types before and after sign-in and assert byte-identical HTML and no `Set-Cookie`; assert every `/account/` response is `private, no-store` and `noindex, nofollow`.
3. `README.md`: the flags to switch on per environment in order (`Accounts`, `Watchlists`, `Alerts`, `Portfolios`, `InventoryValue`, `Newsletter`), the secrets each needs (architecture section 9.5), the gated tasks and their validation dependencies, and the contracts other workstreams call (`IEntitlementService`, `INotificationOutboxWriter`, `IInventoryFetchRequestService`, `IAccountDataExportSection`, `IAccountDeletionService`).
4. Fix nothing in this task: a failing assertion is reported against the task that owns the code.

**Acceptance.**
- [ ] The end-to-end class passes against a locally started site with the sample data.
- [ ] Public HTML is identical for a signed-in and an anonymous visitor on all five page types.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Switching the flags on in production (the owner, by configuration). Billing (`milestone:billing`).

### ACC-047 Channel link tokens and redeemer

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IChannelLinkTokenRedeemer
- Depends on: ACC-019, ACC-029
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Shared/ChannelLinking/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Notifications/ChannelLinking/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/ChannelLinking/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Channels/Index.resx`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Shared/ChannelLinking/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Notifications/ChannelLinking/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/ChannelLinking/`
- Read first: `docs/tasks/GRO-growth-and-distribution.md` section "Capabilities requested from other workstreams" (row `contract:IChannelLinkTokenRedeemer`); `docs/02-product-specification.md` section 6.3 (Channels); `docs/07-data-model.md` section 2.5 (`notification_channels`); decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The linking flow every alert channel beyond email shares, built only after the alert channels demand test passed (gate C, `feature:validation-alert-channels-passed`): the site issues a one-time token and a bot redeems it.

**Steps.**
1. `IChannelLinkTokenRedeemer` in `Notifications/Shared/ChannelLinking/` with exactly `Task<long?> RedeemAsync(NotificationChannelType channelType, string token, string address, CancellationToken cancellationToken)`.
2. `ChannelLinkTokenRedeemer` in `Worker/Jobs/Notifications/ChannelLinking/` (the Notifications project may not use the database context): hash the token, find the unverified `notification_channels` row of that type with a matching `verification_token_hash` that has not expired, and in one conditional update set `address`, `is_verified` 1, `is_enabled` 1, `verified_at_utc`, and clear the token. Return the user identifier, or null. An address already verified for another user returns null.
3. `IChannelLinkTokenIssuer` in the Web feature folder: `IssueAsync(userIdentifier, channelType)` replaces any pending row of that type for the user with a new one (empty address, token valid `Accounts:ChannelLinking:TokenMinutes` 15) and returns the token once.
4. `Settings/Channels/Index` at `/account/settings/channels/`: one block per channel whose switch `Notifications:Channels:<ChannelName>:Enabled` is true; this task renders the blocks through `<partial optional="true">` named `_ChannelTelegram`, `_ChannelDiscord`, `_ChannelWebPush`, supplied by ACC-048 to ACC-050.
5. Tests: redeem once; expiry; wrong type; two parallel redemptions; the conflict with another user.

**Acceptance.**
- [ ] The interface signature equals the one `GRO-020` and `GRO-023` call.
- [ ] A token can be redeemed once and only within 15 minutes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The bots that call the redeemer (workstream GRO). Senders (ACC-048 to ACC-050).

### ACC-048 Telegram alert channel

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:alerts-telegram
- Depends on: ACC-028, ACC-047, owner:telegram-bot-token
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Channels/Telegram/`, `site/src/VirtualEconomyIndex.Notifications/Configuration/Notifications.Telegram.json`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Channels/Telegram/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/_ChannelTelegram.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Telegram.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Telegram.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Channels/Telegram.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Settings/Channels/Telegram/`
- Read first: `docs/02-product-specification.md` section 6.3 (Channels, Wording); `docs/04-traffic-growth-and-retention-playbook.md` sections 4.1 (First alert) and 5.3; `docs/08-data-sources-and-compliance.md` section 8.5 (row "Telegram and Discord"); decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts by Telegram, built only after the alert channels demand test passed (gate C, `feature:validation-alert-channels-passed`).

**Steps.**
1. `TelegramNotificationSender` (`ChannelType` `Telegram`): Bot API `sendMessage` to the chat identifier in `RecipientAddress`, plain text, link preview off, token `Notifications:Channels:Telegram:BotToken` from the environment, named `HttpClient` with the standard resilience handler. Verify the method and error codes. HTTP 429 and 5xx are transient (respect `retry_after`); 403 (bot blocked) and 400 (chat not found) are permanent.
2. Fragment: `Notifications:Channels:Telegram:Enabled` false, `BotUserName`.
3. `Telegram` page handler at `/account/settings/channels/telegram/`: POST issues a token (ACC-047) and shows the link `https://t.me/<BotUserName>?start=<token>` and the same code as text, valid 15 minutes. The bot's `/start` (`GRO-023`) redeems it. `_ChannelTelegram.cshtml` shows the connected state with "Send test" and "Disconnect".
4. Tests with a fake handler: request shape; status mapping; the token never appears in a log; the page shows the link only once per token.

**Acceptance.**
- [ ] A blocked bot gives `PermanentFailure`, so the failure rule of ACC-027 applies.
- [ ] The channel can be chosen in the alert form only when connected and verified.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The bot's update loop and commands (`GRO-023`, `GRO-024`). The broadcast channel (workstream GRO).

### ACC-049 Discord alert channel

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:alerts-discord
- Depends on: ACC-028, ACC-047, owner:discord-application
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Notifications/Channels/Discord/`, `site/src/VirtualEconomyIndex.Notifications/Configuration/Notifications.Discord.json`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Channels/Discord/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/_ChannelDiscord.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Discord.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/Discord.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Account/Settings/Channels/Discord.resx`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Account/Settings/Channels/Discord/`
- Read first: `docs/02-product-specification.md` section 6.3 (Channels, Wording); `docs/tasks/GRO-growth-and-distribution.md` section "Capabilities requested from other workstreams" (row `contract:IChannelLinkTokenRedeemer`, last sentence); `docs/08-data-sources-and-compliance.md` section 8.5; decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts by Discord, to a webhook the visitor pastes or as a direct message from the bot; built only after the alert channels demand test passed (gate C, `feature:validation-alert-channels-passed`).

**Steps.**
1. `DiscordNotificationSender` (`ChannelType` `Discord`), two address forms: (a) a webhook URL: POST `{ "content": text }` with mentions disabled; (b) `discord-user:<identifier>`: create a direct-message channel and post the message through the bot API with `Notifications:Channels:Discord:BotToken`. Verify both requests. 429 and 5xx are transient (respect `Retry-After`); 401, 403 and 404 are permanent.
2. `DiscordWebhookUrlValidator`: scheme `https`, host exactly `discord.com`, path `/api/webhooks/<digits>/<token>`; nothing else is ever requested (no redirects followed).
3. `Discord` page at `/account/settings/channels/discord/`: (1) paste a webhook URL; the POST sends the `ChannelTest` message directly through the sender and stores the verified channel only when it succeeds; (2) "Connect the Discord bot": issue a token (ACC-047) and show the code to use with the bot's `/alert` command (`GRO-020`). `_ChannelDiscord.cshtml` shows the connected state; the webhook URL is displayed only as its last 6 characters.
4. Tests with a fake handler: both address forms; the validator table (other hosts, `http`, user information, lookalike hosts); a failed test message stores nothing; status mapping.

**Acceptance.**
- [ ] A URL on any host other than `discord.com` is refused before any request.
- [ ] The full webhook URL is never rendered or logged after saving.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The installable bot and its commands (`GRO-015` to `GRO-021`).

### ACC-050 Web push alert channel

- Phase: 2
- Size: L
- Model: senior
- Provides: feature:alerts-web-push
- Depends on: ACC-028, ACC-047
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Notifications/VirtualEconomyIndex.Notifications.csproj`, `site/src/VirtualEconomyIndex.Notifications/Channels/WebPush/`, `site/src/VirtualEconomyIndex.Notifications/Configuration/Notifications.WebPush.json`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Channels/WebPush/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/WebPush/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/account-push.js`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Settings/Channels/_ChannelWebPush.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Accounts/WebPush/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/WebPush/`, `site/tests/VirtualEconomyIndex.EndToEnd/Account/WebPushTests.cs`
- Read first: `docs/02-product-specification.md` section 6.3 (Channels, Wording); `docs/04-traffic-growth-and-retention-playbook.md` sections 4.1 (First alert) and 5.4; `docs/08-data-sources-and-compliance.md` section 8.1 (row "Alert channels"); `docs/06-architecture.md` section 3.8 (content security policy); decisions TECH-2, TECH-6, EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Alerts as browser notifications, the one feature that needs JavaScript; built only after the alert channels demand test passed (gate C, `feature:validation-alert-channels-passed`).

**Steps.**
1. Add the newest stable web push package that supports `net10.0` and VAPID (Verify the choice and its licence; record it), referenced by the Notifications project. `WebPushNotificationSender`: the address is the subscription JSON; payload `{ title, body, url }`; keys `Notifications:Channels:WebPush:PublicKey`, `PrivateKey` (environment) and `Subject`. HTTP 404 and 410 are permanent (the rule of ACC-027 deletes the row); 429 and 5xx are transient.
2. Endpoints (`IEndpointModule`): `GET /account/push-service-worker.js` (a static worker from an embedded resource, scope `/account/`, showing the notification and opening `url` on click); `GET /account/push/public-key.json`; `POST /account/push/subscribe/` (anti-forgery header; stores a verified `WebPush` channel; at most 5 per user); `POST /account/push/unsubscribe/`.
3. `account-push.js` (`/* size-budget-bytes: 2048 */`): on `[data-enhance="account-push"]` only; the permission prompt appears only after the visitor presses "Enable browser notifications"; it registers the worker, subscribes and posts the subscription. `_ChannelWebPush.cshtml` holds the button, the state and, without script support, the sentence "Browser notifications need JavaScript."
4. At most `Notifications:Channels:WebPush:MaximumPerDay` (3) pushes per user per day through a `INotificationDispatchFilter` in this folder. Verify the home-screen requirement on iPhone and state it in the page text.
5. Tests: sender status mapping with a fake push service; the subscription cap; Playwright with granted permission: enable, see the channel, disable.

**Acceptance.**
- [ ] No page asks for the notification permission without a press on the button.
- [ ] A subscription that answers 410 is removed.
- [ ] `ScriptBudgetTests` passes for `account-push.js`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Push for the daily close (a later opt-in, workstream GRO). Service worker caching of pages (not planned).

### ACC-051 Weekly personal summary for the weekly email

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IWeeklyPersonalSummaryBuilder, feature:weekly-personal-summary
- Depends on: ACC-044, read-model:WatchlistQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/WeeklyPersonalSummary/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/WeeklyPersonalSummary/`
- Read first: `docs/02-product-specification.md` section 6.5 (Weekly email); `docs/04-traffic-growth-and-retention-playbook.md` sections 4 (loop 6) and 4.2 (weekly market report, item 6); `docs/tasks/GRO-growth-and-distribution.md` task GRO-027; decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The personal block of "The VEI Weekly": the subscriber's own inventory change, watchlist movers and fired alerts. Built only after the weekly email demand test passed (gate C, `feature:validation-weekly-email-passed`). The email itself is generated and sent by `GRO-027`, which calls this contract, so a subscriber receives one weekly email.

**Steps.**
1. `IWeeklyPersonalSummaryBuilder.BuildAsync(long userIdentifier, DateOnly weekEndDate, CancellationToken)` returns `WeeklyPersonalSummary?`: `PortfolioValue`, `PortfolioChangeAmount` and `PortfolioChangePercent` over 7 days from `portfolio_valuation_daily` (summed over the user's portfolios; null without two points), `WatchlistMovers` (entries whose 7 day change is above 5 percent in either direction, largest first, at most 5), `AlertsTriggeredCount` (`alert_events` of the week). Null when the user has none of the three.
2. `WeeklyPersonalSummaryTextRenderer`: the HTML and text block, and `SubjectFragment` in the form of the specification (`your inventory +$41.20`), from a `.resx` file; every price with its observation date (DATA-3); links with `utm_source=newsletter&utm_medium=email`.
3. `BuildManyAsync(IReadOnlyList<long> userIdentifiers, …)` for a batch, with at most four statements per batch of 500.
4. Tests on sample data: each part; a user with nothing returns null; the subject fragment for a gain and a loss; batch and single results are equal.

**Acceptance.**
- [ ] No query runs per user inside the batch method.
- [ ] The block contains no advice wording and no affiliate link.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Generating, approving and sending the issue (`GRO-027`). The daily digest (workstream GRO).

### ACC-052 Welcome email series

- Phase: 2
- Size: M
- Model: standard
- Provides: job:WelcomeSeriesJob, feature:welcome-email-series
- Depends on: ACC-007, ACC-008, ACC-033, feature:newsletter-double-opt-in
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/WelcomeSeriesJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.WelcomeSeriesJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/WelcomeSeriesJob/`, `site/src/VirtualEconomyIndex.Notifications/Templates/WelcomeSeries/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/WelcomeSeries/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 4.2 (rules and the welcome series table); `docs/06-architecture.md` section 7 (Email); `docs/08-data-sources-and-compliance.md` sections 8.1 and 9.1; decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** The four welcome emails for confirmed subscribers who have an account, built only after the weekly email demand test passed (gate C, `feature:validation-weekly-email-passed`).

**Steps.**
1. `WelcomeSeriesJob`, `IntervalSeconds` 3600, options `Accounts:WelcomeSeries:Enabled` (false) and `DayOffsets` [0, 2, 5, 10]. For each confirmed subscription with a `user_identifier` whose confirmation is at most 12 days old: for every offset that has passed, add one outbox row `WelcomeSeries` (key `welcome:<number>:<subscription>`, marketing, with the unsubscribe URL) unless the key exists. At most one new email per subscriber per run; nothing after unsubscribing.
2. Payload: `emailNumber`, and per email the values it needs: 2 the portfolio value when one exists; 3 the current level of `VEI CS2 100` with its close date.
3. `Templates/WelcomeSeries/`: one template class switching on `emailNumber`, subjects and outlines exactly as the playbook table; email 4 mentions Plus in one line without a price claim or discount. All text in `.resx`.
4. Tests: schedule with `FakeTimeProvider`; no duplicates across runs; unsubscribed and unconfirmed addresses receive nothing; each subject; marketing headers present.

**Acceptance.**
- [ ] No welcome email goes to an address that is not confirmed.
- [ ] Every email carries the one-click unsubscribe headers.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The confirmation email (`GRO-026`). Referral rewards (not planned here).

### ACC-053 Re-engagement emails

- Phase: 2
- Size: S
- Model: standard
- Provides: job:NewsletterReEngagementJob, feature:newsletter-re-engagement
- Depends on: ACC-052, ACC-051
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/NewsletterReEngagementJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.NewsletterReEngagementJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/NewsletterReEngagementJob/`, `site/src/VirtualEconomyIndex.Notifications/Templates/ReEngagement/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/ReEngagement/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 4.2 (paragraph "Re-engagement"); `docs/07-data-model.md` section 2.5 (`newsletter_subscriptions`: `last_clicked_at_utc`, `re_engagement_email_count`); decision EVD-3; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Subscribers who stopped clicking get one question and one final email, then are unsubscribed; built only after the weekly email demand test passed (gate C, `feature:validation-weekly-email-passed`).

**Steps.**
1. `NewsletterReEngagementJob`, `DailyAtUtc` 09:00, options `Accounts:ReEngagement:Enabled` (false), `FirstAfterDays` 60, `FinalAfterDays` 90. The reference time of a subscription is `last_clicked_at_utc`, or the confirmation time when it never clicked.
2. At 60 days with count 0: queue `ReEngagement` number 1 ("Still want the weekly numbers?", with the inventory change since the last visit from `IWeeklyPersonalSummaryBuilder` when the subscriber has an account) and set the count to 1. At 90 days with count 1: queue number 2 (final notice) and set 2. Seven days after number 2 without a click: set the unsubscribed state. Alerts are never touched.
3. The thresholds are read from the existing keys `Newsletter:ReEngagementAfterDays` (60) and `Newsletter:AutomaticUnsubscribeAfterDays` (90) of architecture section 8 as the defaults of `FirstAfterDays` and `FinalAfterDays`. This job is the only re-engagement sender: workstream GRO builds none (GRO-056 is the sponsorship slot only).
4. Tests: both steps, the automatic unsubscribe, a click resets the sequence, marketing headers.

**Acceptance.**
- [ ] Nobody receives more than two re-engagement emails per silent period.
- [ ] Alert delivery is unchanged for an unsubscribed address.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Recording clicks into `last_clicked_at_utc` (the newsletter provider integration, `GRO-025`). The sponsorship slot (`GRO-056`).

### ACC-054 Public profiles and leaderboards (coarse)

- Phase: 5
- Size: L
- Model: senior
- Provides: page:profiles, feature:leaderboards
- Depends on: ACC-043, ACC-044, owner:legal-review
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Profiles/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/PublicProfiles/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Profiles/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/LeaderboardJob/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/PublicProfiles/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/LeaderboardJob/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 4 (loop 7); `docs/08-data-sources-and-compliance.md` section 8.3; `docs/01-decisions.md` section 5 (`/profiles/{name}/`) and SEO-4 (`ProfilePage`); `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Coarse phase 5 task, to be split before work starts (expected: schema, profile switch and page, leaderboard job, leaderboard page). Opt-in public profiles at `/profiles/{name}/` and a monthly leaderboard of opted-in profiles, built only when daily use exists.

**Steps.**
1. Write the specification section first (profile name rules, what a profile shows, leaderboard measure) as a pull request to the product specification; the tables need a migration, which becomes a task of workstream DAT (lock `schema`); this task adds none.
2. Two switches, both off by default and not part of sign-up: "Show my profile and inventory value publicly" and "Allow search engines"; turning either off takes effect within one hour (data sources section 8.3). Profiles are `noindex` without the second switch.
3. Leaderboards include opted-in profiles only and reset monthly; rank and percentile only. Account deletion removes the profile at once.
4. No page is ever built about a Steam user who has not signed in and opted in.

**Acceptance.**
- [ ] The split tasks exist in this file before any code is written.
- [ ] No profile is public by default in any test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Social following of other users' lists (excluded by the playbook).

### ACC-055 Prediction game, streaks and badges (coarse)

- Phase: 5
- Size: L
- Model: senior
- Provides: feature:prediction-game, feature:streaks
- Depends on: ACC-054, owner:legal-review
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Account/Predictions/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/Predictions/`, `site/src/VirtualEconomyIndex.Web/Features/Accounts/Streaks/`, `site/src/VirtualEconomyIndex.Worker/Jobs/Accounts/PredictionSettlementJob/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Predictions/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Accounts/Streaks/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Accounts/PredictionSettlementJob/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 4 (loops 8 and 9); decision POS-5; `docs/08-data-sources-and-compliance.md` section 9.2; `docs/tasks/ACC-accounts-and-retention.md` section "Conventions for every ACC task"

**Goal.** Coarse phase 5 task, to be split before work starts. A weekly game of guessing the next Sunday index close for points, and a visit streak counter; both only if daily use already exists.

**Steps.**
1. Write the specification first (round times of the playbook: opens Monday 00:30, closes Wednesday 23:59, settles at the following Sunday close; scoring; season length) and have the legal review confirm that the game is not gambling under Danish rules.
2. No money, stakes, prizes with monetary value or odds, and never the words "bet" or "win" (POS-5).
3. Streaks: a count on the account page for days with a signed-in visit; no notification that pressures a visitor about losing a streak.
4. Split into: schema, round and guess pages, settlement job, results email, streak counter.

**Acceptance.**
- [ ] The split tasks exist in this file before any code is written.
- [ ] The legal review result is recorded in the completion note of the first split task.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Prizes of any kind.
