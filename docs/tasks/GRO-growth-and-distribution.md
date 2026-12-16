# GRO: Growth and distribution

## Purpose

This workstream builds every automated part of `docs/04-traffic-growth-and-retention-playbook.md` (called "the playbook" below) that is not organic search, accounts or the public API: the post generator for X, Bluesky, Telegram and Discord, the installable Discord bot, the Telegram bot, the newsletter, the press kit, the rapid-response kit, the event calendar, the browser extension, the study pipeline, the growth dashboard report, and the documents the owner uses for outreach. Binding decisions are in `docs/01-decisions.md`; where the playbook disagrees with it, the decisions file wins.

## Validation gate (decisions EVD-3 and EVD-6)

Nothing expensive in this file is built before its experiment has passed. The gate is a dependency that workstream VAL provides only when the read-out is "pass" (`docs/tasks/VAL-validation.md`):

| Dependency | Tasks that wait for it |
|---|---|
| `feature:validation-social-posts-passed` (VAL-E13: automated posts and bots) | GRO-004, GRO-006 to GRO-014 (dispatch, channel adapters, post types), GRO-015 to GRO-024 (Discord and Telegram bots), GRO-031, GRO-057, GRO-058 |
| `feature:validation-alert-channels-passed` | GRO-020 and GRO-024 (alerts through a bot), in addition to the row above |
| `feature:validation-weekly-email-passed` | GRO-025, GRO-026, GRO-027, GRO-056 |
| `feature:validation-extension-passed` | GRO-037 to GRO-044, GRO-053, GRO-054 |
| `feature:validation-inventory-tracking-passed` | GRO-053, GRO-055 |
| `feature:validation-german-passed` | GRO-058, GRO-059 |

Not gated, because other features use them or they are single documents: the distribution core (GRO-001 to GRO-003), the approval gate and owner control bot (GRO-005), the press and outreach material, the event calendar, the visit measurement, the growth dashboard and the studies. The weekly personal summary and the re-engagement emails are built once, by workstream ACC (ACC-051, ACC-053); GRO-027 calls the first and GRO-056 waits for the second.

## Owned paths

| Path | Use |
|---|---|
| `site/src/VirtualEconomyIndex.Worker/Distribution/` | All code of this workstream, one folder per feature |
| `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/` | Tests, mirrored folder per feature |
| `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Distribution*.json` | Configuration fragments of this workstream (the folder belongs to ING; only files with this prefix are ours) |
| `extension/` | Browser extension, its tests, tools and store material |
| `content/press/` | Press page, press kit, and the working documents kept in underscore folders |
| `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Worker/VirtualEconomyIndex.Worker.csproj` | GRO-001 only, under the `packages` lock |

Nothing else is edited. In particular this workstream adds no migration, no Razor page, no API route, no file under `VirtualEconomyIndex.Web`, `VirtualEconomyIndex.Api`, `VirtualEconomyIndex.Notifications`, `infrastructure/` or `.github/`. Where a feature needs such a part, the task depends on a capability of another workstream (section "Capabilities requested from other workstreams").

## Conventions for every GRO task

Every code task lists this section under "Read first" and states only what is specific to it.

1. **Folders.** Code lives in `site/src/VirtualEconomyIndex.Worker/Distribution/<Feature>/`, namespace `VirtualEconomyIndex.Worker.Distribution.<Feature>`, tests in `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/<Feature>/`. One public type per file; file name equals type name; no abbreviated identifiers (TECH-14).
2. **Registration (REPO-3).** Each feature folder has `<Feature>ServiceCollectionExtensions.cs` with `public static IServiceCollection Add<Feature>(this IServiceCollection services, IConfiguration configuration)` and `<Feature>Module.cs`, an `IFeatureModule` that calls it. Jobs implement `IBackgroundJob`, are registered with `services.AddBackgroundJob<TJob>()`, and `Name` equals the class name. Shared IIS hosting keeps no process running (TECH-4), so there are no long-running listeners: no `BackgroundService`, no `AddHostedService`, no timer and no open gateway or long-polling connection. The two public bots receive updates through HTTPS webhooks that the feature folder maps with an `IEndpointModule` under `/webhooks/`, and all other work is an `IBackgroundJob` that runs in bounded steps inside the scheduled `/jobs/run` calls (every 5 minutes; an interval shorter than 300 seconds means "at every call"). No task edits `Program.cs`.
3. **Configuration (TECH-13).** Each feature brings `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Distribution<Feature>.json` holding its `Jobs:<Name>` section (architecture section 4.1 keys) and its `Distribution:*` keys with the defaults stated in the task. Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`. Every feature switch defaults to `false`. Secrets are never in a fragment: the task states the environment variable name. A credential is never `[Required]`; a feature whose credential is empty logs one warning at start and behaves as disabled.
4. **Database.** Use the read models named in "Depends on" where they fit. Otherwise use `VirtualEconomyIndexDbContext` with `context.Set<TEntity>()` for the entities of section "Schema requested from DAT", and `context.Database.SqlQuery<T>` with the table and column names of `docs/07-data-model.md` for tables of other areas. No task adds a migration (data model section 6).
5. **Time.** All times are Coordinated Universal Time from an injected `TimeProvider`; tests use `FakeTimeProvider`. A job that must run on one weekday runs daily and returns `JobStepResult.Completed(0, 0, "not due")` on other days. A job that must run at a minute of the hour runs with `IntervalSeconds` 600 and records the hour it last acted in `distribution_settings`.
6. **HTTP.** Named `HttpClient` from `IHttpClientFactory` with `AddStandardResilienceHandler()` and the header `User-Agent: VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/about/)`. Tests never touch the network (README rule 6): they use `FakeHttpMessageHandler` (GRO-002) and JSON fixture files beside the test. Where a task says "Verify", the agent checks the platform's current primary documentation and writes the result in the completion note; if the documented request differs from the task, it follows the documentation and records the deviation.
7. **Text.** Every post, reply and email text is a resource in a `.resx` file beside the class and is read through `IStringLocalizer<T>` (TECH-12). Numbers are formatted only by `PostNumberFormatter` (GRO-002). No emoji.
8. **Conduct rules that no task may break** (POS-5; playbook sections 5.1 and 15; compliance section 5): no automated reply, mention, follow, like or direct message to people who did not ask for it; no gambling, case-opening or skin-betting name, link or sponsor anywhere; no affiliate link in a post, bot reply, email or the extension; no Valve or Steam logo and no item image in any generated image; third-party names only as plain words; never "official", "partner of Valve", "powered by Steam" or "approved by"; index names are written exactly "VEI CS2 100", "VEI CS2 Case Index" and "CS2 listed market capitalisation"; every price shown carries its source count and observation time (DATA-3).
9. **Links.** Built only by `DistributionLinkBuilder` (GRO-002): `{Distribution:SiteBaseUrl}{path}?utm_source={source}&utm_medium={medium}&utm_campaign={campaign}`. Automated posts use the channel name in lower case, `auto-post` and the post type in lower case with hyphens. Bots use `discord-bot` or `telegram-bot` and `bot`. The newsletter uses `newsletter` and `email`. The extension uses `extension` and `overlay`.
10. **Index slugs** follow `docs/02-product-specification.md` section 3.14: `cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`. They are configuration values, never literals in code.
11. **Commands before the pull request.** Code tasks: `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`. Extension tasks: `node --test extension/tests/` (Node.js built-in test runner, no packages, no bundler). Content tasks have no build.
12. **Content files** in `content/press/` follow `content/README.md` (created by `content:style-guide`): front matter of section 2 with `type: page`, figures only as the data short codes of section 4, wording rules of section 3. A file or folder whose name starts with an underscore, and any `README.md`, is working material and is never published. Facts only the owner knows are written as `[[OWNER: what is needed]]`.

## Schema requested from DAT

The tables of this workstream are in `docs/07-data-model.md`: `newsletter_subscriptions` in section 2.5, `distribution_posts` and `operational_flags` in section 2.6, and `distribution_settings`, `bot_installations`, `bot_channel_subscriptions`, `bot_watches`, `newsletter_issues`, `visit_counters` and `growth_indicator_snapshots` in section 2.8. The tasks below depend on `table:growth-and-distribution`, which is provided by DAT-012, DAT-013 and DAT-085 together. Entity classes are in `VirtualEconomyIndex.Domain/Distribution/` (`NewsletterSubscription` is in `Domain/Accounts/`). The data model is the only definition of columns, keys and enumeration values; where a task below disagrees with it, the data model wins. Points the tasks rely on:

| Table | What the tasks below must follow |
|---|---|
| `distribution_posts` | Columns `channel_name`, `image_file_name` (a path relative to `Distribution:Storage:RootDirectory`), `external_post_identifier`, `language_code` (default `en`), `hold_notified_at_utc`, `approval_state`. The unique key is `deduplication_key` alone, so the planner stores `{content key}:{channel name}:{language code}`. Post type keys: `DailyIndexClose`, `TopMovers`, `AllTimeExtreme` (the job class is `AllTimeHighOrLowPostJob`), `NewReleasePage`, `WeeklyRecap`, `EventChart`. A post planned as `Held` has `approval_state` `Pending`; releasing it sets `Approved` and `approved_at_utc`; cancelling it from the control bot sets `Rejected`; every other post has `NotRequired` |
| `operational_flags` | The pause state is the flag `DistributionPaused` (`OperationalFlagNames.DistributionPaused`), not a setting |
| `distribution_settings` | Names in use: `EventMode`, `EventModeStartedAtUtc`, `ControlBotUpdateOffset`, `TelegramBotUpdateOffset`, `AllTimeHighOrLowLastHour` |
| `newsletter_subscriptions` | One row per `(normalized_email, list_name)`; this workstream uses `list_name` `Weekly` only. States are the column `status`: `PendingConfirmation`, `Confirmed`, `Unsubscribed`, `Bounced`. Sources: `AlertForm`, `InventoryResult`, `Onboarding`, `Settings`, `Footer`. Only hashes of tokens are stored (`confirmation_token_hash`, `unsubscribe_token_hash`). The unsubscribe token is therefore derived, not random: Base64 URL form of HMAC-SHA-256 over `{normalized_email}:{list_name}` with the secret `Newsletter:UnsubscribeTokenSecret` (environment variable `Newsletter__UnsubscribeTokenSecret`), so the sign-up form (ACC-033) can store its SHA-256 and every sender can rebuild the link. Expiry and re-engagement use `Newsletter:ConfirmationExpiryHours` (72), `Newsletter:ReEngagementAfterDays` (60), `Newsletter:AutomaticUnsubscribeAfterDays` (90) and `Retention:NewsletterConsentProofDays` (730) of architecture section 8. The table has no language column |
| `bot_installations`, `bot_channel_subscriptions`, `bot_watches`, `newsletter_issues`, `visit_counters`, `growth_indicator_snapshots` | As data model section 2.8 |

## Capabilities requested from other workstreams

These names are not in the specification documents. Each is the closest name available and must become a task in the workstream shown.

| Capability | Workstream | What this file needs from it |
|---|---|---|
| `table:growth-and-distribution` | DAT | The schema above (DAT-012, DAT-013, DAT-085) |
| `feature:newsletter-sign-up-form` | ACC | The unticked newsletter box (alert form, inventory result, onboarding step 4, `/account/settings/`) inserts a `newsletter_subscriptions` row with status `PendingConfirmation`, list `Weekly` and the `unsubscribe_token_hash` of the derived token (section above); `GET /account/newsletter/confirm/?token=` hashes the token with SHA-256, finds `confirmation_token_hash`, sets `Confirmed`; `GET` and one-click `POST /account/newsletter/unsubscribe/?token=` set `Unsubscribed` |
| `contract:IChannelLinkTokenRedeemer` | ACC, in `VirtualEconomyIndex.Notifications/Shared/` | `Task<long?> RedeemAsync(NotificationChannelType channelType, string token, string address, CancellationToken cancellationToken)`: redeems the one-time token a signed-in visitor received on `/account/settings/`, creates the verified `notification_channels` row and returns the user identifier. The Discord sender delivers to an address `discord-user:{identifier}` as a direct message |
| `feature:visit-measurement-beacon` | WEB | An uncached endpoint called once per visit by a first-party script that adds 1 to `visit_counters` for today and one `source_key` (GRO-034 lists the keys and their order of precedence). No cookie, no identifier stored |
| `feature:api-extension-status` | API | `GET https://virtualeconomyindex.com/api/extension/v1/status` returning `{ "isEnabled": true, "minimumVersion": "1.0.0" }` from configuration, cached 300 seconds, no key |
| `page:press` | WEB | Renders `content/press/index.md` at `/press/` and other published files of the folder at `/press/{slug}/`, and serves `Distribution:Storage:RootDirectory/press/` at `/press/files/` |

The owner dashboard page under `/account/` (ACC) reads `growth_indicator_snapshots`; it is not a dependency of any task here.

## Choices made where the documents disagree or are silent

- The playbook says chart images come "from the same SVG code as the site charts". That code is in the Web project, which the Worker may not reference (architecture section 2.1), so GRO-003 draws the images itself with the same geometry and colours.
- The playbook names the extension "Virtual Economy Index: prices and index for Steam Market". Compliance section 5.1 forbids third-party names in the extension name, so GRO-037 uses "Virtual Economy Index: prices and index overlay".
- The movers post template says "at least {n} sales a day"; the movers filter of the architecture (`Movers:*`) has no sales threshold, so GRO-011 states the marketplace minimum.
- The weekly email is Sunday 17:00 Coordinated Universal Time in the playbook and Sunday 18:00 Central European Time in the product specification; the two differ in summer. The send time is the configuration value `SendAtUtc`, default `17:00`.
- The X "manual queue" is a private page in the playbook; this workstream owns no page, so GRO-009 delivers the queue to the owner through the control bot.
- The playbook asks for an "all-time percentile" in the extension, but the free API gives 90 days of history (MON-1), so GRO-038 shows the percentile of the available history and says how many days it covers.
- The job names and the `Distribution:*` keys beyond those of architecture section 8 are defined by the tasks here. The tables are in the data model (sections 2.5, 2.6 and 2.8).
- Index slugs are `cs2-100`, `cs2-case-index` and `cs2-market-capitalisation` (product specification section 3.14).
- GRO-027 depends on GRO-032, which has a higher number, because the numbers GRO-012, GRO-028 and GRO-045 to GRO-052 were already cited by `docs/tasks/CNT-content.md` and had to be kept.

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| GRO-001 | Package references for distribution | 2 | none |
| GRO-002 | Distribution core: options, post log, planner, formatter | 2 | `contract:IDistributionPostStore`, `contract:IDistributionPostPlanner` |
| GRO-003 | Chart image renderer | 2 | `contract:IChartImageRenderer` |
| GRO-004 | Dispatch job, channel adapter contract and kill switch | 2 | `contract:IDistributionChannelAdapter`, `job:DistributionDispatchJob` |
| GRO-005 | Approval gate and owner control bot | 2 | `feature:distribution-approval-gate`, `contract:IOwnerMessenger`, `job:DistributionControlBotJob` |
| GRO-006 | Channel adapter: Telegram channel | 2 | `feature:distribution-channel-telegram` |
| GRO-007 | Channel adapter: Discord webhook | 2 | `feature:distribution-channel-discord` |
| GRO-008 | Channel adapter: Bluesky | 2 | `feature:distribution-channel-bluesky` |
| GRO-009 | Channel adapter: X, with manual queue mode | 2 | `feature:distribution-channel-x` |
| GRO-010 | Post type: daily index close | 2 | `job:DailyIndexClosePostJob` |
| GRO-011 | Post type: top movers | 2 | `job:TopMoversPostJob` |
| GRO-012 | Post type: new release page | 2 | `job:NewReleasePagePostJob` |
| GRO-013 | Post type: all-time highs and lows | 2 | `job:AllTimeHighOrLowPostJob` |
| GRO-014 | Post type: weekly recap | 2 | `job:WeeklyRecapPostJob` |
| GRO-015 | Discord bot: gateway host, command contract, embeds, limits | 2 | `feature:discord-bot`, `contract:IDiscordSlashCommand` |
| GRO-016 | Discord bot command `/price` | 2 | `feature:discord-bot-command-price` |
| GRO-017 | Discord bot command `/index` | 2 | `feature:discord-bot-command-index` |
| GRO-018 | Discord bot command `/movers` | 2 | `feature:discord-bot-command-movers` |
| GRO-019 | Discord bot command `/inventory` | 2 | `feature:discord-bot-command-inventory` |
| GRO-020 | Discord bot command `/alert` | 2 | `feature:discord-bot-command-alert` |
| GRO-021 | Discord bot commands `/subscribe`, `/unsubscribe`, `/help` and subscription delivery | 2 | `feature:discord-bot-subscriptions`, `job:DiscordSubscriptionDeliveryJob` |
| GRO-022 | Discord bot installation page and directory listing texts | 2 | `content:discord-bot-page` |
| GRO-023 | Telegram bot: update loop, `/start`, `/link`, `/help`, `/price`, `/index` | 2 | `feature:telegram-bot`, `contract:ITelegramBotCommand` |
| GRO-024 | Telegram bot: `/watch`, `/list`, `/remove` and watch evaluation | 2 | `feature:telegram-bot-watches`, `job:TelegramWatchEvaluationJob` |
| GRO-025 | Newsletter provider integration | 2 | `contract:INewsletterProvider` |
| GRO-026 | Newsletter sign-up hook with double opt-in | 2 | `feature:newsletter-double-opt-in`, `job:NewsletterConfirmationJob` |
| GRO-027 | Weekly market report generator | 2 | `feature:newsletter-weekly-report`, `job:WeeklyMarketReportJob` |
| GRO-028 | Press page, logo files and naming rules | 2 | `content:press-page` |
| GRO-029 | Press kit chart downloads | 2 | `job:PressKitChartJob` |
| GRO-030 | Rapid-response kit: templates and checklist | 2 | `content:rapid-response-kit` |
| GRO-031 | Event response: chart post and press note draft | 2 | `job:EventResponseJob` |
| GRO-032 | Event calendar data file, reader and procedure | 2 | `content:event-calendar`, `contract:IEventCalendar` |
| GRO-033 | Outreach template documents | 2 | `content:outreach-templates` |
| GRO-034 | First-party returning-visitor measurement | 2 | `contract:IReturningVisitorShareCalculator` |
| GRO-035 | Weekly growth dashboard report | 2 | `job:GrowthDashboardReportJob` |
| GRO-036 | Creator data programme materials | 3 | `content:creator-programme` |
| GRO-037 | Extension 1.0: manifest, icons, build script | 3 | `feature:browser-extension-scaffold` |
| GRO-038 | Extension 1.0: API client, cache, remote disable flag, toolbar pop-up | 3 | `feature:browser-extension-api-client` |
| GRO-039 | Extension 1.0: Steam Market item page content script | 3 | `feature:browser-extension-market-overlay` |
| GRO-040 | Extension 1.0: Steam inventory page content script | 3 | `feature:browser-extension-inventory-overlay` |
| GRO-041 | Extension 1.0: store listing assets | 3 | `content:extension-store-listing` |
| GRO-042 | Extension 1.0: release package and store submission | 3 | `feature:browser-extension-1-0` |
| GRO-043 | Extension 1.1: "Add alert" and "Add to watchlist" buttons | 3 | `feature:browser-extension-1-1` |
| GRO-044 | Extension selector check tool | 3 | `feature:browser-extension-selector-check` |
| GRO-045 | Study pipeline and study 1: what a game update does to prices (coarse) | 3 | `contract:IStudy`, `job:StudyRunnerJob`, `feature:study-update-event-study` |
| GRO-046 | Study 2: the real expected return of every case (coarse) | 3 | `feature:study-case-expected-return` |
| GRO-047 | Study 3: buying every case in its release week (coarse) | 4 | `feature:study-case-release-week-returns` |
| GRO-048 | Study 4: yearly cost of Steam Community Market fees (coarse) | 4 | `feature:study-steam-market-fee-cost` |
| GRO-049 | Study 5: the price of leaving Steam (coarse) | 4 | `feature:study-cross-market-spreads` |
| GRO-050 | Study 6: Major sticker capsule price paths (coarse) | 5 | `feature:study-sticker-capsule-price-paths` |
| GRO-051 | Study 7: how liquid is a knife (coarse) | 5 | `feature:study-knife-liquidity` |
| GRO-052 | Study 8: game currencies as exchange rates (coarse) | 4 | `feature:study-game-currency-exchange-rates` |
| GRO-053 | Extension 1.2: inventory total and one-press sync (coarse) | 4 | `feature:browser-extension-1-2` |
| GRO-054 | Extension 2.0: Rust, Dota 2 and Team Fortress 2 market pages (coarse) | 4 | `feature:browser-extension-2-0` |
| GRO-055 | On-stream inventory value overlay (coarse) | 4 | `feature:stream-overlay` |
| GRO-056 | Newsletter sponsorship slot (coarse) | 4 | `feature:newsletter-sponsorship-slot` |
| GRO-057 | Weekly recap video generator (coarse) | 4 | `job:WeeklyRecapVideoJob` |
| GRO-058 | Localisation preparation: post templates and language channels (coarse) | 4 | `feature:distribution-localisation` |
| GRO-059 | Localisation: bots, newsletter and Russian channel (coarse) | 5 | `feature:distribution-localisation-bots-and-email` |

Parallel work: GRO-006 to GRO-009, GRO-010 to GRO-014 and GRO-016 to GRO-021 each own their own folder and can run at the same time. GRO-037 to GRO-043 are a serial chain because each edits `extension/manifest.json`.

## Tasks

### GRO-001 Package references for distribution

- Phase: 2
- Size: S
- Model: fast
- Provides: none
- Depends on: milestone:skeleton, ING-001
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Worker/VirtualEconomyIndex.Worker.csproj`
- Read first: `docs/06-architecture.md` section 2.1; `docs/tasks/GRO-growth-and-distribution.md` section "Conventions for every GRO task"

**Goal.** The Worker project can draw images and call Discord's HTTP interface, so later GRO tasks need no package change.

**Steps.**
1. In `site/Directory.Packages.props` add, only where absent, a `PackageVersion` for `SkiaSharp` (its Windows native assets cover the `win-x86` publish of HOST-1), `SkiaSharp.NativeAssets.Linux.NoDependencies` (for tests on the Linux continuous integration runner) and `Discord.Net` at the latest stable version. Verify that each restores for `net10.0` and that `dotnet publish -r win-x86 --self-contained` contains the x86 native library of SkiaSharp; if `Discord.Net` does not restore, stop and report.
2. In `VirtualEconomyIndex.Worker.csproj` add the three `PackageReference` items (no versions), `<EmbeddedResource Include="Distribution\**\*.ttf" />` and `<EmbeddedResource Include="Distribution\**\*.template" />`.
3. Change nothing else in either file.

**Acceptance.**
- [ ] `dotnet restore site/VirtualEconomyIndex.slnx` succeeds and the completion note lists the three versions.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any code that uses the packages (GRO-003, GRO-015).

### GRO-002 Distribution core: options, post log, planner, formatter

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IDistributionPostStore, contract:IDistributionPostPlanner
- Depends on: GRO-001, table:growth-and-distribution, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Core/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Core/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Shared/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Distribution.json`
- Read first: playbook section 5.1; `docs/06-architecture.md` sections 2.3 and 8; `docs/02-product-specification.md` section 2.2; this file, sections "Conventions for every GRO task" and "Schema requested from DAT"

**Goal.** The shared pieces every post type and channel uses: configuration with the kill switches, the post log, the planner that turns one piece of content into one `distribution_posts` row per channel, links and number formats.

**Steps.**
1. `DistributionOptions.cs` (section `Distribution`): `Enabled` (false), `SiteBaseUrl` (`https://virtualeconomyindex.com`), `Channels` (dictionary by channel name of `Enabled`, default false), `PostTypes` (dictionary by post type name of `Enabled`, default false), `Limits:MaximumPostsPerChannelPerDay` (6), `Limits:MinimumMinutesBetweenPosts` (60), `Limits:MaximumAttempts` (3), `Limits:MaximumDelayMinutes` (120), `Storage:RootDirectory` (`/app/data/distribution`). Write all keys to `Worker.Distribution.json`.
2. `IDistributionSettingStore.cs` and implementation: `GetAsync(name)`, `SetAsync(name, value, updatedBy)` on `distribution_settings` (upsert), and `IsPausedAsync()` and `SetPausedAsync(isPaused, updatedBy)` on the `operational_flags` row `DistributionPaused`.
3. `IDistributionPostStore.cs` and implementation: `TryCreateAsync(DistributionPost post)` returning false when `deduplication_key` exists (catch the duplicate key error); `GetDueDraftsAsync(nowUtc)`; `GetHeldAsync()`; `MarkSentAsync`, `MarkFailedAsync`, `MarkCancelledAsync(reason)`, `RecordAttemptAsync(error)`, `ReleaseAsync(identifier, nowUtc)` (`Held` to `Draft`, `approval_state` `Approved`, `approved_at_utc` and `scheduled_at_utc` = now); `CountSentOnDateAsync(channel, date)`; `GetLastSentAtAsync(channel)`.
4. `IDistributionPostPlanner.cs` and implementation: `PlanAsync(DistributionPostContent content)` where the record holds `PostType`, `DeduplicationKey`, `ScheduledAtUtc`, `TargetPath`, `ImagePath`, `AlternativeText`, `HoldReason` and `TextByChannel`. It creates one row per channel in `TextByChannel` whose channel switch, post type switch and `Distribution:Enabled` are all true; state `Held` (with `approval_state` `Pending`) when `HoldReason` is set, else `Draft` (`NotRequired`); `deduplication_key` = `{DeduplicationKey}:{channel name}:en`; `ImagePath` is stored in `image_file_name`; `target_url` from `DistributionLinkBuilder`, null for X.
5. `DistributionLinkBuilder.cs` (convention 9), `PostNumberFormatter.cs` (invariant culture: index value `1,042.37`; percent with sign and one decimal, `+0.8%`, `-1.3%`; price `$1,234.56`; capitalisation `$5.61 billion` or `$812.4 million`), `PostTextFitter.Fit(text, maximumLength)` (cuts at the last whole word and appends `…`).
6. `Distribution/Shared/FakeHttpMessageHandler.cs` in the test project: queue of responses, list of captured requests with body text.
7. Tests: planner creates no row when any switch is off; duplicate key returns false; every formatter example above; link builder output.

**Acceptance.**
- [ ] With the fragment defaults the planner creates zero rows.
- [ ] `PostNumberFormatter` tests contain `1,042.37`, `+0.8%`, `-1.3%` and `$5.61 billion`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sending (GRO-004). Images (GRO-003). The pause command (GRO-005).

### GRO-003 Chart image renderer

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IChartImageRenderer
- Depends on: GRO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/ChartImages/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/ChartImages/`
- Read first: playbook section 5.1 (paragraph "Chart image specification"); `docs/09-interface-design-system.md` sections 1.3, 2.2, 6.1 and 6.2; `docs/08-data-sources-and-compliance.md` sections 5.2 and 5.3; this file, section "Conventions for every GRO task"

**Goal.** One renderer draws every image this workstream publishes, with the geometry and colours of the site charts. The Worker may not reference the Web project (architecture section 2.1), so the drawing is done here with SkiaSharp and not with the site's Razor chart code.

**Steps.**
1. Add `Fonts/Inter-Regular.ttf`, `Fonts/Inter-SemiBold.ttf` and `Fonts/OFL.txt` from the official Inter release (SIL Open Font License 1.1: Verify). They are embedded resources (GRO-001).
2. `IChartImageRenderer.cs`: `ChartImageResult RenderLineChart(LineChartRequest request)`, `ChartImageResult RenderListCard(ListCardRequest request)`, `byte[] RenderSparkline(IReadOnlyList<decimal> values)`. `LineChartRequest`: `Title`, `DateLabel`, `ValueText`, `ChangeText`, `ChangeDirection` (`Up`, `Down`, `Flat`), one or two `ChartSeries` (name, points of time and value), optional `MarkerTimeUtc`, `ChartImageSize` (`Landscape1200x675`, `Portrait1080x1920`, `Press1600x900`), `ChartTheme` (`Dark`, `Light`), `ChartImageFormat` (`Png`, `Svg`). `ChartImageResult(byte[] Content, string AlternativeText)`.
3. Layout of the line chart: background `--color-canvas`; title and date top left; value and change top right in large semi-bold type, change in `--color-gain`, `--color-loss` or `--color-ink-secondary`; `virtualeconomyindex.com` bottom right; the logo mark of section 1.3 beside the title; plot per section 6.1 (5 value ticks at nice steps, horizontal grid in `--color-border`, 3 px line in `--color-accent`, area fill at 10 percent, second series in `--color-ink-secondary`); a vertical line at `MarkerTimeUtc`. More than two series throws `ArgumentException`. Use the dark and light hexadecimal values of section 2.2. SVG output uses `SKSvgCanvas`.
4. List card (1200 by 675, dark): title, date, up to 6 rows of name left and change right in gain or loss colour, domain bottom right. Sparkline: 480 by 128 PNG, rules of section 6.2.
5. Alternative text from the same numbers: `Line chart of {Title}, {first date} to {last date}. Latest value {ValueText} ({ChangeText}). Low {minimum}, high {maximum}.`
6. Tests: each size decodes to its pixel size; PNG of 400 points is under 300,000 bytes; the top-left pixel equals the canvas colour per theme; three series throw; alternative text equals the expected string; SVG output starts with `<svg` or `<?xml`.

**Acceptance.**
- [ ] No image file other than the font files is added and no item or third-party image is drawn.
- [ ] The size and byte-limit tests exist and pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing data and writing files to disk (the post type tasks and GRO-029). The site share card (workstream DES).

### GRO-004 Dispatch job, channel adapter contract and kill switch

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IDistributionChannelAdapter, job:DistributionDispatchJob
- Depends on: GRO-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Dispatch/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Dispatch/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionDispatch.json`
- Read first: playbook section 5.1 (paragraphs "Rate rules" and "Kill switch"); `docs/06-architecture.md` sections 2.3 and 4.1; this file, section "Conventions for every GRO task"

**Goal.** One job sends due posts through the channel adapters and enforces every rate rule and switch in one place, so no adapter or post type can break them.

**Steps.**
1. `IDistributionChannelAdapter.cs`: `DistributionChannel Channel { get; }`, `bool IsConfigured { get; }`, `Task<ChannelSendResult> SendAsync(DistributionPost post, CancellationToken cancellationToken)`. `ChannelSendResult(bool Succeeded, string? PlatformPostIdentifier, string? Error, bool IsPermanentFailure)`.
2. `DistributionDispatchJob.cs`, `Jobs:DistributionDispatchJob:IntervalSeconds` 60, which in practice means every `/jobs/run` call, about every 5 minutes (TECH-4). Algorithm, in this order:
   - `Distribution:Enabled` false, or the flag `DistributionPaused` is set (`IDistributionSettingStore.IsPausedAsync`): return with summary `paused`; nothing changes.
   - For each due `Draft` post, oldest first, at most one sent per channel per run:
     a. channel or post type switch off: `Cancelled`, reason `Disabled`;
     b. now later than `scheduled_at_utc` plus `MaximumDelayMinutes`: `Cancelled`, reason `Expired`;
     c. posts sent on the channel today equal `MaximumPostsPerChannelPerDay`: `Cancelled`, reason `DailyLimit`;
     d. last post on the channel sent less than `MinimumMinutesBetweenPosts` ago and setting `EventMode` is not `true`: leave as `Draft`;
     e. no adapter for the channel or `IsConfigured` false: `Failed`, error `ChannelNotConfigured`;
     f. send. Success: `Sent` with identifier and time. Failure: add 1 to `attempt_count`; `Failed` when the failure is permanent or the count reaches `MaximumAttempts` (one send and two retries), else stay `Draft`.
3. Log each state change with post identifier, channel and type; a `Failed` post logs at `Warning`.
4. Tests with fake adapters, `FakeTimeProvider` and the database fixture: one test per branch a to f; the pause setting; event mode skipping rule d; a third failure ends in `Failed`; two due posts on one channel send only one per run.

**Acceptance.**
- [ ] A test proves that with the flag `DistributionPaused` set no adapter is called.
- [ ] A test proves no post is sent more than 120 minutes late and the seventh post of a day is cancelled.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Real adapters (GRO-006 to GRO-009). Setting the flag `DistributionPaused` (GRO-005). Holding posts (the post type tasks set `HoldReason`).

### GRO-005 Approval gate and owner control bot

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:distribution-approval-gate, contract:IOwnerMessenger, job:DistributionControlBotJob
- Depends on: GRO-002, owner:telegram-bot-token
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Approval/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Approval/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionApproval.json`
- Read first: playbook sections 3.1 (step 4) and 5.1 (paragraph "Kill switch"); this file, section "Conventions for every GRO task"

**Goal.** The owner approves or rejects held posts and pauses all distribution from a private Telegram chat, without a web page.

**Steps.**
1. Options `Distribution:ControlBot:BotToken` (environment variable `Distribution__ControlBot__BotToken`, the operations bot of `owner:telegram-bot-token`) and `Distribution:ControlBot:OwnerChatIdentifier`.
2. `IOwnerMessenger.cs` and `TelegramOwnerMessenger.cs` (Telegram Bot API `sendMessage`, `sendPhoto`, `sendDocument`, `answerCallbackQuery`): `SendTextAsync(text)`, `SendPhotoAsync(imagePath, caption)`, `SendDocumentAsync(fileName, content, caption)`, `SendApprovalRequestAsync(kind, identifier, summary, imagePath)` with two inline buttons "Approve" and "Reject" whose callback data are `approve:{kind}:{identifier}` and `reject:{kind}:{identifier}`.
3. `IApprovalHandler.cs`: `string Kind { get; }`, `ApproveAsync(identifier)`, `RejectAsync(identifier)`. `PostApprovalHandler` (kind `post`): approve calls `IDistributionPostStore.ReleaseAsync`; reject cancels with reason `Rejected`. `IControlBotCommand.cs`: `string Name { get; }`, `Task<string> HandleAsync(string argumentText, CancellationToken cancellationToken)`; the job resolves `IEnumerable<IControlBotCommand>` and `IEnumerable<IApprovalHandler>`, so later tasks add commands and kinds from their own folders.
4. `DistributionControlBotJob.cs`, `IntervalSeconds` 15, which in practice means every `/jobs/run` call, so the owner's approvals and commands take effect within about 5 minutes (TECH-4): (a) for every `Held` post with `hold_notified_at_utc` null send an approval request (text, channel, hold reason, image) and set the column; (b) call `getUpdates` with `timeout=0` and the offset stored in setting `ControlBotUpdateOffset`; ignore every update whose chat is not `OwnerChatIdentifier`; handle callbacks through the `IApprovalHandler` of that kind; run the `IControlBotCommand` named by the message and reply with its returned line. Commands built here: `/pause` and `/resume` (set or clear the flag `DistributionPaused` with `updated_by` `TelegramControlBot`), `/status` (pause state, event mode, counts of posts per state today), `/event` with `on` or `off` (set `EventMode` and `EventModeStartedAtUtc`).
5. Tests with recorded update fixtures: approve releases a held post; reject cancels; an update from another chat changes nothing; `/pause` then `/resume`; the offset advances; a held post is announced once.

**Acceptance.**
- [ ] A test proves a message from a chat other than the owner's is ignored.
- [ ] `/pause` sets the setting that GRO-004 reads.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Deciding when a post is held (GRO-010, GRO-031). Newsletter approval handler (GRO-027). Uptime alerts (workstream OPS).

### GRO-006 Channel adapter: Telegram channel

- Phase: 2
- Size: S
- Model: fast
- Provides: feature:distribution-channel-telegram
- Depends on: GRO-004, owner:telegram-bot-token
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Channels/Telegram/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Channels/Telegram/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionChannelTelegram.json`
- Read first: playbook sections 5.1 and 5.3; this file, section "Conventions for every GRO task"

**Goal.** Posts reach the English Telegram broadcast channel.

**Steps.**
1. `TelegramChannelAdapter : IDistributionChannelAdapter`. It reads the existing keys `Notifications:Channels:Telegram:BotToken` and `Notifications:Channels:Telegram:BroadcastChannelIdentifier` (stored by the owner action); `IsConfigured` is true when both are set.
2. With an image: `POST https://api.telegram.org/bot{token}/sendPhoto`, multipart fields `chat_id`, `photo` (the file at `image_file_name` under `Distribution:Storage:RootDirectory`) and `caption` (text, a line break, `target_url`). Without an image: `sendMessage` with `text`. No parse mode.
3. Result: `result.message_id` as the platform identifier. Status 429 or 5xx is a transient failure; 400, 401 and 403 are permanent, with `description` as the error.
4. Fragment: `Distribution:Channels:Telegram:Enabled` false.
5. Tests with fixtures for success, 429 and 403: request URL, fields and the mapping to `ChannelSendResult`. The token never appears in a log message (assert on a captured logger).

**Acceptance.**
- [ ] The caption ends with the tagged link `utm_source=telegram&utm_medium=auto-post`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The interactive bot (GRO-023). Language channels (GRO-058).

### GRO-007 Channel adapter: Discord webhook

- Phase: 2
- Size: S
- Model: fast
- Provides: feature:distribution-channel-discord
- Depends on: GRO-004, owner:discord-application
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Channels/Discord/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Channels/Discord/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionChannelDiscord.json`
- Read first: playbook sections 5.1 and 6.3; this file, section "Conventions for every GRO task"

**Goal.** Posts reach the own Discord server through webhooks, each post type in its channel of section 6.3.

**Steps.**
1. `DiscordWebhookAdapter : IDistributionChannelAdapter`. Webhook address: `Distribution:Channels:Discord:WebhookUrls:{PostType}` when set, else `Notifications:Channels:Discord:AnnouncementWebhookUrl`. Environment variable form: `Distribution__Channels__Discord__WebhookUrls__DailyIndexClose` and so on. Intended mapping (the owner creates the webhooks): `DailyIndexClose` and `WeeklyRecap` to `#index-close`; `TopMovers` and `AllTimeExtreme` to `#movers`; `NewReleasePage` and `EventChart` to `#game-updates`.
2. Send `POST {webhook}?wait=true` as multipart: `payload_json` with `content` (text, a line break, `target_url`), `allowed_mentions` `{ "parse": [] }` and `attachments` `[{ "id": 0, "description": alternative text }]`; `files[0]` is the image when present.
3. Result: `id` of the returned message. Status 429 and 5xx are transient; 401, 403 and 404 are permanent.
4. Fragment: `Distribution:Channels:Discord:Enabled` false.
5. Tests with fixtures: address selection with and without a per-type key; payload fields; no mention can be parsed; result mapping; the webhook address is never logged.

**Acceptance.**
- [ ] `allowed_mentions.parse` is an empty list in every request.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The installable bot and its channel subscriptions (GRO-015 to GRO-021).

### GRO-008 Channel adapter: Bluesky

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:distribution-channel-bluesky
- Depends on: GRO-004, owner:social-accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Channels/Bluesky/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Channels/Bluesky/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionChannelBluesky.json`
- Read first: playbook section 5.1; this file, section "Conventions for every GRO task"

**Goal.** Posts reach Bluesky with image, alternative text and a clickable link, from an account labelled as a bot.

**Steps.**
1. Options: `Distribution:Channels:Bluesky:Enabled` (false), `ServiceUrl` (`https://bsky.social`), `Handle` (`virtualeconomyindex.com`), `AppPassword` (environment variable `Distribution__Channels__Bluesky__AppPassword`).
2. `BlueskyChannelAdapter`: (a) `POST {ServiceUrl}/xrpc/com.atproto.server.createSession` with `identifier` and `password`, keep `accessJwt` and `did` in memory until a 401 or `ExpiredToken`; (b) with an image, `POST /xrpc/com.atproto.repo.uploadBlob` with content type `image/png`; (c) `POST /xrpc/com.atproto.repo.createRecord` with `repo` = `did`, `collection` `app.bsky.feed.post` and a record of `text` (post text, a line break, `target_url`), `createdAt`, `langs` `["en"]`, `embed` of type `app.bsky.embed.images` with `alt` and the blob, and one `facets` entry of type `app.bsky.richtext.facet#link` whose `byteStart` and `byteEnd` are UTF-8 byte offsets of the link. Verify the three routes and the record shape in the AT Protocol documentation.
3. Text is fitted to 300 characters with `PostTextFitter` before the link is appended. Result: the returned `uri`. Status 429 and 5xx are transient; 400 and 401 after one new session are permanent.
4. `README.md` in the folder: the one-time owner step to mark the account as a bot (self-label on the profile: Verify the current method) and to create the app password.
5. Tests with fixtures: session reuse; a 401 triggers exactly one new session; facet byte offsets for a text containing `é`; image embed carries the alternative text.

**Acceptance.**
- [ ] The facet test uses a non-ASCII character before the link.
- [ ] The completion note records the verified routes and the bot label method.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Replies, follows, likes, reposts: never built (convention 8).

### GRO-009 Channel adapter: X, with manual queue mode

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:distribution-channel-x
- Depends on: GRO-004, GRO-005, owner:social-accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Channels/X/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Channels/X/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionChannelX.json`
- Read first: playbook section 5.1 (paragraph "Links"); this file, section "Conventions for every GRO task"

**Goal.** Posts reach X as an image with no link, either through the API or, while the API price is unacceptable, through a manual queue delivered to the owner.

**Steps.**
1. Options: `Distribution:Channels:X:Enabled` (false), `Mode` (`ManualQueue` default, or `Api`), and for `Api` the secrets `ConsumerKey`, `ConsumerSecret`, `AccessToken`, `AccessTokenSecret` (environment variables `Distribution__Channels__X__...`).
2. `XChannelAdapter`. In both modes the text is fitted to 280 characters and never contains a link.
3. Mode `ManualQueue`: call `IOwnerMessenger.SendPhotoAsync` (or `SendTextAsync`) with the caption `Post on X by hand:` followed by the text; return success with platform identifier `manual`. This replaces the "private page" of the playbook, because this workstream owns no web page.
4. Mode `Api`: sign requests with OAuth 1.0a (HMAC-SHA1) in `OAuth1RequestSigner.cs`; upload the image, set its alternative text, then `POST https://api.x.com/2/tweets` with `text` and `media.media_ids`. Verify the current media upload and alternative-text routes and the current price per post in the X developer documentation before writing them; record both in the completion note. Result: `data.id`. Status 429 and 5xx are transient; 401 and 403 are permanent.
5. Tests: the signer against the worked example of RFC 5849 section 3.4.1; `ManualQueue` calls the messenger and no HTTP; `Api` request bodies from fixtures; a text with a URL in it has the URL removed.

**Acceptance.**
- [ ] With the fragment defaults the adapter makes no request to X.
- [ ] The completion note states the verified price and the mode the owner should use.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Replies, mentions, follows, likes, direct messages: never built. Paid promotion (playbook section 13, owner).

### GRO-010 Post type: daily index close

- Phase: 2
- Size: M
- Model: standard
- Provides: job:DailyIndexClosePostJob
- Depends on: GRO-002, GRO-003, job:IndexDailyCloseJob, job:MarketCapitalisationJob, read-model:IndexListQuery, read-model:IndexValuesQuery, read-model:MarketCapitalisationQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/DailyIndexClose/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PostTypes/DailyIndexClose/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionDailyIndexClose.json`
- Read first: playbook sections 3.1 and 5.1 (table row "Daily index close", example output); `docs/07-data-model.md` sections 2.3 and 7; this file, section "Conventions for every GRO task"

**Goal.** Every night at 00:30 the close of the indexes is planned as a post with a chart for all four channels, and held for approval when the quality gate of playbook section 3.1 fails.

**Steps.**
1. Fragment: `Jobs:DailyIndexClosePostJob:DailyAtUtc` `00:30`; `Distribution:PostTypes:DailyIndexClose:Enabled` false, `HeadlineIndexSlug` `cs2-100`, `CaseIndexSlug` `cs2-case-index`, `GameSlug` `cs2`; `Distribution:QualityGate:MinimumCoveragePercent` 90, `MinimumLiveMarketplaces` 3, `MaximumAbsoluteDailyChangePercent` 8.
2. `DailyIndexClosePostJob`: the close date is the day before the run date. Read daily values of both indexes for the close date and the 30 days before (`IIndexValuesQuery`, granularity `Daily`); today's change is against the previous close, the week change against the close 7 days earlier. Read the latest daily close of listed value for the game (`IMarketCapitalisationQuery`).
3. `IndexCloseQualityGate.cs` returns a hold reason or null: `CloseNotFinal` (no `index_values` row with `is_final` = 1 for the close date), `LowCoverage` (`coverage_percent` under the minimum), `FewMarketplaces` (fewer marketplaces with `is_enabled` = 1 and `connector_health.last_success_at_utc` within 6 hours than the minimum), `LargeMove` (absolute daily change at or above the maximum). Read these columns with `SqlQuery` when the read model lacks them.
4. Text from the resource `DailyIndexCloseText`, exactly the template of section 5.1; same text on all four channels. Image: `RenderLineChart` (`Landscape1200x675`, dark, 30 closes of the headline index), written to `{RootDirectory}/posts/daily-index-close-{date}.png`. Plan with deduplication key `daily-index-close:{date}`, target path `/indexes/{HeadlineIndexSlug}/`, scheduled now.
5. Tests: the example of section 5.1 is reproduced character for character from fixture values; each gate reason; a second run for the same date plans nothing; a missing case index value skips its sentence.

**Acceptance.**
- [ ] The expected string `VEI CS2 100 closed at 1,042.37 (+0.8% today, -1.3% this week). Case Index: 976.20 (-0.2%). Listed market capitalisation: $5.61 billion.` is asserted in a test.
- [ ] A 9 percent move produces state `Held` with reason `LargeMove`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calculating or marking the close (workstream ING). Sending (GRO-004). Approval (GRO-005).

### GRO-011 Post type: top movers

- Phase: 2
- Size: S
- Model: fast
- Provides: job:TopMoversPostJob
- Depends on: GRO-002, GRO-003, job:MoversJob, read-model:MoversQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/TopMovers/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PostTypes/TopMovers/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionTopMovers.json`
- Read first: playbook section 5.1 (table row "Top movers"); `docs/06-architecture.md` section 8 (keys `Movers:*`); this file, section "Conventions for every GRO task"

**Goal.** Every day at 12:00 the three largest gainers and losers of the last 24 hours are planned as a post for all four channels.

**Steps.**
1. Fragment: `Jobs:TopMoversPostJob:DailyAtUtc` `12:00`; `Distribution:PostTypes:TopMovers:Enabled` false, `GameSlug` `cs2`.
2. `TopMoversPostJob`: read `IMoversQuery` for window `24-hours`, directions `Gainers` and `Losers`, and take positions 1 to 3 of each. Fewer than 3 rows in either list: plan nothing, summary `insufficient movers`.
3. Text from the resource: `Movers, last 24 hours. Up: {item1} +{p1}%, {item2} +{p2}%, {item3} +{p3}%. Down: {item4} {p4}%, {item5} {p5}%, {item6} {p6}%. Items listed on at least {n} marketplaces.` with `{n}` = `Movers:MinimumMarketplaces`. The playbook wording "at least {n} sales a day" is not used, because the movers filter of the architecture has no sales threshold. Item names are the variant display names of the read model.
4. Image: `RenderListCard` with the six rows, written to `{RootDirectory}/posts/top-movers-{date}.png`. Deduplication key `top-movers:{date}`; target path `/{GameSlug}/movers/gainers/`.
5. Tests: text from fixture rows; fewer than three rows; second run plans nothing.

**Acceptance.**
- [ ] The text on X fits 280 characters for the fixture with the longest item names (assert `PostTextFitter` output still ends with a full item entry or `…`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The movers calculation and its liquidity floor (workstream ING).

### GRO-012 Post type: new release page

- Phase: 2
- Size: S
- Model: standard
- Provides: job:NewReleasePagePostJob
- Depends on: GRO-002, job:ContentMetadataImportJob, job:IndexStateEvaluationJob, read-model:UpdatePageQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/NewReleasePage/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PostTypes/NewReleasePage/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionNewReleasePage.json`
- Read first: playbook section 5.1 (table row "New release page"); `docs/02-product-specification.md` section 3.10; `docs/07-data-model.md` section 2.4 (`content_pages`, `page_index_states`); this file, section "Conventions for every GRO task"

**Goal.** Within 15 minutes of a release page under `/cs2/updates/` becoming `Indexable`, one post announces it on all four channels.

**Steps.**
1. Fragment: `Jobs:NewReleasePagePostJob:IntervalSeconds` 300; `Distribution:PostTypes:NewReleasePage:Enabled` false, `MaximumPageAgeDays` 2.
2. `NewReleasePagePostJob`: select with `SqlQuery` the `content_pages` rows with `content_type` = `Update`, `is_draft` = 0 and `published_on` within `MaximumPageAgeDays`, joined on `url_path` to a `page_index_states` row with `state` = `Indexable`.
3. For each page read `IUpdatePageQuery` (game slug and update slug from the path) for the released items. `{count}` is the number of released items; `{n}` is the number of distinct marketplaces with a non-null `lowest_price` in `marketplace_listing_summaries` for the variants of those items.
4. Text from the resource: `New: price tracker for the {name}. {count} items, first prices from {n} marketplaces.` When `{n}` is 0 the second sentence is `{count} items, prices pending.` When `{count}` is 0 the text is `New: {name}.` `{name}` is the page title.
5. Plan with deduplication key `new-release-page:{url_path}`, target path = the page path, no image, scheduled now.
6. Tests (database fixture): a draft page, a `NoIndex` page and a page older than 2 days plan nothing; the three text forms; a second run plans nothing.

**Acceptance.**
- [ ] A page with `state` = `NoIndex` never produces a post.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Detecting releases and generating the page (workstreams ING, SEO, CNT). The event-day chart post (GRO-031).

### GRO-013 Post type: all-time highs and lows

- Phase: 2
- Size: M
- Model: standard
- Provides: job:AllTimeHighOrLowPostJob
- Depends on: GRO-002, job:ReferencePriceJob, job:DailyRollupJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/AllTimeHighOrLow/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PostTypes/AllTimeHighOrLow/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionAllTimeHighOrLow.json`
- Read first: playbook section 5.1 (table row "New all-time high or low"); `docs/07-data-model.md` section 2.2 (`reference_prices`, `reference_price_daily`); decision PROD-5; this file, section "Conventions for every GRO task"

**Goal.** At ten past each hour, items that set a new all-time high or low are planned as posts for X, Bluesky and Telegram, at most three a day.

**Steps.**
1. Fragment: `Jobs:AllTimeHighOrLowPostJob:IntervalSeconds` 600; `Distribution:PostTypes:AllTimeExtreme:Enabled` false, `MaximumPerDay` 3, `MinimumMarketplaces` 3, `MinimumHistoryDays` 90, `MinimumPrice` 5.00, `RepeatAfterDays` 7.
2. `AllTimeHighOrLowPostJob` acts only when the minute is 10 or later and setting `AllTimeHighOrLowLastHour` differs from the current hour (convention 5).
3. Candidates by one `SqlQuery`: `reference_prices` rows with `price_changed_at_utc` in the last 60 minutes, `marketplace_count` and `price` at or above the minimums, at least `MinimumHistoryDays` rows in `reference_price_daily`, whose `price` is above the highest `high_price` (or below the lowest `low_price`) of all earlier days. Return the previous extreme and its `price_date`. Order by `listed_value` descending.
4. Skip a variant that has a post with the same variant in its deduplication key within `RepeatAfterDays`. Stop when the day's distinct deduplication keys of this type reach `MaximumPerDay`.
5. Text from the resource, the template of section 5.1 (`high` or `low`, price, `{n}` = `marketplace_count`, previous value and date as `16 Dec 2026`). Channels: X, Bluesky, Telegram only. Deduplication key `all-time:{high|low}:{variantIdentifier}:{date}`; target path = the item page path from `slugs`; no image.
6. Tests (database fixture): a high, a low, a variant with 40 days of history (excluded), the fourth candidate of a day (excluded), the repeat rule, and the minute-of-hour rule.

**Acceptance.**
- [ ] No row is planned for channel `Discord`.
- [ ] The candidate statement runs once per acting run (statement counter of the fixture).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** All-time alerts to users (workstream ACC, `AlertEvaluationJob`).

### GRO-014 Post type: weekly recap

- Phase: 2
- Size: S
- Model: standard
- Provides: job:WeeklyRecapPostJob
- Depends on: GRO-002, GRO-003, read-model:IndexListQuery, read-model:IndexValuesQuery, read-model:MoversQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/WeeklyRecap/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PostTypes/WeeklyRecap/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionWeeklyRecap.json`
- Read first: playbook section 5.1 (table row "Weekly recap", chart paragraph); this file, section "Conventions for every GRO task"

**Goal.** Every Sunday at 17:00 the week is summarised in one post on all four channels, and a vertical chart is kept for the later video.

**Steps.**
1. Fragment: `Jobs:WeeklyRecapPostJob:DailyAtUtc` `17:00`; `Distribution:PostTypes:WeeklyRecap:Enabled` false, `DayOfWeek` `Sunday`, `HeadlineIndexSlug` `cs2-100`, `GameSlug` `cs2`.
2. `WeeklyRecapPostJob` returns `not due` on other weekdays. `{week}` is the ISO 8601 week number. `{change}` compares the latest daily close with the close 7 days earlier; `{value}` is the latest close. Biggest gainer and faller are position 1 of `IMoversQuery` for window `7-days`.
3. Text from the resource, the template of section 5.1. On Telegram, Discord and Bluesky `{link}` is the tagged link to `/indexes/{HeadlineIndexSlug}/`; on X the last sentence is `Full report: link in profile.`
4. Images from 30 daily closes: `Landscape1200x675` at `{RootDirectory}/posts/weekly-recap-{year}-W{week}.png` (attached to the post) and `Portrait1080x1920` at `{RootDirectory}/weekly-recap/{year}-W{week}-portrait.png`.
5. Deduplication key `weekly-recap:{year}-W{week}`.
6. Tests: Saturday run does nothing; text per channel; both files are written with the right pixel sizes; second run plans nothing.

**Acceptance.**
- [ ] The X text contains no URL.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The weekly email (GRO-027). The video (GRO-057).

### GRO-015 Discord bot: gateway host, command contract, embeds, limits

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:discord-bot, contract:IDiscordSlashCommand
- Depends on: GRO-001, GRO-002, owner:discord-application
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/Hosting/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/Hosting/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionDiscordBot.json`
- Read first: playbook section 5.2; this file, section "Conventions for every GRO task"

**Goal.** The installable bot answers Discord's slash commands through an HTTPS interactions endpoint (no gateway connection, because shared IIS hosting keeps no process running, TECH-4), registers the commands found through dependency injection and applies the embed rules and limits once, so each command task writes only its own reply.

**Steps.**
1. Options: `Distribution:DiscordBot:Enabled` (false), `CommandsPerServerPerMinute` (30), `ReplyCacheSeconds` (60), `ReplyDeadlineMilliseconds` (2500). The token is the existing key `Notifications:Channels:Discord:BotToken`; the application's public key for request signatures arrives as the environment variable `Distribution__DiscordBot__PublicKey` (a GitHub secret written into `web.config`, HOST-5).
2. Contract types, free of Discord.Net types: `IDiscordSlashCommand` (`DiscordCommandDefinition Definition { get; }`, `Task<DiscordReply> HandleAsync(DiscordCommandContext context, CancellationToken cancellationToken)`); `DiscordCommandDefinition(Name, Description, Options, RequiresManageServer)`; `DiscordCommandOption(Name, Description, OptionType, IsRequired, Choices)`; `DiscordCommandContext(ServerIdentifier, ChannelIdentifier, UserIdentifier, Options)`; `DiscordReply(Title, PagePath, Description, Fields, ImagePng, ObservedAtUtc, IsEphemeral, IsCacheable)`.
3. `DiscordInteractionEndpointModule` (an `IEndpointModule`) maps `POST /webhooks/discord/interactions/`, the Interactions Endpoint URL that the owner enters in the Discord application settings (Verify the current documentation for headers and response types). Every request is checked against the headers `X-Signature-Ed25519` and `X-Signature-Timestamp` with the public key and answered 401 when the signature is invalid; a `PING` is answered with `PONG`. `DiscordCommandRegistrationJob` (`IBackgroundJob`, `RunAtStartup` true, `IntervalSeconds` 86400) bulk-overwrites the global commands from all `IDiscordSlashCommand` services through Discord's HTTP interface. On a slash command: apply the per-server limit (ephemeral "Too many commands, try again in a minute." when exceeded), look up the reply cache by command name and options when the reply is cacheable, run the handler in a new service scope, and answer with the reply when it is ready within `ReplyDeadlineMilliseconds`; otherwise answer with a deferred response and send the reply as a follow-up message when the handler finishes. An exception sends the ephemeral text "Something went wrong. Please try again."
4. `DiscordEmbedFactory`: title links to `PagePath` through `DistributionLinkBuilder` (`discord-bot`, `bot`, command name); footer `Data: Virtual Economy Index` with `ObservedAtUtc`; one link button "Open on site"; the image as an attachment. No advertising and no affiliate link.
5. Without a gateway the bot receives no join or leave event: the first command from a server upserts `bot_installations` (platform `Discord`), and every command sets `last_active_at_utc`. Verify whether Discord's webhook events report an installation or removal; if they do, record it in the completion note as a follow-up.
6. Tests: signature check with a fixed key pair (valid, wrong signature, old timestamp); `PING`; limit and cache behaviour with fake commands and `FakeTimeProvider`; the deferred path of a slow handler; embed factory output; installation upsert. The Discord HTTP client sits behind an internal interface so tests need no connection.

**Acceptance.**
- [ ] No gateway connection is opened, and a request with an invalid signature is answered 401 without running a command.
- [ ] The 31st command of a server within one minute gets the limit message.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The commands (GRO-016 to GRO-021). Directory listings and verification (owner, GRO-022).

### GRO-016 Discord bot command `/price`

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:discord-bot-command-price
- Depends on: GRO-015, GRO-003, read-model:SearchQuery, read-model:ItemPageQuery, read-model:MarketplaceComparisonQuery, read-model:PriceHistoryQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/PriceCommand/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/PriceCommand/`
- Read first: playbook section 5.2 (table row `/price`, embed rules); `docs/07-data-model.md` section 7; decisions PROD-1 and DATA-3; this file, section "Conventions for every GRO task"

**Goal.** `/price item:` answers with the cross-market price of one item.

**Steps.**
1. `PriceCommand : IDiscordSlashCommand`, name `price`, one required text option `item`.
2. Resolve: `ISearchQuery` with the text, game `cs2`, limit 5; take the first document of type `Item`. None: ephemeral "No item found for "{text}"." Then `IItemPageQuery` and its default variant.
3. Reply: title = variant display name; page path = the item page; fields "Reference price (median of {n} marketplaces)", "7 day change", and "Lowest prices" with the 5 cheapest rows of `IMarketplaceComparisonQuery` ordered by total buyer price (PROD-1), each as marketplace name and price; image = `RenderSparkline` of 30 daily closes from `IPriceHistoryQuery`; `ObservedAtUtc` = the oldest observation time among the rows shown.
4. Marketplace names are plain text, never links (no affiliate links, convention 8).
5. Tests with fake queries: found, not found, an item with two marketplaces only, an item without history (no image).

**Acceptance.**
- [ ] The reply contains no URL other than the page path.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Option autocomplete. Variant selection (later, with `/compare`, playbook "double down").

### GRO-017 Discord bot command `/index`

- Phase: 2
- Size: S
- Model: fast
- Provides: feature:discord-bot-command-index
- Depends on: GRO-015, GRO-003, read-model:IndexListQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/IndexCommand/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/IndexCommand/`
- Read first: playbook section 5.2 (table row `/index`); this file, section "Conventions for every GRO task"

**Goal.** `/index name:` answers with the level of one index and a chart.

**Steps.**
1. `IndexCommand`, name `index`, one optional option `name` whose choices are the indexes of `IIndexListQuery` at start (value = slug, label = index name). The default index is the slug in the existing key `Distribution:PostTypes:DailyIndexClose:HeadlineIndexSlug` (`cs2-100`); this task adds no configuration fragment.
2. Reply: title = index name; page path `/indexes/{slug}/`; fields "Level" (two decimals; marked "indicative" when the value is not a final close), "Today" and "7 days" (changes computed from daily values as in GRO-010); image = `RenderLineChart` (`Landscape1200x675`, dark, 30 closes); `ObservedAtUtc` = time of the value.
3. Tests with fake queries: default index, chosen index, unknown slug (ephemeral "Unknown index.").

**Acceptance.**
- [ ] An intraday value is labelled "indicative" (playbook section 3.1).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index alerts (workstream ACC).

### GRO-018 Discord bot command `/movers`

- Phase: 2
- Size: S
- Model: fast
- Provides: feature:discord-bot-command-movers
- Depends on: GRO-015, read-model:MoversQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/MoversCommand/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/MoversCommand/`
- Read first: playbook section 5.2 (table row `/movers`); this file, section "Conventions for every GRO task"

**Goal.** `/movers` answers with the top 5 gainers and losers of the last 24 hours.

**Steps.**
1. `MoversCommand`, name `movers`, no options.
2. Reply: title "Movers, last 24 hours"; page path `/cs2/movers/gainers/`; two fields "Up" and "Down", each five lines of variant name, price and signed change from `IMoversQuery` (window `24-hours`); `ObservedAtUtc` = `calculated_at_utc` of the snapshot; no image. An empty snapshot gives the description "No movers yet."
3. Tests with fake queries: full lists, empty snapshot.

**Acceptance.**
- [ ] Each line shows price and percent formatted by `PostNumberFormatter`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Other windows.

### GRO-019 Discord bot command `/inventory`

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:discord-bot-command-inventory
- Depends on: GRO-015, feature:steam-inventory-fetch, contract:IInventoryFetchRequestService
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/InventoryCommand/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/InventoryCommand/`
- Read first: playbook sections 4 (loop 2, excluded column) and 5.2 (table row `/inventory`); `docs/02-product-specification.md` section 5.5; decision DATA-4; this file, section "Conventions for every GRO task"

**Goal.** `/inventory profile:` answers with the total value of a public Steam inventory and its three most valuable items.

**Steps.**
1. `InventoryCommand`, name `inventory`, one required option `profile` (the profile forms of product specification section 5.5). The reply is ephemeral and not cacheable.
2. Call `IInventoryFetchRequestService.RequestAsync(profileText, clientAddressHash, cancellationToken)` with the hash = SHA-256 of `discord:{UserIdentifier}`, and read the result through that service's own result contract, waiting at most 20 seconds. If the service lives in a project the Worker may not reference (architecture section 2.1), stop and report; do not copy its code and never call Steam from this folder.
3. Reply: title "Inventory value"; page path `/cs2/tools/inventory-value/`; fields "Total value", "Items priced" and "Top 3 items" (name and value); `ObservedAtUtc` = valuation time. Private or invalid profile: the service's message as ephemeral text plus "Set your Steam inventory to public and try again." No Steam name or identifier is echoed.
4. Tests with a fake service: success, private inventory, invalid profile, timeout ("Still working. Try again in a minute.").

**Acceptance.**
- [ ] The folder contains no HTTP call.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fetching and matching the inventory (workstream ACC). Saving a portfolio.

### GRO-020 Discord bot command `/alert`

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:discord-bot-command-alert
- Depends on: GRO-015, milestone:accounts, contract:IChannelLinkTokenRedeemer, read-model:SearchQuery, read-model:ItemPageQuery, job:AlertEvaluationJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/AlertCommand/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/AlertCommand/`
- Read first: playbook sections 4 (loop 1) and 5.2 (table row `/alert`); `docs/07-data-model.md` section 2.5 (`alerts`, `notification_channels`, `entitlements`); `docs/06-architecture.md` section 8 (keys `Plans:*`); this file, sections "Conventions for every GRO task" and "Capabilities requested from other workstreams"

**Goal.** `/alert item: below: above:` creates a price alert delivered by direct message for a user who linked a site account once.

**Steps.**
1. `AlertCommand`, name `alert`: required `item`; optional decimals `below` and `above` (at least one); optional `code`. Replies are ephemeral.
2. Linking: find a verified `notification_channels` row with `channel_type` = `Discord` and `address` = `discord-user:{UserIdentifier}`. None and no `code`: reply "Link your account first: open /account/settings/ on the site, choose Connect Discord bot, and run /alert again with the code." With `code`: call `IChannelLinkTokenRedeemer.RedeemAsync(Discord, code, address)`; null means "That code is not valid or has expired."
3. Limit: the user's plan is `entitlements.plan_name` (no row means `Free`); refuse when enabled alerts already equal `Plans:{PlanName}:MaximumAlerts` with "You have used all {n} alerts of your plan."
4. Resolve the item as in GRO-016 and insert one `alerts` row per given bound: `condition_type` `PriceBelow` or `PriceAbove`, `threshold_value`, the default variant, `marketplace_identifier` null, the channel row, `cooldown_minutes` 1440, enabled.
5. Reply: "Alert saved: {variant} below ${value}. {used} of {maximum} alerts used." with the page path `/account/alerts/`.
6. Tests (database fixture, fake redeemer): unlinked, bad code, good code, limit reached, both bounds create two rows, a non-positive bound is refused.

**Acceptance.**
- [ ] A sixth alert on the `Free` plan is refused.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Evaluating and delivering alerts, the link code page (workstream ACC).

### GRO-021 Discord bot commands `/subscribe`, `/unsubscribe`, `/help` and subscription delivery

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:discord-bot-subscriptions, job:DiscordSubscriptionDeliveryJob
- Depends on: GRO-015, GRO-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/Subscriptions/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/DiscordBot/Subscriptions/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionDiscordBotSubscriptions.json`
- Read first: playbook section 5.2 (table rows `/subscribe`, `/unsubscribe`, `/help`; platform rules); this file, sections "Conventions for every GRO task" and "Schema requested from DAT"

**Goal.** Server administrators can have the daily close, the movers or new releases posted in a channel of their server.

**Steps.**
1. `SubscribeCommand` (name `subscribe`, `RequiresManageServer` true): options `type` (choices `daily-close`, `movers`, `releases`, mapped to `DailyIndexClose`, `TopMovers`, `NewReleasePage`) and `channel`. Upsert a `bot_channel_subscriptions` row with `last_delivered_post_identifier` = the newest `Sent` Discord post of that type, so nothing old is delivered.
2. `UnsubscribeCommand` (same permission): options `type` and `channel`; deletes the row. `HelpCommand`: lists every registered command with its description and links to `/press/discord-bot/`.
3. `DiscordSubscriptionDeliveryJob`, `IntervalSeconds` 300: for each subscription select `distribution_posts` with channel `Discord`, the matching type, state `Sent`, identifier above `last_delivered_post_identifier` and `sent_at_utc` within 2 hours; post text, image and the link (source `discord-bot`) to the channel through the bot (permission Send Messages, Embed Links, Attach Files); store the identifier. A 403 or 404 from Discord deletes the subscription. The job respects `Distribution:Enabled` and the flag `DistributionPaused`.
4. Tests: subscribe twice keeps one row; delivery sends each post once; a post older than 2 hours is skipped but the pointer advances; 403 deletes; paused sends nothing.

**Acceptance.**
- [ ] Delivery reuses posts already sent to the own server, so the quality gate and rate rules of GRO-004 apply to subscribers too.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `/compare` and server leaderboards (playbook "double down", later task).

### GRO-022 Discord bot installation page and directory listing texts

- Phase: 2
- Size: S
- Model: fast
- Provides: content:discord-bot-page
- Depends on: GRO-016, GRO-017, GRO-018, GRO-019, GRO-020, GRO-021, content:style-guide, owner:discord-application
- Locks: none
- Owned paths: `content/press/discord-bot.md`, `content/press/_listings/`
- Read first: playbook section 5.2; `docs/08-data-sources-and-compliance.md` section 5; `content/README.md`; this file, section "Conventions for every GRO task" (items 8 and 12)

**Goal.** One page tells a server administrator what the bot does and how to add it, and the texts for the three bot directories are ready for the owner to paste.

**Steps.**
1. `content/press/discord-bot.md`: `title: Discord Bot for CS2 Prices and Indexes`, `slug: discord-bot`, `type: page`, `status: draft`. Sections: `## What it does`; `## Add it to your server` (the install link as `[[OWNER: Discord install link]]`); `## Commands` (the table of section 5.2, one line each); `## Permissions` (exactly Send Messages, Embed Links, Attach Files, Use Application Commands, and why each); `## Data and privacy` (stores server and channel identifiers for subscriptions, links an account only on request, reads no message content); `## Rules` (not available to servers whose purpose is gambling or case opening; removed on report); the sentence "Not affiliated with Valve."
2. `content/press/_listings/discord-bot-listing.md`: short description (at most 100 characters), long description (150 to 250 words), tag list, for top.gg, discordbotlist.com and the Discord App Directory; no price and no index value in the text.
3. `content/press/_listings/README.md`: when to list (after GRO-016 to GRO-021 are live), apply for developer verification at 60 servers (Verify the current threshold), 30 minutes a week for support.

**Acceptance.**
- [ ] The commands table has one row per command provided by GRO-016 to GRO-021.
- [ ] No typed price, no gambling site name, no Valve logo reference.

**Out of scope.** Rendering the page (`page:press`). Submitting listings (owner).

### GRO-023 Telegram bot: update loop, `/start`, `/link`, `/help`, `/price`, `/index`

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:telegram-bot, contract:ITelegramBotCommand
- Depends on: GRO-002, owner:telegram-bot-token, contract:IChannelLinkTokenRedeemer, read-model:SearchQuery, read-model:ItemPageQuery, read-model:IndexListQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/TelegramBot/Hosting/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/TelegramBot/Hosting/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionTelegramBot.json`
- Read first: playbook section 5.3; `docs/02-product-specification.md` section 6.3 (bullet "Channels"); this file, sections "Conventions for every GRO task" and "Capabilities requested from other workstreams"

**Goal.** The public Telegram bot answers commands. This service is the only reader of the bot's updates, so it also redeems the start token that connects a site account for alerts.

**Steps.**
1. Options: `Distribution:TelegramBot:Enabled` (false), `CommandsPerChatPerMinute` (20), `UnlinkedMaximumWatches` (2). Token: the existing key `Notifications:Channels:Telegram:BotToken`.
2. `ITelegramBotCommand`: `string Name { get; }`, `string Description { get; }`, `Task<TelegramReply> HandleAsync(TelegramCommandContext context, CancellationToken cancellationToken)`; `TelegramCommandContext(ChatIdentifier, ArgumentText)`; `TelegramReply(Text, PagePath)`.
3. `TelegramBotWebhookEndpointModule` (an `IEndpointModule`) maps `POST /webhooks/telegram/`, which receives the bot's updates (no long polling, because shared IIS hosting keeps no process running, TECH-4). A request whose header `X-Telegram-Bot-Api-Secret-Token` does not equal `Distribution:TelegramBot:WebhookSecret` (environment variable `Distribution__TelegramBot__WebhookSecret`) is answered 401. An update whose `update_id` is not above the setting `TelegramBotUpdateOffset` is ignored (Telegram repeats an update after an error), and the setting is raised after handling. `TelegramBotSetupJob` (`IBackgroundJob`, `RunAtStartup` true, `IntervalSeconds` 86400) calls `setWebhook` with that address and secret and `setMyCommands` with all registered commands (Verify both methods in the current Bot API documentation). Only private-chat messages starting with `/` are handled; everything else is ignored. Apply the per-chat limit. Upsert `bot_installations` (platform `Telegram`) and set `last_active_at_utc`. Replies go out with `sendMessage`; the tagged link (source `telegram-bot`) is appended when `PagePath` is set. The bot never writes first (convention 8).
4. Commands in this task: `/start` (with a token: as `/link`; without: the help text); `/link {token}` (calls `IChannelLinkTokenRedeemer.RedeemAsync(Telegram, token, chat identifier)`; replies "Account linked." or "That code is not valid or has expired."); `/help`; `/price {item}` (reference price, source count, 7 day change, observation time; resolved as in GRO-016); `/index {name}` (level, daily and weekly change; default `cs2-100`).
5. Tests with update fixtures and fake queries: each command; a group message is ignored; a request without the secret header is refused; a repeated `update_id` is ignored; the limit; the offset advances after a handler exception.

**Acceptance.**
- [ ] No code path sends a message to a chat that did not just send a command.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Alert delivery by Telegram (workstream ACC sender). `/watch`, `/list`, `/remove` (GRO-024).

### GRO-024 Telegram bot: `/watch`, `/list`, `/remove` and watch evaluation

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:telegram-bot-watches, job:TelegramWatchEvaluationJob
- Depends on: GRO-023, milestone:accounts, job:ReferencePriceJob, job:AlertEvaluationJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/TelegramBot/Watches/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/TelegramBot/Watches/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionTelegramBotWatches.json`
- Read first: playbook sections 4 (loop 1, excluded column) and 5.3; `docs/02-product-specification.md` section 6.3 (bullet "Wording"); `docs/07-data-model.md` section 2.5 (`alerts`); this file, section "Schema requested from DAT"

**Goal.** A Telegram user sets a price watch in one line. Linked users get real alerts within their plan limit; unlinked users get 2 watches evaluated here.

**Steps.**
1. `WatchCommandParser.TryParse(text)`: `{item text} < {number}` or `{item text} > {number}`, for example `AK-47 Redline < 20`; decimal point or comma; anything else fails with the usage line.
2. `/watch`: resolve the item (as GRO-016). Linked chat (verified `notification_channels` row, type `Telegram`, address = chat identifier): insert an `alerts` row as in GRO-020 with the plan limit. Unlinked: insert a `bot_watches` row, refused beyond `UnlinkedMaximumWatches` with "Link a free account with /link for 5 alerts."
3. `/list`: numbered list of the chat's alerts or watches with item, condition and current reference price. `/remove {number}`: deletes that entry.
4. `TelegramWatchEvaluationJob`, `IntervalSeconds` 300: for each `bot_watches` row compare `reference_prices.price`; when the condition holds and `last_triggered_at_utc` is null or older than 6 hours, send the Telegram wording of product specification section 6.3 with the tagged link and set the time. A 403 from Telegram (bot blocked) deletes the chat's watches.
5. Tests (database fixture): parser table of 10 inputs; third unlinked watch refused; linked watch creates an alert; evaluation triggers once per 6 hours; blocked chat cleanup.

**Acceptance.**
- [ ] A watch never sends more than one message per 6 hours.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Evaluation of `alerts` rows (workstream ACC).

### GRO-025 Newsletter provider integration

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:INewsletterProvider
- Depends on: GRO-002, owner:email-provider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Newsletter/Provider/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Newsletter/Provider/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionNewsletter.json`
- Read first: playbook section 4.2 (rules paragraph); decision PROD-9; `docs/08-data-sources-and-compliance.md` sections 8.1 and 9.1; `docs/05-monetisation-plan.md` section 9 (row "Financial-advice disclaimer"); this file, section "Conventions for every GRO task"

**Goal.** Marketing email is sent through the email provider behind one interface, with the legally required footer and unsubscribe headers built in one place.

**Steps.**
1. Options `Distribution:Newsletter`: `Enabled` (false), `Provider` (`Resend`), `ApiKey` (environment variable `Distribution__Newsletter__ApiKey`), `FromAddress` and `ReplyToAddress` (no default; required when enabled), `BatchSize` (100), `OperatorLine` (name and postal address of the operator, no default).
2. `INewsletterProvider`: `SendAsync(NewsletterEmail email)`, `SendBatchAsync(IReadOnlyList<NewsletterEmail> emails)` returning one `NewsletterSendResult(Succeeded, ProviderMessageIdentifier, Error, IsPermanentFailure)` per email, and `GetStatisticsAsync(tag)` returning delivered and unique-click counts or null. `NewsletterEmail(ToAddress, Subject, HtmlBody, TextBody, UnsubscribeUrl, Tag)`.
3. `ResendNewsletterProvider`: `POST https://api.resend.com/emails` and `/emails/batch` with bearer key. Every email carries the headers `List-Unsubscribe: <{UnsubscribeUrl}>` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click`. Verify the routes, the batch limit and whether a statistics route exists; when none exists `GetStatisticsAsync` returns null and the completion note says so.
4. `NewsletterLayoutRenderer.Render(title, sectionsHtml, sectionsText, unsubscribeUrl)`: HTML with inline styles and a plain-text twin; header with the wordmark as text; footer with `OperatorLine`, the unsubscribe link, the disclaimer sentence of the monetisation plan and "We sell no items and take no gambling money."; no remote image except chart files from `{SiteBaseUrl}/press/files/`.
5. Tests with fixtures: headers present; batch split at `BatchSize`; 429 transient, 422 permanent; layout contains the unsubscribe link in both bodies.

**Acceptance.**
- [ ] Every outgoing request in the tests carries both unsubscribe headers.
- [ ] The completion note records the verified provider limits.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Transactional email (workstream ACC). Who receives what (GRO-026, GRO-027).

### GRO-026 Newsletter sign-up hook with double opt-in

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:newsletter-double-opt-in, job:NewsletterConfirmationJob
- Depends on: GRO-025, feature:newsletter-sign-up-form
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Newsletter/Confirmation/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Newsletter/Confirmation/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionNewsletterConfirmation.json`
- Read first: playbook sections 4.1 (first sign-in, step 4) and 4.2 (rules paragraph); `docs/08-data-sources-and-compliance.md` section 8.1 (row "Email address for the newsletter"); this file, sections "Schema requested from DAT" and "Capabilities requested from other workstreams"

**Goal.** A sign-up made on the site becomes a subscription only after the person clicks the link in a confirmation email; nothing else is ever sent to an unconfirmed address.

**Steps.**
1. Fragment: `Jobs:NewsletterConfirmationJob:IntervalSeconds` 60, which in practice means every `/jobs/run` call, so a confirmation email leaves within about 5 minutes (TECH-4). Expiry and retention are read from the existing keys `Newsletter:ConfirmationExpiryHours` (72) and `Retention:NewsletterConsentProofDays` (730) of architecture section 8; the fragment does not repeat them.
2. `NewsletterConfirmationJob`:
   - for each `PendingConfirmation` row of list `Weekly` with `confirmation_sent_at_utc` null: create a 32-byte random token (Base64 URL form), store its SHA-256 as `confirmation_token_hash`, send one email through `INewsletterProvider` and set `confirmation_sent_at_utc` only on success. Subject "Confirm your subscription to The VEI Weekly". Body: one sentence on what is sent and how often (weekly, Sundays), the button link `{SiteBaseUrl}/account/newsletter/confirm/?token={token}`, the sentence "If you did not ask for this, ignore this email." The unsubscribe URL is `{SiteBaseUrl}/account/newsletter/unsubscribe/?token={token}` with the derived unsubscribe token of section "Schema requested from DAT", built by `NewsletterUnsubscribeTokenFactory` in this folder (the later newsletter tasks reuse it);
   - delete `PendingConfirmation` rows older than `Newsletter:ConfirmationExpiryHours`;
   - delete `Unsubscribed` rows whose `unsubscribed_at_utc` is older than `Retention:NewsletterConsentProofDays`.
3. `IConfirmedSubscriberReader.GetAsync(afterIdentifier, take)`: `Confirmed` rows of list `Weekly` ordered by identifier (used by GRO-027).
4. The wording of the consent sentence is confirmed against the legal review (playbook 4.2 "Verify"); record the result in the completion note.
5. Tests (database fixture, fake provider): one email per pending row; a failed send is retried next run; the stored value is the hash, never the token; expiry and retention deletes; `Unsubscribed`, `Bounced` and `PendingConfirmation` rows are never returned by the reader; the derived unsubscribe token hashes to the stored `unsubscribe_token_hash`.

**Acceptance.**
- [ ] No test or code path sends anything but the confirmation email to a `PendingConfirmation` address.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The form, the confirm and unsubscribe endpoints (workstream ACC). The welcome series of playbook 4.2, which are account emails (workstream ACC).

### GRO-027 Weekly market report generator

- Phase: 2
- Size: L
- Model: senior
- Provides: feature:newsletter-weekly-report, job:WeeklyMarketReportJob
- Depends on: GRO-003, GRO-005, GRO-026, GRO-032, milestone:accounts, read-model:IndexListQuery, read-model:IndexValuesQuery, read-model:MoversQuery, read-model:MarketCapitalisationQuery, contract:IWeeklyPersonalSummaryBuilder
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Newsletter/WeeklyReport/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Newsletter/WeeklyReport/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionNewsletterWeeklyReport.json`
- Read first: playbook section 4.2 (weekly market report, targets); `docs/02-product-specification.md` section 6.5; `docs/07-data-model.md` sections 2.4 and 2.5; this file, section "Schema requested from DAT"

**Goal.** "The VEI Weekly" is generated from the site's own data every Sunday, approved by the owner during the first 8 weeks, and sent to confirmed subscribers at 17:00. Built only after the weekly email demand test passed (EVD-3, `feature:validation-weekly-email-passed`). The personal block is not built here: it comes from `IWeeklyPersonalSummaryBuilder` (ACC-051).

**Steps.**
1. Fragment: `Jobs:WeeklyMarketReportJob:IntervalSeconds` 600; `Distribution:Newsletter:WeeklyReport`: `Enabled` (false), `DayOfWeek` (`Sunday`), `DraftAtUtc` (`15:00`), `SendAtUtc` (`17:00`), `RequireApproval` (true; the owner sets false after 8 issues), `ApprovalGraceMinutes` (120).
2. `WeeklyReportBuilder` builds the six sections of playbook 4.2 in order: (1) index levels and weekly change with a landscape chart of 30 daily closes drawn with `IChartImageRenderer` (`Landscape1200x675`, written to `{RootDirectory}/press/weekly-report-{year}-W{week}.png` so the email can load it from `/press/files/`; this task does not depend on the weekly recap post of GRO-014, which exists only if the social post test passed); (2) five gainers and five losers (`7-days`), each with its change and marketplace count as the one-line reason; (3) "What changed": `content_pages` of type `Update` published in the last 7 days, title and link; (4) statistic of the week, chosen by ISO week number modulo 3: share of priced variants with a positive `change_percent_7_days`, change of listed market capitalisation over the week, median `spread_percent` of variants with at least 3 marketplaces; (5) calendar: `IEventCalendar` events of the next 14 days; (6) personal block, per subscriber with a `user_identifier`: the HTML and text block that `IWeeklyPersonalSummaryBuilder.BuildManyAsync` (ACC-051) returns for the batch, rendered by its `WeeklyPersonalSummaryTextRenderer`; a null summary means no block. This task runs no query of its own on `portfolio_valuation_daily`, `alert_events` or watchlists. Subject: the pattern of product specification section 6.5, with the `SubjectFragment` of ACC-051 as the inventory part, and without it for subscribers without an account or without a summary.
3. `WeeklyMarketReportJob` on the configured weekday: at or after `DraftAtUtc` create the `newsletter_issues` row if absent (`Draft` when approval is required, else `Approved`) and send an approval request of kind `issue` with the text body; at or after `SendAtUtc` send an `Approved` issue to all confirmed subscribers in identifier order through `SendBatchAsync`, storing `last_sent_subscription_identifier` after each batch so a restart resumes without duplicates, then mark `Sent`; a `Draft` issue past `SendAtUtc` plus the grace period becomes `Cancelled`.
4. `IssueApprovalHandler : IApprovalHandler` (kind `issue`): `Draft` to `Approved` or `Cancelled`.
5. Two days after sending, store `delivered_count` and `unique_click_count` from `GetStatisticsAsync` when available. All links use source `newsletter`.
6. Tests (database fixture, fake provider, fake `IWeeklyPersonalSummaryBuilder`): section content from sample data; the builder is called once per batch, never once per subscriber; subscriber without account gets no personal block; resume after a simulated crash sends each address once; unapproved issue is cancelled; no email to `PendingConfirmation`, `Bounced` or `Unsubscribed`.

**Acceptance.**
- [ ] A test proves each confirmed subscriber receives exactly one email per issue across a recycle of the application in the middle of a step.
- [ ] With `RequireApproval` true nothing is sent without an approval.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The content of the personal block (ACC-051). Re-engagement emails (ACC-053). The sponsored block (GRO-056). A midweek edition (playbook "double down").

### GRO-028 Press page, logo files and naming rules

- Phase: 2
- Size: M
- Model: standard
- Provides: content:press-page
- Depends on: content:style-guide
- Locks: none
- Owned paths: `content/press/index.md`, `content/press/assets/`, `content/press/notes/`
- Read first: playbook sections 3.2 ("Cite this" text), 3.4 and 3.5 (template press note); `docs/02-product-specification.md` section 3.21 (row Press); `docs/09-interface-design-system.md` section 1.3; `docs/08-data-sources-and-compliance.md` section 5; `content/README.md`

**Goal.** The text of `/press/` and the downloadable brand files exist, so a journalist finds the description, the numbers, the charts, the citation rule and a contact in one place.

**Steps.**
1. `content/press/index.md`: `title: Press and Media Kit`, `slug: press`, `type: page`, `status: draft`. Sections in the order of playbook 3.4: `## About` (one paragraph, then the paste-ready sentence of item 1, word for word); `## Contact` (`[[OWNER: founder name]]`, `[[OWNER: photograph file]]`, `[[OWNER: press email address]]`, and the reply promise of item 2); `## Current index values` (one line per index with `{{index-value:<slug>}}`, `{{index-change:<slug>:24h}}` and `{{as-of}}` for the three slugs of convention 10); `## Charts` (links to the files of GRO-029 under `/press/files/`: per index, dark and light PNG and SVG); `## Logos and names`; `## How to cite` (the citation format of playbook 3.2 and the licence Creative Commons Attribution 4.0, decision PROD-6); `## Press notes` (newest first, links into `notes/`); `## For creators` and `## For researchers` (two sentences each; GRO-036 expands them).
2. No "As cited in" section is written; add an HTML comment saying it is added only after real citations exist (item 9).
3. `content/press/assets/`: `logo-mark.svg`, `logo-full-dark.svg`, `logo-full-light.svg` drawn from the brief of design section 1.3 (wordmark text converted to the Inter font family reference, colours from section 2.2), and `brand-usage.md` with: the three index names written exactly, "VEI" only inside index names, minimum size and clear space, "not affiliated with Valve", no use beside gambling brands.
4. `content/press/notes/README.md`: a press note is `content/press/notes/<yyyy-mm-dd>-<slug>.md`, copied from the template of GRO-030, published only by the owner.
5. Publication: the owner replaces the markers in review; the reviewer then sets `status: published`, `reviewer` and `reviewed` in the same pull request (PROD-7).

**Acceptance.**
- [ ] The sentence "Virtual Economy Index, an independent data site that sells no items and takes no money from gambling sites" appears once, unchanged.
- [ ] No typed index value or price; the three SVG files contain no Valve or Steam artwork.
- [ ] Every `[[OWNER: ...]]` marker is listed in the pull request description.

**Out of scope.** Rendering (`page:press`). Chart files (GRO-029). Journalist list (owner, never committed).

### GRO-029 Press kit chart downloads

- Phase: 2
- Size: S
- Model: fast
- Provides: job:PressKitChartJob
- Depends on: GRO-002, GRO-003, job:IndexDailyCloseJob, read-model:IndexListQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/PressKit/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/PressKit/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionPressKit.json`
- Read first: playbook section 3.4 (item 4); this file, section "Conventions for every GRO task"

**Goal.** Fresh, downloadable charts of every index exist each morning under stable file names for the press page.

**Steps.**
1. Fragment: `Jobs:PressKitChartJob:DailyAtUtc` `00:40`; `Distribution:PressKit:Enabled` (false), `IndexSlugs` (the three slugs of convention 10), `HistoryDays` (365).
2. `PressKitChartJob`: for each slug read the daily closes and render `Press1600x900` in themes `Dark` and `Light` as PNG and as SVG. Write to `{RootDirectory}/press/{slug}-{dark|light}.png` and `.svg` by writing a temporary file and renaming it, so a reader never sees half a file. Also write `{RootDirectory}/press/last-updated.txt` with the close date.
3. An index with fewer than 30 closes is skipped and logged (product specification section 3.14 gate).
4. Tests with fake queries and a temporary directory: 4 files per index; file names; an index with 10 closes writes nothing; a second run overwrites.

**Acceptance.**
- [ ] File names are stable across runs (no date in the name).
- [ ] The completion note asks workstream OPS for a persistent volume at `Distribution:Storage:RootDirectory` and names `page:press` as the server of `/press/files/`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Serving the files. Custom charts for creators (owner, GRO-036).

### GRO-030 Rapid-response kit: templates and checklist

- Phase: 2
- Size: S
- Model: fast
- Provides: content:rapid-response-kit
- Depends on: content:style-guide, content:release-templates
- Locks: none
- Owned paths: `content/press/_rapid-response/`
- Read first: playbook sections 3.5 and 11 (checklist); `content/updates/_templates/README.md`; this file, section "Conventions for every GRO task" (items 8 and 12)

**Goal.** On a game-update day the owner opens one folder and finds every text to fill in and every step to take, in order.

**Steps.**
1. `press-note.md.template`: the template press note of section 3.5, word for word, with its placeholders in braces; a comment states the limit of 120 words and that the chart is attached and linked.
2. `chart-post.md.template`: the template chart post of section 3.5, word for word.
3. `journalist-email.md.template`: a personal covering line plus the press note; a comment states "never sent automatically; the owner sends each email personally".
4. `checklist.md`: first the timeline table of section 3.5 (time after trigger, automation, owner), then the nine numbered steps of section 11 as tick boxes, each naming where the thing is done (`/event on` in the control chat, the update page template of `content:release-templates`, the subreddit rules of playbook 6.1, `#game-updates`, `docs/growth-log.md`).
5. `rehearsal.md`: a 60-minute dry run with the October 2025 event: fill the three templates from archived figures marked as rehearsal, time each step, write the times into the growth log. To be done once before the post generator goes live (playbook section 14, month 3).
6. `README.md`: the folder is working material and is never published.

**Acceptance.**
- [ ] The two playbook templates are reproduced without change of wording.
- [ ] `checklist.md` has exactly nine numbered steps after the timeline.
- [ ] No file in the folder has front matter with `status: published`.

**Out of scope.** The automation (GRO-031). The journalist list (owner, outside the repository).

### GRO-031 Event response: chart post and press note draft

- Phase: 2
- Size: M
- Model: standard
- Provides: job:EventResponseJob
- Depends on: GRO-003, GRO-005, GRO-010, GRO-030, job:IndexCalculationJob, read-model:IndexValuesQuery, read-model:MoversQuery, read-model:MarketCapitalisationQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/EventResponse/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/EventResponse/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionEventResponse.json`
- Read first: playbook section 3.5; this file, section "Conventions for every GRO task"

**Goal.** During event mode the chart post and a filled-in press note draft are ready without the owner being awake; the post goes out alone only when the move is confirmed.

**Steps.**
1. Fragment: `Jobs:EventResponseJob:IntervalSeconds` 300; `Distribution:EventResponse`: `Enabled` (false), `IndexSlug` (`cs2-100`), `TriggerChangePercent` (4), `TriggerWindowHours` (6), `DurationHours` (24).
2. Start: event mode is on when setting `EventMode` is `true` (set by `/event on` or by the update monitor of another workstream). The job also sets it, with `EventModeStartedAtUtc`, when the latest indicative value differs from any value in the trigger window by more than the trigger percent, and tells the owner through `IOwnerMessenger`. It clears both settings after `DurationHours`.
3. Once per event (deduplication key `event-chart:{start:yyyyMMddHH}`), 30 minutes after the start: render a 48-hour chart with the marker at the start time; build the chart post text from the embedded copy of `chart-post.md.template` (biggest falls = positions 1 to 3 of the 24-hour losers); plan it as type `EventChart` on all four channels. It is `Draft` only when two consecutive runs measured a change beyond the trigger and `IndexCloseQualityGate` (coverage and marketplace rules) passes; otherwise `Held` with reason `UnconfirmedMove`.
4. 60 minutes after the start: fill the embedded `press-note.md.template` with every number, leave the two quotable sentences as the placeholders, and send it to the owner as a document. Never send it anywhere else.
5. Tests with `FakeTimeProvider`: trigger by setting and by movement; one post per event; held when the second measurement falls back; the document goes only to the owner messenger; mode ends after 24 hours.

**Acceptance.**
- [ ] No code in the folder sends email.
- [ ] The templates are embedded copies whose text equals the files of GRO-030 (a test compares them when the content folder is present).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Steam news monitor and the draft update page (workstreams ING and SEO). Posting to Reddit (owner).

### GRO-032 Event calendar data file, reader and procedure

- Phase: 2
- Size: S
- Model: fast
- Provides: content:event-calendar, contract:IEventCalendar
- Depends on: GRO-002, content:style-guide
- Locks: none
- Owned paths: `content/press/_data/`, `site/src/VirtualEconomyIndex.Worker/Distribution/EventCalendar/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/EventCalendar/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionEventCalendar.json`
- Read first: playbook section 11; this file, section "Conventions for every GRO task"

**Goal.** Upcoming events live in one data file with a written procedure, and worker code can read them for the weekly email and the studies.

**Steps.**
1. `content/press/_data/event-calendar.json`: `{ "events": [] }`. Each event: `slug`, `name`, `eventType` (`NewCase`, `RuleChange`, `StickerCapsule`, `SteamSale`, `Tournament`, `Regulation`), `gameSlug`, `startDate`, `endDate` (optional), `urlPath` (optional, the permanent page), `sourceUrl`, `isConfirmed`. The file starts empty: the agent adds no event, because dates must come from official sources.
2. `content/press/_data/README.md`: the procedure. Who adds an event and when (tournament capsule hubs 14 days before, Steam sales 7 days before, regulation by hand); dates only from the organiser's or publisher's own announcement, linked in `sourceUrl`; one permanent `urlPath` per event; past events are never deleted; the table of recurring event types and their page templates from section 11; one worked example entry shown as text.
3. `IEventCalendar.GetAsync(fromDate, toDate)` and `JsonFileEventCalendar` reading `Distribution:EventCalendar:FilePath` (default `content/press/_data/event-calendar.json`, relative to the content root), cached 600 seconds; a missing or invalid file returns an empty list and logs a warning.
4. Tests: valid file, date filtering, unknown `eventType` rejected, missing file, and one test that parses the committed file when the content folder is present.

**Acceptance.**
- [ ] The committed JSON file parses and contains no event.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The public calendar page `/cs2/updates/` (workstream WEB). Event page templates (`content:release-templates`).

### GRO-033 Outreach template documents

- Phase: 2
- Size: S
- Model: fast
- Provides: content:outreach-templates
- Depends on: content:style-guide
- Locks: none
- Owned paths: `content/press/_outreach/`
- Read first: playbook sections 3.6, 3.7, 7.2 (outreach template) and 10; decision POS-5; this file, section "Conventions for every GRO task" (items 8 and 12)

**Goal.** Every message the owner sends by hand has a ready template with its rules, so outreach stays consistent and never touches gambling businesses.

**Steps.**
1. One file per template, text word for word from the playbook with placeholders in braces: `creator-outreach.md.template` (section 7.2), `marketplace-link-request.md.template`, `wiki-embed-offer.md.template` and `tournament-widget-offer.md.template` (section 10).
2. `journalist-request-reply.md.template`: the reply form of section 3.7: at most 150 words, one dated figure, the source page, the paste-ready description of the site.
3. `journalist-list-procedure.md`: the steps, columns and rules of section 3.6; states that the list is a private spreadsheet, holds only public professional details and is never committed.
4. `README.md`: rules for all templates: sent personally by the owner, never by automation; no outreach to businesses whose main activity is case opening or betting; the stop conditions of each channel (30 unanswered creator emails; two unanswered follow-ups per partner; 6 months without an accepted journalist reply); record each batch in `docs/growth-log.md`.

**Acceptance.**
- [ ] The four playbook templates are reproduced without change of wording.
- [ ] No file contains a real person's name or contact detail.

**Out of scope.** Sending anything. The permission email itself (`owner:marketplace-permission-emails`).

### GRO-034 First-party returning-visitor measurement

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IReturningVisitorShareCalculator
- Depends on: GRO-002, feature:visit-measurement-beacon, feature:page-view-counter
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/VisitMeasurement/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/VisitMeasurement/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionVisitMeasurement.json`
- Read first: playbook section 16 (row "Returning visitor share"); decisions HOST-2 and HOST-7; this file, sections "Schema requested from DAT" and "Capabilities requested from other workstreams"

**Goal.** The returning visitor share is computed from first-party counters and the first-party page-view total (`AllPageViews`, HOST-7), without cookies or visitor identifiers.

**Steps.**
1. `VisitSourceKeys.cs`: constants `Email`, `Alert`, `Extension`, `Bot`, `WebPush`, `SignedIn`, `AllPageViews`. `VisitSourceClassifier.md` in the folder documents, for the beacon's author, the rule: the first match wins, in this order: `utm_source` `newsletter` gives `Email`; `alert` gives `Alert`; `extension` gives `Extension`; `discord-bot` or `telegram-bot` gives `Bot`; `web-push` gives `WebPush`; a signed-in session gives `SignedIn`; otherwise nothing is counted.
2. No import job: the denominator is the `AllPageViews` key that the page-view counter of workstream WEB already writes to `visit_counters` (architecture section 9.7). Option `Distribution:VisitMeasurement:Enabled` (false).
3. `IReturningVisitorShareCalculator.CalculateAsync(weekStartDate)`: sum of the six returning keys over the 7 days divided by the sum of `AllPageViews`; null when the denominator is 0; capped at 1.
4. Tests: calculator table (normal, zero total, more returning than total) on rows inserted into `visit_counters`.

**Acceptance.**
- [ ] No table or log written here contains an address, cookie value or user identifier.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The beacon endpoint and script (workstream WEB).

### GRO-035 Weekly growth dashboard report

- Phase: 2
- Size: M
- Model: standard
- Provides: job:GrowthDashboardReportJob
- Depends on: GRO-005, GRO-034, table:growth-and-distribution, milestone:accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/GrowthDashboard/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/GrowthDashboard/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionGrowthDashboard.json`
- Read first: playbook section 16; `docs/07-data-model.md` section 2.5; this file, section "Schema requested from DAT"

**Goal.** Every Monday at 06:00 the ten indicators of playbook section 16 are stored with their targets and review signals, and the owner gets the summary by Telegram. The account page that shows the 12-week trend reads the same rows.

**Steps.**
1. Fragment: `Jobs:GrowthDashboardReportJob:DailyAtUtc` `06:00`; `Distribution:GrowthDashboard`: `Enabled` (false), `DayOfWeek` (`Monday`), `StartDate` (first day of phase 0, no default), `Targets:{IndicatorKey}:Month6` and `Month12` with the values of the section 16 table.
2. Indicator keys and sources. Calculated: `ReturningVisitorShare` (GRO-034); `AlertSubscribers` (distinct users with an enabled alert); `InventoriesTracked` (distinct portfolios with a `portfolio_valuation_daily` row in 7 days); `NewsletterSubscribers` (`Confirmed` rows); `NewsletterClickRate` (unique clicks divided by delivered of the latest sent issue); `DiscordServers` (`bot_installations`, not removed); `TelegramBotUsers` (active in 30 days); `TotalVisits` (`AllPageViews`, 28 days). Manual, entered by the owner: `ExtensionWeeklyActiveUsers`, `ReferringDomains`, `IndexCitations`, `LiveEmbeds`. Every calculated key is read from its table only, so this task does not wait for the bots or the weekly email; an indicator whose feature was not built, because its demand test did not pass (EVD-3), has the value 0 or null.
3. `GrowthDashboardReportJob` writes one `growth_indicator_snapshots` row per key for the week starting that Monday. `target_value` is the linear path from 0 at `StartDate` to `Month6` and on to `Month12`. `review_signal`: `Stop` when the value was below half the target in each of the last 4 weeks, `DoubleDown` when above 150 percent in each, else `None`. Manual keys keep the owner's value and are created empty when absent.
4. `IndicatorCommand : IControlBotCommand` (GRO-005), name `indicator`: `/indicator {key} {value}` writes a manual value for the current week and answers with the stored line; an unknown key answers with the list of manual keys.
5. Send the owner one message listing each indicator, value, target and signal.
6. Tests (database fixture): each calculated key from sample data; target interpolation at months 3, 6 and 9; both signals; manual entry; Tuesday does nothing.

**Acceptance.**
- [ ] Twelve keys exist per week, eight calculated and four manual.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The dashboard page under `/account/` (workstream ACC). The growth log file (owner).

### GRO-036 Creator data programme materials

- Phase: 3
- Size: S
- Model: fast
- Provides: content:creator-programme
- Depends on: GRO-028, GRO-033, feature:api-indexes
- Locks: none
- Owned paths: `content/press/index.md`, `content/press/_creators/`
- Read first: playbook sections 7.2, 9 (free API tier, researchers) and 3.9 (embargo); decision POS-5; `content/README.md`

**Goal.** Creators and researchers find the offer on the press page, and the owner has the working rules for charts on request and embargoed studies.

**Steps.**
1. In `content/press/index.md` replace only the bodies of `## For creators` and `## For researchers`. Creators: charts are free with the on-screen credit "Data: virtualeconomyindex.com"; where to find "This week's data" (`/statistics/this-week/`); custom charts within 48 hours for channels above 10,000 subscribers, requested through the press contact; early access to studies; "No payment either way." Researchers: the free API tier and its attribution rule, the extended tier for university addresses on request, the open dataset, and the citation string of playbook 3.2.
2. `content/press/_creators/programme-rules.md`: who is approached (10,000 to 200,000 subscribers for embargoes), who is not (channels mainly sponsored by case opening: they may use public data under the licence but are not approached, featured or given early access), the embargo terms (48 hours for creators, 5 working days for one outlet), the target and stop rule of section 7.2.
3. `content/press/_creators/custom-chart-procedure.md`: the request log columns (date, channel, request, delivered, used), the 48-hour promise, charts come only from site data and carry the domain, no item art.
4. Set `status: draft` again on the page so the change is reviewed before publication.

**Acceptance.**
- [ ] Only the two named sections of `index.md` differ in the pull request.
- [ ] No sponsorship offer and no gambling brand appears.

**Out of scope.** Presentation mode and `/statistics/this-week/` (workstream WEB). The stream overlay (GRO-055). Sending outreach (owner).

### GRO-037 Extension 1.0: manifest, icons, build script

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:browser-extension-scaffold
- Depends on: none
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/README.md`, `extension/LICENSE`, `extension/build.sh`, `extension/icons/`, `extension/tests/manifest.test.mjs`, `extension/.gitignore`
- Read first: playbook section 8; `docs/08-data-sources-and-compliance.md` section 5.1; `docs/09-interface-design-system.md` section 1.3; this file, section "Conventions for every GRO task" (items 8 and 11)

**Goal.** A loadable, empty Manifest V3 extension with exactly the permissions the playbook allows, a build script for three stores and a public statement of what it never does.

**Steps.**
1. `manifest.json`: `manifest_version` 3; `name` "Virtual Economy Index: prices and index overlay" (the playbook name contains "Steam Market"; compliance section 5.1 forbids third-party names in the extension name, so the name of the marketplace appears only in the description); `description` = the short description of section 8; `version` `1.0.0`; `permissions` `["storage"]`; `host_permissions` exactly `https://steamcommunity.com/market/*`, `https://steamcommunity.com/id/*/inventory*`, `https://steamcommunity.com/profiles/*/inventory*`, `https://virtualeconomyindex.com/api/*`; `icons`; `browser_specific_settings.gecko.id` `extension@virtualeconomyindex.com`. No `content_scripts`, `background` or `action` yet (GRO-038 to GRO-040 add them).
2. `icons/icon-16.png`, `-32`, `-48`, `-128` rendered from the mark of design section 1.3 with `rsvg-convert`, plus the source `icon.svg`.
3. `build.sh` (`set -euo pipefail`): copies the extension without `tests/`, `tools/`, `store/` and `dist/` and writes `dist/virtual-economy-index-{version}-chrome.zip`, `-firefox.zip` and `-edge.zip` with sorted entries and fixed timestamps so the archive is reproducible. `dist/` is ignored by Git.
4. `README.md`: what the extension shows; the list "never": reads no Steam cookies or session data, never buys, sells, lists or accepts trades, loads no remote code, no advertising, no affiliate links; how to load it unpacked; how to run the tests. `LICENSE`: the MIT licence text (the source is public, section 8).
5. `tests/manifest.test.mjs`: permissions and host permissions equal the lists above exactly; no `cookies`, `tabs`, `webRequest` or `scripting` permission; the name contains neither "Steam" nor "Valve".

**Acceptance.**
- [ ] `node --test extension/tests/` passes.
- [ ] `sh extension/build.sh` run twice gives byte-identical archives.

**Out of scope.** All behaviour (GRO-038 to GRO-040). Store material (GRO-041).

### GRO-038 Extension 1.0: API client, cache, remote disable flag, toolbar pop-up

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:browser-extension-api-client
- Depends on: GRO-037, feature:api-search, feature:api-items, feature:api-history, feature:api-indexes, feature:api-extension-status
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/background/`, `extension/popup/`, `extension/shared/`, `extension/tests/background/`
- Read first: playbook section 8; `docs/06-architecture.md` section 6; decision DATA-3; this file, sections "Conventions for every GRO task" and "Capabilities requested from other workstreams"

**Goal.** One background module is the only code that talks to the public API. It caches hard, honours the remote disable flag, and feeds the toolbar pop-up with today's index close.

**Steps.**
1. Add to the manifest: `background.service_worker` `background/service-worker.js` with `type` `module`; `action.default_popup` `popup/popup.html`.
2. `background/api-client.js`: `fetch` to `https://virtualeconomyindex.com/api/` only, with the header `X-Client: virtual-economy-index-extension/{version}` and no key. Functions: `getStatus()` (`/api/extension/v1/status`), `findItem(marketHashName)` (the search route documented in `/api/openapi/v1.json`; accept only a result whose name equals the market hash name), `getItem`, `getDailyHistory` (90 days), `getIndexConstituents`, `getIndex`. Routes are those of architecture section 6. Status 429 yields `{ status: "rateLimited" }`; a network error yields `{ status: "unavailable" }`.
3. `background/cache.js` on `chrome.storage.local`, time to live per kind: status 1 hour, name to slug 30 days, item 5 minutes, history 6 hours, constituents 24 hours, index 15 minutes.
4. `background/service-worker.js`: message handlers `getItemSummary` (reference price, source count, observation time, 30 daily closes, position of the current price within the available history as a percentile, index memberships, page URL with the extension link tags) and `getIndexClose`. When the status says `isEnabled` false or the version is below `minimumVersion`, every handler returns `{ status: "disabled" }`.
5. `shared/percentile.js`, `shared/format.js` (formats of product specification section 2.2) as pure modules.
6. `popup/`: the index name, last close, daily change and "as of" time, a link to the index page, and the text "Not affiliated with Valve". No script from outside the package.
7. Tests (`node --test`, `fetch` and `chrome.storage` replaced by fakes): cache hit avoids `fetch`; expiry; disabled flag; 429 mapping; percentile table.

**Acceptance.**
- [ ] Every `fetch` call goes to `https://virtualeconomyindex.com/api/`.
- [ ] The completion note states the measured number of API calls for a first and a repeated item view, against the keyless limit of architecture section 6 (30 per hour per address).
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Anything on Steam pages (GRO-039, GRO-040). Signed-in features (GRO-043).

### GRO-039 Extension 1.0: Steam Market item page content script

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:browser-extension-market-overlay
- Depends on: GRO-038
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/content/selectors.js`, `extension/content/overlay.js`, `extension/content/overlay.css`, `extension/content/market-listing.js`, `extension/tests/content/market-listing.test.mjs`, `extension/tests/fixtures/market-listing.html`, `extension/tests/manual-checklist.md`
- Read first: playbook section 8 (release 1.0, permissions, policy risks); decision DATA-4; this file, section "Conventions for every GRO task"

**Goal.** On a Counter-Strike 2 item page of the Steam Community Market a small panel shows the cross-market reference price, a sparkline, the history percentile, index membership and a link to the full history.

**Steps.**
1. Manifest: one `content_scripts` entry matching `https://steamcommunity.com/market/listings/730/*` with `js` `content/selectors.js`, `content/overlay.js`, `content/market-listing.js` (classic scripts sharing the object `globalThis.virtualEconomyIndexExtension`) and `css` `content/overlay.css`, `run_at` `document_idle`.
2. `selectors.js`: every selector for Steam pages in this one file, each with a comment saying what it finds.
3. `market-listing.js`: take the market hash name from the URL path (`decodeURIComponent` of the segment after `/730/`), never from page scripts; send `getItemSummary`; pass the answer to the overlay.
4. `overlay.js`: build the panel inside a closed shadow root, with `textContent` only (never `innerHTML`): "Reference price {price} from {n} marketplaces, observed {time}", an inline SVG sparkline of 30 closes, "{p}th percentile of the last {days} days", index names, the link "Full history on Virtual Economy Index", and "Not affiliated with Valve". States `disabled`, `rateLimited`, `unavailable` and "not tracked" each show one quiet line or nothing.
5. The script reads no cookie, no `g_sessionID`, no wallet or account element, injects nothing into the page's script context, and changes no Steam control.
6. Tests: hash name parsing for 8 URLs (spaces, `|`, `™`, `★`, parentheses); the panel text builder for each state; a test that every selector in `selectors.js` occurs in the saved fixture page. `manual-checklist.md`: 10 checks to run in Chrome, Firefox and Edge before a release.

**Acceptance.**
- [ ] `grep` finds no `innerHTML`, `document.cookie`, `eval` or remote script URL under `extension/content/`.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Inventory pages (GRO-040). Other games (GRO-054).

### GRO-040 Extension 1.0: Steam inventory page content script

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:browser-extension-inventory-overlay
- Depends on: GRO-039
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/content/selectors.js`, `extension/content/inventory.js`, `extension/tests/content/inventory.test.mjs`, `extension/tests/fixtures/inventory.html`
- Read first: playbook section 8; playbook section 4 (loop 2, excluded column); this file, section "Conventions for every GRO task"

**Goal.** On a Steam inventory page the same panel appears for the Counter-Strike 2 item the visitor has selected.

**Steps.**
1. Manifest: a second `content_scripts` entry matching `https://steamcommunity.com/id/*/inventory*` and `https://steamcommunity.com/profiles/*/inventory*` with `selectors.js`, `overlay.js`, `inventory.js` and the style sheet.
2. Add the inventory selectors to `selectors.js` (selected item name, item information panel, application marker).
3. `inventory.js`: act only when the selected application is 730. Watch the item information panel with one `MutationObserver`; when the visible item name changes, wait 400 milliseconds, then request `getItemSummary` for the market hash name shown and render the panel under the item information. One request per selection; never a request per inventory tile (the keyless API limit is 30 per hour).
4. The script never reads the inventory list as a whole, the owner's identity, trade or wallet elements.
5. Tests: the debounce (three quick selections give one request); a non-730 context does nothing; selectors occur in the fixture.

**Acceptance.**
- [ ] A test proves at most one `getItemSummary` message per selected item.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Total inventory value and sync (GRO-053).

### GRO-041 Extension 1.0: store listing assets

- Phase: 3
- Size: S
- Model: fast
- Provides: content:extension-store-listing
- Depends on: GRO-040, content:legal-pages-published
- Locks: none
- Owned paths: `extension/store/listing.md`, `extension/store/data-use-answers.md`, `extension/store/images/`, `extension/store/screenshots/README.md`
- Read first: playbook section 8 (store listing, policy risks); `docs/08-data-sources-and-compliance.md` sections 5.1 and 5.2; `docs/tasks/OWN-owner-actions.md` task OWN-028

**Goal.** Everything the three stores ask for is written and drawn, so the owner only uploads.

**Steps.**
1. `listing.md`: name (as in the manifest); short description (section 8, word for word); long description of 150 to 250 words covering what is shown, where the data comes from, the "never" list of the extension README and "Not affiliated with Valve"; the single purpose statement ("Shows cross-market price and index data from virtualeconomyindex.com on Steam Community Market and inventory pages"); a justification line per permission and host permission; links to `/legal/privacy/` and the public source; category "Shopping" or the nearest each store offers.
2. `data-use-answers.md`: the truthful answers for the Chrome Web Store, Firefox Add-ons and Microsoft Edge Add-ons questionnaires: no personal data collected, no Steam cookies or session data read, no remote code, the only network host is the project's own API.
3. `images/`: promotional tile 440 by 280 and marquee 1400 by 560 as SVG and PNG, dark canvas, logo mark, the line "Cross-market prices and index data", no Valve or Steam artwork and no item art.
4. `screenshots/README.md`: how the owner captures 3 screenshots at 1280 by 800 from the manual checklist pages (market item page, inventory page, pop-up), and that Steam page content in a screenshot must show no account name.

**Acceptance.**
- [ ] The name in `listing.md` equals `manifest.json`.
- [ ] The two PNG files have the stated pixel sizes.

**Out of scope.** Uploading (owner). Building the package (GRO-042).

### GRO-042 Extension 1.0: release package and store submission

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:browser-extension-1-0
- Depends on: GRO-041, owner:browser-extension-store-accounts, feature:api-extension-status, milestone:production-live
- Locks: none
- Owned paths: `extension/CHANGELOG.md`, `extension/store/release-1.0.0.md`
- Read first: playbook section 8; `docs/tasks/OWN-owner-actions.md` task OWN-028; `extension/tests/manual-checklist.md`

**Goal.** Release 1.0.0 is packaged, checked and handed to the owner for submission to the three stores.

**Steps.**
1. Run `node --test extension/tests/` and `sh extension/build.sh`. Confirm against production that `/extension/v1/status` answers and that setting the flag off makes the panel disappear (record the check).
2. Work through `manual-checklist.md` in Chrome, Firefox and Edge with the unpacked build and record each result.
3. `CHANGELOG.md`: entry `1.0.0` with the features of release 1.0.
4. `store/release-1.0.0.md`: the SHA-256 of each archive, the checklist results, which listing text and images to use, the review-time warning (allow 2 weeks) and the hand-over line for the owner (OWN-028 step 4).
5. After the owner has submitted, add the three listing addresses and review states to the completion note.

**Acceptance.**
- [ ] The three archives exist under `extension/dist/` and their hashes match the release note.
- [ ] The completion note lists the store review state for each store.

**Out of scope.** Paid install tests (playbook section 13, owner). Automated publishing credentials (only on a later request to the owner).

### GRO-043 Extension 1.1: "Add alert" and "Add to watchlist" buttons

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:browser-extension-1-1
- Depends on: GRO-042, feature:alerts-email, feature:watchlist
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/content/overlay.js`, `extension/content/overlay.css`, `extension/tests/content/actions.test.mjs`, `extension/CHANGELOG.md`, `extension/store/release-1.1.0.md`
- Read first: playbook section 8 (release 1.1); this file, section "Conventions for every GRO task"

**Goal.** The panel gains two buttons that take the visitor to the site with the item preselected, so the extension creates alerts and watchlist entries without holding any credential.

**Steps.**
1. In `overlay.js` add two links styled as buttons below the panel: "Add alert" to `{item page URL}?action=add-alert` and "Add to watchlist" to `{item page URL}?action=watch`, both with the extension link tags and `target="_blank"` with `rel="noopener"`. The site handles sign-in and the action; the extension stores no session, key or token.
2. Bump the version to `1.1.0`; add the change log entry and `release-1.1.0.md` in the form of GRO-042.
3. Record in the completion note, under "Follow-up needed", that the item page must honour the two `action` values (workstream ACC or WEB) before submission.
4. Tests: both URLs for an item with special characters; no new permission in the manifest.

**Acceptance.**
- [ ] `manifest.json` permissions are unchanged from 1.0.0.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Creating alerts through the API from inside the extension.

### GRO-044 Extension selector check tool

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:browser-extension-selector-check
- Depends on: GRO-040
- Locks: none
- Owned paths: `extension/tools/`, `extension/tests/tools/`
- Read first: playbook section 8 (policy risks); decision DATA-4; this file, section "Conventions for every GRO task"

**Goal.** A daily check tells the owner when Valve changes the page structure, before users notice a missing panel.

**Steps.**
1. `extension/tools/check-selectors.mjs` (Node.js, no packages): read the identifiers and class names from `content/selectors.js`; with `--file {path}` check a saved page, with `--url {address}` fetch one public market listing page once, with the User-Agent of convention 6; print each selector as found or missing; exit code 1 when any is missing.
2. Default address: the public listing of one high-volume item, set in `extension/tools/check-selectors.config.json` (`url`, `timeoutSeconds` 20). The tool makes exactly one request per run; inventory selectors are checked only against the saved fixture, because inventory pages need a profile.
3. `extension/tools/README.md`: how to run it, and the request to workstream OPS for a scheduled workflow that runs it once a day and reports a failure (record it under "Follow-up needed").
4. Tests run only with `--file` against the two fixtures: all found; one selector removed from a copy gives exit code 1.

**Acceptance.**
- [ ] No test makes a network request.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** The workflow file (workstream OPS). Fixing selectors (a new task when the check fails).

### GRO-045 Study pipeline and study 1: what a game update does to prices (coarse)

- Phase: 3
- Size: L
- Model: senior
- Provides: contract:IStudy, job:StudyRunnerJob, feature:study-update-event-study
- Depends on: GRO-002, GRO-003, GRO-032, milestone:phase-1-live, read-model:IndexValuesQuery, job:ContentMetadataImportJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/Shared/`, `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/UpdateEventStudy/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/Shared/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/UpdateEventStudy/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionStudies.json`
- Read first: playbook section 3.8; decisions DATA-5 and PROD-6; `docs/02-product-specification.md` section 3.15; this file, section "Conventions for every GRO task"

**Goal.** The shared study pipeline exists and produces the data of study 1, "What a game update does to prices: an event study of every Counter-Strike 2 update since launch". This task is coarse and may be split by the agent's lead into pipeline and study.

**Steps.**
1. `Studies/Shared/`: `IStudy` (`string Slug { get; }`, `Task<StudyResult> RunAsync(CancellationToken cancellationToken)`); `StudyResult(Columns, Rows, Figures, ChartRequest, MethodText)`; `StudyOutputWriter` writing `{RootDirectory}/studies/{slug}/{slug}.csv`, `figures.json` (key, value, as-of date), `chart.png` and `method.txt` by temporary file and rename; `StudyRunnerJob` (`DailyAtUtc` `02:30`) running every registered study whose `Distribution:Studies:{Slug}:Enabled` is true. The fragment lists all eight slugs of GRO-045 to GRO-052 with `Enabled` false, so later study tasks need no fragment.
2. Study 1, slug `update-event-study`: events are `content_pages` of type `Update` (`published_on`) plus `RuleChange` and `NewCase` entries of the event calendar. For each event and each configured index take daily closes from 7 days before to 30 days after; output one row per event and index with the change after 1, 7 and 30 days and the largest drawdown; figures: median and worst 7-day change, count of events.
3. Only derived data is written; no marketplace's raw prices (DATA-5).
4. Tests: writer round trip; study on fixture series with one event; runner skips disabled studies.

**Acceptance.**
- [ ] The CSV header and `figures.json` keys are documented in `method.txt`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The article and statistics page text (a later CNT task). Serving the files (`page:press`, workstream WEB). Reddit and newsletter reuse (owner, GRO-027).

### GRO-046 Study 2: the real expected return of every case (coarse)

- Phase: 3
- Size: L
- Model: standard
- Provides: feature:study-case-expected-return
- Depends on: GRO-045, job:ContainerValuationJob, calculator:CaseExpectedValue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/CaseExpectedReturn/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/CaseExpectedReturn/`
- Read first: playbook section 3.8 (title 2); `docs/02-product-specification.md` section 4.1; decision DATA-5; `docs/08-data-sources-and-compliance.md` section 9.2

**Goal.** Data for "The real expected return of every Counter-Strike 2 case". Coarse: split if it exceeds one pull request.

**Steps.**
1. `CaseExpectedReturnStudy : IStudy`, slug `case-expected-return`: one row per container of type `Case` from `container_valuation_daily` for the latest date: case price, key price, expected value, return ratio as defined in product specification section 4.1, and the 90-day average of the ratio.
2. Figures: share of cases with a ratio below 1, the best and the worst case, the median ratio.
3. Chart: the median ratio over 90 days.
4. `method.txt` states the formula source and that the numbers describe expected value, not advice; the text never uses "win", "profit chance" or other gambling wording (POS-5).
5. Tests on fixture valuations.

**Acceptance.**
- [ ] Ratios equal the values of `calculator:CaseExpectedValue` for the fixture.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Case opening simulators of any kind.

### GRO-047 Study 3: buying every case in its release week (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:study-case-release-week-returns
- Depends on: GRO-045, job:DailyRollupJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/CaseReleaseWeekReturns/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/CaseReleaseWeekReturns/`
- Read first: playbook section 3.8 (title 3); `docs/07-data-model.md` section 2.2 (`reference_price_daily`); decision DATA-1

**Goal.** Data for "If you had bought every case in its release week: annualised returns by case". Coarse.

**Steps.**
1. `CaseReleaseWeekReturnsStudy`, slug `case-release-week-returns`: for each case whose first `reference_price_daily` row is inside our own archive (DATA-1: history cannot be backfilled, so older cases are listed as "not covered"), the average close of its first 7 days, the latest close, the total and the annualised return.
2. Figures: count covered, median annualised return, best and worst case. Chart: return by release date.
3. `method.txt` states the coverage limit and "past prices do not indicate future prices".
4. Tests on fixture series, including a case with under 30 days of history (excluded with a reason).

**Acceptance.**
- [ ] A case released before the archive began appears with the reason "not covered", not with a number.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Third-party historic data.

### GRO-048 Study 4: yearly cost of Steam Community Market fees (coarse)

- Phase: 4
- Size: L
- Model: senior
- Provides: feature:study-steam-market-fee-cost
- Depends on: GRO-045, connector:SteamCommunityMarket, calculator:SteamMarketFee
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/SteamMarketFeeCost/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/SteamMarketFeeCost/`
- Read first: playbook section 3.8 (title 4); `docs/02-product-specification.md` section 5.1; `docs/07-data-model.md` section 2.2 (`marketplace_listing_summaries`); decisions DATA-4 and DATA-5

**Goal.** Data for "How much do Steam Community Market fees cost traders each year? An estimate". Coarse.

**Steps.**
1. `SteamMarketFeeCostStudy`, slug `steam-market-fee-cost`: each day, for variants with a Steam Community Market summary, estimate traded value as `sales_count_last_24_hours` times `median_price` (or `lowest_price` when the median is null) and the fee with `calculator:SteamMarketFee`. Because sales counts are not kept in history, the study appends one row per day to its own CSV (date, variants covered, estimated traded value, estimated fees); a rerun for a date replaces that date's row.
2. Figures: sum of the last 30 days, the yearly projection, coverage share of variants. Every figure is labelled "estimate".
3. `method.txt` states the limits: only items we poll, 24-hour counts, aggregated output only.
4. Tests: daily append and replace; fee equals the calculator for sample prices.

**Acceptance.**
- [ ] The output holds only daily aggregates, no per-item Steam price list.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Any extra Steam request: the study reads only stored summaries.

### GRO-049 Study 5: the price of leaving Steam (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:study-cross-market-spreads
- Depends on: GRO-045, job:DailyRollupJob, calculator:SellerProceeds, contract:IMarketplaceFeeScheduleProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/CrossMarketSpreads/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/CrossMarketSpreads/`
- Read first: playbook section 3.8 (title 5); `docs/07-data-model.md` section 2.2 (`price_rollups_daily`); `docs/06-architecture.md` section 8 (keys `Marketplaces:*:Fees`); decision DATA-5

**Goal.** Data for "The price of leaving Steam: cross-market spreads and the true cost of cashing out". Coarse.

**Steps.**
1. `CrossMarketSpreadsStudy`, slug `cross-market-spreads`: for each day of the last 90 and each variant with a Steam close and at least 2 other marketplaces, the ratio of the median non-Steam close to the Steam close, and the seller proceeds on the cheapest-to-sell marketplace after its fees. Aggregate by price band (under 10, 10 to 100, 100 to 1,000, above 1,000 dollars) and day.
2. Output rows: date, price band, variants, median ratio, median net cash-out share. Figures: latest median per band. Chart: median ratio over 90 days.
3. Output is by price band only; no marketplace is ranked or named as best.
4. Tests on fixture rollups for two bands.

**Acceptance.**
- [ ] No per-marketplace price column exists in the CSV.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Affiliate links.

### GRO-050 Study 6: Major sticker capsule price paths (coarse)

- Phase: 5
- Size: L
- Model: standard
- Provides: feature:study-sticker-capsule-price-paths
- Depends on: GRO-045, GRO-032, job:DailyRollupJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/StickerCapsulePricePaths/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/StickerCapsulePricePaths/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionStudyStickerCapsulePricePaths.json`
- Read first: playbook sections 3.8 (title 6) and 11 (row "Major tournament sticker capsule"); `docs/07-data-model.md` sections 2.1 (`containers`) and 2.2

**Goal.** Data for "Major tournament sticker capsules: price paths during and after the sale". Coarse.

**Steps.**
1. `StickerCapsulePricePathsStudy`, slug `sticker-capsule-price-paths`: capsules are containers of type `Capsule` linked to a `StickerCapsule` calendar event through `Distribution:Studies:sticker-capsule-price-paths:CapsuleSlugsByEvent` (event slug to list of container slugs, in this task's own fragment). For each, daily closes indexed to 100 on the sale end date (`endDate`), from 30 days before to 365 days after.
2. Output rows: event, capsule, day offset, indexed price. Figures: median indexed price at 30, 90 and 365 days after the sale end. Chart: median path.
3. Events without an `endDate` or outside the archive are listed as "not covered".
4. Tests on fixture series with one event.

**Acceptance.**
- [ ] Day offset 0 has indexed price 100 for every covered capsule.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). The team sticker index widget (workstream API).

### GRO-051 Study 7: how liquid is a knife (coarse)

- Phase: 5
- Size: L
- Model: senior
- Provides: feature:study-knife-liquidity
- Depends on: GRO-045, job:ReferencePriceJob-changes, calculator:LiquidityScore
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/KnifeLiquidity/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/KnifeLiquidity/`
- Read first: playbook section 3.8 (title 7); `docs/07-data-model.md` section 2.2 (`marketplace_listing_summaries`, `reference_prices`); decision DATA-5

**Goal.** Data for "How liquid is a knife? Time to sell by price band across marketplaces". Coarse.

**Steps.**
1. `KnifeLiquidityStudy`, slug `knife-liquidity`: variants in the knife category. Estimated days to sell = `quantity` divided by `sales_count_last_24_hours`, per marketplace that reports sales counts; variants without a count are excluded and counted. Like GRO-048 the study appends one aggregate row per day and price band (under 200, 200 to 500, 500 to 1,500, above 1,500 dollars): variants, median estimated days, median `liquidity_score`.
2. Figures: 30-day median per band, share of knives with no reported sale in 24 hours. Chart: median days by band.
3. `method.txt` names the estimate's limits (listing counts are snapshots; sources differ in what they report).
4. Tests: band assignment; zero sales excluded; daily replace.

**Acceptance.**
- [ ] Every figure is labelled "estimate" in `figures.json`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Per-marketplace rankings.

### GRO-052 Study 8: game currencies as exchange rates (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:study-game-currency-exchange-rates
- Depends on: GRO-045, job:ExchangeRateImportJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Studies/GameCurrencyExchangeRates/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Studies/GameCurrencyExchangeRates/`
- Read first: playbook section 3.8 (title 8); decision POS-6; `docs/07-data-model.md` section 2.2 (`currencies`, `exchange_rates`); `docs/08-data-sources-and-compliance.md` section 4

**Goal.** Data for "Game currencies as exchange rates: WoW Token, EVE PLEX and RuneScape bonds in real money". Coarse, and blocked until the currency exchange board of workstream EXP is live; the agent confirms that first and stops if it is not.

**Steps.**
1. `GameCurrencyExchangeRatesStudy`, slug `game-currency-exchange-rates`: for each currency of type `GameCurrency` with daily rates, the United States dollar value per unit per day, 30-day volatility (standard deviation of daily changes) and change over 30, 90 and 365 days.
2. Output rows: currency, date, dollars per unit. Figures: latest value, volatility and yearly change per currency, with the euro against the dollar as the comparison row. Chart: indexed paths.
3. No real-money trading site is named or linked; only publisher-sanctioned instruments are covered.
4. Tests on fixture rates.

**Acceptance.**
- [ ] The completion note names the EXP task that provided the currency data.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Article text (CNT). Gold-selling sites of any kind.

### GRO-053 Extension 1.2: inventory total and one-press sync (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:browser-extension-1-2
- Depends on: GRO-043, GRO-044, milestone:accounts, feature:steam-inventory-fetch, feature:api-prices
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/content/inventory-total.js`, `extension/content/selectors.js`, `extension/background/`, `extension/tests/`, `extension/CHANGELOG.md`, `extension/store/release-1.2.0.md`
- Read first: playbook sections 8 (release 1.2) and 4 (loop 2); decision DATA-4; `docs/02-product-specification.md` sections 5.5 and 6.4

**Goal.** Release 1.2.0 shows the total value of the visible Counter-Strike 2 inventory and offers one button that sends the visitor to the site's tracker with the profile preselected. Coarse: to be split when planned in detail.

**Steps.**
1. Total value: the site, not the extension, values the inventory. The button "Value this inventory" opens `/cs2/tools/inventory-value/?profile={public profile address from the page URL}` with the extension link tags; the returned total is shown on the Steam page only if the API offers a keyless route for it at that time (confirm with workstream API first; otherwise the total stays on the site).
2. "Sync to my tracker" opens the same address with `&action=track`; the site handles sign-in.
3. The extension still reads no cookies, no session data and no inventory contents beyond the profile address in the URL; no new permission.
4. Version `1.2.0`, change log, release note, tests for URL building.

**Acceptance.**
- [ ] `manifest.json` permissions are unchanged from 1.0.0.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Reading inventory contents in the page. Private inventories.

### GRO-054 Extension 2.0: Rust, Dota 2 and Team Fortress 2 market pages (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:browser-extension-2-0
- Depends on: GRO-053, feature:api-items, feature:api-search
- Locks: none
- Owned paths: `extension/manifest.json`, `extension/content/`, `extension/background/`, `extension/tests/`, `extension/CHANGELOG.md`, `extension/store/release-2.0.0.md`, `extension/store/listing.md`
- Read first: playbook section 8 (release 2.0, "double down"); decisions POS-6 and URL-1

**Goal.** Release 2.0.0 shows the panel on Steam Community Market pages of the other Steam games once workstream EXP has released them on the site. Coarse; the agent first confirms which games are live and builds only those.

**Steps.**
1. Replace the fixed application number with `shared/games.js`: a map from Steam application number to site game slug, holding only released games.
2. Widen the market content script match to `https://steamcommunity.com/market/listings/*` (already inside the host permission) and act only for mapped applications; pass the game slug to the API client and the cache keys.
3. Update the listing text and screenshots instructions for the new games; version `2.0.0`, change log, release note.
4. Tests: application mapping, unknown application does nothing, cache keys differ per game.

**Acceptance.**
- [ ] No host permission is added.
- [ ] `node --test extension/tests/` passes.

**Out of scope.** Games not yet live on the site. Inventory pages of other games.

### GRO-055 On-stream inventory value overlay (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:stream-overlay
- Depends on: GRO-036, milestone:accounts, job:PortfolioValuationJob, component:ShareCard
- Locks: none
- Owned paths: `extension/stream-overlay/`
- Read first: playbook section 7.2 (bullet "On-stream inventory value overlay"); `docs/02-product-specification.md` section 6.4 (value card); decision POS-5; playbook section 4 (loop 7, excluded column)

**Goal.** A browser source for OBS Studio shows a streamer's live inventory value, the change during the session and a small logo. Coarse; before building, the agent confirms that no comparable overlay exists (playbook "Verify") and that workstream ACC offers a JSON form of the value card at the secret share address.

**Steps.**
1. `extension/stream-overlay/overlay.html`, `overlay.css`, `overlay.js`: a static, transparent page that reads `?token=` and polls the share card data of that token every 60 seconds; shows total value, change since the page was opened and the logo mark; no account name and no Steam identifier.
2. `chat-reply.md`: the text for an `!inventory` chat command pointing to the streamer's opted-in public profile, for the streamer's own chat bot.
3. Never show a "last unboxed item" or any case-opening element.
4. `README.md`: set-up in OBS Studio, sizes, how to revoke the token on the site.
5. Tests in `extension/stream-overlay/tests/` (`node --test extension/stream-overlay/tests/`): change calculation; a revoked token (status 404) blanks the overlay.

**Acceptance.**
- [ ] The overlay requests only the site's own share address.
- [ ] `node --test extension/stream-overlay/tests/` passes.

**Out of scope.** The share data endpoint and hosting of the overlay files (workstreams ACC and WEB). Outreach to streamers (owner).

### GRO-056 Newsletter sponsorship slot (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:newsletter-sponsorship-slot
- Depends on: GRO-027, owner:legal-review, feature:newsletter-re-engagement
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Newsletter/Sponsorship/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Newsletter/Sponsorship/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionNewsletterSponsorship.json`
- Read first: `docs/05-monetisation-plan.md` sections 5.2, 8 (bullet "Newsletter sponsorship") and 9; decisions POS-5 and MON-5

**Goal.** One labelled sponsor block can be placed in an issue when the list has 5,000 confirmed subscribers. Re-engagement of inactive subscribers is not part of this task: `NewsletterReEngagementJob` (ACC-053, `feature:newsletter-re-engagement`) does it, and this task waits for it so that the list size it checks is a list of active readers. Coarse: planned in detail before execution.

**Steps.**
1. Sponsorship: configuration `Distribution:Newsletter:Sponsorship:Enabled` (false), `MinimumConfirmedSubscribers` (5000) and one block per issue date (sponsor name, text of at most 60 words, marketplace slug). The block is placed after the first section, labelled "Sponsored" before the text, with one link through `/go/{marketplace}/?placement=Newsletter`.
2. A sponsor must be a marketplace with a profile on the site; gambling, case-opening and skin-betting businesses are refused by rule, and the block is refused when the list is under the minimum.
3. Tests: a 61-word block is rejected; a block under the minimum list size is refused; label and link form.

**Acceptance.**
- [ ] A sponsored block without the label cannot be rendered.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Re-engagement emails (ACC-053). Selling the slot and invoicing (owner). The midweek edition.

### GRO-057 Weekly recap video generator (coarse)

- Phase: 4
- Size: L
- Model: senior
- Provides: job:WeeklyRecapVideoJob
- Depends on: GRO-005, GRO-014, owner:social-accounts
- Locks: packages
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Video/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Video/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionVideo.json`, `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Worker/VirtualEconomyIndex.Worker.csproj`
- Read first: playbook section 7.1; decision POS-5; this file, section "Conventions for every GRO task"

**Goal.** A 60 to 90 second vertical recap video is rendered every Sunday from the weekly recap data and sent to the owner for approval and manual upload. Coarse specification only; the agent first proposes the rendering method (frames drawn with the chart renderer and encoded with an FFmpeg binary in the worker image is the expected one) in the pull request description, and the image change is requested from workstream OPS.

**Steps.**
1. `WeeklyRecapVideoJob` (`DailyAtUtc` `17:30`, Sunday only, `Distribution:Video:Enabled` false): scenes: title with week number; index change with the portrait chart of GRO-014; top 5 gainers; top 5 losers; one explanation line taken from the newsletter issue's "What changed"; closing card with the domain. 1080 by 1920, no audio track required.
2. Write the file to `{RootDirectory}/video/{year}-W{week}.mp4` and send the owner a message with the path and a caption text. Upload is manual; the job never uploads.
3. No case-opening or gambling imagery, no item art, no third-party logos.
4. Tests: scene list from fixture data; job does nothing on other days; encoder call is behind an interface and faked.

**Acceptance.**
- [ ] No code path uploads a video.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The daily "biggest mover" format (only if the weekly format reaches its target). The horizontal long format.

### GRO-058 Localisation preparation: post templates and language channels (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: feature:distribution-localisation
- Depends on: GRO-006, GRO-010, GRO-011, GRO-012, GRO-013, GRO-014, seo:hreflang
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Localisation/`, `site/src/VirtualEconomyIndex.Worker/Distribution/PostTypes/`, `site/src/VirtualEconomyIndex.Worker/Distribution/Channels/Telegram/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Localisation/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionLocalisation.json`
- Read first: playbook sections 12 and 5.3; decisions URL-6 and TECH-12; `docs/tasks/OWN-owner-actions.md` task OWN-032

**Goal.** Automated posts can be planned in Portuguese (Brazil), German, Polish and Turkish, each to its own Telegram channel. Coarse; run only after the site itself serves the language, and after all listed post type tasks are merged (this task edits their folders).

**Steps.**
1. Configuration `Distribution:Languages:{code}`: `Enabled` (false), `TelegramChannelIdentifier`, `PathPrefix` (`/pt-br`, `/de`, `/pl`, `/tr`), `DisplayCurrencyCode` (`BRL` for Portuguese, `TRY` for Turkish, else `USD`).
2. Add one `.resx` per language beside each post type's resource file, translated by a model; the planner creates one extra row per enabled language with `language_code` set, channel `Telegram` only. Prices in the text are converted with the latest `exchange_rates` row for the display currency.
3. The Telegram adapter chooses the channel by `language_code`. Links carry the path prefix.
4. `Localisation/review-checklist.md`: the one-time native-speaker review of the post templates (playbook section 12), with the sign-off recorded per language.
5. Tests: one row per language; currency conversion; an untranslated key fails a test.

**Acceptance.**
- [ ] With all languages disabled the planner output equals the output before this task.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Site translation (workstreams WEB and SEO). Channel creation (owner). Chinese: not planned.

### GRO-059 Localisation: bots, newsletter and Russian channel (coarse)

- Phase: 5
- Size: L
- Model: standard
- Provides: feature:distribution-localisation-bots-and-email
- Depends on: GRO-058, GRO-016, GRO-017, GRO-018, GRO-019, GRO-020, GRO-021, GRO-024, GRO-027, owner:legal-review
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Distribution/Localisation/`, `site/src/VirtualEconomyIndex.Worker/Distribution/DiscordBot/`, `site/src/VirtualEconomyIndex.Worker/Distribution/TelegramBot/`, `site/src/VirtualEconomyIndex.Worker/Distribution/Newsletter/WeeklyReport/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DistributionLocalisation.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Distribution/Localisation/`
- Read first: playbook section 12 (order of translation, Russian row); playbook section 5.3; `docs/tasks/OWN-owner-actions.md` task OWN-034

**Goal.** Bot replies and the weekly email exist in the released languages, and the Russian Telegram channel starts with the Russian site. Coarse; to be split per surface when planned in detail.

**Steps.**
1. Bot replies: add translated `.resx` files; the Discord bot uses the locale Discord sends with the command, the Telegram bot the `language_code` of the user, falling back to English.
2. Weekly email: one issue per language with at least 50 confirmed subscribers of that language (`newsletter_subscriptions` has no language column; this task first asks DAT for a schema task that adds one); otherwise those subscribers receive English.
3. Russian: add `Distribution:Languages:ru` with prefix `/ru`; before enabling, the sanctions and payment questions of playbook section 12 are answered by the legal review and recorded in the completion note.
4. `Localisation/README.md` records the stop rule: a language under 2 percent of visits after 6 months gets no channel work, and its `Enabled` key is set back to false.
5. Tests: locale fallback; issue split by language; Russian disabled by default.

**Acceptance.**
- [ ] Every new resource key exists in every enabled language (test).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Translating articles and the press page (CNT). A VK presence (owner decision after the legal review).
