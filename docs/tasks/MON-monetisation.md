# MON Monetisation

## Purpose

This file holds every task of workstream MON: advertising slots and networks, the consent platform, outbound marketplace links with click logging, the featured-marketplace module, and subscriptions (billing provider, webhook, state machine, entitlements, checkout, emails, reconciliation, reporting). The specification is `docs/05-monetisation-plan.md` ("the plan"), `docs/06-architecture.md` sections 3.6, 4.2, 7 and 8 ("the architecture document"), `docs/07-data-model.md` section 2.6 and `docs/09-interface-design-system.md` section 3.5. `docs/01-decisions.md` is binding and newer than the plan: where they differ, the decisions file wins (table "Choices" below).

The work has four parts:

1. Advertising: `MON-001` to `MON-003` (phases 2 and 3, everything switched off; templates reserve slots through `DES-024` from the first release, MON-4), `MON-011`, `MON-012`, `MON-016` to `MON-019`, `MON-021`, later `MON-041` and `MON-042`.
2. Affiliates: `MON-004` to `MON-010`. The link builder and disclosure (`MON-004`, `MON-006`, `MON-007`) ship with the first item pages because the comparison table links through them; every programme stays switched off until the owner joins one (phase 3).
3. Consent: `MON-013` to `MON-015`, `MON-020`, `MON-021`. Nothing from a third party loads before consent.
4. Billing: `MON-022` to `MON-040`, later `MON-043`. **Every billing task depends on `feature:validation-pricing-passed`** (the pricing experiment of workstream VAL; decisions MON-2, EVD-3 and gate C). Prices and the split of features between tiers are hypotheses until then, so no billing task writes a price, a limit or a plan's feature list into code or a resource file.

## Owned paths

| Path | Use |
|---|---|
| `site/src/VirtualEconomyIndex.Web/Features/Advertising/`, `site/src/VirtualEconomyIndex.Web/Features/Consent/`, `site/src/VirtualEconomyIndex.Web/Features/Affiliates/`, `site/src/VirtualEconomyIndex.Web/Features/Billing/` | One subfolder per task |
| `site/src/VirtualEconomyIndex.Web/Configuration/Web.<Name>.json` | One fragment per task, named in the task |
| `site/src/VirtualEconomyIndex.Web/Resources/Features/` | Interface text, same subfolders as the features |
| `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/` | The three billing pages (`Index`, `Thanks`, `Cancel`), one page per task. Workstream ACC owns the rest of `Pages/Account/` |
| `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_ConsentLoader.cshtml`, `_AdvertisingLoader.cshtml`, `_GoogleAnalyticsLoader.cshtml` | Single files discovered by the layout (`DES-008`) |
| `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/` | Only the script files named in a task |
| `site/src/VirtualEconomyIndex.Web/Components/AdvertisingSlot/`, `site/src/VirtualEconomyIndex.Web/Styles/layout/advertising-slot.css` | One serial edit by `MON-011` after `milestone:design-foundation` |
| `site/src/VirtualEconomyIndex.Worker/Jobs/Billing/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<Name>.json` | Thin jobs that trigger billing work in the web application |
| `site/src/VirtualEconomyIndex.Notifications/Templates/Billing<Name>/` | New email template folders only |
| `site/tests/VirtualEconomyIndex.Web.Tests/Features/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/Billing/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/Billing<Name>/`, `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/`, `site/tests/VirtualEconomyIndex.EndToEnd/Billing/` | Tests |

## Conventions

- **C1 Folder and module.** A task owns one subfolder, for example `Features/Billing/Webhook/`. It contains its own `<Name>ServiceCollectionExtensions.cs` and `<Name>Module.cs` (architecture document section 2.3) and, when it maps endpoints, an `IEndpointModule`. A task never edits another task's module, `Program.cs`, `appsettings.json` or the layout. One public type per file; no abbreviated identifiers (TECH-14).
- **C2 Configuration.** Every key is bound to an options class with `ValidateDataAnnotations().ValidateOnStart()`; defaults live in the task's own fragment. Secrets come from environment variables only (TECH-13).
- **C3 Tests.** Unit tests sit in the matching folder under `site/tests/VirtualEconomyIndex.Web.Tests/Features/`. Tests that start MySQL carry `[Trait("Category", "Integration")]`; Playwright tests carry `[Trait("Category", "EndToEnd")]`. Time comes from `TimeProvider`. No test calls a payment provider, an advertising network or a consent platform: use recorded fixtures.
- **C4 Text.** All visible text goes through `IStringLocalizer` with a resource file under `Resources/Features/<Area>/<Subfolder>/` (TECH-12).
- **C5 Scripts.** A script is one ECMAScript module in `wwwroot/scripts/`, starting with the line `/* size-budget-bytes: <number> */`, required with `<require-script name="…" />` from the task's partial in `Pages/Shared/BodyEnd/`. Third-party script elements are created only by `consent.js` and by loaders that wait for its consent state (`MON-013`).
- **C6 Identical public HTML (HOST-2).** No task reads a cookie or sets one on a public response. Nothing on a public page varies by visitor, country or plan. Subscribers are handled by the marker cookie and attribute of decision MON-7, which workstreams ACC and DES implement.
- **C7 No gambling money (POS-5).** No slot, link, module or email may carry a gambling, case-opening or skin-betting advertiser. Tasks that accept a partner or advertiser from configuration validate it against `Advertising:BlockedAdvertiserDomains`.
- **C8 Billing values come from configuration.** Plan names, provider price identifiers, displayed prices and limits are read from `Billing:*` and `Plans:*`. Tests use invented values (for example a plan `Sample` at 1.23) to prove that nothing is hard-coded.
- **C9 Verify and stop.** A step marked "Verify" is confirmed on the primary source and written in the completion note. If a step cannot be done as written, stop and report under "Follow-up needed"; do not redesign.
- **C10 Commands and jobs on shared hosting.** Production on simply.com has no command line and keeps no process running (HOST-1, TECH-4). An `IHostCommand` of this file runs on a development machine; one that reads or changes production data (`report-affiliate-clicks`, `clear-billing-checkout-block`, `report-revenue`) works only if simply.com accepts remote connections to the production database: the first such task verifies this and records it, and if it does not, builds and tests the command anyway and reports that the owner needs another way to run it in production. Jobs run in bounded steps inside the scheduled `/jobs/run` calls and resume from their saved state (architecture section 4.1).

## Choices where documents disagree or are silent

| Topic | Documents | Choice used in this file |
|---|---|---|
| Alert, watchlist and portfolio limits | Decisions MON-1 and MON-2 say 50, 500 and 5,000 alerts, one watchlist of 200 entries and three portfolios on Free; the plan and the defaults in architecture section 8 state the same. The entitlement identifiers `AlertLimit5`, `AlertLimit50`, `AlertLimit500` and `PortfolioLimit1` keep their names, and the numbers in those names are not the limits | No MON task contains a limit: limits come from `Plans:<PlanName>` (fragment of workstream ACC) through `IEntitlementService`. |
| Entitlement names | Plan section 6.2 lists names such as `AlertLimit5` | Not used. The contract is the `Entitlements` record of architecture section 7 |
| When subscriptions are built | Plan section 1.1 and 10.1: 500 registered accounts; decisions MON-2, EVD-3, gate C: only after the pricing experiment passes | `feature:validation-pricing-passed` on every billing task; go-live stays an owner switch (`Features:Billing`) |
| Advertising for subscribers | Plan section 3.4 and design system section 3.5: `account-state.js` removes the slots; decision MON-7: marker cookie, root attribute, CSS | MON-7. MON code only checks `data-advertising-free` before loading a network script |
| House promotion | Plan section 3.2 calls the one-line notice of section 3.5 the house promotion; design system section 3.5 defines a promotion card | Network `None`: promotion cards (`MON-012`). A named network that does not fill: the notice of plan section 3.5 (`MON-017`) |
| Consent Mode defaults | Plan section 4.2 asks for an inline head script; architecture section 3.8 allows exactly one inline script | The defaults are set by the first-party module `consent.js`, the only code allowed to create a Google script element (`MON-013`) |
| Disclosure sentence | Plan section 5.3 says "sorted from lowest to highest" | Kept; the order is by total buyer price (PROD-1) |
| `page_type` of a click | Architecture section 7 gives `/go/` three query parameters and no page type | Derived from the same-origin `Referer` path (`MON-005`) |
| Reconciliation and email jobs | Architecture section 4.2 puts `SubscriptionReconciliationJob` in the worker, but the worker may not reference the Web project where `IBillingProvider` lives (section 2.1) | Jobs run inside the web process (TECH-4) and Web references Worker, so both job classes live in their Web feature folder, implement `IBackgroundJob` and call the billing services directly; no internal endpoint, no shared secret (`MON-036`). `BillingEmailJob` (`MON-037`) is an addition to section 4.2 |
| Dispute flag, pause end date | The data model has no column for either | The flag is the Identity user claim `billing-checkout-blocked` (`MON-032`); the pause end date stays at the provider (`MON-038`) |
| Paused portfolios | Plan section 6.2 pauses alerts and portfolios on downgrade; `portfolios` has no pause column | Alerts are paused in the database (`MON-029`); portfolio pages compute "paused" from creation order and `MaximumPortfolios` (workstream ACC) |
| `IEntitlementService` | Architecture section 7 defines it in `Features/Accounts/`; the plan (section 10.1) gives phase 0 "the free mapping only" | `MON-025` replaces the registered implementation with one that reads subscription grants, and adds cache eviction |
| Pricing page | The Razor page `/pricing/` belongs to workstream WEB | `MON-031` supplies its model; the page task should depend on `feature:pricing-plans`, not on `milestone:billing` |
| Third-party hosts in the content security policy | `FND-014` appends `Security:ContentSecurityPolicy:Additional*Sources` when `Advertising:Enabled` is true; several fragments write the same arrays | Each task uses its own index range in its fragment: consent 0 to 9, Google Analytics 10 to 19, AdSense 20 to 39, NitroPay 40 to 59, later networks 60 to 99 |

## Task table

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| MON-001 | Advertising options and configuration fragment | 2 | `contract:AdvertisingOptions` |
| MON-002 | Per-page-type slot policy | 2 | `feature:advertising-slot-switch` |
| MON-003 | ads.txt endpoint | 3 | `feature:ads-txt` |
| MON-004 | Affiliate options and destination builder | 0 | `contract:IAffiliateDestinationBuilder` |
| MON-005 | Outbound redirect `/go/{marketplace}/` with click logging | 1 | `feature:affiliate-redirect` |
| MON-006 | Outbound link builder and link labelling | 0 | `contract:IOutboundMarketplaceLinkBuilder` |
| MON-007 | Affiliate disclosure and paying-marketplace list | 0 | `feature:affiliate-disclosure` |
| MON-008 | Comparison order neutrality guard | 1 | none |
| MON-009 | Affiliate click report | 2 | `feature:affiliate-click-report` |
| MON-010 | Featured-marketplace module | 2 | `feature:featured-marketplace` |
| MON-011 | Slot component hooks: breakpoints and promotion content | 2 | `contract:IHousePromotionProvider` |
| MON-012 | House promotions | 2 | `feature:house-promotions` |
| MON-013 | Consent contract and Consent Mode version 2 defaults | 3 | `contract:IConsentPlatform`, `feature:consent-mode` |
| MON-014 | Google Privacy and messaging integration | 3 | `feature:consent-platform` |
| MON-015 | CookieYes and network-provided consent fallback | 3 | `feature:consent-platform-fallback` |
| MON-016 | Advertising network contract and loader script | 3 | `contract:IAdvertisingNetwork` |
| MON-017 | Ad-block notice and slot events | 3 | `feature:advertising-fallback-notice` |
| MON-018 | Blocked advertiser category procedure | 3 | `feature:blocked-advertiser-procedure` |
| MON-019 | Google AdSense adapter | 3 | `feature:advertising-adsense` |
| MON-020 | Google Analytics behind consent | 3 | `feature:google-analytics` |
| MON-021 | Consent gate and placement compliance tests | 3 | `feature:advertising-compliance-verified` |
| MON-022 | Billing options and plan catalogue | 3 | `contract:IPlanCatalogue` |
| MON-023 | `IBillingProvider` contract and fake provider | 3 | `contract:IBillingProvider` |
| MON-024 | Subscription state machine | 3 | `contract:SubscriptionStateMachine` |
| MON-025 | Entitlement service, grant and revoke | 3 | `feature:entitlement-grants` |
| MON-026 | Subscription synchroniser | 3 | `contract:ISubscriptionSynchroniser` |
| MON-027 | Polar provider with sandbox fixtures | 3 | `feature:billing-provider-polar` |
| MON-028 | Billing webhook receiver | 3 | `feature:billing-webhook` |
| MON-029 | Downgrade limit enforcement | 3 | `feature:downgrade-limit-enforcement` |
| MON-030 | Checkout flow | 3 | `feature:billing-checkout` |
| MON-031 | Pricing page wiring | 3 | `feature:pricing-plans` |
| MON-032 | Refund and dispute handling | 3 | `feature:billing-refunds` |
| MON-033 | Account billing page and customer portal link | 3 | `page:account-billing`, `feature:billing-portal` |
| MON-034 | Upgrade prompt service | 3 | `feature:upgrade-prompts` |
| MON-035 | Receipts and billing emails | 3 | `feature:billing-emails` |
| MON-036 | Subscription reconciliation job | 3 | `job:SubscriptionReconciliationJob` |
| MON-037 | Renewal reminder and win-back emails | 3 | `job:BillingEmailJob` |
| MON-038 | Cancel flow and pause | 3 | `feature:billing-cancel-flow` |
| MON-039 | Revenue reporting | 3 | `feature:revenue-report` |
| MON-040 | Billing end-to-end verification | 3 | `milestone:billing` |
| MON-041 | NitroPay adapter | 4 | `feature:advertising-nitropay` |
| MON-042 | Network split test: Playwire and Venatus | 5 | `feature:advertising-split-test` |
| MON-043 | Paddle fallback provider | 4 | `feature:billing-provider-paddle` |
| MON-044 | Google Analytics after a cookie choice, first version | 1 | `feature:google-analytics-first-version` |

## Tasks

### MON-001 Advertising options and configuration fragment

- Phase: 2
- Size: S
- Model: standard
- Provides: contract:AdvertisingOptions
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/Options/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Advertising.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Options/`
- Read first: `docs/05-monetisation-plan.md` sections 3.2 to 3.4; `docs/06-architecture.md` section 8 (`Advertising:*`); decisions MON-4, MON-7, TECH-13; `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent"

**Goal.** One validated options model holds every `Advertising:*` key, with everything switched off, so later tasks and the owner change advertising by configuration only.

**Steps.**
1. `AdvertisingOptions.cs` bound from `Advertising`: `Enabled` (false), `Network` (enumeration `AdvertisingNetworkName`: `None`, `AdSense`, `NitroPay`, `Playwire`, `Venatus`), `ServeWithoutConsent` (false), `BlockedAdvertiserDomains`, `Slots` (per slot: `Enabled`, `Sizes`, `ReservedHeight`, `Refresh`), `PageTypes` (per page type and slot: `Desktop`, `Mobile`; for `InContent` also `MaximumPerPage`, 0 to 2), `Networks` (per network: `PublisherIdentifier`, `ScriptUrl`), `SplitTest` (`ChallengerNetwork`, `ChallengerSharePercent` 0 to 50).
2. `Web.Advertising.json`: defaults of plan section 3.4; the `PageTypes` table of section 3.3 with the keys `Home`, `GameHub`, `ItemList`, `Movers`, `Item`, `Variant`, `Container`, `Collection`, `Marketplace`, `MarketplaceComparison`, `Index`, `Statistics`, `Tool`, `Content`, `Update`, `Search` ("InContent (second): yes" becomes `MaximumPerPage` 2); refresh true only for `Rail` and `Anchor`. Do not write `Advertising:Enabled`, `Network` or `Slots:*:Enabled` true anywhere.
3. `AdvertisingOptionsValidator.cs` (`IValidateOptions`): rejects a share above 50, a challenger equal to the network, and a named network without `PublisherIdentifier` when `Enabled` is true.
4. Module and tests for binding, defaults and each validation rule.

**Acceptance.**
- [ ] With the fragment alone, `Enabled` is false, `Network` is `None` and every slot is disabled.
- [ ] The `PageTypes` defaults equal plan section 3.3 row by row (asserted by a test table).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Deciding whether a slot renders (`MON-002`). The slot options class of the design system (`DES-024`), which binds three of the same keys and is left unchanged.

### MON-002 Per-page-type slot policy

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:advertising-slot-switch
- Depends on: MON-001, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/SlotPolicy/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/SlotPolicy/`
- Read first: `docs/05-monetisation-plan.md` sections 3.2 (density limits) and 3.3; `docs/06-architecture.md` section 3.6; `docs/09-interface-design-system.md` section 3.5; task `DES-024` in `docs/tasks/DES-design-system.md`; decisions MON-4, MON-7, HOST-2

**Goal.** A slot is rendered only when it is enabled for the page type (MON-7) and never on a forbidden page (MON-4); a disabled slot emits nothing.

**Steps.**
1. `PageTypeAdvertisingSlotPolicy.cs` implements `IAdvertisingSlotPolicy` of `DES-024` and replaces the default with `services.Replace`. `IsRendered` is true only when: `Advertising:Enabled`; the slot is enabled; `ViewData["HideAdvertising"]` is not true; the request path does not start with a forbidden prefix; `ViewData["PageType"]` names a key of `Advertising:PageTypes` whose slot has `Desktop` or `Mobile` true. A missing or unknown page type renders nothing. The `AdvertisingSlotOverride` of the style guide keeps priority.
2. `ForbiddenAdvertisingPaths.cs`: a code constant, not configuration: `/account/`, `/pricing/`, `/legal/`, `/about/`, `/press/`, `/contact/`, `/style-guide/`, `/share/`, `/go/`, `/webhooks/`. Responses with a status of 400 or above also render nothing.
3. `InContent`: a scoped counter returns false after `MaximumPerPage` renders in one request.
4. `IAdvertisingSlotBreakpointProvider.cs` with `AdvertisingSlotBreakpoints Get(AdvertisingSlotName slot, ViewContext viewContext)` returning `(bool Desktop, bool Mobile)`; `MON-011` uses it.
5. Startup validation: the page type `Tool` may not enable `Anchor`, nor `Leaderboard` on `Mobile` (MON-4: nothing above a calculator on mobile).
6. Tests: every row of section 3.3; every forbidden prefix; unknown page type; counter; the policy never reads a cookie or the user.

**Acceptance.**
- [ ] With default configuration no slot renders on any page type.
- [ ] With everything enabled, a page under `/account/` or `/pricing/` still renders no slot.
- [ ] The decision depends only on configuration, page type and path (HOST-2).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Markup and CSS of the slot (`DES-024`, `MON-011`). Placing `Rail`, `InContent` and `AfterContent` in templates (page tasks).

### MON-003 ads.txt endpoint

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:ads-txt
- Depends on: MON-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/AdsTxt/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingAdsTxt.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/AdsTxt/`
- Read first: `docs/05-monetisation-plan.md` section 3.4 (paragraph "ads.txt"); `docs/06-architecture.md` section 2.3 (`IEndpointModule`)

**Goal.** `/ads.txt` exists in placeholder mode and can be switched to a network's lines or redirect by configuration.

**Steps.**
1. `AdsTxtOptions.cs` bound from `Advertising:AdsTxt`: `Mode` (`Placeholder`, `Inline`, `Redirect`; default `Placeholder`), `Lines`, `RedirectUrl`. Validation: `Inline` needs at least one line; `Redirect` needs an absolute `https` URL.
2. `AdsTxtEndpointModule.cs` maps `GET /ads.txt`: `Placeholder` returns the record and the `OWNERDOMAIN` line of the plan (Verify the placeholder record against the current ads.txt specification of the Interactive Advertising Bureau Tech Lab); `Inline` returns the configured lines plus `OWNERDOMAIN`; `Redirect` answers 301. Content type `text/plain; charset=utf-8`, `Cache-Control: public, max-age=3600`.
3. Tests for the three modes, headers and both validation rules.

**Acceptance.**
- [ ] `GET /ads.txt` with default configuration returns status 200 and the placeholder record.
- [ ] No line is written in code except the placeholder and `OWNERDOMAIN`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `app-ads.txt`. Choosing the lines (owner, with `owner:adsense-application`).

### MON-004 Affiliate options and destination builder

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:IAffiliateDestinationBuilder
- Depends on: table:marketplaces-and-prices, job:MarketplaceConfigurationSyncJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/Destinations/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AffiliateDestinations.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/Destinations/`
- Read first: `docs/05-monetisation-plan.md` sections 5.1 and 5.2 (rules 2 and 8); `docs/06-architecture.md` section 8 (`Marketplaces:<Name>:*`); `docs/07-data-model.md` section 2.2 (`marketplaces`, `marketplace_listing_summaries`); decisions MON-5, POS-5

**Goal.** One service turns a marketplace, and optionally a variant, into the outbound destination URL, using only stored data and per-marketplace configuration, never a URL from the request.

**Steps.**
1. `AffiliateMarketplaceOptions.cs` bound per entry of `Marketplaces`: `Slug`, `WebsiteUrl`, `AffiliateEnabled` (false), `AffiliateUrlTemplate`, and the addition `AffiliateAllowedHosts` (list; default the host of `WebsiteUrl`). Template placeholders: `{listingUrl}`, `{encodedListingUrl}`, `{websiteUrl}`. The fragment holds no marketplace values (they are in the connector fragments); it documents the placeholders in a `_comment` key only.
2. `IAffiliateDestinationBuilder.cs`: `Task<AffiliateDestination?> BuildAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)` returning `AffiliateDestination(short MarketplaceIdentifier, Uri Url, bool IsAffiliateLink)`; `null` for an unknown or not displayed marketplace.
3. Implementation: the base is the variant's `listing_url` when present, otherwise `WebsiteUrl`. With `AffiliateEnabled` and a template, apply the template; otherwise return the base and `IsAffiliateLink` false. Reject (return `null`, log a warning) any result that is not `https` or whose host is not in `AffiliateAllowedHosts`.
4. Startup validation (C7): fail when `AffiliateEnabled` is true for a marketplace whose host is in `Advertising:BlockedAdvertiserDomains`, read directly from configuration (an empty list when absent, because the advertising options of `MON-001` arrive only in a later phase).
5. Tests: each placeholder, encoding, host rejection, disabled programme, unknown slug, the validation.

**Acceptance.**
- [ ] No code path copies a request value into the destination.
- [ ] Switching `AffiliateEnabled` off returns the plain listing URL (rule 8).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The endpoint and logging (`MON-005`). Joining programmes (owner, plan section 5.5).

### MON-005 Outbound redirect `/go/{marketplace}/` with click logging

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:affiliate-redirect
- Depends on: MON-004, table:money-api-operations
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/Redirect/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AffiliateRedirect.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/Redirect/`
- Read first: `docs/05-monetisation-plan.md` section 5.2 (rules 1 to 4); `docs/06-architecture.md` section 7 (paragraph "Outbound marketplace links") and 3.8; `docs/07-data-model.md` section 2.6 (`affiliate_clicks`); decisions HOST-2, MON-5, section 5 (`/go/`)

**Goal.** Every outbound marketplace click passes through one endpoint that logs it without identifying the visitor and redirects to a destination built on the server.

**Steps.**
1. `AffiliateRedirectEndpointModule.cs` maps `GET /go/{marketplaceSlug}/` with optional query `item`, `variant`, `placement` (enumeration `AffiliatePlacement` with the six values of rule 1; anything else is stored as `Unknown`). Resolve the variant from the item and variant slugs; unknown marketplace, item or variant returns 404.
2. Response: 302 to `IAffiliateDestinationBuilder`'s URL with `Cache-Control: no-store` and `X-Robots-Tag: noindex, nofollow`. No cookie is read or set. Use the rate limiting policy `Pages`.
3. `AffiliateClickWriter.cs` inserts one `affiliate_clicks` row: time, marketplace, variant, `placement`, `is_affiliate_link`, `country_code` null (no content delivery network supplies a country at launch, HOST-2; the `CF-IPCountry` header returns with the upgrade of architecture section 13), `device_class` from client hints or the user agent, `page_type` from the same-origin `Referer` path through `RefererPageTypeMapper.cs` (`Item`, `Variant`, `Container`, `Collection`, `Marketplace`, `MarketplaceComparison`, `Tool`, otherwise `Unknown`), `address_hash` = SHA-256 of the client address plus a random salt held in memory and replaced at 00:00 Coordinated Universal Time. The salt, the address and the user agent are never stored or logged.
4. Requests whose user agent contains a token of `Affiliates:CrawlerUserAgentTokens` (fragment default: `bot`, `crawler`, `spider`, `preview`, `monitor`) are redirected but not logged. A failed insert is logged and never blocks the redirect.
5. Integration tests: row content, 404 cases, headers, crawler skip, no `Set-Cookie`, redirect still works when the insert throws.

**Acceptance.**
- [ ] A request with a `url` or `destination` query parameter never changes the target.
- [ ] No user identifier column or value exists in the click path.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering links (`MON-006`). The `robots.txt` line (`seo:robots-txt`). Deleting old rows (`job:DataRetentionJob`).

### MON-006 Outbound link builder and link labelling

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IOutboundMarketplaceLinkBuilder
- Depends on: MON-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/Links/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Affiliates/Links/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/Links/`
- Read first: `docs/05-monetisation-plan.md` section 5.2 (rules 1, 5, 6) and section 9 (row "Danish Marketing Practices Act labelling"); `docs/09-interface-design-system.md` section 4.3 (MarketplaceComparisonTable, action cell); decision MON-5

**Goal.** Page tasks get the address, `rel` value and label of a marketplace link from one place, so labelling is the same everywhere and is decided by configuration.

**Steps.**
1. `IOutboundMarketplaceLinkBuilder.cs`: `OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement)`; record `OutboundMarketplaceLink(string Url, bool IsAffiliate, string Rel, string? LabelText)`.
2. Implementation: `Url` is `/go/{slug}/` plus the query parameters that are set, in the order `item`, `variant`, `placement`. `IsAffiliate` equals `AffiliateEnabled` of the marketplace. Affiliate: `Rel` `sponsored nofollow noopener` and `LabelText` from the resource key `AffiliateLabel` ("Affiliate link"). Otherwise `nofollow noopener` and no label. A `Reklame` resource for Danish is added as `Links.da.resx`.
3. The builder is synchronous and reads only the bound options, so it never queries the database.
4. Tests: both relationship states, query order, encoding of slugs, Danish label.

**Acceptance.**
- [ ] The values fit `MarketplaceOffer.OutboundUrl` and `IsAffiliate` of `DES-053` without conversion.
- [ ] No absolute marketplace URL is ever returned.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sorting (never uses this type; `MON-008`). The table markup (workstream DES).

### MON-007 Affiliate disclosure and paying-marketplace list

- Phase: 0
- Size: S
- Model: fast
- Provides: feature:affiliate-disclosure
- Depends on: MON-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/Disclosure/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Affiliates/Disclosure/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/Disclosure/`
- Read first: `docs/05-monetisation-plan.md` section 5.3 and section 9 (first row); decision MON-5

**Goal.** The disclosure sentence above every comparison table and the list of paying marketplaces on `/legal/affiliate-disclosure/` come from code and configuration, never from hand-edited text.

**Steps.**
1. `AffiliateDisclosureTagHelper.cs` (`<affiliate-disclosure />`): writes `<p class="affiliate-disclosure">` with the first quoted paragraph of section 5.3 word for word (resource key `TableDisclosure`) and a link "How we make money" to `/legal/affiliate-disclosure/`. It renders on every page that includes it, whether or not a programme is enabled, so public HTML does not change when a deal is signed mid-cache.
2. `IPayingMarketplaceListProvider.cs`: `IReadOnlyList<PayingMarketplace> Get()` with `PayingMarketplace(string Name, string Slug, bool IsFeaturedPartner)`: every marketplace with `AffiliateEnabled`, ordered by name. `IsFeaturedPartner` is false until `MON-010` registers `IFeaturedPartnerSource` (define that one-method interface here).
3. `PayingMarketplaceListTagHelper.cs` (`<paying-marketplace-list />`): an unordered list, or the resource sentence `NoPayingMarketplaces` when empty. This is the renderer for the short code `{{table:paying-marketplaces}}` of `CNT-006`.
4. Markup tests for both helpers and the provider.

**Acceptance.**
- [ ] The sentence equals plan section 5.3 exactly.
- [ ] The list changes only when `AffiliateEnabled` or the featured partner configuration changes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The legal page text (workstream CNT). Wiring the short code into the content renderer (the task that owns the renderer).

### MON-008 Comparison order neutrality guard

- Phase: 1
- Size: S
- Model: fast
- Provides: none
- Depends on: MON-006, read-model:MarketplaceComparisonQuery
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/OrderNeutrality/`
- Read first: `docs/05-monetisation-plan.md` section 5.2 (rule 7); `docs/07-data-model.md` section 7 (`MarketplaceComparison`); decisions PROD-1, MON-5

**Goal.** A test fails the build if affiliate status, a fee paid to us or a contract ever influences the order, tie-break, highlight or "Lowest" badge of a comparison table.

**Steps.**
1. `ComparisonOrderNeutralityTests.cs` (integration, sample data set): run `IMarketplaceComparisonQuery` for five variants; flip `AffiliateEnabled` for every marketplace through configuration; run again; assert identical row order and identical total buyer prices.
2. Assert the order is total buyer price ascending with ties broken by the most recent observation.
3. `ComparisonReadModelShapeTests.cs`: by reflection, the read-model records of the query contain no property whose name contains `Affiliate`, `Sponsored`, `Featured` or `Partner`.
4. `OutboundLinkIndependenceTests.cs`: `OutboundMarketplaceLink` is not referenced by any type in the `VirtualEconomyIndex.Data` assembly.

**Acceptance.**
- [ ] The three test classes exist and pass against the sample data.
- [ ] Adding an `IsAffiliate` property to the read model makes the shape test fail (try it locally, then revert).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Changing the query (workstream DAT). The visitor's own sort choice.

### MON-009 Affiliate click report

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:affiliate-click-report
- Depends on: MON-005, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/ClickReport/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/ClickReport/`
- Read first: `docs/05-monetisation-plan.md` sections 5.4 (outreach template, rate card), 10.2 (step 12) and 2.1; `docs/07-data-model.md` section 2.6 (`affiliate_clicks`, the report index)

**Goal.** The owner can state, per marketplace and month, how many buyers the site sent, which is the evidence used in every partner conversation.

**Steps.**
1. `AffiliateClickReportQuery.cs`: for a month in Coordinated Universal Time, clicks per marketplace, split by `is_affiliate_link`, `placement`, `page_type`, `country_code` and `device_class`, plus distinct `address_hash` per day summed (an estimate of visitors). Uses the index `(clicked_at_utc, country_code, device_class)`; reads through the database context, no tracking.
2. `AffiliateClickReportCommand.cs` (`IHostCommand` named `report-affiliate-clicks`, arguments `--month yyyy-MM` and optional `--marketplace slug`): writes CSV to standard output, one row per marketplace and dimension value, and a final section "Marketplaces above 500 clicks" (threshold `Affiliates:ClickReport:OfferThreshold`, default 500 in the options class).
3. `AffiliateClickSummary.cs`: `Task<int> GetMonthlyClicksAsync(string marketplaceSlug, …)` for the featured module and the revenue report.
4. Integration tests with seeded clicks across two months and a month boundary.

**Acceptance.**
- [ ] The command output for the seeded month matches a stored expected CSV.
- [ ] No output column contains `address_hash`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** An owner page under `/account/owner/` (workstream ACC may call the query). Commission amounts, which come from each programme's own dashboard.

### MON-010 Featured-marketplace module

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:featured-marketplace
- Depends on: MON-006, MON-007, component:Badge, component:Button, read-model:MarketplaceComparisonQuery, owner:marketplace-permission-emails
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Affiliates/Featured/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Affiliates/Featured/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AffiliateFeatured.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Affiliates/Featured/`
- Read first: `docs/05-monetisation-plan.md` section 5.4 ("What is sold", "What is never sold", "Label"); decisions MON-5, POS-5, HOST-2

**Goal.** A labelled "Featured marketplace - Sponsored" module that sits outside the comparison table and can be sold or given to founding partners by configuration.

**Steps.**
1. `FeaturedMarketplaceOptions.cs` bound from `Affiliates:Featured`: `Enabled` (false), `Partners` (at most three: `MarketplaceSlug`, `CopyResourceKey`, `DiscountCode`, `StartsOn`, `EndsOn`). Validation: more than three partners fails; a partner in `Advertising:BlockedAdvertiserDomains` fails (C7); an unknown slug fails.
2. `FeaturedPartnerSelector.cs`: among partners active today, pick one by `(day number + variant identifier) modulo count`, so shares are equal and the HTML is the same for every visitor (C6).
3. `FeaturedMarketplaceTagHelper.cs` (`<featured-marketplace variant-identifier="…" item-slug="…" variant-slug="…" />`): a section using existing design system classes with the label "Featured marketplace - Sponsored" in body size above the logo, one line of copy, the partner's current total buyer price for the variant (omitted when it has none) and a button whose link comes from `IOutboundMarketplaceLinkBuilder` with placement `FeaturedModule` and `rel="sponsored nofollow noopener"`. Renders nothing when disabled or without an active partner.
4. `FeaturedPartnersStripTagHelper.cs` for the top of `/marketplaces/`; `FeaturedPartnerSource.cs` implements `IFeaturedPartnerSource` of `MON-007`.
5. Tests: rotation, label, date window, validation, nothing rendered by default.

**Acceptance.**
- [ ] The module never renders inside a `table` element and changes no row, order or badge of the comparison table.
- [ ] With default configuration the helpers emit no markup.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Placing the helper in item, case and collection pages (page tasks, below the comparison table). The newsletter mention (workstream GRO). Rates and contracts (owner).

### MON-011 Slot component hooks: breakpoints and promotion content

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IHousePromotionProvider
- Depends on: MON-002, milestone:design-foundation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/AdvertisingSlot/`, `site/src/VirtualEconomyIndex.Web/Styles/layout/advertising-slot.css`, `site/src/VirtualEconomyIndex.Web/Features/Advertising/SlotHooks/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/AdvertisingSlot/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/SlotHooks/`
- Read first: task `DES-024` in `docs/tasks/DES-design-system.md`; `docs/09-interface-design-system.md` section 3.5; `docs/05-monetisation-plan.md` sections 3.2 and 3.3; decisions MON-4, MON-7

**Goal.** The slot component of `DES-024` can hide a slot on one breakpoint (for example the tool page leaderboard on mobile) and takes its house promotion content from a provider, without changing any existing rendering. This is the only MON task that edits design system files.

**Steps.**
1. In `Features/Advertising/SlotHooks/`: `IHousePromotionProvider.cs` with `HousePromotion Get(AdvertisingSlotName slot, ViewContext viewContext, bool networkActive)` and the record `HousePromotion(string Heading, string Text, string ActionText, string ActionUrl, string PromotionKey)`. `DefaultHousePromotionProvider.cs` returns exactly the text that `DES-024` renders today; register it with `TryAddScoped`.
2. In `AdvertisingSlotViewComponent` and its view: read the promotion from the provider instead of the resources (same elements, same classes); add `data-house-promotion="{PromotionKey}"` to the promotion element; add the modifier class `advertising-slot--desktop-only` or `advertising-slot--mobile-only` when `IAdvertisingSlotBreakpointProvider` reports one breakpoint only.
3. `advertising-slot.css`: `advertising-slot--desktop-only` is `display: none` below 48 rem and `advertising-slot--mobile-only` from 48 rem. No other rule changes.
4. Extend `AdvertisingSlotMarkupTests.cs` with both modifiers and a substituted provider; add provider tests.

**Acceptance.**
- [ ] With default configuration the layout HTML is byte-identical to the HTML before this task, and the visual baselines of `DES-025` pass unchanged.
- [ ] A slot enabled for desktop only reserves no space at width 375.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Promotion content and rotation (`MON-012`). Network scripts (`MON-016`). Any other design system file.

### MON-012 House promotions

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:house-promotions
- Depends on: MON-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/HousePromotions/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Advertising/HousePromotions/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingHousePromotions.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/HousePromotions/`
- Read first: `docs/09-interface-design-system.md` section 3.5 (table "Appearance of an enabled slot"); `docs/05-monetisation-plan.md` section 3.2 (rule "Reserved height"); decisions MON-7, HOST-2, PROD-10

**Goal.** An enabled slot that no network fills shows one of a configured set of house promotions at the reserved size, so layout never shifts and the space promotes the site's own features.

**Steps.**
1. `HousePromotionOptions.cs` bound from `Advertising:HousePromotions`: a list of `Key`, `HeadingResourceKey`, `TextResourceKey`, `ActionTextResourceKey`, `ActionUrl` (a site-relative path), `SlotNames`, `RequiredFeatureFlag` (optional name under `Features`). Fragment defaults: `CreateAlert` (requires `Alerts`), `InventoryValue` (requires `InventoryValue`), `Newsletter` (requires `Newsletter`), `Methodology` (no flag, always available).
2. `ConfiguredHousePromotionProvider.cs` replaces the default provider: among promotions allowed for the slot whose flag is on, pick by a stable hash of the request path and slot name, so every visitor gets the same HTML for the same page (C6). When `networkActive` is true it returns the first available promotion (`MON-017` replaces that branch).
3. Validation: `ActionUrl` must start with `/` and must not start with `//`; at least one promotion has no flag.
4. Tests: selection is deterministic, flags are respected, validation, resource keys exist for every default.

**Acceptance.**
- [ ] No promotion links to another domain and none mentions a plan price.
- [ ] The same path and slot always yield the same promotion.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Plus notice of plan section 3.5 (`MON-017`, after billing exists). Direct sponsorships sold as house line items (owner, phase 5; a new task).

### MON-013 Consent contract and Consent Mode version 2 defaults

- Phase: 3
- Size: M
- Model: senior
- Provides: contract:IConsentPlatform, feature:consent-mode
- Depends on: MON-001, component:ConsentBannerContainer, milestone:design-foundation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Consent/Core/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Consent.json`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_ConsentLoader.cshtml`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/consent.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Consent/Core/`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/Core/`
- Read first: `docs/05-monetisation-plan.md` sections 4.1 to 4.4; `docs/06-architecture.md` sections 3.8 and 8 (`Consent:*`); decisions MON-6, HOST-2, HOST-7; `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent"

**Already built (2026-12-22, decisions HOST-7 and MON-6).** A first version for Google Analytics alone: `Features/Consent/`, `Components/ConsentBannerContainer/`, `consent.js` and `google-analytics.js`. Extend it instead of starting over.

**Goal.** One first-party script owns the consent state: it sets the Consent Mode version 2 defaults, loads the configured platform, and tells every other loader when a choice is known. Until then nothing from a third party except the platform itself loads.

**Steps.**
1. `ConsentOptions.cs` bound from `Consent`: `Enabled` (false), `Provider` (`None`, `GooglePrivacyAndMessaging`, `CookieYes`, `NetworkProvided`), `RegulatedRegions` (fragment default: the country codes of the European Economic Area, the United Kingdom and Switzerland), `WaitForUpdateMilliseconds` (500). Validation: `Advertising:Network` other than `None`, or `Analytics:GoogleAnalyticsEnabled`, requires `Enabled` and a provider.
2. `IConsentPlatform.cs`: `ConsentProviderName Name`, `ConsentPlatformSettings GetSettings()` (script URL, platform identifier, extra data attributes). No implementation here.
3. `_ConsentLoader.cshtml`: when enabled, one hidden element with the settings and regions as `data-` attributes plus `<require-script name="consent" />`; otherwise nothing. Not rendered under `/style-guide/`.
4. `consent.js` (budget 2048 bytes): define `dataLayer` and `gtag`; call `gtag('consent', 'default', …)` twice as section 4.4 describes (all four signals denied for `RegulatedRegions`, granted elsewhere; `functionality_storage` and `security_storage` granted; `wait_for_update`); inject the platform script; export through `window.virtualEconomyIndexConsent` the functions `whenKnown()` (a promise of `{ advertising, personalisation, statistics }`) and `onChange(callback)`, resolved from the platform's `__tcfapi` events with the mapping of section 4.2; open the platform dialog on a click on `[data-consent-settings]`.
5. Tests: options and validation; loader markup on and off; a script test (Playwright, stubbed platform) for the default calls and the mapping table row by row.

**Acceptance.**
- [ ] With default configuration no page contains the loader element or requests `consent.js`.
- [ ] `consent.js` is the only file in `wwwroot/scripts/` that contains `__tcfapi` or a `gtag('consent'` call (asserted by a test).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** A concrete platform (`MON-014`, `MON-015`). The cookie register (`content/legal/cookie-register.json`, workstream CNT; list any cookie in the completion note).

### MON-014 Google Privacy and messaging integration

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:consent-platform
- Depends on: MON-013, owner:consent-platform, owner:adsense-application
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Consent/GooglePrivacyAndMessaging/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ConsentGooglePrivacyAndMessaging.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Consent/GooglePrivacyAndMessaging/`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/GooglePrivacyAndMessaging/`
- Read first: `docs/05-monetisation-plan.md` sections 4.1 (the four Verify points), 4.3, 4.4 and 4.5; decision MON-6; `docs/tasks/OWN-owner-actions.md` task OWN-030

**Goal.** The chosen consent platform of decision MON-6 shows its message through `consent.js`, with refuse and accept equally prominent, and reports the choice in the standard way.

**Steps.**
1. Verify and record in the completion note the four points (a) to (d) of plan section 4.1, the script URL pattern, and the cookie names of section 4.5 (`FCCDCF`, `FCNEC`). If (c) or (d) fails, stop: the fallback is `MON-015`.
2. `GooglePrivacyAndMessagingPlatform.cs` implements `IConsentPlatform`; options `Consent:GooglePrivacyAndMessaging:PublisherIdentifier` (empty in the fragment; set by environment variable).
3. Fragment: the hosts the platform needs in `Security:ContentSecurityPolicy:AdditionalScriptSources`, `AdditionalConnectSources` and `AdditionalFrameSources`, at indexes 0 to 9 (Verify the host list in Google's documentation).
4. Re-consent after 12 months and on vendor list change is the platform's own behaviour: Verify the setting name and write it in the completion note for the owner.
5. Tests: settings output; validation that the publisher identifier is required when the provider is selected. One Playwright test against a recorded copy of the platform script: banner appears in a regulated region, "Do not consent" keeps all four signals denied, the footer "Cookie settings" button reopens the dialog.

**Acceptance.**
- [ ] With `Consent:Provider` `GooglePrivacyAndMessaging` and no choice made, the only third-party requests on a page are to the platform's hosts.
- [ ] The banner renders inside or above `#consent-banner` and never shifts page content.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Configuring the message in the AdSense console (owner, OWN-030). United States state messages beyond what the platform provides.

### MON-015 CookieYes and network-provided consent fallback

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:consent-platform-fallback
- Depends on: MON-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Consent/Fallback/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ConsentFallback.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Consent/Fallback/`
- Read first: `docs/05-monetisation-plan.md` section 4.1 (paragraph "Fallback"); decision MON-6

**Goal.** The consent platform can be swapped by configuration to CookieYes, or to the platform bundled by a later advertising network, without touching `consent.js` consumers. Build this only when `MON-014` stopped at its Verify step or a network requires its own platform; otherwise leave it until then.

**Steps.**
1. Verify CookieYes certification by Google, page-view cap, price and Transparency and Consent Framework support; record the result.
2. `CookieYesPlatform.cs` (`Consent:CookieYes:SiteKey`) and `NetworkProvidedPlatform.cs` (script URL taken from `Advertising:Networks:<Network>:ConsentScriptUrl`), both implementing `IConsentPlatform`.
3. Fragment: content security policy hosts at indexes 5 to 9 of the consent range.
4. Tests as in `MON-014` steps 5, with stubbed scripts.

**Acceptance.**
- [ ] Changing only `Consent:Provider` switches the platform; the `whenKnown()` result has the same shape.
- [ ] Exactly one `IConsentPlatform` is selected at start; an unknown provider stops the application with a clear error.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Running two platforms at once. Migrating stored choices between platforms (visitors are asked again).

### MON-016 Advertising network contract and loader script

- Phase: 3
- Size: M
- Model: senior
- Provides: contract:IAdvertisingNetwork
- Depends on: MON-011, MON-013
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/Loader/`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_AdvertisingLoader.cshtml`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-loader.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Loader/`, `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/Loader/`
- Read first: `docs/05-monetisation-plan.md` sections 3.2 (rules "Lazy load", "Refresh", "Script weight"), 3.4 and 4.3; `docs/06-architecture.md` section 3.6; task `DES-024`; decisions MON-4, MON-6, MON-7

**Goal.** One loader decides when a network script may load and when each slot may request or refresh an advertisement; a network is a small adapter behind `IAdvertisingNetwork`.

**Steps.**
1. `IAdvertisingNetwork.cs`: `AdvertisingNetworkName Name`, `AdvertisingNetworkSettings GetSettings()` (script URL, publisher identifier, per-slot unit identifiers, adapter script name). `AdvertisingNetworkSelector.cs` picks the adapter named by `Advertising:Network`; a named network without an adapter stops the application.
2. `_AdvertisingLoader.cshtml`: rendered only when `Advertising:Enabled`, the network is not `None` and the page is not forbidden (`MON-002`): one hidden element with the settings and `Advertising:ServeWithoutConsent` as `data-` attributes plus `<require-script name="advertising-loader" />`.
3. `advertising-loader.js` (budget 3072 bytes): return at once when the root element has `data-advertising-free` or no `[data-advertising-slot]` exists; wait for `virtualEconomyIndexConsent.whenKnown()`; without advertising consent load nothing unless `ServeWithoutConsent`; otherwise import the adapter module `/scripts/advertising-network-{name}.js` (contract: `load(settings, consent)`, `request(element)`, `refresh(element)`) after first paint; request `Leaderboard` and `Anchor` immediately and the others through an `IntersectionObserver` with a root margin of 100 percent; refresh only `Rail` and `Anchor`, only while at least 50 percent visible and the tab is active, at most every 30 seconds and 5 times per page view; reveal the hidden house promotion of a slot not filled within 3 seconds; wire the anchor's close button.
4. Tests: selector and partial rendering; Playwright tests with a stub adapter for consent refusal, the subscriber attribute, lazy requests, refresh limits and the 3-second fallback.

**Acceptance.**
- [ ] With `Network` `None`, or the subscriber attribute set, no adapter is imported and no third-party request is made.
- [ ] Refresh never fires for `Leaderboard`, `InContent` or `AfterContent`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any real network (`MON-019`, `MON-041`). Split-test assignment (`MON-042`).

### MON-017 Ad-block notice and slot events

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:advertising-fallback-notice
- Depends on: MON-012, MON-016
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/FallbackNotice/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Advertising/FallbackNotice/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-events.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/FallbackNotice/`
- Read first: `docs/05-monetisation-plan.md` sections 3.5, 3.6 (last row) and 6.4 (row "Advertising slot notice"); decisions PROD-10, MON-7

**Goal.** When a network is active but a slot stays empty (blocked script, refused consent, no fill), the visitor sees one quiet line instead of a hole: no wall, no detection pop-up, no blocked content.

**Steps.**
1. `FallbackNoticePromotionProvider.cs` wraps `ConfiguredHousePromotionProvider` of `MON-012` (injected as the concrete type) and replaces the `IHousePromotionProvider` registration: when `networkActive` is true it returns the notice of plan section 3.5 word for word (resource keys `Heading`, `Text`, action "See Plus" to `/pricing/`, `PromotionKey` `PlusNotice`). While `Features:Billing` is false it returns the `Methodology` promotion instead, because Plus cannot be bought yet.
2. `advertising-events.js` (budget 1024 bytes): when the loader reveals a fallback, send one beacon `POST /data/advertising-events` with `{ slot, event: "Unfilled" }`; on a click on the notice link send `event: "UpgradeClick"`. No cookie, no identifier.
3. `AdvertisingEventsEndpointModule.cs`: accepts the two events, validates slot and event names against the enumerations, increments in-process `System.Diagnostics.Metrics` counters (`advertising.slot.unfilled`, `advertising.notice.upgrade_click`, tagged with slot) and writes one log line per event (no exporter at launch, MIN-6), answers 204. Rate limiting policy `Pages`.
4. Tests: provider branches, endpoint validation, metric increments.

**Acceptance.**
- [ ] The notice has one line of text and one link, no animation, and no script tests whether advertising was blocked.
- [ ] Nothing is stored per visitor.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Acceptable Ads recovery (decided at the NitroPay step, `MON-041`).

### MON-018 Blocked advertiser category procedure

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:blocked-advertiser-procedure
- Depends on: MON-001, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/BlockedAdvertisers/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingBlockedAdvertisers.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/BlockedAdvertisers/`
- Read first: `docs/05-monetisation-plan.md` sections 1.3 (the table of categories) and 10.2 (steps 9 and 14); decision POS-5

**Goal.** The blocked advertiser list is versioned in the repository and the owner has an exact, repeatable procedure for applying it in each network console on the day an account opens and on the first day of every month.

**Steps.**
1. `Web.AdvertisingBlockedAdvertisers.json`: `Advertising:BlockedAdvertiserDomains` with a starting list of at least 40 gambling, case-opening, case-battle and skin-betting domains known to target Counter-Strike 2 players, and `Advertising:BlockedCategories` with the eight rows of the table in plan section 1.3 as names.
2. `BlockedAdvertiserCommand.cs` (`IHostCommand` named `export-blocked-advertisers`): prints one domain per line, sorted and without duplicates, ready to paste into a console block list.
3. `PROCEDURE.md` in the feature folder: numbered steps for AdSense (sensitive categories, advertiser URL block list), a section per later network to fill in when joined, the monthly re-check, and how to add a domain (pull request to the fragment).
4. Validation: when `Advertising:Network` is not `None`, an empty domain list stops the application.
5. Tests: command output, duplicate removal, validation, every category of the plan is present.

**Acceptance.**
- [ ] The fragment contains no domain of a marketplace listed in `Marketplaces:*`.
- [ ] `PROCEDURE.md` names every category of plan section 1.3.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Applying the list in a console (owner, OWN-029). Automatic synchronisation with a network interface.

### MON-019 Google AdSense adapter

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:advertising-adsense
- Depends on: MON-016, MON-017, MON-018, MON-003, feature:consent-platform, owner:adsense-application
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/Networks/AdSense/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingAdSense.json`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-network-adsense.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Networks/AdSense/`, `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/Networks/AdSense/`
- Read first: `docs/05-monetisation-plan.md` sections 3.1 (step 1), 3.2, 3.4, 4.2 and 4.3; decisions MON-4, MON-6

**Goal.** Step 1 of the network ladder: with three configuration values the owner switches AdSense on in the reserved slots, after consent, with no layout shift.

**Steps.**
1. `AdSenseNetwork.cs` implements `IAdvertisingNetwork`. Options `Advertising:Networks:AdSense`: `PublisherIdentifier`, `ScriptUrl`, `Slots:<SlotName>:UnitIdentifier`. Validation: selected network needs the publisher identifier and a unit identifier for every enabled slot.
2. `advertising-network-adsense.js` (budget 2048 bytes): `load` adds the network script once with `async`; `request` inserts a fixed-size unit of the slot's exact reserved size (never a responsive or auto-sized unit, never automatic placement); without personalisation consent it requests non-personalised advertising (Verify the current parameter in Google's documentation); `refresh` does nothing (Verify that AdSense forbids refresh and record it).
3. Fragment: empty identifiers; content security policy hosts at indexes 20 to 39 (Verify the list).
4. Verify in AdSense policy: the anchor slot and the "Advertisement" label are allowed as built; record the answer. If the anchor is not allowed, leave `Anchor` disabled for this network in the fragment and report.
5. Tests: options, validation, settings; Playwright test with the network script stubbed: unit sizes equal the reserved sizes at 375, 768 and 1280 px.

**Acceptance.**
- [ ] Switching on needs only `Advertising:Enabled`, `Advertising:Network`, slot switches and the identifiers; no template changes.
- [ ] Cumulative layout shift of the sample item page with stubbed creatives stays below 0.1.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `/ads.txt` line and the console settings (owner, OWN-029). Auto advertisements, vignettes and any format outside plan section 3.2.

### MON-020 Google Analytics behind consent

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:google-analytics
- Depends on: MON-013, feature:consent-platform, owner:adsense-application, MON-044
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Consent/GoogleAnalytics/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.GoogleAnalytics.json`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_GoogleAnalyticsLoader.cshtml`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/google-analytics-loader.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Consent/GoogleAnalytics/`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/GoogleAnalytics/`
- Read first: `docs/05-monetisation-plan.md` sections 4.2, 4.3 and 10.2 (step 10); `docs/06-architecture.md` section 8 (`Analytics:GoogleAnalyticsEnabled`); decision HOST-7

**Already built (2026-12-22, decisions HOST-7 and MON-6).** A first version for Google Analytics alone: `Features/Consent/`, `Components/ConsentBannerContainer/`, `consent.js` and `google-analytics.js`. Extend it instead of starting over.

**Goal.** Google Analytics can be switched on together with advertising and loads only after consent for statistics.

**Steps.**
1. Options `Analytics`: `GoogleAnalyticsEnabled` (false), `GoogleAnalyticsMeasurementIdentifier`. Validation: enabled requires the identifier, `Consent:Enabled` and `Advertising:Enabled` (HOST-7).
2. `_GoogleAnalyticsLoader.cshtml`: rendered only when enabled and the path is not under `/owner/`, `/embed/` or `/style-guide/` (plan section 4.3, last row).
3. `google-analytics-loader.js` (budget 1024 bytes): wait for `whenKnown()`; load the tag only when `statistics` is true; on `onChange` to false, stop sending. It uses the `gtag` function defined by `consent.js` and defines none itself.
4. Fragment: content security policy hosts at indexes 10 to 19.
5. Tests: validation; partial on and off; Playwright test with a stubbed tag for consent granted, refused and withdrawn.

**Acceptance.**
- [ ] With statistics consent refused, no request goes to a Google Analytics host.
- [ ] The script contains no measurement identifier (it comes from the `data-` attribute).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Creating the property (owner). Event tracking beyond page views. The first-party page-view counter (HOST-7), which needs no consent because it sets no cookie.

### MON-021 Consent gate and placement compliance tests

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:advertising-compliance-verified
- Depends on: MON-019, MON-020, milestone:phase-1-live, contract:SiteFixture
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/Compliance/`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/Gate/`
- Read first: `docs/05-monetisation-plan.md` sections 3.2 (density limits), 3.3 (forbidden list), 3.6 and 4.3; decisions MON-4, MON-6, MON-7, HOST-2

**Goal.** An automated proof, run before the owner switches advertising on, that nothing loads before consent and that no page breaks a placement rule. Advertising is not enabled in production until this task is done.

**Steps.**
1. `ConsentGateTests.cs`: start the site with advertising, AdSense, Google Analytics and the consent platform enabled and all third-party hosts stubbed. For one page of every page type of plan section 3.3: before a choice, the only third-party requests are to the consent platform; after "Do not consent", none to an advertising or analytics host; after "Accept all", both load. On `/account/`, `/pricing/` and `/legal/privacy/` no third-party script loads except the consent platform.
2. `PlacementComplianceTests.cs`: for the same pages at widths 375 and 1280: no `.advertising-slot` inside `table`, `.price-chart`, `.calculator` or between the `h1` and the headline value; none above `.calculator` at 375; at most three in-page slots plus the anchor on mobile and four on desktop; total slot height at most 30 percent of `main` height on mobile; the anchor at most 30 percent of the viewport.
3. `SubscriberTests.cs`: with the cookie `advertising-free=1`, no slot is painted, no network request is made, and the HTML bytes equal those of a visitor without the cookie.
4. `LayoutShiftTests.cs`: cumulative layout shift below 0.1 with stubbed creatives arriving after 2 seconds.

**Acceptance.**
- [ ] All four test classes pass against the sample data set, and fail when a slot is placed inside a table (try it locally, then revert).
- [ ] The completion note lists each page type and its result.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fixing a page that fails (report it to the page's workstream). Real-user Core Web Vitals (owner routine of plan section 3.6).

### MON-022 Billing options and plan catalogue

- Phase: 3
- Size: M
- Model: standard
- Provides: contract:IPlanCatalogue
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Plans/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Billing.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Plans/`
- Read first: decisions section 8 (MON-1 to MON-3) and EVD-3; `docs/06-architecture.md` section 8 (`Billing:*`, `Plans:*`, `Features:Billing`); `docs/05-monetisation-plan.md` sections 6.1 and 8; the result of the pricing experiment recorded under decision MON-2; `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent"

**Goal.** Plans, intervals, currencies, provider price identifiers and displayed prices are data, so the prices and tier split that the pricing experiment confirmed are set in configuration without a code change.

**Steps.**
1. `BillingOptions.cs` bound from `Billing`: `Provider` (`Polar`, `Paddle`, `Fake`), `Environment` (`Sandbox`, `Production`), `WebhookToleranceSeconds` (300), `PastDueGraceDays` (7), `RefundWindowDays` (14), `EuroCountryCodes` (European Economic Area), `PlanOrder` (list of plan names, lowest first), `Plans:<PlanName>:<Interval>:<CurrencyCode>` (provider price identifier) and the addition `DisplayPrices:<PlanName>:<Interval>:<CurrencyCode>` (decimal). `Fake` is rejected outside the `Development` environment and tests.
2. `Web.Billing.json`: the non-secret defaults above; `PlanOrder` `Free`, `Plus`, `Pro`, `Metered49`, `Metered199`, `Metered499`; **no** price identifiers and **no** display prices. They are set per environment after the experiment.
3. `IPlanCatalogue.cs`: `IReadOnlyList<PlanOffer> GetOffers()`, `PlanOffer? Find(string planName, BillingPeriod period, string currencyCode)`, `PlanOffer? FindByProviderPriceIdentifier(string identifier)`, `int GetRank(string planName)`, `string GetCurrencyCode(string? countryCode)` (euro for `EuroCountryCodes`, otherwise dollars). `PlanOffer(string PlanName, BillingPeriod Period, string CurrencyCode, string ProviderPriceIdentifier, decimal DisplayPrice)`.
4. Validation when `Features:Billing` is true: every plan of `PlanOrder` except `Free` has an identifier and a display price for both intervals and both currencies, each plan has a `Plans:<PlanName>` section, and no identifier appears twice.
5. Tests with an invented plan `Sample` (C8): lookups, rank, currency choice, each validation rule.

**Acceptance.**
- [ ] No file of this task contains a price, an alert limit or the text of a plan feature.
- [ ] With `Features:Billing` false the application starts with an empty catalogue.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `Plans:<PlanName>` limits (fragment of workstream ACC; values of decisions MON-1 and MON-2). Regional pricing (plan section 6.1, phase 4 decision).

### MON-023 `IBillingProvider` contract and fake provider

- Phase: 3
- Size: M
- Model: senior
- Provides: contract:IBillingProvider
- Depends on: MON-022
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Provider/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Provider/`
- Read first: `docs/06-architecture.md` section 7 (paragraph "Billing webhook"); `docs/05-monetisation-plan.md` sections 7.1 (last paragraph) and 7.2 (checkout flow, events to handle); decision MON-3

**Goal.** All provider code sits behind one interface with exactly one implementation selected at a time, plus an in-memory fake that every other billing task tests against.

**Steps.**
1. `IBillingProvider.cs` with the four members named in the architecture document: `string Name`; `Task<Uri> CreateCheckoutUrlAsync(CheckoutRequest request, …)`; `Task<Uri> CreateCustomerPortalUrlAsync(string providerCustomerIdentifier, Uri returnUrl, …)`; `Task<ParsedBillingEvent?> ParseWebhookAsync(BillingWebhookRequest request, …)` (returns `null` for an invalid signature or a timestamp outside the tolerance; throws nothing for unknown event types, which map to `BillingEventType.Ignored`); `Task<ProviderSubscriptionSnapshot?> GetSubscriptionAsync(string providerSubscriptionIdentifier, …)`.
2. Records: `CheckoutRequest(long UserIdentifier, string? EmailAddress, PlanOffer Offer, Uri SuccessUrl, Uri CancelUrl)`; `BillingWebhookRequest(string RawBody, IReadOnlyDictionary<string, string> Headers)`; `ParsedBillingEvent(string ProviderEventIdentifier, BillingEventType EventType, string ProviderEventTypeName, string? ProviderSubscriptionIdentifier, DateTime OccurredAtUtc)`; `ProviderSubscriptionSnapshot(string ProviderSubscriptionIdentifier, string ProviderCustomerIdentifier, long? UserIdentifier, string ProviderPriceIdentifier, SubscriptionStatus Status, DateTime? CurrentPeriodEndsAtUtc, bool CancelsAtPeriodEnd, string CurrencyCode, DateTime UpdatedAtUtc)`.
3. `BillingEventType.cs`: the internal event names of plan section 7.2, one value each, plus `Ignored`.
4. Optional capability interfaces, one file each: `IBillingInvoiceProvider` (`ListInvoicesAsync`), `ISubscriptionPauseProvider` (`PauseAsync`, `ResumeAsync`).
5. `BillingProviderSelector.cs`: resolves the implementation whose `Name` equals `Billing:Provider`; none or more than one stops the application when `Features:Billing` is true.
6. `FakeBillingProvider.cs` (registered only for `Fake`): in-memory subscriptions, signed test payloads through `FakeWebhookSigner`, a controllable clock, all capability interfaces.
7. Tests for selector and fake.

**Acceptance.**
- [ ] No type outside `Features/Billing/Providers/` references a provider-specific type (architecture test in this task's test folder).
- [ ] The fake can produce every `BillingEventType`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Polar (`MON-027`), Paddle (`MON-043`), the endpoint (`MON-028`).

### MON-024 Subscription state machine

- Phase: 3
- Size: M
- Model: senior
- Provides: contract:SubscriptionStateMachine
- Depends on: MON-023
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/StateMachine/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/StateMachine/`
- Read first: `docs/05-monetisation-plan.md` section 7.2 (tables "Events to handle" and "State machine", "Idempotency and ordering"); `docs/07-data-model.md` section 2.6 (`subscriptions`); decision MON-2 (no trial)

**Goal.** A pure, exhaustively tested function decides every subscription transition and whether a state is entitled, so the webhook, the reconciliation job and the pages cannot disagree.

**Steps.**
1. `SubscriptionStateMachine.cs`, no dependencies except `TimeProvider`: `SubscriptionTransition Evaluate(SubscriptionStatus? current, SubscriptionStatus reported, BillingEventType? trigger)` returning `(SubscriptionStatus Next, bool IsAllowed, string Reason)`.
2. Allowed transitions are exactly the table of plan section 7.2, reproduced here as the test oracle:

   | State | Entitled | Entered from | Leaves to |
   |---|---|---|---|
   | `Trialing` (reserved, unused) | yes | none | `Active`, `Expired` |
   | `Active` | yes | new purchase, `PastDue`, `Paused`, `Cancelled` | `PastDue`, `Paused`, `Cancelled`, `Expired` |
   | `PastDue` | yes for `Billing:PastDueGraceDays`, then no | `Active` | `Active`, `Expired` |
   | `Paused` | no | `Active` | `Active`, `Cancelled`, `Expired` |
   | `Cancelled` | yes until the current period end | `Active`, `Paused` | `Active`, `Expired` |
   | `Expired` | no | any | none; `Active` only as a new subscription row from a new checkout |

3. Rules: no stored row (`current` null) accepts `Active` or `Trialing` (and, for late delivery, any reported state); `reported` equal to `current` is allowed and changes nothing; triggers `OrderRefunded` and `DisputeOpened` force `Expired` from any state whatever is reported; any other pair is `IsAllowed` false and `Next` stays `current`.
4. `bool IsEntitled(SubscriptionStatus status, DateTime? currentPeriodEndsAtUtc, int pastDueGraceDays)`: `Active` and `Trialing` yes; `Cancelled` until the period end; `PastDue` until the period end plus the grace days (the failed payment falls on the period end); `Paused` and `Expired` no.
5. `DateTime? GetEntitlementEnd(…)` with the same rules, for `entitlements.valid_until_utc`.
6. Tests: a theory covering all 36 state pairs against the table, both forcing triggers from every state, and the entitlement boundaries one second before and after each limit. If the Domain enumeration `SubscriptionStatus` lacks `Paused`, stop and report (C9).

**Acceptance.**
- [ ] Every pair of the 6 by 6 matrix has an explicit expected result in the test data.
- [ ] The class reads no configuration, database or clock except through its parameters and `TimeProvider`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Writing rows (`MON-026`). Mapping provider status names (`MON-027`).

### MON-025 Entitlement service, grant and revoke

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:entitlement-grants
- Depends on: MON-022, MON-024, contract:IEntitlementService, milestone:accounts, table:money-api-operations
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Entitlements/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Entitlements/`
- Read first: `docs/06-architecture.md` section 7 (paragraph "Entitlements") and 8 (`Plans:*`, `Api:Tiers:*`); `docs/07-data-model.md` sections 2.6 (`entitlements`, `export_usage_counters`) and 7 (`Entitlements`); `docs/05-monetisation-plan.md` section 6.2 (the four rules under the table); decisions MON-1, MON-2

**Goal.** Paid plans take effect: a grant row gives a user the limits of its plan, a revoke returns the user to Free, and every feature keeps asking `IEntitlementService` and never a tier name.

**Steps.**
1. `EntitlementGrantWriter.cs`: `GrantAsync(long userIdentifier, string planName, long subscriptionIdentifier, DateTime? validUntilUtc, …)` and `RevokeAsync(long userIdentifier, long subscriptionIdentifier, …)`, both taking part in the caller's transaction. Grant upserts the `entitlements` row with source `Subscription`; it does not replace an unexpired `Manual` or `Promotion` row of a higher `IPlanCatalogue` rank. Revoke deletes only a row with source `Subscription` and that subscription identifier.
2. `BillingEntitlementService.cs` implements `IEntitlementService` and replaces the registered implementation with `services.Replace`: no row, or a row past `valid_until_utc`, means `Free`; the `Entitlements` record is filled from `Plans:<PlanName>` and `Api:Tiers:<ApiTierName>` exactly as the architecture document lists its fields; an unknown plan name falls back to `Free` and logs an error. Cached 60 seconds per user in `IMemoryCache`.
3. `IEntitlementCacheEvictor.cs` with `Evict(long userIdentifier)`, implemented by the service.
4. While `Features:Billing` is false, every user resolves to `Free` regardless of rows.
5. Integration tests: grant, revoke, manual grant kept, expiry, cache eviction, flag off, limits equal configuration for an invented plan (C8).

**Acceptance.**
- [ ] The resolved `IEntitlementService` is `BillingEntitlementService`, and it never calls the payment provider.
- [ ] No limit value appears in code.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Enforcing a limit at a write (the feature that owns the write). The marker cookie (workstream ACC, from `ShowAdvertising`). Pausing alerts (`MON-029`).

### MON-026 Subscription synchroniser

- Phase: 3
- Size: M
- Model: senior
- Provides: contract:ISubscriptionSynchroniser
- Depends on: MON-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Synchronisation/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Synchronisation/`
- Read first: `docs/05-monetisation-plan.md` section 7.2 ("Idempotency and ordering", "Granting and revoking"); `docs/06-architecture.md` section 7 (paragraph "Billing webhook") and 4.2 (row `SubscriptionReconciliationJob`); `docs/07-data-model.md` section 2.6 (`subscriptions`)

**Goal.** One method writes the provider's current state of a subscription and the matching entitlement in one transaction. The webhook and the reconciliation job both call it, so out-of-order delivery is harmless.

**Steps.**
1. `ISubscriptionSynchroniser.cs`: `Task<SubscriptionSynchronisationResult> SynchroniseAsync(string providerSubscriptionIdentifier, BillingEventType? trigger, …)`; result `(bool Changed, SubscriptionStatus? Previous, SubscriptionStatus? Current, long? UserIdentifier, string? Difference)`.
2. Implementation: fetch the snapshot with `IBillingProvider.GetSubscriptionAsync` (not found: result unchanged with a difference text); open a transaction; lock the `subscriptions` row by `(provider_name, provider_subscription_identifier)` with `FOR UPDATE`, or prepare a new row; ignore a snapshot whose `UpdatedAtUtc` is not newer than `updated_at_utc`, unless the trigger is `OrderRefunded` or `DisputeOpened`; map the price identifier to a plan through `IPlanCatalogue` (unknown: throw, so the caller answers 500); evaluate the state machine (a disallowed transition is logged as a warning and not written); write the row; grant or revoke through `EntitlementGrantWriter` with `GetEntitlementEnd`; call every registered `ISubscriptionChangeHandler` inside the transaction; commit; evict the cache.
3. `ISubscriptionChangeHandler.cs`: `Task HandleAsync(SubscriptionChange change, …)` with `SubscriptionChange(long SubscriptionIdentifier, long? UserIdentifier, SubscriptionStatus? Previous, SubscriptionStatus Current, string? PreviousPlanName, string PlanName, BillingPeriod Period, BillingEventType? Trigger, DateTime? CurrentPeriodEndsAtUtc)`. Later tasks add handlers without editing this folder.
4. A snapshot without a user identifier (account deleted) writes the subscription row with a null user and no entitlement.
5. Integration tests with the fake provider: first purchase, stale snapshot ignored, duplicate call is a no-operation, every transition of the table, handler exception rolls everything back, unknown price identifier.

**Acceptance.**
- [ ] Subscription row, entitlement row and handler writes commit or roll back together.
- [ ] Calling the method twice with the same provider state changes nothing the second time.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Signature checks and event storage (`MON-028`). Emails, limits and disputes (handlers of `MON-029`, `MON-035`, `MON-032`).

### MON-027 Polar provider with sandbox fixtures

- Phase: 3
- Size: L
- Model: senior
- Provides: feature:billing-provider-polar
- Depends on: MON-023, owner:payment-provider-account
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Providers/Polar/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.BillingPolar.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Providers/Polar/`
- Read first: `docs/05-monetisation-plan.md` sections 7.1 (table, every Verify row) and 7.2; decision MON-3; `docs/tasks/OWN-owner-actions.md` task OWN-022 and its recorded answers under decision MON-3

**Goal.** The provider of decision MON-3 behind `IBillingProvider`, proven against payloads recorded from its sandbox.

**Steps.**
1. Verify in Polar's current documentation and record: the interface base addresses for sandbox and production, how a checkout session is created for a price, the field that carries our user identifier as external reference, the customer portal session call, the webhook signature scheme and header names, the event names, the subscription status names, and whether one product can carry a euro and a dollar price with tax-inclusive display. If two currencies are not supported, stop and report: decision MON-3 then switches to `MON-043`.
2. `PolarBillingProvider.cs` (`Name` `Polar`) on a named `HttpClient` with `Microsoft.Extensions.Http.Resilience` and no provider package. Options `Billing:Polar`: `SandboxBaseAddress`, `ProductionBaseAddress` (fragment), `AccessToken` (secret). The base address follows `Billing:Environment`.
3. `PolarWebhookVerifier.cs`: signature against `Billing:WebhookSecret`, constant-time comparison, timestamp within `Billing:WebhookToleranceSeconds`.
4. `PolarEventMap.cs` and `PolarStatusMap.cs`: provider names to `BillingEventType` and `SubscriptionStatus`, each a table with one test row per entry; unknown names map to `Ignored` and are logged once.
5. `PolarInvoiceProvider.cs` (`IBillingInvoiceProvider`) when the interface offers invoice links.
6. Fixtures in the test folder `Fixtures/`: one recorded sandbox request and response per call and one webhook payload per event of plan section 7.2, with tokens, emails and names replaced. Record them with a sandbox token from the environment; never commit a token.
7. Tests against the fixtures through a recorded-response handler: each call, each event, invalid signature, stale timestamp, HTTP 429 and 500 retries.

**Acceptance.**
- [ ] Every event of plan section 7.2 has a fixture and a mapping test, or the completion note states that the provider has no such event.
- [ ] No test opens a network connection; the access token and webhook secret appear in no file.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Creating products and prices in the provider dashboard (owner, with the tested prices). Pause calls (`MON-038`).

### MON-028 Billing webhook receiver

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:billing-webhook
- Depends on: MON-026
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Webhook/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Webhook/`
- Read first: `docs/05-monetisation-plan.md` section 7.2 ("Webhook endpoint", "Idempotency and ordering", "Testing"); `docs/06-architecture.md` section 7 (paragraph "Billing webhook"); `docs/07-data-model.md` section 2.6 (`billing_webhook_events`)

**Goal.** Provider events reach the site exactly once in effect: verified, stored, applied through the synchroniser, and safe under duplicate and out-of-order delivery.

**Steps.**
1. `BillingWebhookEndpointModule.cs` maps `POST /webhooks/billing/{providerName}`: no anti-forgery, no session, `Cache-Control: no-store`, body limit 256 KB. 404 when `Features:Billing` is false or the name is not the selected provider.
2. Read the raw body; `ParseWebhookAsync`; `null` answers 401 and stores nothing.
3. Insert the `billing_webhook_events` row (provider name, event identifier, provider event type name, payload). On a duplicate key: if the stored row has `processed_at_utc`, answer 200 and stop; if not (an earlier attempt failed), continue with that row.
4. `Ignored` events and events without a subscription identifier: set `processed_at_utc`, answer 200.
5. Otherwise call `SynchroniseAsync(subscriptionIdentifier, eventType)`. Success: set `processed_at_utc`, clear `processing_error`, answer 200. Exception: store the first 500 characters in `processing_error`, log, answer 500 so the provider retries.
6. Log event identifier, type and result; never log the payload or the signature.
7. Integration tests with the fake provider, replaying payloads: valid event, duplicate delivery, retry after a failed attempt, two events delivered in reverse order, invalid signature, stale timestamp, wrong provider name, flag off, oversized body.

**Acceptance.**
- [ ] The return URL of the checkout grants nothing; only this endpoint (and the reconciliation job) changes `subscriptions` and `entitlements`.
- [ ] Replaying the whole fixture set twice leaves the same rows as once.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Provider-specific parsing (`MON-027`). Pruning old events (`job:DataRetentionJob`, `Retention:WebhookEventDays`).

### MON-029 Downgrade limit enforcement

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:downgrade-limit-enforcement
- Depends on: MON-026, milestone:accounts, table:accounts-and-retention-features
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/DowngradeLimits/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/DowngradeLimits/`
- Read first: `docs/05-monetisation-plan.md` section 6.2 (rule "On downgrade nothing is deleted"); `docs/07-data-model.md` section 2.5 (`alerts`: `state`, `pause_reason`); decisions MON-1, MON-2

**Goal.** When a plan change lowers a user's limits, nothing is deleted: alerts above the new limit are paused, newest first, and come back when the limit rises again.

**Steps.**
1. `AlertLimitChangeHandler.cs` implements `ISubscriptionChangeHandler`. After the entitlement write, read `MaximumAlerts` for the user's new plan from `Plans:<PlanName>` (inside the transaction, not from the cache).
2. Lower limit: alerts in `Active` or `CoolingDown` are counted; those beyond the limit, highest identifier first, get `state` `Paused` and `pause_reason` `PlanLimit`.
3. Higher limit: alerts with `pause_reason` `PlanLimit`, lowest identifier first, return to `Active` with `pause_reason` null until the limit is reached. Alerts paused by the user are never touched.
4. Portfolios and watchlists are not written (no pause column; see "Choices").
5. Integration tests with invented limits (C8): downgrade, upgrade, mixed user and plan pauses, no change when under the limit.

**Acceptance.**
- [ ] No alert row is deleted by any path of this task.
- [ ] The handler runs in the synchroniser's transaction and a failure rolls the plan change back.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The "Paused - upgrade or remove others to resume" text on account pages (workstream ACC). Limits at alert creation (workstream ACC).

### MON-030 Checkout flow

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:billing-checkout
- Depends on: MON-028, milestone:accounts, contract:RateLimitingPolicyNames
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Checkout/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Thanks.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Thanks.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/Checkout/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/billing-thanks.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Checkout/`
- Read first: `docs/05-monetisation-plan.md` sections 7.2 ("Checkout flow") and 9 (rows "Minors", "Right of withdrawal"); `docs/06-architecture.md` sections 3.6 and 3.8; decisions MON-2, MON-3

**Goal.** A signed-in user goes from a plan button to the provider's hosted checkout and back, and no card data touches the site.

**Steps.**
1. `CheckoutEndpointModule.cs` maps `POST /account/billing/checkout` (authorised, anti-forgery validated, rate limiting policy `AccountWrite`) with form fields `plan`, `interval` and `ageStatement`. 404 when `Features:Billing` is false.
2. Rules, in order: `ageStatement` not ticked returns to `/account/billing/` with a validation message (the statement text of plan section 9); a user with the claim `billing-checkout-blocked` gets status 403 with a contact message; a user with a subscription that is not `Expired` is redirected to the customer portal, never to a second checkout; the currency is `IPlanCatalogue.GetCurrencyCode` of the `CF-IPCountry` header and is never taken from the form; an offer that does not exist returns 400.
3. Create the session with `CreateCheckoutUrlAsync` (user identifier as external reference, email if known, success URL `/account/billing/thanks/`, cancel URL `/pricing/`) and redirect with status 303.
4. `Thanks` page: "Payment received - your plan activates within a minute"; `noindex`; no advertising. It reads nothing from the query string and grants nothing.
5. `GET /account/billing/state.json` (`private, no-store`): `{ planName, status }`. `billing-thanks.js` (budget 1024 bytes) polls it every 3 seconds for at most 60 seconds, then shows "active" or the fallback text with a link to `/account/billing/`. Without JavaScript the page shows that link at once.
6. Tests with the fake provider: each rule of step 2, the redirect, anonymous request redirected to sign-in with a return path, the state endpoint.

**Acceptance.**
- [ ] Visiting `/account/billing/thanks/` directly changes no row.
- [ ] No request field can select a price identifier or a currency directly.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The plan buttons and the form (`MON-033`). Sign-in and return handling (workstream ACC).

### MON-031 Pricing page wiring

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:pricing-plans
- Depends on: MON-022, component:PricingTable
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Pricing/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/Pricing/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Pricing/`
- Read first: `docs/05-monetisation-plan.md` sections 6.1, 6.3 and 8 (plan table); task `DES-064` in `docs/tasks/DES-design-system.md`; decisions MON-1, MON-2, PROD-6, SEO-4, HOST-2

**Goal.** The pricing page gets its plan cards, comparison rows and questions from one provider that reads configuration, so the page shows exactly what checkout sells.

**Steps.**
1. `IPricingPageModelProvider.cs`: `PricingPageModel Get(BillingPeriod period, string currencyCode)` returning the `PricingPlan`, `PricingFeatureRow` and `PricingQuestion` lists that the `PricingTable` component takes, the metered plans for the section "For developers and businesses", and `IsCheckoutEnabled`.
2. Plan cards: one per plan of `Billing:PlanOrder` up to `Pro`; price from `IPlanCatalogue`; the action links to `/account/billing/?plan={name}&interval={interval}` (a link, because the cached public page cannot carry an anti-forgery token), or to `/account/sign-in/` for Free. While `Features:Billing` is false the paid actions are omitted.
3. Comparison rows are generated from `Plans:<PlanName>` values (alerts, watchlists, portfolios, history days, export counts, API tier, webhooks, advertising), with number formatting from resources; row labels are resources, values never are.
4. The "Most popular" mark, the five bullet points per plan and the yearly saving text come from `Billing:PricingPage:*` keys in configuration (set with the experiment result), with the yearly saving computed from the two prices.
5. Questions: the eleven topics of plan section 6.3 item 7 as resource keys; answers that state a number take it from configuration.
6. Tests with an invented plan and prices (C8): model content for both periods and currencies, flag off, computed saving.

**Acceptance.**
- [ ] Changing a display price or a limit in configuration changes the model without a code or resource change.
- [ ] The model contains no `FAQPage` data and no advertising.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Razor page `/pricing/`, its currency and period links and its metadata (workstream WEB). The component (`DES-064`).

### MON-032 Refund and dispute handling

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:billing-refunds
- Depends on: MON-030, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Refunds/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/Refunds/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Refunds/`
- Read first: `docs/05-monetisation-plan.md` sections 6.1 ("Refund"), 7.1 ("Dispute prevention"), 7.2 (events `OrderRefunded`, `DisputeOpened`) and 9 (row "Right of withdrawal"); decision MON-2 (14-day refund)

**Goal.** A refund ends access at once, a dispute also blocks a new checkout until the owner clears it, and a subscriber can see how to ask for a refund. Refunds themselves are issued by the owner in the provider's dashboard.

**Steps.**
1. `RefundAndDisputeChangeHandler.cs` (`ISubscriptionChangeHandler`): on trigger `DisputeOpened` add the Identity user claim `billing-checkout-blocked` with value `Dispute` through `UserManager`, and log at `Warning` with the subscription identifier. On `OrderRefunded` only log at `Information`; the state machine already forces `Expired` and the entitlement is revoked.
2. `ClearCheckoutBlockCommand.cs` (`IHostCommand` named `clear-billing-checkout-block`, argument `--user <identifier>`): removes the claim and logs who was cleared.
3. `RefundEligibility.cs`: `bool CanRequest(Subscription subscription, DateTime nowUtc)`: true while the current paid period started at most `Billing:RefundWindowDays` ago (the period start is `current_period_ends_at_utc` minus one month or one year, because `subscriptions` has no creation column) and the status is `Active` or `Cancelled`. Whether it is the customer's first refund is the owner's decision in the provider dashboard. Used by `MON-033`.
4. `RefundRequestTagHelper.cs` (`<refund-request />`): when eligible, the sentence of plan section 6.1 and a `mailto:` link to the support address of `Email:ReplyToAddress` with the subscription identifier in the subject.
5. Integration tests with the fake provider: refund, dispute, blocked checkout (through the rule of `MON-030`), clearing, eligibility boundaries.

**Acceptance.**
- [ ] After `OrderRefunded` or `DisputeOpened` the user's entitlements are `Free` within the same transaction.
- [ ] The site never calls a provider refund interface.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Refund decisions and renewals refunded "if unused" (owner). An owner page for the flag (workstream ACC may call the command's service).

### MON-033 Account billing page and customer portal link

- Phase: 3
- Size: M
- Model: standard
- Provides: page:account-billing, feature:billing-portal
- Depends on: MON-030, MON-031, MON-032, component:Button, component:Notice
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Portal/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Index.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Index.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/Portal/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Portal/`
- Read first: `docs/05-monetisation-plan.md` sections 7.2 ("Customer portal", "Receipts") and 6.4 (row "Account page"); `docs/02-product-specification.md` section 3 (row `/account/billing/`); `docs/06-architecture.md` section 7

**Goal.** `/account/billing/` shows what the user pays for and hands every change (card, invoices, plan, cancellation) to the provider's portal.

**Steps.**
1. `BillingSummaryProvider.cs`: from the local `subscriptions` and `entitlements` rows only: plan, status, interval, next payment date, amount from `IPlanCatalogue`, cancel-at-period-end, and grace or pause notices.
2. `PortalEndpointModule.cs`: `POST /account/billing/portal` (authorised, anti-forgery, `AccountWrite`) creates a portal session with `CreateCustomerPortalUrlAsync` (return URL `/account/billing/`) and redirects with 303; 404 for a user without a provider customer identifier.
3. `Index` page (`noindex`, no advertising, 404 while `Features:Billing` is false):
   - Subscriber: the summary, a "Manage subscription" button (the portal form), a "Cancel subscription" link to `/account/billing/cancel/`, the `<refund-request />` helper of `MON-032`, and invoice links when the provider implements `IBillingInvoiceProvider`.
   - Free user: one plan card per paid offer from `IPricingPageModelProvider` (this is the "Account page" placement of plan section 6.4) with a form posting `plan`, `interval` and the age statement checkbox to the checkout endpoint. `?plan=` and `?interval=` preselect an offer, so links from `/pricing/` land on the right form.
   - Seller-of-record sentence and the 14-day refund sentence of plan section 6.3 (trust row).
4. Tests: summary for each subscription status, portal redirect, page for subscriber and free user, preselection.

**Acceptance.**
- [ ] The page never calls the provider when it renders, except for invoice links, which fail soft (the page still renders).
- [ ] No price or plan feature is written in the view or resources.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The cancel page (`MON-038`). Account navigation entry styling (workstream ACC; this task registers one `INavigationEntryProvider` entry in `AccountMenu`).

### MON-034 Upgrade prompt service

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:upgrade-prompts
- Depends on: MON-025, component:UpgradePrompt
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/UpgradePrompts/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/UpgradePrompts/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/UpgradePrompts/`
- Read first: `docs/05-monetisation-plan.md` section 6.4 (the table and the "Never" sentence); decisions PROD-10, MON-1, MON-2, HOST-2; task `DES-063`; `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent" (first row of "Choices")

**Goal.** Upgrade prompts appear only at the eight placements of plan section 6.4 (decision PROD-10), with sentences and thresholds taken from configuration, and never before billing is on.

**Steps.**
1. `UpgradePromptPlacement.cs`: exactly `ChartRangeSelector`, `AlertCreation`, `PortfolioCreation`, `ExportButton`, `AdvertisingSlotNotice`, `AccountPage`, `ApiDocumentation`, `AlertEmail`.
2. `IUpgradePromptService.cs`: `Task<UpgradePromptModel?> GetAsync(UpgradePromptPlacement placement, long? userIdentifier, …)` returning `(string FeatureSentence, UpgradePromptVariant Variant)` for the `UpgradePrompt` component, or `null`.
3. Rules: `null` while `Features:Billing` is false; `null` when the user's entitlements already include the feature; on public pages `userIdentifier` is null and the result is the same for every visitor (C6); `AlertCreation` and `PortfolioCreation` return a prompt only when the user's count has reached `MaximumAlerts` or `MaximumPortfolios`; a scoped counter returns `null` for a second prompt in the same request ("never more than one prompt in view").
4. `bool ShouldAppendToAlertEmail(long sentAlertEmailCount)`: true for every fifth email of a Free user.
5. Sentences are resources with placeholders filled from the cheapest plan that unlocks the feature (`IPlanCatalogue` order and `Plans:*`); no number is typed into a resource.
6. Tests: each placement for a Free and an entitled user, flag off, the single-prompt counter, the email cadence, and a reflection test that the enumeration has exactly eight values.

**Acceptance.**
- [ ] No prompt is a modal, hides free content, or uses a countdown or scarcity wording (resource review in the test: forbidden words list).
- [ ] With default configuration the service always returns `null`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calling the service from pages, emails and the API documentation (the owning workstreams). Any placement outside section 6.4 of the monetisation plan (PROD-10; product specification section 8.2 defers to it).

### MON-035 Receipts and billing emails

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:billing-emails
- Depends on: MON-026, job:NotificationDispatchJob, milestone:accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Emails/`, `site/src/VirtualEconomyIndex.Notifications/Templates/BillingWelcome/`, `site/src/VirtualEconomyIndex.Notifications/Templates/BillingPaymentFailed/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Emails/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/BillingWelcome/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/BillingPaymentFailed/`
- Read first: `docs/05-monetisation-plan.md` sections 7.2 ("Receipts"; event `PaymentFailed`) and 6.6 ("Failed payments"); `docs/06-architecture.md` section 7 (paragraphs "Notification outbox" and "Email"); `docs/07-data-model.md` section 2.5 (`notification_outbox`); decision PROD-9

**Goal.** The site sends the two transactional billing emails; the tax receipt itself comes from the provider as seller of record.

**Steps.**
1. `BillingEmailChangeHandler.cs` implements `ISubscriptionChangeHandler` and inserts `notification_outbox` rows (channel `Email`, the user's email address; skip when the user has none) in the synchroniser's transaction:
   - First entry into `Active` for a subscription: template `BillingWelcome`, deduplication key `billing-welcome:{subscriptionIdentifier}`.
   - Entry into `PastDue`: template `BillingPaymentFailed`, key `billing-payment-failed:{subscriptionIdentifier}:{periodEndDate}`, so it is sent once per failed renewal.
2. Templates, following the convention of the existing folders in `Notifications/Templates/`: `BillingWelcome` (plan name, what is unlocked, link to `/account/billing/`, the sentence that the provider sends the receipt and is the seller, the 14-day refund sentence); `BillingPaymentFailed` (link to `/account/billing/` to update the card, the date access ends, from `GetEntitlementEnd`). Plain text and HTML parts; all values from the payload.
3. Both are transactional and use `Email:FromAddress`; neither contains marketing content or an upgrade prompt.
4. Tests: handler rows and keys for each transition, no duplicate on a repeated synchronisation, template rendering with an invented plan (C8).

**Acceptance.**
- [ ] A repeated webhook produces no second email (unique deduplication key).
- [ ] No template contains a price, a limit or a plan feature as literal text.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Renewal reminders and win-back (`MON-037`). The email transport and dispatch (workstream ACC).

### MON-036 Subscription reconciliation job

- Phase: 3
- Size: M
- Model: senior
- Provides: job:SubscriptionReconciliationJob
- Depends on: MON-028, contract:IBackgroundJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Reconciliation/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SubscriptionReconciliation.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Reconciliation/`
- Read first: `docs/06-architecture.md` sections 2.1, 4.1 and 4.2 (row `SubscriptionReconciliationJob`); `docs/05-monetisation-plan.md` section 7.2 ("Idempotency and ordering", last point); `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent" (row "Reconciliation and email jobs")

**Goal.** Every night each live subscription is compared with the provider and corrected through the synchroniser, so a lost webhook cannot leave a wrong entitlement for more than a day.

**Steps.**
1. `SubscriptionReconciliationJob.cs` (`IBackgroundJob`, name `SubscriptionReconciliationJob`, registered with `AddBackgroundJob` by the folder's module): pages through `subscriptions` rows not `Expired` in identifier order, `Billing:Reconciliation:PageSize` (100) at a time, and calls `SynchroniseAsync(identifier, null)` for each; a row whose fetch fails is left untouched and counted as failed. Each difference is logged at `Warning`. Returns `JobStepResult.Completed(checked, failed, "corrected n")` when the last page is done. Skipped with a summary while `Features:Billing` is false.
2. Fragment `Web.SubscriptionReconciliation.json`: `Jobs:SubscriptionReconciliationJob:DailyAtUtc` `01:45` and `Billing:Reconciliation:PageSize`. The job runs in steps: it checks `context.DeadlineUtc` between pages, returns `JobStepResult.Continue(...)` with the last checked identifier in `SavedState`, and resumes from that saved state at the next `/jobs/run` call.
3. Tests with the fake provider: drift corrected, fetch failure, paging, skip while switched off.

**Acceptance.**
- [ ] A subscription changed at the provider without a webhook is corrected by one run, and a second run corrects nothing.
- [ ] The worker project gains no reference to the Web project.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Webhook replay.

### MON-037 Renewal reminder and win-back emails

- Phase: 3
- Size: M
- Model: standard
- Provides: job:BillingEmailJob
- Depends on: MON-035, MON-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/LifecycleEmails/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.BillingLifecycleEmails.json`, `site/src/VirtualEconomyIndex.Notifications/Templates/BillingRenewalReminder/`, `site/src/VirtualEconomyIndex.Notifications/Templates/BillingWinBack/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/LifecycleEmails/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/BillingRenewalReminder/`, `site/tests/VirtualEconomyIndex.Notifications.Tests/Templates/BillingWinBack/`
- Read first: `docs/05-monetisation-plan.md` section 6.6 ("Renewal reminder", "Win-back"); `docs/07-data-model.md` section 2.5 (`users.marketing_consent_at_utc`, `notification_outbox`); `docs/06-architecture.md` section 7 (paragraph "Email")

**Goal.** Yearly subscribers are told seven days before they are charged, and former subscribers who accepted marketing email get at most two win-back emails.

**Steps.**
1. `LifecycleEmailPlanner.cs`: inserts outbox rows and returns counts.
2. Renewal reminder: subscriptions in `Active`, yearly, not cancelling, whose period ends in `Billing:LifecycleEmails:RenewalReminderDays` (7) days: template `BillingRenewalReminder` with the amount (`IPlanCatalogue`), the renewal date and a link to `/account/billing/cancel/`; transactional sender; key `billing-renewal-reminder:{subscriptionIdentifier}:{periodEndDate}`.
3. Win-back: subscriptions in `Expired` whose period ended `FirstWinBackDays` (30) or `SecondWinBackDays` (90) days ago, whose user has `marketing_consent_at_utc` set, has no newer subscription, and was not ended by refund or dispute: template `BillingWinBack` with variant `First` (what was added since, from `Billing:LifecycleEmails:WhatIsNewResourceKeys`) or `Second` (the coupon code `Billing:LifecycleEmails:WinBackCouponCode`; skipped while that is empty); marketing sender `Email:MarketingFromAddress` with the `List-Unsubscribe` headers; keys `billing-win-back:{subscriptionIdentifier}:first` and `:second`. Nothing after the second.
4. `BillingEmailJob.cs` in the same folder (`IBackgroundJob`, registered with `AddBackgroundJob`): calls the planner once a day (`Jobs:BillingEmailJob:DailyAtUtc` `08:00` in `Web.BillingLifecycleEmails.json`); skipped while `Features:Billing` is false.
5. Tests with a fake clock: each window boundary, consent missing, refund exclusion, duplicate run inserts nothing, empty coupon; template rendering.

**Acceptance.**
- [ ] A user without marketing consent never receives a win-back email; every subscriber on a yearly plan receives the reminder.
- [ ] Running the job twice on one day creates no second row.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Creating the coupon at the provider (owner). The existing-customer marketing exception (owner's lawyer, plan section 6.6): until verified, consent is required.

### MON-038 Cancel flow and pause

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:billing-cancel-flow
- Depends on: MON-033, MON-027
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/CancelFlow/`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Cancel.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Account/Billing/Cancel.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Billing/CancelFlow/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.BillingCancelFlow.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/CancelFlow/`
- Read first: `docs/05-monetisation-plan.md` sections 6.6 ("Cancel flow") and 7.1 (row "Pause, customer portal, sandbox"); `docs/tasks/MON-monetisation.md` sections "Conventions" and "Choices where documents disagree or are silent" (row "Dispute flag, pause end date")

**Goal.** "Cancel in two clicks" from `/account/billing/`, with an honest offer to pause or switch to yearly first, and no obstacle.

**Steps.**
1. `Cancel` page (`noindex`, no advertising), reached by the first click. It shows: the date access ends; for monthly subscribers a link to the portal to switch to yearly; when `Billing:CancelFlow:PauseOfferEnabled` is true and the provider implements `ISubscriptionPauseProvider`, three buttons to pause for one, two or three months; one optional question "Why are you leaving?" (a select with the options of `Billing:CancelFlow:ReasonKeys` and no free text); and the button "Continue to cancel".
2. Second click: `POST /account/billing/cancel` records the reason as one structured log event and the metric `billing.cancellation.reason` (tag: reason key; no user identifier), then redirects to a portal session where the provider cancels at the end of the paid period. The webhook then moves the state to `Cancelled`.
3. Pause: Verify whether Polar supports pausing with a resume date. If yes, add `PolarSubscriptionPauseProvider.cs` in this folder (named `HttpClient` of `MON-027`) and `POST /account/billing/pause` with `months` 1 to 3; the resulting state arrives by webhook. If no, leave `PauseOfferEnabled` false in the fragment, write the finding in the completion note and build nothing else for pause.
4. A user without a live subscription is redirected to `/account/billing/`.
5. Tests with the fake provider: page variants (monthly, yearly, pause on and off), reason logging, redirect, pause calls.

**Acceptance.**
- [ ] From `/account/billing/` the provider's cancellation is reached in two clicks, and no step requires an answer.
- [ ] No dark pattern: the cancel button is at least as prominent as the pause offer (Secondary or Primary, never Tertiary).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Storing a pause end date (the provider holds it). Plan changes (portal).

### MON-039 Revenue reporting

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:revenue-report
- Depends on: MON-009, MON-028, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/RevenueReport/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/RevenueReport/`
- Read first: `docs/05-monetisation-plan.md` sections 2.1, 2.2, 3.6 and 6.5; `docs/07-data-model.md` section 2.6 (`subscriptions`, `affiliate_clicks`)

**Goal.** One monthly report puts the four revenue lines of plan section 1.1 beside the model of section 2, so the owner can apply the switch rules with measured figures.

**Steps.**
1. `RevenueReportQuery.cs` for a month: subscriptions by plan, interval, currency and status at month end; new, cancelled, expired and refunded in the month; estimated gross monthly recurring revenue from `IPlanCatalogue` display prices (yearly divided by 12), stated as an estimate before provider fees and tax; share on yearly plans; outbound clicks and clicks on affiliate links from `AffiliateClickSummary`.
2. `RevenueReportCommand.cs` (`IHostCommand` named `report-revenue`): arguments `--month yyyy-MM` and the hand-entered figures the site cannot know: `--sessions`, `--unique-visitors`, `--advertising-revenue`, `--affiliate-revenue`, `--featured-revenue`, `--provider-payout`. Output: CSV with one section per revenue line plus derived figures: revenue per thousand sessions in total and per line, paying share of unique visitors, share of sessions with an outbound click.
3. A last section compares each derived figure with the low, base and high values of plan section 2.1, which are read from the options class `RevenueModelOptions` (fragment not needed: defaults in the class, overridable).
4. Integration tests with seeded subscriptions and clicks across a month boundary; an output snapshot test.

**Acceptance.**
- [ ] The report runs without the hand-entered arguments and marks the dependent figures "not supplied".
- [ ] No row identifies a user.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Pulling figures from network, provider or analytics interfaces. Viewability and Core Web Vitals (owner routine, plan section 3.6).

### MON-040 Billing end-to-end verification

- Phase: 3
- Size: M
- Model: senior
- Provides: milestone:billing
- Depends on: MON-027, MON-029, MON-031, MON-032, MON-033, MON-034, MON-035, MON-036, MON-037, MON-038, milestone:production-live, contract:SiteFixture, owner:payment-provider-account, owner:business-registration, owner:legal-review
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Billing/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/EndToEnd/`
- Read first: `docs/05-monetisation-plan.md` section 7.2 ("Testing") and 10.1 (row "3 Money and reach"); `docs/tasks/README.md` (milestone table); decisions MON-2, MON-3, EVD-3

**Goal.** Proof that a visitor can subscribe and that entitlements are enforced, which is `milestone:billing`. The flag `Features:Billing` stays false in every committed file; switching it on in production is the owner's step.

**Steps.**
1. `SubscriptionLifecycleTests.cs` (integration, fake provider, invented plan and limits): sign in; post the checkout form; deliver the webhook; `IEntitlementService` returns the paid limits and `ShowAdvertising` false; create alerts up to the paid limit; payment fails and the grace period passes; entitlements are `Free` and the newest alerts are paused; a new checkout restores them.
2. `TestingMatrixTests.cs`: one named test per item of plan section 7.2 "Testing" (duplicate delivery, out-of-order delivery, invalid signature, every state transition, refund, dispute, downgrade pausing of alerts), each delegating to the scenario helpers; the class fails to compile the list if an item is missing (a theory over an enumeration of the items).
3. `SandboxCheckoutTests.cs` (Playwright, `EndToEnd`, runs only when the environment variable `BILLING_SANDBOX_END_TO_END` is `1`): against a local run of the site configured with the provider's sandbox keys (there is no staging, MIN-3), sign in with a test account, choose a plan on `/account/billing/`, complete the provider's sandbox checkout with its test card, and wait on the thanks page until the plan is active; then open the portal.
4. Run step 3 once and record the run in the completion note, together with every "Verify" answer of plan section 7.1 that earlier tasks recorded, and the configured (tested) prices.
5. Confirm by a test that with default configuration `/account/billing/`, the checkout endpoint and the webhook answer 404.

**Acceptance.**
- [ ] The sandbox checkout ended with an active plan granted by the webhook, not by the return URL.
- [ ] All items of the plan's testing list have a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Production products, live keys and switching the flag (owner). The pricing page (workstream WEB). Metered API plans (workstream API with a later MON task).

### MON-041 NitroPay adapter

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:advertising-nitropay
- Depends on: MON-019, MON-021
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/Networks/NitroPay/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingNitroPay.json`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-network-nitropay.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Networks/NitroPay/`, `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/Networks/NitroPay/`
- Read first: `docs/05-monetisation-plan.md` sections 3.1 (step 2), 3.2, 3.4 (ads.txt `Redirect` mode), 3.5 (last sentence) and 4.1 (network-provided consent); decision MON-4

**Goal.** Step 2 of the network ladder, started in the first month with 100,000 page views and after the owner has NitroPay's approval and revenue share in writing (plan section 10.2 step 11). This task is coarse: split it when NitroPay's integration documents are in hand.

**Steps.**
1. Verify in NitroPay's publisher documentation: the script, how fixed-size placements are declared, the refresh declaration, whether it bundles a consent platform, the ads.txt redirect address, and the Acceptable Ads recovery terms.
2. `NitroPayNetwork.cs` and the adapter script, mapping the five slots to fixed-size placements at the reserved sizes, with refresh only for `Rail` and `Anchor` within the limits of `MON-016`.
3. Fragment: identifiers empty; content security policy hosts at indexes 40 to 59; AdSense settings stay in place for rollback.
4. If a consent platform is bundled, document the `Consent:Provider` `NetworkProvided` switch (`MON-015`).
5. `FloatingVideo` and Acceptable Ads recovery stay off; each needs its own task after a 30-day measurement.
6. Tests as in `MON-019`; re-run the suite of `MON-021` with this network selected.

**Acceptance.**
- [ ] Switching between `AdSense` and `NitroPay` is a configuration change only.
- [ ] The compliance tests of `MON-021` pass with `Advertising:Network` `NitroPay`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The application and contract (owner). The split test (`MON-042`).

### MON-042 Network split test: Playwire and Venatus

- Phase: 5
- Size: L
- Model: senior
- Provides: feature:advertising-split-test
- Depends on: MON-041
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Advertising/SplitTest/`, `site/src/VirtualEconomyIndex.Web/Features/Advertising/Networks/Playwire/`, `site/src/VirtualEconomyIndex.Web/Features/Advertising/Networks/Venatus/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.AdvertisingSplitTest.json`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-split-test.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-network-playwire.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/advertising-network-venatus.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/SplitTest/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Networks/Playwire/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Advertising/Networks/Venatus/`, `site/tests/VirtualEconomyIndex.EndToEnd/Advertising/SplitTest/`
- Read first: `docs/05-monetisation-plan.md` sections 3.1 (steps 3 and 4), 3.4 (`Advertising:SplitTest:*`) and 3.6; decisions MON-4, HOST-2

**Goal.** Step 3 of the ladder: a challenger network serves a configured share of sessions for 30 days so the owner keeps the one with the higher revenue per thousand sessions. Coarse by intent (phase 5): split into one task per network and one for assignment when the first challenger's terms are signed (Playwire at 500,000 monthly page views, Venatus at 1,500,000).

**Steps.**
1. Assignment on the client, because public HTML is identical (C6): `advertising-split-test.js` picks the challenger for `ChallengerSharePercent` of sessions with a value kept in `sessionStorage` (no cookie, nothing that outlives the session), and tells the loader which adapter to import. The loader partial of `MON-016` already carries both networks' settings when a challenger is configured; extend it through `IAdvertisingNetwork` only.
2. One adapter per challenger, as `MON-041`, after verifying each network's documentation and consent requirements; content security policy hosts at indexes 60 to 99.
3. The slot event beacon of `MON-017` gains the network name, so fill can be compared.
4. Tests: share distribution over 10,000 simulated sessions within 2 percentage points; a share above 50 is rejected; the compliance suite of `MON-021` passes for each challenger.

**Acceptance.**
- [ ] With `ChallengerNetwork` `None` or a share of 0 no split-test script is requested.
- [ ] Assignment sets no cookie and survives no longer than the browser session.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing the winner (owner, with `MON-039` and the Core Web Vitals rule of plan section 3.1). Direct sponsorship line items (step 4).

### MON-043 Paddle fallback provider

- Phase: 4
- Size: L
- Model: senior
- Provides: feature:billing-provider-paddle
- Depends on: MON-023, owner:payment-provider-account
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Billing/Providers/Paddle/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.BillingPaddle.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Billing/Providers/Paddle/`
- Read first: `docs/05-monetisation-plan.md` sections 7.1 (column "Paddle (fallback)"; the switch rule under the table) and 7.2; decision MON-3

**Goal.** The fallback of decision MON-3, built only if Polar rejects the business, cannot price in both currencies or cannot pay out to the owner's business. It is listed in phase 4 as a coarse task; if the switch is needed during phase 3 it replaces `MON-027` in the dependencies of `MON-038` and `MON-040`.

**Steps.**
1. Verify in Paddle's documentation the same points as `MON-027` step 1, and record them.
2. `PaddleBillingProvider.cs` (`Name` `Paddle`), verifier, event map, status map, invoice provider and pause provider, mirroring the structure of `Providers/Polar/` file for file.
3. Recorded sandbox fixtures for every call and event, with secrets and personal data removed.
4. The same test list as `MON-027` step 7, plus one run of `MON-040` step 3 with `Billing:Provider` `Paddle` against the sandbox.
5. Migration note in the completion note: existing Polar subscribers stay on Polar until their period ends; `subscriptions.provider_name` already separates the two, but only one provider can be selected for new checkouts, so the note states how long both webhook secrets must stay configured. If two selected providers are needed at once, stop and report: `BillingProviderSelector` then needs a follow-up task.

**Acceptance.**
- [ ] Setting `Billing:Provider` to `Paddle` requires no change outside this task's folders.
- [ ] Every event of plan section 7.2 has a fixture and a mapping test, or a recorded reason.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Moving to Stripe as a direct seller (plan section 7.3; a new task when its three conditions hold). Migrating active subscribers between providers.

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### MON-044 Google Analytics after a cookie choice, first version

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:google-analytics-first-version
- Depends on: component:Badge, feature:page-view-counter
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Consent/GoogleAnalytics/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/google-analytics.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Consent/ConsentMarkupTests.cs`, `site/tests/VirtualEconomyIndex.EndToEnd/Consent/ConsentBehaviourTests.cs`
- Read first: `docs/01-decisions.md` HOST-7 and MON-6

**Goal.** Added 2026-12-22 (project manager), after it was built. The owner sees visits in Google Analytics, and only of visitors who agreed.

**Steps.**
1. An own cookie choice with an equal yes and no, and a button to change it later.
2. The Google tag loads only after a yes.

**Acceptance.**
- [ ] Before a choice and after a no, no request goes to Google and no cookie of it exists.
- [ ] Without a measurement identifier nothing of this appears.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Consent Mode version 2 and a certified consent platform (MON-013, MON-020).
