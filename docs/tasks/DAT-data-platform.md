# DAT: Data platform

## Purpose

This workstream builds the two projects everything else stands on:

- `VirtualEconomyIndex.Domain`: value objects, enumerations, entity classes, slug generation, and the pure formulas for reference price, spread, change, liquidity score, market capitalisation, case expected value and index value. No packages, no dependencies.
- `VirtualEconomyIndex.Data`: entity configurations, the four launch migrations, bulk and rollup writers, the batched retention delete, the sample data set, the shared MySQL test fixture, every read model of `docs/07-data-model.md` section 7, and the SVG rasteriser.

Owned paths (decisions section 12): `site/src/VirtualEconomyIndex.Domain/` (except `Calculators/`, which belongs to workstream TLS), `site/src/VirtualEconomyIndex.Data/` (except `Context/` and `Composition/`, which belong to workstream FND), and the matching folders under `site/tests/VirtualEconomyIndex.Domain.Tests/`, `site/tests/VirtualEconomyIndex.Data.Tests/` and `site/tests/Shared/DatabaseFixture/`.

Order of work: DAT-001 to DAT-009 are small prerequisites that run in parallel. DAT-010 to DAT-014 are the **serial schema chain**; each holds the `schema` lock and the last one provides `milestone:launch-schema`. The formula tasks DAT-015 to DAT-024 need only the value objects and can run beside the schema chain. Everything after DAT-014 runs in parallel, subject to the stated dependencies; the read-model tasks DAT-037 to DAT-082 run at the same time once DAT-035 and DAT-036 are done (a few also wait for DAT-024 or for one other read model, as their "Depends on" line says). DAT-084 and DAT-085 are two later schema tasks that continue the serial chain after DAT-014 (data model sections 2.7 and 2.8); DAT-086 is the writer for the visit counter; DAT-087 is the writer for the crawler hit recorder (decision SEO-8).

## What the skeleton is assumed to provide

`milestone:skeleton` (workstream FND) is assumed to provide the following. A task that finds one of these missing stops and reports; it does not create it.

- The solution `site/VirtualEconomyIndex.slnx`, all projects and test projects, central package versions for `MySql.EntityFrameworkCore`, `MySqlConnector`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.Extensions.Caching.Hybrid`, xUnit. Each project file copies `Configuration/*.json` to the output folder.
- `site/src/VirtualEconomyIndex.Data/Context/VirtualEconomyIndexDbContext.cs`, which calls `ApplyConfigurationsFromAssembly` and applies the `snake_case` naming convention (data model section 0). It has **no `DbSet` properties**; all code in this workstream uses `context.Set<TEntity>()`, so no task edits the context. The same folder registers a singleton `MySqlConnector.MySqlDataSource` for bulk copy and raw SQL.
- `site/src/VirtualEconomyIndex.Data/Composition/` with `IFeatureModule`, `ModuleDiscovery`, `Commands/IHostCommand` and `Migration/DatabaseMigrator` with `Migration/IPostMigrationStep` (architecture sections 2.3 and 9.1).
- The connection string `ConnectionStrings:VirtualEconomyIndex` and the local MySQL container.

## Conventions for every task in this file

1. **Namespace.** The namespace is the project name plus the area folder only: `VirtualEconomyIndex.Domain.Pricing`, `VirtualEconomyIndex.Data.Queries.Catalogue`, `VirtualEconomyIndex.Data.Writers`. Deeper folders (`Entities/`, `ReferencePriceCalculation/`, `ItemPageQuery/`) exist only so parallel tasks own separate paths; they are not part of the namespace. If the build reports rule IDE0130 for this, put `#pragma warning disable IDE0130` on the first line of the file.
2. **One public type per file**, file name equals type name (architecture section 2.2). No abbreviated identifiers (TECH-14).
3. **Entities** are plain classes with `{ get; set; }` properties, no behaviour, no attributes. The key property is `Identifier` unless the table has a composite key. Money columns are `decimal`; enumerations are C# `enum` properties stored by name; `DATETIME` columns are `DateTime` with the suffix `Utc`; `DATE` columns are `DateOnly`; `TIME` columns are `TimeOnly`; JSON columns are `string?` properties named `AttributesJson` (column `attributes`) or as stated.
4. **Entity configurations** are one `internal sealed class <Entity>Configuration : IEntityTypeConfiguration<<Entity>>` per file in `Data/Configurations/<Area>/`. Each calls `builder.ToTable("<table name of the data model>")` explicitly, sets every length, precision (`HasPrecision(18, 4)` unless the data model states another), column type and nullability from the data model, `HasConversion<string>().HasMaxLength(<length of the data model>)` for enumerations, and `UseCollation("utf8mb4_0900_bin")` on exact-match text columns (slugs, paths, hashes, tokens, source keys, market hash names, deduplication keys). Object names: unique key `uq_<table>_<columns joined by _>`, index `ix_<table>_<columns>` (the index that backs a foreign key included), foreign key `fk_<table>_<column>`, check constraint `ck_<table>_<rule>`; the primary key keeps the MySQL name `PRIMARY`. MySQL allows 64 characters, so four names are shortened: `ix_marketplace_listing_summaries_marketplace_last_seen`, `uq_movers_snapshots_game_window_direction_position`, `ix_inventory_imports_steam_game_requested`, `uq_billing_webhook_events_provider_event`. Catalogue references use `DeleteBehavior.Restrict`; user-owned tables use `DeleteBehavior.Cascade` on the user. A column `<name>_identifier` that names an existing table gets a foreign key unless the task says otherwise; `entity_identifier`, `related_entity_identifier` and `scope_identifier` never get one.
5. **Tests.** Unit tests need no database. Integration tests carry `[Trait("Category", "Integration")]` and use the shared fixture (DAT-009, DAT-035). Time comes from `TimeProvider`; tests use `FakeTimeProvider`.
6. **Commands** every task runs before its pull request: `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
7. **Formulas** (DAT-015 to DAT-024) are `public static` classes with pure methods on `decimal`. They read no configuration and no clock: thresholds arrive as a rule record, the time as a parameter. Results are immutable records. An argument outside its documented range throws `ArgumentOutOfRangeException`. Unless a task says otherwise, money is rounded to 4 decimals and percentages to 4 decimals, half away from zero, at the end of the calculation only. The decisions file wins over the product specification where they differ; each task names the difference. The metric formulas are in product specification section 4; its worked examples are in sections 5.2 and 5.4.
8. **Writers** (DAT-025 to DAT-031) live in `Data/Writers/<Name>/`: a public interface, an `internal sealed` implementation that takes `MySqlDataSource`, `TimeProvider` and `ILogger`, `<Name>ServiceCollectionExtensions.cs` with `Add<Name>` (scoped registration) and `<Name>Module.cs` (`IFeatureModule`). SQL is parameterised and set-based; no statement runs once per row. Running a writer twice with the same input leaves the same rows.

## Read-model conventions

Every read-model task (DAT-037 to DAT-082) follows this section; the task states only what differs.

- **Names.** `<Name>` is the name in data model section 7 (`ItemPage`). The capability is `read-model:<Name>Query` (`read-model:ItemPageQuery`, the form of `docs/tasks/README.md`); the types are `I<Name>Query`, `<Name>Query` and `<Name>ReadModel`.
- **Folder.** `site/src/VirtualEconomyIndex.Data/Queries/<Area>/<Name>Query/`, tests in `site/tests/VirtualEconomyIndex.Data.Tests/Queries/<Area>/<Name>Query/`. A task owns only these two folders.
- **Files.** `I<Name>Query.cs` (public interface, one method `GetAsync(<inputs>, CancellationToken cancellationToken)` returning `Task<<Name>ReadModel?>`); `<Name>Query.cs` (`internal sealed`, constructor receives `VirtualEconomyIndexDbContext`, `ICachedQuery`, `TimeProvider` and any options stated); `<Name>ReadModel.cs` (public `sealed record`); one file per nested record or input type, each name starting with `<Name>`; `<Name>QueryServiceCollectionExtensions.cs` with `public static IServiceCollection Add<Name>Query(this IServiceCollection services, IConfiguration configuration)`, which calls `services.AddQueryInfrastructure(configuration)` (DAT-036) and registers the query as scoped; `<Name>QueryModule.cs`, an `IFeatureModule` that calls it.
- **Implementation.** `AsNoTracking` LINQ projections or `context.Database.SqlQuery<T>` through the context only (never a separate connection, so the statement counter sees every statement). No lazy loading, no statement inside a loop, at most the stated number of SQL statements. SQL never filters or sorts on a JSON column; a JSON column is returned as its string.
- **Prices.** Every price is a `PriceReadModel` (DAT-036). For a reference price `MarketplaceName` and `MarketplaceSlug` are `null` and `ObservedAtUtc` is `reference_prices.calculated_at_utc`. A listing summary older than `Freshness:ExpiredAfterMinutes` is never returned as a price (PROD-5).
- **Caching.** `GetAsync` wraps its work in `ICachedQuery.GetOrCreateAsync` with the cache key `<Name>:<inputs joined by ':'>`, the policy stated in the task (a constant of `QueryCachePolicyNames`) and the tags stated in the task (built with `CacheTags`). A task that says "not cached" does not call `ICachedQuery`.
- **Not found.** Return `null` when the game, entity or page does not exist. The page turns `null` into status 404. A list that exists but is empty is an empty list, not `null`.
- **Tests (integration, sample data at 2027-01-01 12:00 Coordinated Universal Time).** One class `<Name>QueryTests` in collection `DatabaseCollection.Name`, resolving the query with `DatabaseFixture.CreateServiceProvider(services => services.Add<Name>Query(fixture.SampleConfiguration))`. Always include: (a) the found case with the assertions stated in the task; (b) the not-found case returns `null` (or the empty result the task states); (c) `fixture.StatementCounter` shows at most the stated number of statements; (d) the plan check, when the task gives one: `ExplainAssert.CanUseIndexAsync(context, "<statement>", "<table>", "<index>")` passes. A test that changes rows calls `fixture.ResetAsync()` when its class finishes.
- **Well-known sample entities** used in assertions (created by DAT-032 to DAT-034, values at the sample time):
  - Game `cs2`. Marketplaces `skinport`, `waxpeer`, `bitskins`, `steam-community-market`. Category paths `rifles` and `rifles/ak-47`.
  - Item `ak-47-redline`: 8 variants, default variant `field-tested`. Lowest asks of that variant: Skinport 31.20 (12 listed), Waxpeer 30.85 (5), BitSkins 32.10 (8), SteamCommunityMarket 35.40 (140, highest buy order 29.50), all confirmed at 11:55. Reference price 31.65 from 4 marketplaces, lowest 30.85 on Waxpeer, highest 35.40, total quantity 165, listed value 5,741.45, spread 4.3760 percent, liquidity score 70, change 0.7962 percent (24 hours), 5.1495 (7 days), −4.0909 (30 days).
  - Buyer fees in the sample configuration: Waxpeer 2 percent, the others 0; seller fees Skinport 8, Waxpeer 6, BitSkins 10 percent, SteamCommunityMarket `SteamExact`.
  - Container `kilowatt-case` (reference price 0.90; latest valuation: expected value 2.88, opening cost 3.39, return ratio 0.8496) with key `kilowatt-case-key`. Collection `the-kilowatt-collection`, whose items are the contents of that case. `ak-47-redline` belongs to collection `the-phoenix-collection` and to the contents of container `operation-phoenix-weapon-case`.
  - Indexes `cs2-100` (current value 1,042.37, previous close 1,038.11, 20 constituents of weight 0.05, the pinned variant among them) and `cs2-case-index`, 120 daily values each.
  - Item `sticker-crown-foil` (one marketplace only, `NoIndex`); item `charm-lil-ava` (no price, `Hidden`). Redirect `/cs2/items/ak-47-red-line/` to `/cs2/items/ak-47-redline/`. Content pages `/learn/how-cs2-skin-prices-work/`, `/learn/what-is-float-value/`, `/glossary/float-value/`, `/methodology/cs2-100/`, `/cs2/updates/kilowatt-case-release/`.
  - Game update `kilowatt-case-release` (`ContainerRelease`, `Published`) with 3 released entities.
  - Users `free@example.test` (identifier 1) and `plus@example.test` (identifier 2, plan `Plus`). Portfolio share token `SampleShareToken000001`; inventory import result token `SampleResultToken00001`.

## Tables requested by other workstreams

Three capabilities were requested by other workstreams after the launch schema was planned. Their tables are now in `docs/07-data-model.md` sections 2.7 and 2.8:

- `table:validation` (workstream VAL): DAT-084.
- `table:growth-and-distribution` (workstreams GRO, ACC and WEB): the tables that were already in the launch schema are created by DAT-012 (`distribution_posts`, `operational_flags`) and DAT-013 (`newsletter_subscriptions`); the rest by DAT-085. All three tasks provide the capability, so a task that depends on it waits for all three.
- `contract:IVisitCounterWriter` (workstream WEB): DAT-086.
- `contract:ICrawlerHitWriter` (workstream SEO): DAT-087. It writes the existing table `crawler_hits_daily` and needs no migration.

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| DAT-001 | Pricing value objects | 0 | `contract:Money`, `contract:PercentageChange` |
| DAT-002 | Slug value object and slug generator | 0 | `contract:SlugGenerator` |
| DAT-003 | Catalogue enumerations, variant dimensions and Counter-Strike 2 attribute records | 0 | `contract:VariantDimensions` |
| DAT-004 | Catalogue entities | 0 | none |
| DAT-005 | Marketplace and price entities | 0 | none |
| DAT-006 | Index, movers and capitalisation entities | 0 | none |
| DAT-007 | Site, indexation and operations entities | 0 | `contract:IndexState` |
| DAT-008 | Account and money entities | 0 | none |
| DAT-009 | MySQL container fixture | 0 | `contract:MySqlContainerFixture` |
| DAT-010 | Migration `LaunchCatalogue` | 0 | `table:catalogue` |
| DAT-011 | Migration `LaunchMarketData` | 0 | `table:marketplaces-and-prices`, `table:indexes-movers-capitalisation` |
| DAT-012 | Migration `LaunchSiteOperations` | 0 | `table:urls-indexation-search-content`, `table:growth-and-distribution` |
| DAT-013 | Migration `LaunchAccounts` | 0 | `table:accounts-and-retention-features`, `table:money-api-operations`, `table:accounts-and-retention-additions`, `table:growth-and-distribution` |
| DAT-014 | Launch schema verification | 0 | `milestone:launch-schema` |
| DAT-015 | Reference price calculator | 0 | `calculator:ReferencePrice` |
| DAT-016 | Spread calculator | 1 | `calculator:Spread` |
| DAT-017 | Price change calculator | 1 | `calculator:PriceChange` |
| DAT-018 | Liquidity score calculator | 1 | `calculator:LiquidityScore` |
| DAT-019 | Market capitalisation calculator | 1 | `calculator:MarketCapitalisation` |
| DAT-020 | Exterior distribution calculator | 1 | `calculator:ExteriorDistribution` |
| DAT-021 | Case expected value calculator | 1 | `calculator:CaseExpectedValue` |
| DAT-022 | Index weighting calculator | 1 | `calculator:IndexWeighting` |
| DAT-023 | Index value calculator | 1 | `calculator:IndexValue` |
| DAT-024 | Marketplace fee schedule and seller proceeds | 0 | `calculator:SellerProceeds`, `contract:IMarketplaceFeeScheduleProvider` |
| DAT-025 | Price observation bulk writer | 0 | `contract:IPriceObservationWriter` |
| DAT-026 | Marketplace listing summary writer | 0 | `contract:IMarketplaceListingSummaryWriter` |
| DAT-027 | Hourly rollup writer | 0 | `contract:IHourlyRollupWriter` |
| DAT-028 | Daily rollup writer | 0 | `contract:IDailyRollupWriter` |
| DAT-029 | Batched retention delete | 0 | `contract:IRetentionDeleter` |
| DAT-030 | Slug allocation, rename and redirect resolution | 0 | `contract:ISlugAllocator`, `contract:RedirectResolver` |
| DAT-031 | Search document builder | 1 | `contract:ISearchDocumentBuilder` |
| DAT-032 | Sample data: seeder and catalogue | 0 | `contract:SampleDataSeeder` |
| DAT-033 | Sample data: prices, history, indexes | 0 | none |
| DAT-034 | Sample data: pages, content, accounts, operations | 0 | none |
| DAT-035 | Database fixture with sample data | 0 | `contract:DatabaseFixture` |
| DAT-036 | Query infrastructure | 0 | `contract:ICachedQuery`, `contract:PriceReadModel` |
| DAT-037 | Read model `GameList` | 1 | `read-model:GameListQuery` |
| DAT-038 | Read model `HomePage` | 1 | `read-model:HomePageQuery` |
| DAT-039 | Read model `GameHub` | 1 | `read-model:GameHubQuery` |
| DAT-040 | Read model `ItemList` | 1 | `read-model:ItemListQuery` |
| DAT-041 | Read model `ItemPage` | 0 | `read-model:ItemPageQuery` |
| DAT-042 | Read model `VariantPage` | 1 | `read-model:VariantPageQuery` |
| DAT-043 | Read model `MarketplaceComparison` | 0 | `read-model:MarketplaceComparisonQuery` |
| DAT-044 | Read model `PriceHistory` | 1 | `read-model:PriceHistoryQuery` |
| DAT-045 | Read model `ContainerList` | 1 | `read-model:ContainerListQuery` |
| DAT-046 | Read model `ContainerPage` | 1 | `read-model:ContainerPageQuery` |
| DAT-047 | Read model `CollectionList` | 1 | `read-model:CollectionListQuery` |
| DAT-048 | Read model `CollectionPage` | 1 | `read-model:CollectionPageQuery` |
| DAT-049 | Read model `Movers` | 1 | `read-model:MoversQuery` |
| DAT-050 | Read model `MarketplaceList` | 1 | `read-model:MarketplaceListQuery` |
| DAT-051 | Read model `MarketplacePage` | 1 | `read-model:MarketplacePageQuery` |
| DAT-052 | Read model `MarketplaceVersus` | 1 | `read-model:MarketplaceVersusQuery` |
| DAT-053 | Read model `IndexList` | 1 | `read-model:IndexListQuery` |
| DAT-054 | Read model `IndexPage` | 1 | `read-model:IndexPageQuery` |
| DAT-055 | Read model `IndexValues` | 1 | `read-model:IndexValuesQuery` |
| DAT-056 | Read model `MarketCapitalisation` | 1 | `read-model:MarketCapitalisationQuery` |
| DAT-057 | Read model `Statistics` | 2 | `read-model:StatisticsQuery` |
| DAT-058 | Read model `ContentPage` | 1 | `read-model:ContentPageQuery` |
| DAT-059 | Read model `ContentList` | 1 | `read-model:ContentListQuery` |
| DAT-060 | Read model `UpdatePage` | 1 | `read-model:UpdatePageQuery` |
| DAT-061 | Read model `GameUpdateList` | 1 | `read-model:GameUpdateListQuery` |
| DAT-062 | Read model `AllItemsPage` | 1 | `read-model:AllItemsPageQuery` |
| DAT-063 | Read model `ShareCard` | 2 | `read-model:ShareCardQuery` |
| DAT-064 | Read model `CalculatorPrices` | 1 | `read-model:CalculatorPricesQuery` |
| DAT-065 | Read model `Search` | 1 | `read-model:SearchQuery` |
| DAT-066 | Read model `PageIndexState` | 0 | `read-model:PageIndexStateQuery` |
| DAT-067 | Read model `SitemapFiles` | 1 | `read-model:SitemapFilesQuery` |
| DAT-068 | Read model `SitemapUrls` | 1 | `read-model:SitemapUrlsQuery` |
| DAT-069 | Read model `Redirects` | 1 | `read-model:RedirectsQuery` |
| DAT-070 | Read model `ExchangeRates` | 1 | `read-model:ExchangeRatesQuery` |
| DAT-071 | Read model `AccountState` | 2 | `read-model:AccountStateQuery` |
| DAT-072 | Read model `Entitlements` | 2 | `read-model:EntitlementsQuery` |
| DAT-073 | Read model `Watchlist` | 2 | `read-model:WatchlistQuery` |
| DAT-074 | Read model `AlertList` | 2 | `read-model:AlertListQuery` |
| DAT-075 | Read model `Portfolio` | 2 | `read-model:PortfolioQuery` |
| DAT-076 | Read model `AlertNotificationHistory` | 2 | `read-model:AlertNotificationHistoryQuery` |
| DAT-077 | Read model `InventoryImportResult` | 2 | `read-model:InventoryImportResultQuery` |
| DAT-078 | Read model `SharedPortfolioCard` | 2 | `read-model:SharedPortfolioCardQuery` |
| DAT-079 | Read model `NewsletterSubscription` | 2 | `read-model:NewsletterSubscriptionQuery` |
| DAT-080 | Read model `DistributionPostList` | 2 | `read-model:DistributionPostListQuery` |
| DAT-081 | Read model `IndexationDashboard` | 1 | `read-model:IndexationDashboardQuery` |
| DAT-082 | Read model `LinkGraphProblems` | 1 | `read-model:LinkGraphProblemsQuery` |
| DAT-083 | SVG rasteriser | 2 | `contract:ISvgRasteriser` |
| DAT-084 | Migration `Dat084AddValidation` | 0 | `table:validation` |
| DAT-085 | Migration `Dat085AddGrowthAndDistribution` | 1 | `table:growth-and-distribution` |
| DAT-086 | Visit counter writer | 1 | `contract:IVisitCounterWriter` |
| DAT-087 | Crawler hit writer | 1 | `contract:ICrawlerHitWriter` |
| DAT-093 | Trade-up: keep a result without a float range | 1 | none |

## Tasks

### DAT-001 Pricing value objects

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:Money, contract:PercentageChange
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/ValueObjects/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/ValueObjects/`
- Read first: `docs/02-product-specification.md` sections 2.2 and 2.3; `docs/07-data-model.md` section 0; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The small immutable types every calculator, writer and read model uses for money, prices, change and freshness, so rounding and validation are written once.

**Steps.**
1. Create `CurrencyCode.cs`: `public readonly record struct CurrencyCode(string Value)`; the constructor throws `ArgumentException` unless the value is 3 to 10 upper-case letters or digits. Static members `UnitedStatesDollar` (`USD`) and `Euro` (`EUR`).
2. Create `Money.cs`: `public readonly record struct Money(long MinorUnits, CurrencyCode Currency)`. Members: `static Money FromDecimal(decimal amount, CurrencyCode currency)` (multiplies by 100 and rounds with `MidpointRounding.AwayFromZero`), `decimal ToDecimal()` (`MinorUnits / 100m`), operators `+` and `-` (throw `InvalidOperationException` on different currencies), `Money Multiply(decimal factor)` (rounds half away from zero), `static decimal RoundToMinorUnits(decimal amount)` (two decimals, half away from zero), `IComparable<Money>`.
3. Create `Price.cs`: `public sealed record Price(Money Amount, string MarketplaceConnectorName, DateTime ObservedAtUtc)`; the constructor throws when `ObservedAtUtc.Kind` is not `DateTimeKind.Utc` or the amount is negative (DATA-3).
4. Create `PercentageChange.cs`: `public readonly record struct PercentageChange(decimal Percent)` with `static PercentageChange? Between(decimal? current, decimal? earlier)` returning `null` when either value is `null` or `earlier <= 0`, otherwise `Math.Round((current / earlier - 1) * 100, 4, MidpointRounding.AwayFromZero)`; property `ChangeDirection Direction`; create `ChangeDirection.cs` (`Up`, `Down`, `Unchanged`; `Unchanged` when the percent rounded to one decimal is 0).
5. Create `PriceFreshness.cs` (enum `Current`, `Stale`, `Expired`) and `PriceFreshnessRule.cs`: `public sealed record PriceFreshnessRule(TimeSpan CurrentMaximumAge, TimeSpan ExpiredAge)` with `PriceFreshness Classify(DateTime lastSeenAtUtc, DateTime nowUtc)`: age up to and including `CurrentMaximumAge` is `Current`; up to and including `ExpiredAge` is `Stale`; otherwise `Expired`.
6. Unit tests, one class per type: `Money.FromDecimal(31.205m)` gives 3121 minor units; `Money.FromDecimal(1.015m)` gives 102; adding two currencies throws; `PercentageChange.Between(110m, 100m)` is `10.0000`; `Between(100m, null)` and `Between(100m, 0m)` are `null`; freshness with rule (6 hours, 72 hours): 5 hours `Current`, 6 hours `Current`, 7 hours `Stale`, 73 hours `Expired`.

**Acceptance.**
- [ ] The six types exist in namespace `VirtualEconomyIndex.Domain.Pricing` and the Domain project still has no package or project reference.
- [ ] All tests listed in step 6 exist and pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Display formatting of money and percent (design system component `Price`, workstream DES). Entities (DAT-005). Fee mathematics (DAT-024).

### DAT-002 Slug value object and slug generator

- Phase: 0
- Size: S
- Model: fast
- Provides: contract:SlugGenerator
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Slugs/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Slugs/`
- Read first: `docs/07-data-model.md` section 4; `docs/01-decisions.md` URL-5; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One pure implementation of the slug rules so every importer produces identical, stable URL segments.

**Steps.**
1. Create `Slug.cs`: `public readonly record struct Slug(string Value)`; the constructor throws `ArgumentException` unless the value matches `^[a-z0-9]+(-[a-z0-9]+)*$` and is at most 80 characters. `ToString()` returns the value.
2. Create `SlugGenerator.cs`: `public static class SlugGenerator` with `public static Slug Generate(string displayName, string entityTypeName, long identifier)` implementing steps 1 to 6 of data model section 4 in that order. In step 6 the fallback is `<entityTypeName lower-cased>-<identifier>`.
3. Add `public static Slug WithSuffix(Slug slug, int number)` returning `<slug>-<number>`, cutting the base at a hyphen boundary so the result stays within 80 characters.
4. Add `public static readonly IReadOnlySet<string> ReservedTopLevelCategorySlugs` containing `items`, `cases`, `collections`, `movers`, `updates`, `tools`, `all-items` (data model section 4), and `public static bool IsReservedTopLevelCategorySlug(Slug slug)`.
5. Unit tests in `SlugGeneratorTests.cs` using `[Theory]`: `AK-47 | Redline` → `ak-47-redline`; `★ Karambit | Doppler` → `karambit-doppler`; `StatTrak™ Field-Tested` → `stattrak-field-tested`; `Souvenir Factory New` → `souvenir-factory-new`; `Dreams & Nightmares Case` → `dreams-and-nightmares-case`; `Köln 2016` → `koln-2016`; `Chef d'Escadron` → `chef-descadron`; `龍王` with entity type `Item` and identifier 42 → `item-42`; a 200-character name gives at most 80 characters and does not end with a hyphen; `WithSuffix(ak-47-redline, 2)` → `ak-47-redline-2`. `SlugTests.cs`: upper case, a leading hyphen, a double hyphen and 81 characters each throw.

**Acceptance.**
- [ ] Every example of data model section 4 is a passing test case.
- [ ] `SlugGenerator` has no state and uses `CultureInfo.InvariantCulture` only.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Uniqueness within a scope, the `slugs` table and redirects (DAT-030). The variant slug `standard` for single-variant items is chosen by the catalogue import (workstream ING).

### DAT-003 Catalogue enumerations, variant dimensions and Counter-Strike 2 attribute records

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:VariantDimensions
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Catalogue/Attributes/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/CounterStrike2/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/Attributes/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/CounterStrike2/`
- Read first: `docs/07-data-model.md` section 0 (item "Multiple games") and section 2.1; `docs/02-product-specification.md` sections 2.1 and 5.2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The game-neutral way to describe what distinguishes variants (a list of dimensions with values) and the documented Counter-Strike 2 records stored in the `attributes` JSON columns, so shared code never mentions exteriors.

**Steps.**
1. In `Catalogue/Attributes/` create: `VariantDimensionValue.cs` (`public sealed record VariantDimensionValue(string DimensionKey, string ValueKey, string Label, int SortOrder)`); `IVariantAttributes.cs` (`IReadOnlyList<VariantDimensionValue> GetDimensions()`); `IItemAttributes.cs` and `IContainerAttributes.cs` (marker interfaces); `GameAttributeSerializer.cs` (`public static class` with `Serialize<T>(T attributes)` and `Deserialize<T>(string? json)` using `System.Text.Json` with camelCase property names and enumerations as strings; `Deserialize` returns `default` for `null` or empty input).
2. In `Catalogue/CounterStrike2/` create `Exterior.cs`: enum `FactoryNew`, `MinimalWear`, `FieldTested`, `WellWorn`, `BattleScarred` in that order.
3. Create `ExteriorFloatBands.cs`: `public static class` with `(decimal Minimum, decimal Maximum) GetBand(Exterior exterior)` returning 0.00–0.07, 0.07–0.15, 0.15–0.38, 0.38–0.45, 0.45–1.00; `Exterior FromFloat(decimal floatValue)` (lower bound inclusive, upper exclusive, 1.00 is `BattleScarred`; throws outside 0 to 1); `IReadOnlyList<Exterior> ExteriorsInRange(decimal minimumFloat, decimal maximumFloat)`; `string GetLabel(Exterior exterior)` (`Factory New`, `Minimal Wear`, `Field-Tested`, `Well-Worn`, `Battle-Scarred`).
4. Create `CounterStrike2ItemAttributes.cs`: `public sealed record CounterStrike2ItemAttributes(string? WeaponName, string? FinishName, decimal? MinimumFloat, decimal? MaximumFloat) : IItemAttributes`.
5. Create `CounterStrike2VariantAttributes.cs`: `public sealed record CounterStrike2VariantAttributes(Exterior? Exterior, bool IsStatTrak, bool IsSouvenir) : IVariantAttributes`. `GetDimensions()` returns dimension `quality` (`normal`, `stattrak` or `souvenir`; labels `Normal`, `StatTrak`, `Souvenir`; sort order 0, 1, 2) and, when `Exterior` is set, dimension `exterior` (value key the enumeration name, label from `ExteriorFloatBands.GetLabel`, sort order the enumeration value). Add `string GetVariantLabel()` (`StatTrak Field-Tested`, `Field-Tested`, `Souvenir Factory New`, or `Standard` when there is no exterior and no quality).
6. Create `CounterStrike2ContainerAttributes.cs`: `public sealed record CounterStrike2ContainerAttributes(decimal StatTrakProbability, bool RequiresKey) : IContainerAttributes`.
7. Create `DefaultVariantSelector.cs`: `public static class` with `int? SelectDefault(IReadOnlyList<DefaultVariantCandidate> candidates)` and record `DefaultVariantCandidate(int VariantIdentifier, CounterStrike2VariantAttributes Attributes, int? LiquidityScore)` in its own file. Rule (product specification 2.1): among candidates that are neither StatTrak nor Souvenir take the highest liquidity score (`null` counts as −1); ties go to `FieldTested`, then `MinimalWear`, `FactoryNew`, `WellWorn`, `BattleScarred`, then the lowest identifier. When no normal candidate exists apply the same rule to all candidates. Empty input returns `null`.
8. Unit tests: JSON round trip gives exactly `{"exterior":"FieldTested","isStatTrak":true,"isSouvenir":false}` and `{"weaponName":"AK-47","finishName":"Redline","minimumFloat":0.1,"maximumFloat":0.7}`; `FromFloat(0.15m)` is `FieldTested`, `FromFloat(0.0699m)` is `FactoryNew`, `FromFloat(1m)` is `BattleScarred`; `ExteriorsInRange(0.10m, 0.70m)` has four entries without `FactoryNew`; labels as in step 5; default variant tie-break order.

**Acceptance.**
- [ ] No type outside `Catalogue/CounterStrike2/` mentions exterior, StatTrak or Souvenir.
- [ ] The two JSON documents of data model section 0 are produced byte for byte.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The float range tool (workstream TLS, `calculator:FloatRange`; it may call `ExteriorFloatBands`). Exterior drop probabilities (DAT-020). Attribute records for other games (workstream EXP).

### DAT-004 Catalogue entities

- Phase: 0
- Size: M
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Catalogue/Entities/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/Entities/`
- Read first: `docs/07-data-model.md` sections 0 and 2.1; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One entity class per table of the catalogue group, with property names that the `snake_case` convention maps to the documented columns.

**Steps.**
1. Create one class per table, namespace `VirtualEconomyIndex.Domain.Catalogue`: `Game` (`games`), `ItemClass`, `ItemCategory`, `Rarity`, `Item`, `ItemVariant`, `MarketplaceVariantMapping`, `Container`, `ContainerContent` (`container_contents`), `ContainerRarityOdds` (`container_rarity_odds`), `ContainerValuationDaily`, `Collection`, `CollectionItem`.
2. Property names are the column names in PascalCase (`source_game_key` → `SourceGameKey`). Identifier types follow the table: `short` for `SMALLINT`, `int` for `INT`, `long` for `BIGINT`. Tables with the default key have `Identifier` and `CreatedAtUtc`. JSON columns are `string? AttributesJson`.
3. Create the enumerations, one file each: `EconomyType` (`SteamCommunityMarket`, `InGameExchange`, `TradingCards`), `ItemStatus` (`Active`, `Discontinued`, `Untradable`), `ContainerType` (`Case`, `Capsule`, `Package`, `Terminal`), `ItemClassTemplate` (`Item`, `Container`). `ItemClass.ClassKey` and `Rarity.RarityKey` stay `string` because they differ per game.
4. Add reference navigation properties only where a read model needs a join: `Item.Game`, `Item.ItemClass`, `Item.Category`, `Item.Rarity`, `Item.Variants` (`List<ItemVariant>`), `ItemVariant.Item`, `Container.Item`, `Container.Contents`, `ContainerContent.Item`, `Collection.Items` (`List<CollectionItem>`), `CollectionItem.Item`, `ItemCategory.ParentCategory`. All nullable or initialised to an empty list.
5. Unit test `CatalogueEntityShapeTests.cs`: by reflection, every class in the folder has only auto-properties, a public parameterless constructor and no property whose name contains `Id` followed by an upper-case letter or end of name (guards against `ItemId`).

**Acceptance.**
- [ ] 13 entity classes and 4 enumerations exist; every column of section 2.1 has a property of the matching type and nullability.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Entity configurations and the migration (DAT-010). Entities `Currency`, `SlugRecord`, `UrlRedirect` (DAT-005, DAT-007).

### DAT-005 Marketplace and price entities

- Phase: 0
- Size: M
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/Entities/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/Entities/`
- Read first: `docs/07-data-model.md` sections 0 and 2.2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for the marketplaces and prices group.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Pricing`: `Marketplace`, `MarketplaceListingSummary`, `PriceObservation`, `PriceRollupHourly`, `PriceRollupDaily`, `ReferencePrice`, `ReferencePriceHourly`, `ReferencePriceDaily`, `Currency`, `ExchangeRate`. Property names are the column names in PascalCase; `change_percent_24_hours` → `ChangePercent24Hours`, `units_per_united_states_dollar` → `UnitsPerUnitedStatesDollar`.
2. `PriceObservation`, the two rollups and `ReferencePriceHourly` have no `Identifier` and no `CreatedAtUtc` (composite keys, data model section 2.2). `MarketplaceListingSummary`, `ReferencePrice`, `ReferencePriceDaily` and `ExchangeRate` have their documented composite or single key and `CreatedAtUtc` only where section 0 implies it (they state another primary key, so: no `Identifier`, no `CreatedAtUtc`).
3. Create enumerations, one file each: `MarketplaceType` (`PeerToPeer`, `OperatorStock`, `CommunityMarket`, `InGameExchange`, `PriceAggregator`), `PermissionStatus` (`NotAsked`, `Asked`, `Granted`, `Refused`), `CurrencyType` (`Fiat`, `GameCurrency`).
4. Navigation properties: `MarketplaceListingSummary.Marketplace`, `ReferencePrice.LowestMarketplace`, `Marketplace.QuoteCurrency`, `ExchangeRate.Currency`. None on the four high-volume price entities (`PriceObservation`, the two rollups, `ReferencePriceHourly`).
5. Unit test `PricingEntityShapeTests.cs` with the same reflection checks as DAT-004 step 5.

**Acceptance.**
- [ ] 10 entity classes and 3 enumerations exist; every column of section 2.2 has a property of the matching type and nullability (`TINYINT` counts are `byte`, `SMALLINT` are `short`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Configurations and the migration (DAT-011). Value objects (DAT-001).

### DAT-006 Index, movers and capitalisation entities

- Phase: 0
- Size: S
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Indexes/Entities/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Indexes/Entities/`
- Read first: `docs/07-data-model.md` sections 0 and 2.3; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for the indexes, movers and capitalisation group.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Indexes`: `MarketIndex` (table `indexes`; the class is not named `Index` because `System.Index` exists), `IndexConstituent`, `IndexValue`, `MoversSnapshot`, `MarketCapitalisationSnapshot`.
2. Create enumerations, one file each: `IndexStatus` (`Draft`, `Live`, `Retired`), `IndexValueGranularity` (`Hourly`, `Daily`; the earlier value `FiveMinute` no longer exists), `MoversDirection` (`Gainers`, `Losers`), `CapitalisationScopeType` (`Game`, `ItemClass`, `Category`). `MoversSnapshot.WindowKey` stays a `string` (`24-hours`, `7-days`, `30-days`; PROD-8); create `MoversWindowKeys.cs` with the constants `Hours24`, `Days7`, `Days30`, the list `All` and `IsValid(string windowKey)`.
3. Navigation: `IndexConstituent.Index` (type `MarketIndex`), `MarketIndex.Constituents`.
4. Unit test `IndexEntityShapeTests.cs` with the reflection checks of DAT-004 step 5, and `MoversWindowKeysTests.cs`.

**Acceptance.**
- [ ] 5 entity classes, 4 enumerations and `MoversWindowKeys` exist; every column of section 2.3 has a property.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index formulas (DAT-022, DAT-023). Configurations and the migration (DAT-011).

### DAT-007 Site, indexation and operations entities

- Phase: 0
- Size: L
- Model: fast
- Provides: contract:IndexState
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Site/`, `site/src/VirtualEconomyIndex.Domain/Distribution/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Site/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Distribution/`
- Read first: `docs/07-data-model.md` sections 0, 2.4 and 2.6 (tables `job_runs`, `connector_health`, `cache_invalidation_events`, `distribution_posts`, `operational_flags`); `docs/01-decisions.md` SEO-2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for URLs, indexation, search, content, game updates, the link graph, crawler statistics, operations and distribution, including the `IndexState` enumeration and the pure state rule every page depends on.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Site`: `SlugRecord` (table `slugs`), `UrlRedirect`, `ReleaseCohort`, `PageIndexState`, `SearchDocument`, `ContentPage`, `GameUpdate`, `GameUpdateEntity`, `InternalLink`, `LinkGraphReport`, `CrawlerHitsDaily` (table `crawler_hits_daily`), `IndexationCheck`, `JobRun`, `ConnectorHealth`, `CacheInvalidationEvent`. Create, namespace `VirtualEconomyIndex.Domain.Distribution`: `DistributionPost`, `OperationalFlag`. Property names are the column names in PascalCase (`search_impressions_last_90_days` → `SearchImpressionsLast90Days`, `percentile_95_response_milliseconds` → `Percentile95ResponseMilliseconds`).
2. The tables that state their own primary key (`game_update_entities`, `internal_links`, `link_graph_reports`, `crawler_hits_daily`, `connector_health`, `operational_flags`) have no `Identifier` and no `CreatedAtUtc`.
3. Create enumerations, one file each, with exactly the values of the data model: `IndexState` (`Hidden`, `NoIndex`, `Indexable`), `PageType` (the 14 values of `page_index_states.page_type`), `PruneReason` (3), `ReleaseCohortStatus` (`Planned`, `Open`, `Closed`), `SearchDocumentType` (6), `ContentType` (8), `GameUpdateType` (6), `GameUpdateSourceName` (3), `GameUpdateStatus` (4), `GameUpdateEntityType` (`Item`, `Container`, `Collection`), `InternalLinkTargetStatus` (4), `IndexationCheckSourceName` (2), `IndexationCheckDecision` (3), `JobRunStatus` (4), `CircuitState` (`Closed`, `Open`, `HalfOpen`), and in `Distribution/`: `DistributionPostState` (5), `DistributionApprovalState` (4).
4. These columns stay `string` because their values are configuration keys or mixed: `DistributionPost.PostType`, `DistributionPost.ChannelName`, `DistributionPost.RelatedEntityType`, `CrawlerHitsDaily.CrawlerName`, `CrawlerHitsDaily.PageType` (it also holds `Other`), `SlugRecord.EntityType`, `ContentPage.RelatedEntityType`. Create `Distribution/OperationalFlagNames.cs` with the constant `DistributionPaused`.
5. Navigation properties: `PageIndexState.Cohort`, `GameUpdate.Entities` (`List<GameUpdateEntity>`), `GameUpdate.ContentPage`. No others.
6. Create `IndexStateRuleInput.cs`: `public sealed record IndexStateRuleInput(bool IsEditorialOrStatic, bool HasEverHadPrice, bool WasReleasedBefore, bool PassesDataQuality, ReleaseCohortStatus? CohortStatus, bool IsPruned, int? InboundLinkCount, int MinimumInboundLinks)`. Create `IndexStateRule.cs`: `public static IndexState Evaluate(IndexStateRuleInput input)`. Rule, in this order (data model section 2.4, "State rule"): editorial or static → `Indexable`; never had a price and not released before → `Hidden`; pruned → `NoIndex`; `InboundLinkCount` set and below `MinimumInboundLinks` → `NoIndex` (`null` means not yet checked and does not block); `PassesDataQuality` and cohort status `Open` or `Closed` → `Indexable`; otherwise `NoIndex`.
7. Create `ScopeKeys.cs`: `public static class` building `slugs.scope_key` values: `ForItems(short gameIdentifier)` → `game:<n>:item`, `ForCollections` → `game:<n>:collection`, `ForUpdates` → `game:<n>:update`, `ForVariants(int itemIdentifier)` → `item:<n>:variant`, `ForCategories(short gameIdentifier, int? parentCategoryIdentifier)` → `game:<n>:category:<parent or root>`, constants `Marketplaces` = `global:marketplace`, `Indexes` = `global:index`, `Content` = `global:content`.
8. Unit tests: `IndexStateRuleTests.cs` with one case per branch, including "released before and price lost → `NoIndex`, never `Hidden`", "pruned with an open cohort → `NoIndex`", "4 inbound links with minimum 5 → `NoIndex`" and "`null` inbound links → `Indexable`"; `ScopeKeysTests.cs`; `SiteEntityShapeTests.cs` and `DistributionEntityShapeTests.cs` with the reflection checks of DAT-004 step 5.

**Acceptance.**
- [ ] 17 entity classes, 17 enumerations, `IndexStateRule`, `ScopeKeys` and `OperationalFlagNames` exist; every column of the sections listed under "Read first" has a property of the matching type and nullability.
- [ ] `IndexStateRule` has a test for each of its six branches.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The data-quality rules, cohort logic and pruning (workstreams SEO and ING). Configurations and migrations (DAT-010, DAT-012). Sending posts (workstream GRO).

### DAT-008 Account and money entities

- Phase: 0
- Size: L
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Accounts/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Accounts/`
- Read first: `docs/07-data-model.md` sections 0, 2.5 and 2.6; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for accounts, retention features, billing, the API and affiliate clicks. The Identity user class itself is not here because Domain has no packages; it is created in DAT-013.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Accounts`, from section 2.5: `MagicLinkToken`, `NotificationChannel`, `Watchlist`, `WatchlistItem`, `Alert`, `AlertNotificationChannel`, `NotificationThrottleCounter`, `AlertEvent`, `NotificationOutboxMessage` (table `notification_outbox`), `Portfolio`, `InventoryImport`, `NewsletterSubscription`, `PortfolioHolding`, `PortfolioValuationDaily`; from section 2.6: `Subscription`, `Entitlement`, `ExportUsageCounter`, `BillingWebhookEvent`, `ApiKey`, `ApiUsageCounter`, `AffiliateClick`, `AccountDeletion`. The user key is `long UserIdentifier`; there is no navigation property to a user class.
2. `WatchlistItem` has `long Identifier` and the three nullable targets `ItemIdentifier`, `VariantIdentifier`, `IndexIdentifier` (`short?`). `Alert` has no `NotificationChannelIdentifier`: the channels of an alert are `AlertNotificationChannel` rows. The tables that state their own primary key (`alert_notification_channels`, `notification_throttle_counters`, `portfolio_valuation_daily`, `entitlements`, `export_usage_counters`, `api_usage_counters`) have no `Identifier` and no `CreatedAtUtc`.
3. Create enumerations, one file each, with exactly the values of the data model: `NotificationChannelType` (5), `NotificationChannelDisabledReason` (3), `AlertPriceBasis` (`ReferencePrice`, `LowestAsk`), `AlertConditionType` (7, `BackInStock` included), `AlertState` (5), `AlertPauseReason` (`User`, `PlanLimit`), `NotificationOutboxStatus` (5), `HoldingSourceName` (`Manual`, `InventoryImport`), `InventoryImportStatus` (7), `NewsletterListName` (`Weekly`, `DailyDigest`), `NewsletterSubscriptionStatus` (4), `NewsletterSourceName` (5), `BillingPeriod` (`Monthly`, `Yearly`), `SubscriptionStatus` (6, `Paused` included), `PlanName` (`Free`, `Plus`, `Pro`, `Metered49`, `Metered199`, `Metered499`), `EntitlementSourceName` (3), `AccountDeletionReason` (3), `DeviceClass` (4). `Alert.WindowKey` stays a `string` (the values of `MoversWindowKeys`, DAT-006); `ApiKey.TierName`, `Subscription.ProviderName` and `AffiliateClick.PageType` stay `string`.
4. JSON columns: `NotificationOutboxMessage.PayloadJson` and `BillingWebhookEvent.PayloadJson` (column `payload`), `Portfolio.ShareCardSnapshotJson` (column `share_card_snapshot`), `InventoryImport.ResultJson` (column `result`).
5. Navigation: `Watchlist.Items`, `Portfolio.Holdings`, `Alert.NotificationChannels` (`List<AlertNotificationChannel>`), `AlertNotificationChannel.NotificationChannel`.
6. Unit test `AccountEntityShapeTests.cs` with the reflection checks of DAT-004 step 5, plus: `Alert` has no property whose name starts with `NotificationChannelIdentifier`.

**Acceptance.**
- [ ] 22 entity classes and 18 enumerations exist; every column of sections 2.5 and 2.6 (except the Identity tables and the tables of DAT-007) has a property of the matching type and nullability.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `ApplicationUser` and the Identity tables (DAT-013). `JobRun`, `ConnectorHealth`, `CacheInvalidationEvent`, `DistributionPost`, `OperationalFlag` (DAT-007). Any business rule for alerts or billing (workstreams ACC, MON).

### DAT-009 MySQL container fixture

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:MySqlContainerFixture
- Depends on: milestone:skeleton
- Locks: packages
- Owned paths: `site/tests/Shared/DatabaseFixture/MySqlContainerFixture.cs`, `site/tests/Shared/DatabaseFixture/StatementCountingInterceptor.cs`, `site/tests/Shared/DatabaseFixture/ExplainAssert.cs`, `site/tests/Shared/DatabaseFixture/DatabaseFixture.targets`, `site/tests/VirtualEconomyIndex.Data.Tests/VirtualEconomyIndex.Data.Tests.csproj`, `site/tests/VirtualEconomyIndex.Data.Tests/Fixture/`, `site/Directory.Packages.props`
- Read first: `docs/06-architecture.md` sections 2.4 and 12; `docs/07-data-model.md` section 6; `docs/01-decisions.md` TECH-3 and TECH-8; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One Testcontainers MySQL 8.4 fixture, shared as source files so any test project can use it without referencing another test project. The schema chain needs it to test each migration.

**Steps.**
1. In `site/Directory.Packages.props` add `PackageVersion` entries for `Testcontainers.MySql` and `Microsoft.Extensions.TimeProvider.Testing` (latest stable), each only when absent.
2. Create `site/tests/Shared/DatabaseFixture/DatabaseFixture.targets`: an MSBuild file that adds `<Compile Include="$(MSBuildThisFileDirectory)*.cs" LinkBase="Shared/DatabaseFixture" />` and `PackageReference` items for the two packages. A test project opts in with `<Import Project="../Shared/DatabaseFixture/DatabaseFixture.targets" />`. Add that import to `VirtualEconomyIndex.Data.Tests.csproj`.
3. Create `MySqlContainerFixture.cs` (namespace `VirtualEconomyIndex.Testing`, `public class MySqlContainerFixture : IAsyncLifetime`): starts image `mysql:8.4` with database `virtualeconomyindex`, command arguments `--local-infile=0 --character-set-server=utf8mb4 --collation-server=utf8mb4_0900_ai_ci` (like shared hosting, where `LOAD DATA LOCAL INFILE` is usually disabled, TECH-3); exposes `string ConnectionString` (the container connection string), `StatementCountingInterceptor StatementCounter`, `VirtualEconomyIndexDbContext CreateContext()` (options `UseMySQL(ConnectionString)` with the interceptor added), `MySqlConnector.MySqlConnection CreateBulkConnection()`. `InitializeAsync` starts the container and calls `CreateContext().Database.MigrateAsync()`. Protected virtual `Task AfterMigrationsAsync()` is called afterwards and does nothing here.
4. Create `StatementCountingInterceptor.cs`: a `DbCommandInterceptor` counting executed commands; members `int Count`, `void Reset()`, `IReadOnlyList<string> CommandTexts`.
5. Create `ExplainAssert.cs`: `public static Task CanUseIndexAsync(VirtualEconomyIndexDbContext context, string sql, string tableName, string indexName)` runs `EXPLAIN <sql>` and passes when the row for `tableName` names `indexName` in `key` or `possible_keys` (`PRIMARY` for the primary key); otherwise it throws `Xunit.Sdk.XunitException` with the whole plan.
6. In `site/tests/VirtualEconomyIndex.Data.Tests/Fixture/` create `MySqlContainerCollection.cs` (`[CollectionDefinition(Name)]`, `ICollectionFixture<MySqlContainerFixture>`, constant `Name = "MySqlContainer"`) and `MySqlContainerFixtureTests.cs` (trait `Category=Integration`): the container reports a version starting with `8.4`; `SELECT @@local_infile` is 0, so no writer can depend on it; the migrations history table exists; `StatementCounter` counts one statement for one `SELECT 1`.

**Acceptance.**
- [ ] `dotnet test site/tests/VirtualEconomyIndex.Data.Tests --filter "Category=Integration"` starts one container and the four tests pass.
- [ ] No project reference between test projects was added and `site/VirtualEconomyIndex.slnx` is unchanged.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Loading sample data and `ResetAsync` (DAT-035). Importing the targets file into other test projects (each workstream does it in its own test project file).

### DAT-010 Migration `LaunchCatalogue`

- Phase: 0
- Size: L
- Model: senior
- Provides: table:catalogue
- Depends on: DAT-003, DAT-004, DAT-005, DAT-007, DAT-009
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Configurations/Catalogue/`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchCatalogue/`
- Read first: `docs/07-data-model.md` sections 0, 2.1, 2.2 (table `currencies` only), 2.4 (tables `slugs` and `url_redirects` only), 5 and 6; `docs/06-architecture.md` section 2.4; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The first launch migration: all catalogue tables plus `currencies`, `slugs` and `url_redirects`, with the seed rows for the game, its item classes and the currencies.

**Steps.**
1. Create one configuration class per entity in `Data/Configurations/Catalogue/` following convention 4: the 13 catalogue entities of DAT-004 plus `CurrencyConfiguration`, `SlugRecordConfiguration` and `UrlRedirectConfiguration` (16 files). Declare every unique key, index and foreign key of the data model, including `items.default_variant_identifier` → `item_variants` (restrict) and `games.native_currency_identifier` → `currencies`. `attributes` columns use column type `json`. `item_variants.market_hash_name`, `marketplace_variant_mappings.external_item_identifier`, `url_redirects.from_path`, and every `slug`, `path`, `source_key` column use collation `utf8mb4_0900_bin`. `MarketplaceVariantMappingConfiguration` declares no foreign key to `marketplaces` (that table arrives in DAT-011, which adds the key).
2. Seed with `HasData` (fixed identifiers, `created_at_utc` 2026-12-16 00:00:00):
   - `games`: identifier 1, slug `cs2`, name `Counter-Strike 2`, short name `CS2`, source game key `730`, economy type `SteamCommunityMarket`, released, sort order 1, native currency null.
   - `item_classes` for game 1, identifiers 1 to 12 in this order with sort order equal to the identifier: `WeaponSkin` (Weapon skin / Weapon skins), `Knife` (Knife / Knives), `Gloves` (Gloves / Gloves), `Sticker` (Sticker / Stickers), `Agent` (Agent / Agents), `Charm` (Charm / Charms), `Container` (Container / Containers), `Key` (Key / Keys), `Patch` (Patch / Patches), `MusicKit` (Music kit / Music kits), `Graffiti` (Graffiti / Graffiti), `Other` (Other item / Other items). Template `Container` for `Container`, otherwise `Item`.
   - `currencies`, type `Fiat`, 2 decimal places (0 for `JPY`, `KRW`, `HUF`, `ISK`, `IDR`), identifiers in this order starting at 1: `USD`, `EUR`, `GBP`, `DKK`, `PLN`, `BRL`, `TRY` (these seven have `is_selectable` 1), then `JPY`, `CZK`, `HUF`, `RON`, `SEK`, `CHF`, `ISK`, `NOK`, `AUD`, `CAD`, `CNY`, `HKD`, `IDR`, `ILS`, `INR`, `KRW`, `MXN`, `MYR`, `NZD`, `PHP`, `SGD`, `THB`, `ZAR` (`is_selectable` 0). Use the ISO 4217 English names and the usual symbols (`$`, `€`, `£`, `kr`, `zł`, `R$`, `₺`; the code itself where no common symbol exists).
3. Rebase on `main`, then run `dotnet ef migrations add LaunchCatalogue --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`. Open the generated file and confirm the database character set and collation: add as the first statement `migrationBuilder.Sql("ALTER DATABASE CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;")`.
4. Integration tests in `Migrations/LaunchCatalogue/LaunchCatalogueMigrationTests.cs` (collection `MySqlContainerCollection.Name`): all 16 tables exist in `information_schema.tables`; `item_variants.market_hash_name` has collation `utf8mb4_0900_bin`; unique key `uq_items_game_identifier_slug` exists; inserting two items with the same game and slug fails; seed counts are 1 game, 12 item classes, 31 currencies of which 7 selectable; deleting a game that has items fails (restrict).

**Acceptance.**
- [ ] Exactly one new migration named `LaunchCatalogue` exists and `dotnet ef migrations has-pending-model-changes --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web` reports none.
- [ ] Every table, column, key and index of the sections listed under "Read first" exists with the documented type (checked by the tests of step 4 and by reading the migration).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rows that arrive from jobs: rarities, categories, items (data model section 5). All other table groups (DAT-011 to DAT-013).

### DAT-011 Migration `LaunchMarketData`

- Phase: 0
- Size: L
- Model: senior
- Provides: table:marketplaces-and-prices, table:indexes-movers-capitalisation
- Depends on: DAT-010, DAT-005, DAT-006
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Configurations/Pricing/`, `site/src/VirtualEconomyIndex.Data/Configurations/Indexes/`, `site/src/VirtualEconomyIndex.Data/Configurations/Catalogue/MarketplaceVariantMappingConfiguration.cs`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchMarketData/`
- Read first: `docs/07-data-model.md` sections 0, 2.2, 2.3, 3 and 6; `docs/01-decisions.md` TECH-3 and DATA-2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The second launch migration: marketplaces, all price tables, exchange rates, indexes, movers and capitalisation. No table is partitioned (TECH-3).

**Steps.**
1. Create configurations in `Data/Configurations/Pricing/` for `Marketplace`, `MarketplaceListingSummary`, `PriceObservation`, `PriceRollupHourly`, `PriceRollupDaily`, `ReferencePrice`, `ReferencePriceHourly`, `ReferencePriceDaily`, `ExchangeRate` and in `Data/Configurations/Indexes/` for `MarketIndex` (table `indexes`), `IndexConstituent`, `IndexValue`, `MoversSnapshot`, `MarketCapitalisationSnapshot`. `MoversSnapshot.Position` maps to column `position`; `IndexConstituent.Position` likewise. `index_values.granularity` has length 16 and `movers_snapshots.window_key` length 8. Two names use the short forms of convention 4: `ix_marketplace_listing_summaries_marketplace_last_seen` and `uq_movers_snapshots_game_window_direction_position`.
2. The four high-volume price entities (`PriceObservation`, `PriceRollupHourly`, `PriceRollupDaily`, `ReferencePriceHourly`) are mapped with their composite keys and the secondary time indexes of data model section 2.2 (`ix_price_observations_observed_at_utc`, `ix_price_rollups_hourly_bucket_start_utc`, `ix_price_rollups_daily_bucket_date`; `reference_price_hourly` has none beyond its primary key), and declare no foreign keys. Entity Framework Core creates them like every other table.
3. Edit `MarketplaceVariantMappingConfiguration.cs` to add the foreign key to `marketplaces` (restrict).
4. Rebase on `main`, then `dotnet ef migrations add LaunchMarketData --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`.
5. Integration tests in `Migrations/LaunchMarketData/LaunchMarketDataMigrationTests.cs`: all 14 tables exist; none of the four high-volume price tables is partitioned or has a row in `information_schema.referential_constraints`; inserting the same `(variant_identifier, marketplace_identifier, observed_at_utc)` twice with `INSERT IGNORE` leaves one row; `reference_prices.listed_value` is `decimal(20,4)`; `index_values` primary key is `(index_identifier, granularity, period_start_utc)` and a row with granularity `Hourly` can be inserted; `movers_snapshots` accepts window key `24-hours` and rejects a duplicate `(game_identifier, window_key, direction, position)`.

**Acceptance.**
- [ ] Exactly one new migration named `LaunchMarketData` exists; the model has no pending changes.
- [ ] `SHOW CREATE TABLE price_observations` shows no `PARTITION BY` and no foreign key.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Retention (DAT-029, `job:DataRetentionJob`). Rows of `marketplaces` and `indexes` (job `MarketplaceConfigurationSyncJob`, workstream ING).

### DAT-012 Migration `LaunchSiteOperations`

- Phase: 0
- Size: L
- Model: standard
- Provides: table:urls-indexation-search-content, table:growth-and-distribution
- Depends on: DAT-011, DAT-007
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Configurations/Site/`, `site/src/VirtualEconomyIndex.Data/Configurations/Distribution/`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSiteOperations/`
- Read first: `docs/07-data-model.md` sections 0, 2.4, 2.6 (tables `job_runs`, `job_state`, `application_log`, `connector_health`, `cache_invalidation_events`, `distribution_posts`, `operational_flags`), 5 and 6; `docs/06-architecture.md` sections 4.1 (`job_state`) and 9.7 (`application_log`); `docs/01-decisions.md` TECH-4, TECH-10, SEO-2 and HOST-7; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The third launch migration: release cohorts, page index states, search documents with the `ngram` full-text index, content pages, game updates, the link graph, crawler statistics, indexation checks, the five operations tables (`job_runs`, `job_state`, `application_log`, `connector_health`, `cache_invalidation_events`), distribution posts and operational flags (17 tables).

**Steps.**
1. Create configurations in `Data/Configurations/Site/` for `ReleaseCohort`, `PageIndexState`, `SearchDocument`, `ContentPage`, `GameUpdate`, `GameUpdateEntity`, `InternalLink`, `LinkGraphReport`, `CrawlerHitsDaily`, `IndexationCheck`, `JobRun`, `JobState`, `ApplicationLogEntry`, `ConnectorHealth`, `CacheInvalidationEvent`, and in `Data/Configurations/Distribution/` for `DistributionPost` and `OperationalFlag`. Primary keys, unique keys and indexes exactly as the data model states them, named by convention 4.
2. Details the data model leaves open: `page_index_states.demand_score` is `decimal(7,6)`; shares are `decimal(5,4)`; `click_depth` and `attempt_count` are `byte`. Foreign keys: `page_index_states` to `games`, `release_cohorts` and `game_updates`; `game_updates` to `games` and `content_pages`; `content_pages` and `search_documents` to `games`; `indexation_checks` to `release_cohorts` (all restrict); `game_update_entities` to `game_updates` (cascade); `internal_links.source_page_identifier` to `page_index_states` (cascade) and `target_page_identifier` (set null). Binary collation on every `url_path`, `source_path`, `target_url_path`, `slug`, `source_key`, `content_hash` and `deduplication_key` column.
3. Seed with `HasData` (`created_at_utc` 2026-12-16 00:00:00 where the table has the column): `release_cohorts` with identifiers and cohort numbers 1 to 5, size limits 300, 1500, 5000, 10000, 20000 (SEO-2), status `Planned`, counts 0, indexed share 0; `operational_flags` with one row `DistributionPaused`, `is_set` 0, `updated_at_utc` 2026-12-16 00:00:00, `updated_by` `Migration`.
4. Rebase on `main`, then `dotnet ef migrations add LaunchSiteOperations --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`.
5. In `Up`, after the generated code, add `migrationBuilder.Sql("ALTER TABLE search_documents ADD FULLTEXT INDEX ft_search_documents_title_search_text (title, search_text) WITH PARSER ngram;")`; in `Down` drop that index before the table.
6. Integration tests in `Migrations/LaunchSiteOperations/LaunchSiteOperationsMigrationTests.cs` (collection `MySqlContainerCollection.Name`): the 17 tables exist; `job_state` has the primary key `job_name` and `application_log` the index on `logged_at_utc`; `information_schema.statistics` has index `ft_search_documents_title_search_text` of type `FULLTEXT`; after inserting a search document titled `AK-47 | Redline`, `SELECT COUNT(*) FROM search_documents WHERE MATCH(title, search_text) AGAINST('redl' IN BOOLEAN MODE)` is 1; a second `page_index_states` row with the same `url_path` fails; `release_cohorts` has 5 rows with the sizes of step 3; `operational_flags` has the row `DistributionPaused` with `is_set` 0; a second `game_updates` row with the same game, source name and source key fails; deleting a `page_index_states` row removes its `internal_links` rows; `crawler_hits_daily` has the four-column primary key of the data model.

**Acceptance.**
- [ ] Exactly one new migration named `LaunchSiteOperations` exists; the model has no pending changes.
- [ ] The full-text index exists with the `ngram` parser (`SHOW CREATE TABLE search_documents`).
- [ ] `page_index_states` has all 31 columns of data model section 2.4 besides `identifier` and `created_at_utc` (count them in a test against `information_schema.columns`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `slugs` and `url_redirects` (already in DAT-010). Filling these tables (jobs in workstreams ING, SEO and GRO; sample data in DAT-034).

### DAT-013 Migration `LaunchAccounts`

- Phase: 0
- Size: L
- Model: senior
- Provides: table:accounts-and-retention-features, table:money-api-operations, table:accounts-and-retention-additions, table:growth-and-distribution
- Depends on: DAT-012, DAT-008
- Locks: schema, packages
- Owned paths: `site/src/VirtualEconomyIndex.Data/Identity/`, `site/src/VirtualEconomyIndex.Data/Configurations/Accounts/`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/src/VirtualEconomyIndex.Data/VirtualEconomyIndex.Data.csproj`, `site/Directory.Packages.props`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchAccounts/`
- Read first: `docs/07-data-model.md` sections 0, 2.5, 2.6 and 6; `docs/06-architecture.md` section 2.4; `docs/01-decisions.md` TECH-11; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The fourth launch migration: ASP.NET Core Identity tables with `long` keys under the documented names, and all account, newsletter, inventory, billing, API, affiliate and deletion-log tables (29 tables).

**Steps.**
1. Ensure `Microsoft.AspNetCore.Identity.EntityFrameworkCore` has a `PackageVersion` in `site/Directory.Packages.props` and a `PackageReference` in the Data project file (add each only when absent).
2. Create in `Data/Identity/`: `ApplicationUser.cs` (`public sealed class ApplicationUser : IdentityUser<long>` with added properties `DisplayName`, `PreferredCurrencyCode`, `LastSignedInAtUtc`, `MarketingConsentAtUtc`, `TimeZoneName`, `TimeOnly? QuietHoursStartLocal`, `TimeOnly? QuietHoursEndLocal`, `InactivityWarningSentAtUtc`, `CreatedAtUtc`), `ApplicationRole.cs` (`IdentityRole<long>`) and `ApplicationUserLogin.cs` (`IdentityUserLogin<long>` with `string? ProviderAvatarUrl`). The context is not changed to `IdentityDbContext`; the Identity entity types are added to the model by the configurations below. Workstream ACC registers `UserStore<ApplicationUser, ApplicationRole, VirtualEconomyIndexDbContext, long, IdentityUserClaim<long>, IdentityUserRole<long>, ApplicationUserLogin, IdentityUserToken<long>, IdentityRoleClaim<long>>`.
3. Create in `Data/Configurations/Accounts/`: `ApplicationUserConfiguration` (table `users`, `Id` → column `identifier`, `LockoutEnd` → `lockout_end_utc` as `datetime(0)` with a `DateTimeOffset`-to-UTC-`DateTime` converter, the two quiet-hours columns as `time`, `uq_users_normalized_user_name`, `ix_users_normalized_email`, string lengths of the data model), `ApplicationRoleConfiguration` (`roles`), `ApplicationUserLoginConfiguration` (`user_external_logins`, `ProviderDisplayName` length 100, `ProviderAvatarUrl` length 500), `UserTokenConfiguration` (`user_tokens`), `UserClaimConfiguration` (`user_claims`), `UserRoleConfiguration` (`user_roles`), `RoleClaimConfiguration` (`role_claims`). In every Identity table `Id` maps to `identifier`, `UserId` to `user_identifier`, `RoleId` to `role_identifier`.
4. Create one configuration per entity of DAT-008 (22 files) with every key and index of the data model. Rules the data model leaves open:
   - Foreign keys to `users` cascade, except `notification_outbox`, `subscriptions` and `newsletter_subscriptions` (`SetNull`). `account_deletions.user_identifier` has no foreign key.
   - `alert_notification_channels`: both keys cascade. `inventory_imports`: user and portfolio cascade. `portfolios.last_inventory_import_identifier`, `newsletter_subscriptions.notification_channel_identifier`, `entitlements.subscription_identifier` and `alert_events.notification_outbox_identifier`: `SetNull`. References to variants, items, indexes, marketplaces and games restrict.
   - Check constraints: `ck_alerts_exactly_one_target` as `(variant_identifier IS NULL) <> (index_identifier IS NULL)`; `ck_watchlist_items_exactly_one_target` as `((item_identifier IS NOT NULL) + (variant_identifier IS NOT NULL) + (index_identifier IS NOT NULL)) = 1`.
   - Defaults: `alerts.price_basis` `ReferencePrice`, `is_repeating` 0, `cooldown_minutes` 1440, `is_armed` 1, `trigger_count` 0; `portfolios.is_share_enabled` 0 and `is_steam_name_shown` 0; `newsletter_subscriptions.re_engagement_email_count` 0.
   - `entitlements` has primary key `user_identifier`. JSON columns use column type `json`. `share_token` and `result_token` are `char(22)` with binary collation; every `*_hash` column is `char(64)` with binary collation. Totals named `total_value` and `total_cost` are `decimal(20,4)`.
5. Rebase on `main`, then `dotnet ef migrations add LaunchAccounts --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`.
6. Integration tests in `Migrations/LaunchAccounts/LaunchAccountsMigrationTests.cs` (collection `MySqlContainerCollection.Name`): all 29 tables exist (7 Identity, 22 others); a `UserManager<ApplicationUser>` built on the fixture context creates a user, adds an external login (`Steam`, a 17-digit key) and finds the user by that login; deleting the user removes its watchlists, alerts, alert channels, portfolios and inventory imports, and sets `subscriptions.user_identifier` and `newsletter_subscriptions.user_identifier` to null; an alert with both or neither target is rejected; a watchlist entry with two targets or none is rejected, and the same item twice in one watchlist is rejected; one alert accepts two `alert_notification_channels` rows; `alerts` has no column `notification_channel_identifier`; `alert_events` rejects a duplicate `(alert_identifier, trigger_bucket_utc)`; `notification_outbox` rejects a duplicate `deduplication_key`; `newsletter_subscriptions` rejects a duplicate `(normalized_email, list_name)`.

**Acceptance.**
- [ ] Exactly one new migration named `LaunchAccounts` exists; the model has no pending changes.
- [ ] No table has a column named `id`, `user_id` or `role_id` (query `information_schema.columns` in a test).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Registering Identity services, sign-in flows, cookie settings (workstream ACC). Billing logic (workstream MON).

### DAT-014 Launch schema verification

- Phase: 0
- Size: M
- Model: standard
- Provides: milestone:launch-schema
- Depends on: DAT-013
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSchema/`
- Read first: `docs/07-data-model.md` sections 0 to 3, 5 and 6; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Proof that the four migrations together create every table of the data model with its seed data, so every later task can rely on `milestone:launch-schema`.

**Steps.**
1. Create `Migrations/LaunchSchema/ExpectedSchema.cs` in the test project: a static list of every table name of data model sections 2.1 to 2.6 (76 tables; DAT-084 and DAT-085 later add those of sections 2.7 and 2.8: 16 from `LaunchCatalogue`, 14 from `LaunchMarketData`, 17 from `LaunchSiteOperations`, 29 from `LaunchAccounts`, the Identity tables `users`, `user_external_logins`, `user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims` included), and for each table its primary key columns in order.
2. Create `LaunchSchemaConformanceTests.cs` (collection `MySqlContainerCollection.Name`): (a) the set of base tables in the database, excluding the migrations history table, equals the expected list exactly; (b) every primary key matches; (c) every table has engine `InnoDB` and collation `utf8mb4_0900_ai_ci`; (d) every column whose name ends with `_utc` has type `datetime` with precision 0; (e) every `DECIMAL` column named `price`, `*_price`, `expected_value` or `opening_cost` is `decimal(18,4)`; (f) no column or table name ends with `_id`, `_qty`, `_amt`, `_num` or `_dt` or contains one of them followed by an underscore (TECH-14), and no object name is longer than 64 characters; (g) the four high-volume price tables are not partitioned and have no foreign keys, and the total count of foreign keys elsewhere is at least 60 (list them in the failure message); (h) `index_values.granularity` accepts `Hourly` and `Daily`, `alerts` has no column `notification_channel_identifier`, `watchlist_items` has the primary key `identifier`, and the check constraints `ck_alerts_exactly_one_target` and `ck_watchlist_items_exactly_one_target` exist.
3. Add test `SeedDataTests.cs`: games 1, item classes 12, currencies 31, release cohorts 5, operational flags 1; applying migrations a second time changes nothing.
4. Add test `EmptyDatabaseMigrationTests.cs`: start a second, fresh container, apply migrations one at a time in order with `IMigrator.MigrateAsync(<name>)`, then migrate down to `0` and up again without error.
5. Run `dotnet ef migrations has-pending-model-changes --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`. Only when a test of step 2 or this command shows a difference from the data model, add one corrective migration named `Dat014LaunchSchemaCorrections` (a merged migration is never edited) and list each correction in the completion note.

**Acceptance.**
- [ ] The conformance, seed and empty-database tests pass against `mysql:8.4`.
- [ ] `has-pending-model-changes` reports no changes.
- [ ] The completion note lists the final table count (74 expected) and any correction made.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** New tables or columns not in the data model. Sample data (DAT-032 to DAT-034).

### DAT-015 Reference price calculator

- Phase: 0
- Size: M
- Model: senior
- Provides: calculator:ReferencePrice
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/ReferencePriceCalculation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/ReferencePriceCalculation/`
- Read first: `docs/02-product-specification.md` sections 2.3 and 4 (rows "Lowest ask", "Reference price", "Listings" and the outlier filter); `docs/01-decisions.md` PROD-2, PROD-4, PROD-5; `docs/07-data-model.md` section 2.2 (table `reference_prices`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The one implementation of the neutral price of a variant: the median of eligible lowest asks, with the outlier rule of PROD-4.

**Steps.**
1. Create `MarketplaceAsk.cs` (`record MarketplaceAsk(short MarketplaceIdentifier, decimal LowestPrice, int Quantity, DateTime LastSeenAtUtc, bool IncludesInReferencePrice)`), `ReferencePriceRule.cs` (`record ReferencePriceRule(TimeSpan MaximumAge, decimal OutlierFactor, int MinimumMarketplaces)`; defaults come from `ReferencePrice:*`, architecture section 8) and `ReferencePriceResult.cs` (`decimal? Price`, `decimal? LowestPrice`, `decimal? HighestPrice`, `short? LowestMarketplaceIdentifier`, `int MarketplaceCount`, `int TotalQuantity`, `decimal ListedValue`, `bool IsLowConfidence`, `IReadOnlyList<short> ExcludedMarketplaceIdentifiers`).
2. Create `ReferencePriceCalculator.cs` with `Calculate(IReadOnlyList<MarketplaceAsk> asks, ReferencePriceRule rule, DateTime nowUtc, decimal? previousDailyClose)`:
   - Eligible: `IncludesInReferencePrice`, age at most `MaximumAge`, quantity at least 1, price above 0. The Steam Community Market is one marketplace like any other (PROD-2).
   - Outliers: with 3 or more eligible asks take their median and exclude every ask above `OutlierFactor × median` or below `median ÷ OutlierFactor`. With 1 or 2 and a `previousDailyClose`, apply the same bounds around that close.
   - `Price` is the median of what remains (even count: mean of the two middle values), rounded to 2 decimals half away from zero. Fewer than `MinimumMarketplaces` remaining: `Price`, `LowestPrice`, `HighestPrice` are `null`, the counts and `ListedValue` are 0.
   - `LowestMarketplaceIdentifier`: the cheapest remaining ask; a tie goes to the most recent `LastSeenAtUtc`, then the lowest identifier. `TotalQuantity` and `ListedValue` (sum of price × quantity) cover the remaining asks. `IsLowConfidence` is true for 1 or 2 remaining.
3. Tests (`ReferencePriceCalculatorTests.cs`, rule 360 minutes, factor 2.0, minimum 1):
   - Asks 31.20 (quantity 12), 30.85 (5), 32.10 (8), 35.40 (140): price 31.65, count 4, lowest 30.85, highest 35.40, quantity 165, listed value 5,741.45.
   - 30.85, 31.20, 32.10: 31.20. 30.00 and 31.01: 30.51, low confidence.
   - 10.00, 30.85, 31.20, 32.10: 10.00 excluded, price 31.20, count 3. 30.00, 31.00, 70.00: 70.00 excluded, price 30.50.
   - 30.00 and 31.00 with previous close 10.00: no price. Without a close: 30.50.
   - An ask seen 361 minutes ago is ignored, one seen exactly 360 minutes ago counts; quantity 0 and `IncludesInReferencePrice` false are ignored; an empty list gives no price.

**Acceptance.**
- [ ] Every case of step 3 is a passing test.
- [ ] The Domain project still has no package reference.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The 5-minute schedule (PROD-3; specification section 4) and the "hold a move above 50 percent" rule of specification section 4, which needs stored state: both belong to `job:ReferencePriceJob` (workstream ING). The ingestion outlier rule of factor 10 (workstream ING).

### DAT-016 Spread calculator

- Phase: 0
- Size: S
- Model: fast
- Provides: calculator:Spread
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/SpreadCalculation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/SpreadCalculation/`
- Read first: `docs/02-product-specification.md` section 4 (rows "Highest bid" and "Spread"); `docs/07-data-model.md` section 2.2 (column `reference_prices.spread_percent`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Spread in dollars and percent between the lowest ask and the highest bid.

**Steps.**
1. Create `SpreadResult.cs`: `record SpreadResult(decimal Amount, decimal Percent, bool IsCrossedMarket)`.
2. Create `SpreadCalculator.cs`: `static decimal? HighestBid(IEnumerable<decimal?> buyOrderPrices)` (maximum of the values above 0, `null` when none) and `static SpreadResult? Calculate(decimal? lowestAsk, decimal? highestBid)`: `null` when either is `null` or the ask is not above 0; `Amount = ask − bid`; `Percent = Amount ÷ ask × 100` rounded to 4 decimals; `IsCrossedMarket` when the amount is negative (the value is kept as it is).
3. Tests (`SpreadCalculatorTests.cs`): ask 30.85, bid 29.50 → 1.35 and 4.3760; ask 31.20, bid 29.50 → 1.70 and 5.4487; ask 30.00, bid 30.60 → −0.60, −2.0000, crossed; no bid → `null`; `HighestBid` of `null`, 29.50, 28.00 is 29.50.

**Acceptance.**
- [ ] Every case of step 3 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading buy orders (`job:ReferencePriceJob`, workstream ING). The "crossed market" label (workstream WEB).

### DAT-017 Price change calculator

- Phase: 0
- Size: S
- Model: fast
- Provides: calculator:PriceChange
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/PriceChangeCalculation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/PriceChangeCalculation/`
- Read first: `docs/02-product-specification.md` section 4 (rows "24 hour change", "7 day and 30 day change", "All-time high and low"); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The three change percentages of a price and its all-time extremes, with one rule for which earlier value each compares against.

**Steps.**
1. Create `PriceChangeReferenceTimes.cs`: `record PriceChangeReferenceTimes(DateTime HourlyBucket24HoursAgoUtc, DateOnly DailyClose7DaysAgo, DateOnly DailyClose30DaysAgo)` with `static For(DateTime nowUtc)`: the start of the hour 24 hours before `nowUtc`, and the dates 7 and 30 days before the date of `nowUtc`.
2. Create `PriceChangeSet.cs` (`record PriceChangeSet(PercentageChange? Change24Hours, PercentageChange? Change7Days, PercentageChange? Change30Days)`) and `PriceChangeCalculator.cs` with `Calculate(decimal? currentPrice, decimal? hourlyPrice24HoursAgo, decimal? dailyClose7DaysAgo, decimal? dailyClose30DaysAgo)`; each change is `PercentageChange.Between` (DAT-001). A missing earlier value gives `null`; nothing is interpolated.
3. Create `DailyClose.cs` (`record DailyClose(DateOnly Date, decimal Close)`), `PriceExtremes.cs` (`record PriceExtremes(DailyClose High, DailyClose Low, DateOnly FirstObservationDate)`) and `PriceExtremesCalculator.cs` with `static PriceExtremes? Find(IReadOnlyList<DailyClose> closes)`: maximum and minimum close, the earliest date on a tie, `null` for an empty list.
4. Tests: now 2027-01-01 12:34 → bucket 2026-12-31 12:00, dates 2026-12-25 and 2026-12-02; current 31.65 against 31.40, 30.10 and 33.00 → 0.7962, 5.1495, −4.0909; a missing or zero earlier value → `null`; extremes of (1 Dec, 30.00), (2 Dec, 33.00), (3 Dec, 33.00), (4 Dec, 29.00) → high 33.00 on 2 Dec, low 29.00 on 4 Dec, first observation 1 Dec.

**Acceptance.**
- [ ] Every case of step 4 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading history (`job:ReferencePriceJob-changes`, workstream ING). The rule that a new extreme needs the low-confidence badge to be absent is applied by the caller.

### DAT-018 Liquidity score calculator

- Phase: 0
- Size: S
- Model: standard
- Provides: calculator:LiquidityScore
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/LiquidityScoreCalculation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/LiquidityScoreCalculation/`
- Read first: `docs/02-product-specification.md` section 4 (row "Liquidity score"); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The 0 to 100 liquidity score and its label, exactly as the specification defines it.

**Steps.**
1. Create `LiquidityScoreRule.cs`: `record LiquidityScoreRule(decimal VolumeWeight, decimal ListingsWeight, decimal MarketplacesWeight, decimal SpreadWeight, int VolumeSaturation, int ListingsSaturation, int MarketplacesSaturation, decimal SpreadSaturationPercent)` with `static Default` = (0.40, 0.30, 0.20, 0.10, 100, 500, 8, 30).
2. Create `LiquidityLabel.cs` (`VeryLow`, `Low`, `Medium`, `High`) and `LiquidityScoreCalculator.cs`:
   - `static int Calculate(decimal? averageDailyVolume7Days, int listings, int eligibleMarketplaces, decimal? spreadPercent, LiquidityScoreRule rule)`: `V = min(1, log10(1 + volume) ÷ log10(1 + VolumeSaturation))`, `L = min(1, log10(1 + listings) ÷ log10(1 + ListingsSaturation))`, `M = min(1, marketplaces ÷ MarketplacesSaturation)`, `S = 1 − min(1, max(0, spreadPercent) ÷ SpreadSaturationPercent)`. A `null` volume moves its weight to `L`; a `null` spread (no bid) makes `S` 0. The result is `100 × (weighted sum)` rounded half away from zero to an integer and clamped to 0 to 100. `Math.Log10` on `double` is allowed here.
   - `static LiquidityLabel GetLabel(int score)`: 0 to 24, 25 to 49, 50 to 74, 75 to 100.
3. Tests (`LiquidityScoreCalculatorTests.cs`, default rule; volume, listings, marketplaces, spread → score): (20, 165, 4, 5.4487) → 69; (20, 165, 4, 4.3760) → 70; (`null`, 165, 4, `null`) → 68; (100, 500, 8, 0) → 100; (0, 0, 0, `null`) → 0; (20, 165, 4, −2) → 71 (a crossed market counts as spread 0); (20, 165, 4, 45) scores the same as spread 30. Labels at 24, 25, 49, 50, 74, 75.

**Acceptance.**
- [ ] Every case of step 3 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Collecting volume and listings (`job:ReferencePriceJob-changes`, workstream ING). Label text (resource files of workstream WEB).

### DAT-019 Market capitalisation calculator

- Phase: 1
- Size: S
- Model: standard
- Provides: calculator:MarketCapitalisation
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Pricing/MarketCapitalisationCalculation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/MarketCapitalisationCalculation/`
- Read first: `docs/02-product-specification.md` section 4 (rows "Market capitalisation of a variant" and "Market capitalisation of a game"); `docs/01-decisions.md` POS-3; `docs/07-data-model.md` section 2.3 (table `market_capitalisation_snapshots`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Listed market capitalisation of a variant and of a scope (game, item class or category), based on listed supply.

**Steps.**
1. Create `VariantCapitalisationInput.cs`: `record VariantCapitalisationInput(int VariantIdentifier, decimal? ReferencePrice, int MarketplaceCount, IReadOnlyList<int> DailyListingTotals, long? EstimatedSupply)`; `DailyListingTotals` holds the total listed quantity of each of the last 7 days that has one.
2. Create `CapitalisationTotal.cs`: `record CapitalisationTotal(decimal ListedValue, decimal? EstimatedCapitalisation, int VariantCount, int PricedVariantCount)`.
3. Create `MarketCapitalisationCalculator.cs`:
   - `static decimal ListedSupply(IReadOnlyList<int> dailyListingTotals)`: the median (even count: mean of the two middle values); 0 for an empty list.
   - `static decimal? VariantCapitalisation(decimal? referencePrice, decimal listedSupply)`: price × supply; `null` without a price.
   - `static CapitalisationTotal Total(IReadOnlyList<VariantCapitalisationInput> variants, int minimumMarketplaces)`: `ListedValue` is the sum of `VariantCapitalisation` over variants with a price from at least `minimumMarketplaces` marketplaces (2 in the specification); `PricedVariantCount` counts those variants; `EstimatedCapitalisation` is the sum of price × `EstimatedSupply` over the same variants and `null` when any of them has no `EstimatedSupply`.
4. Tests (`MarketCapitalisationCalculatorTests.cs`): totals 150, 160, 165, 170, 158, 162, 166 → supply 162; 150, 160, 162, 170 → 161; price 31.65 × 162 = 5,127.30. Scope of four variants, minimum 2: (31.65, 4 marketplaces, supply 162), (2.00, 2, supply 1,000), (500.00, 1, supply 3), (no price) → listed value 7,127.30, variant count 4, priced 2, estimated capitalisation `null`.

**Acceptance.**
- [ ] Every case of step 4 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading listings history and writing snapshots (`job:MarketCapitalisationJob`, workstream ING). The label "Listed market capitalisation" (workstream WEB).

### DAT-020 Exterior distribution calculator

- Phase: 0
- Size: M
- Model: standard
- Provides: calculator:ExteriorDistribution
- Depends on: DAT-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Catalogue/CounterStrike2/ExteriorDistribution/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/CounterStrike2/ExteriorDistribution/`
- Read first: `docs/02-product-specification.md` section 4.1 (bullets on `P(exterior)` and `P(StatTrak)`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** For one Counter-Strike 2 item, the probability that an opened case gives each exterior and each StatTrak state. This is the game-specific input of the case expected value.

**Steps.**
1. Create `ExteriorDropBands.cs`: `record ExteriorDropBands(decimal FactoryNew, decimal MinimalWear, decimal FieldTested, decimal WellWorn, decimal BattleScarred)`; the constructor throws unless the five values sum to 1; `static Default` = (0.03, 0.24, 0.33, 0.24, 0.16).
2. Create `ExteriorDistributionCalculator.cs` with `static IReadOnlyDictionary<Exterior, decimal> Calculate(decimal minimumFloat, decimal maximumFloat, ExteriorDropBands bands)`. Model: a raw float is drawn from one of the five bands of `ExteriorFloatBands` (DAT-003) with the band's probability, uniformly inside the band, then mapped to `minimumFloat + raw × (maximumFloat − minimumFloat)`; the result is the share of raw floats whose mapped value falls in each exterior. Compute it exactly by intersecting intervals: for each exterior, map its float bounds back to raw space, clamp to 0 to 1, and add, for each band, band probability × overlap length ÷ band length. Exteriors with probability 0 are left out. Requires `0 ≤ minimum < maximum ≤ 1`.
3. Create `CounterStrike2OutcomeProbability.cs` (`record (Exterior Exterior, bool IsStatTrak, decimal Probability)`) and `CounterStrike2OutcomeProbabilityBuilder.cs` with `static IReadOnlyList<CounterStrike2OutcomeProbability> Build(decimal minimumFloat, decimal maximumFloat, decimal statTrakProbability, ExteriorDropBands bands)`: each exterior probability times `statTrakProbability` (StatTrak) and times `1 − statTrakProbability` (normal); with probability 0 only the normal rows.
4. Tests (default bands, 4 decimals): range 0.00 to 1.00 → 0.0300, 0.2400, 0.3300, 0.2400, 0.1600; range 0.10 to 0.70 → no Factory New, Minimal Wear 0.0700, Field-Tested 0.7748, Well-Worn 0.0339, Battle-Scarred 0.1212; range 0.00 to 0.50 → 0.2400, 0.2452, 0.4450, 0.0407, 0.0291; every result sums to 1 within 0.0000001; `Build(0.10, 0.70, 0.10, …)` has 8 rows, StatTrak Field-Tested 0.0775 and normal Field-Tested 0.6974; with StatTrak probability 0 it has 4 rows.

**Acceptance.**
- [ ] Every case of step 4 is a passing test.
- [ ] Nothing outside `Catalogue/CounterStrike2/` is changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The share of a float range per exterior for the float tool (`calculator:FloatRange`, workstream TLS; that is a share of the range, not a drop probability). Verifying Valve's odds (the specification marks them "Verify"; the methodology page states the model).

### DAT-021 Case expected value calculator

- Phase: 0
- Size: M
- Model: senior
- Provides: calculator:CaseExpectedValue
- Depends on: DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Catalogue/ContainerValuation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/ContainerValuation/`
- Read first: `docs/02-product-specification.md` sections 4.1 and 5.4 (worked example); `docs/07-data-model.md` section 2.1 (tables `container_contents`, `container_rarity_odds`, `container_valuation_daily`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Expected value, return and chance of profit of opening a container, game-neutral: the caller supplies tiers, items and priced outcomes.

**Steps.**
1. Create the input records: `ContainerOutcome(int VariantIdentifier, decimal Probability, decimal? Price)` (probability within its item), `ContainerItem(int ItemIdentifier, decimal? ExplicitProbability, IReadOnlyList<ContainerOutcome> Outcomes)`, `ContainerTier(decimal Probability, IReadOnlyList<ContainerItem> Items)`, `CaseExpectedValueInput(IReadOnlyList<ContainerTier> Tiers, decimal Cost, decimal MinimumPricedShare)`.
2. Create the result records: `ContainerItemContribution(int ItemIdentifier, decimal Probability, decimal? Value, decimal Contribution)` and `CaseExpectedValueResult(decimal? ExpectedValue, decimal Cost, decimal? ReturnOnInvestment, decimal? ReturnRatio, decimal? ChanceOfProfit, decimal PricedContentShare, IReadOnlyList<ContainerItemContribution> Contributions)`.
3. Create `CaseExpectedValueCalculator.cs` with `Calculate(CaseExpectedValueInput input)`:
   - Item value: sum of probability × price over its priced outcomes, divided by the sum of their probabilities (an unpriced outcome's probability is spread over the other outcomes of the item). An item without a priced outcome has no value.
   - Item probability: tier probability × the item's weight ÷ the sum of weights of the valued items of the tier, where the weight is `ExplicitProbability` when every item of the tier has one and 1 otherwise (items of a tier are equally likely; an item without value passes its share to the rest of the tier).
   - `ExpectedValue` = sum of item probability × item value; `Contribution` is each term. `PricedContentShare` = priced outcomes ÷ all outcomes; when it is below `MinimumPricedShare` (0.90), `ExpectedValue`, both returns and `ChanceOfProfit` are `null`.
   - `ReturnOnInvestment = (ExpectedValue − Cost) ÷ Cost`; `ReturnRatio = ExpectedValue ÷ Cost` (the value stored in `container_valuation_daily.return_ratio`); both `null` when `Cost` is 0. `ChanceOfProfit` = total probability of outcomes whose price exceeds `Cost`. All results rounded to 4 decimals.
4. Tests (`CaseExpectedValueCalculatorTests.cs`):
   - Specification 5.4: five tiers with probabilities 0.7992, 0.1598, 0.032, 0.0064, 0.0026, each with one item with one outcome priced 0.40, 2.10, 9.50, 48.00, 620.00; cost 3.39 → expected value 2.8785 (2.88 at two decimals), return on investment −0.1509, return ratio 0.8491, chance of profit 0.0410.
   - One item with outcomes (0.5, 10.00), (0.3, 20.00), (0.2, no price) has value 13.75.
   - A tier of probability 0.5 with items valued 10 and 30 contributes 10.00; with explicit probabilities 0.3 and 0.1 it contributes 7.50.
   - 10 outcomes of which 8 priced: share 0.8000 and no expected value. Cost 0: returns `null`.

**Acceptance.**
- [ ] The worked example of specification section 5.4 is a passing test.
- [ ] No type in this folder mentions exterior, StatTrak or a rarity name.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Building the input from the catalogue, the 7-day fallback to the last daily close and the key price (`job:ContainerValuationJob`, workstream ING; `calculator:ExteriorDistribution` supplies the outcome probabilities). The tool page (workstream TLS).

### DAT-022 Index weighting calculator

- Phase: 0
- Size: M
- Model: senior
- Provides: calculator:IndexWeighting
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Indexes/Weighting/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Indexes/Weighting/`
- Read first: `docs/02-product-specification.md` section 4.2; `docs/07-data-model.md` section 2.3 (tables `indexes`, `index_constituents`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Constituent weights at a rebalance (capped proportional or equal) and the `units` and `divisor` that make the index value continuous.

**Steps.**
1. Create `WeightingCandidate.cs` (`record WeightingCandidate(int VariantIdentifier, decimal Basis, decimal Price)`; the basis is the 30-day median listed market capitalisation, the price is the reference price at the rebalance), `RebalancedConstituent.cs` (`record (int VariantIdentifier, decimal Weight, decimal Units, short Position)`) and `RebalanceResult.cs` (`record (IReadOnlyList<RebalancedConstituent> Constituents, decimal Divisor)`).
2. Create `IndexWeightingCalculator.cs`:
   - `static IReadOnlyList<decimal> CappedProportionalWeights(IReadOnlyList<decimal> bases, decimal maximumWeight)`: weights proportional to the basis; while any weight exceeds the cap, set it to the cap and spread the excess over the uncapped weights in proportion to them; repeat until none exceeds. Throws `ArgumentException` when `count × maximumWeight < 1`.
   - `static IReadOnlyList<decimal> EqualWeights(int count)`.
   - Both round to 10 decimals and add the rounding remainder to the largest uncapped weight so the sum is exactly 1.
   - `static RebalanceResult Rebalance(IReadOnlyList<WeightingCandidate> candidates, IReadOnlyList<decimal> weights, decimal indexValueAtRebalance)`: `Units = Weight ÷ Price` (10 decimals), `Divisor = (Σ Units × Price) ÷ indexValueAtRebalance`, `Position` 1 for the largest weight (ties by variant identifier). This makes `Σ Units × Price ÷ Divisor` equal the value at the rebalance, and afterwards equal `Index(r) × Σ w × P(t) ÷ P(r)`.
3. Tests (`IndexWeightingCalculatorTests.cs`): bases 60, 25, 15 with cap 0.40 → 0.40, 0.375, 0.225; bases 50, 38, 12 with cap 0.40 → 0.40, 0.40, 0.20 (two rounds); 100 equal bases with cap 0.05 → 0.01 each; 10 bases with cap 0.05 throws; `EqualWeights(3)` sums to exactly 1; weights 0.40, 0.375, 0.225 with prices 100, 50, 10 at value 1,000 → units 0.004, 0.0075, 0.0225, divisor 0.001, positions 1, 2, 3.

**Acceptance.**
- [ ] Every case of step 3 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing constituents (eligibility and selection rules: `contract:IIndexSelectionRule`, workstream ING). The index value (DAT-023).

### DAT-023 Index value calculator

- Phase: 0
- Size: M
- Model: senior
- Provides: calculator:IndexValue
- Depends on: DAT-022
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Indexes/Valuation/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Indexes/Valuation/`
- Read first: `docs/02-product-specification.md` section 4.2; `docs/01-decisions.md` PROD-3; `docs/07-data-model.md` section 2.3 (table `index_values`); `docs/06-architecture.md` section 8 (keys `Indexes:MinimumCoveragePercent`, `Indexes:DecimalPlaces`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The value of a chain-linked index from its constituents' units and prices, its coverage, the daily summary, and the removal of a constituent that lost its price.

**Steps.**
1. Create `ConstituentPrice.cs` (`record ConstituentPrice(int VariantIdentifier, decimal Units, decimal Weight, decimal? Price, bool IsFresh, int DaysSinceLastPrice)`; `Price` is the reference price, or the last known one when `IsFresh` is false), `IndexValueRule.cs` (`record IndexValueRule(decimal MinimumCoveragePercent, int DecimalPlaces, int MaximumCarryForwardDays)`; defaults 90, 2, 7) and `IndexValueResult.cs` (`record (decimal? Value, decimal CoveragePercent, short ConstituentCount, IReadOnlyList<int> ConstituentsToRemove)`).
2. Create `IndexValueCalculator.cs`:
   - `static IndexValueResult Calculate(IReadOnlyList<ConstituentPrice> constituents, decimal divisor, IndexValueRule rule)`: `Value = Σ Units × Price ÷ divisor`, rounded to `DecimalPlaces` half away from zero. `CoveragePercent` = sum of `Weight` of fresh constituents × 100 (2 decimals). `Value` is `null` when coverage is below the minimum or any constituent has no price at all. `ConstituentsToRemove` lists those that are not fresh with `DaysSinceLastPrice` above `MaximumCarryForwardDays`.
   - `static RebalanceResult RemoveConstituents(IReadOnlyList<ConstituentPrice> constituents, IReadOnlyCollection<int> variantIdentifiersToRemove, decimal divisor)`: the unrounded value before removal is kept; the new weights of the remaining constituents are their shares of `Σ Units × Price` among themselves; return `IndexWeightingCalculator.Rebalance` (DAT-022) with those weights at that value.
   - `static (decimal Open, decimal High, decimal Low) DailySummary(IReadOnlyList<decimal> hourlyValues)` in time order.
3. Tests (`IndexValueCalculatorTests.cs`, units 0.004, 0.0075, 0.0225, weights 0.40, 0.375, 0.225, divisor 0.001): prices 100, 50, 10 → 1,000.00, coverage 100.00; prices 110, 50, 9 → 1,017.50 (equal to 1,000 × (0.40 × 1.10 + 0.375 × 1.00 + 0.225 × 0.90)); third constituent not fresh → coverage 77.50, value `null`; with minimum coverage 70 → 1,017.50; third not fresh for 8 days → listed for removal; removing it at prices 110, 50, 9 gives weights 0.5398773006 and 0.4601226994 and a value of 1,017.50 immediately after; a value of 1,042.365 rounds to 1,042.37; `DailySummary` of 1,000.00, 1,010.50, 995.25 → 1,000.00, 1,010.50, 995.25.

**Acceptance.**
- [ ] Every case of step 3 is a passing test, including continuity across the removal.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Hourly scheduling, the daily close at 00:00 Coordinated Universal Time, `is_final` and the quality gate (`job:IndexCalculationJob` and `job:IndexDailyCloseJob`, workstream ING). The base date rule. Granularity `Hourly` replaced the earlier `FiveMinute` (data model section 2.3).

### DAT-024 Marketplace fee schedule and seller proceeds

- Phase: 0
- Size: M
- Model: standard
- Provides: calculator:SellerProceeds, contract:IMarketplaceFeeScheduleProvider
- Depends on: milestone:skeleton, calculator:MarketplaceProfit, calculator:SteamMarketFee, calculator:MoneyAmountParser
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Fees/`, `site/src/VirtualEconomyIndex.Data/Fees/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Fees/`, `site/tests/VirtualEconomyIndex.Data.Tests/Fees/`
- Read first: `docs/01-decisions.md` PROD-1 and MON-5; `docs/06-architecture.md` section 8 (keys `Marketplaces:<Name>:Fees:*`); `docs/02-product-specification.md` section 5.3; `docs/tasks/TLS-tools.md` tasks TLS-001, TLS-002 and TLS-009 (types `CentRounding`, `SteamMarketFeeCalculator`, `MarketplaceFeeSchedule`, which this task reuses and does not copy); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The total a buyer pays and what a seller receives for one listed price on one marketplace, and one place where the Data project reads fee settings from configuration. The comparison table is ordered by these totals (PROD-1).

**Steps.**
1. `Domain/Fees/SellerProceedsCalculator.cs` (namespace `VirtualEconomyIndex.Domain.Fees`), amounts in cents:
   - `static long TotalBuyerPriceCents(long listedPriceCents, MarketplaceFeeSchedule schedule)`: `Percentage` → listed price + `CentRounding.PercentOf(listedPrice, BuyerFeePercent)`; `SteamExact` → the listed price.
   - `static long? SellerProceedsCents(long listedPriceCents, MarketplaceFeeSchedule schedule, SteamMarketFeeRates steamRates)`: `Percentage` → listed price − `PercentOf(listedPrice, SellerFeePercent)`; `SteamExact` → `SteamMarketFeeCalculator.FromBuyerPrice(...).SellerReceivesCents`, `null` below the Steam minimum. Deposit and withdrawal fees are not included.
2. `Data/Fees/MarketplaceFeeSettings.cs` (`record (string ConnectorName, MarketplaceFeeSchedule Schedule, DateOnly? VerifiedOn, string? SourceUrl, bool IsConfirmed)`), `IMarketplaceFeeScheduleProvider.cs` (`MarketplaceFeeSettings Get(string connectorName)`, `IReadOnlyList<MarketplaceFeeSettings> GetAll()`), `ConfigurationMarketplaceFeeScheduleProvider.cs` (reads `Marketplaces:<Name>:Fees` from `IConfiguration` on every call with the invariant culture; a missing percentage is 0; `FeeModel` defaults to `Percentage`; `IsConfirmed` only when `VerifiedOnDate` and `SourceUrl` are present; an unknown connector gives an unconfirmed schedule of zeros), `MarketplaceFeesServiceCollectionExtensions.cs` (`AddMarketplaceFees`, singleton) and `MarketplaceFeesModule.cs`.
3. Tests. Domain: 30.85 with buyer fee 2 → 31.47; 31.20 with buyer fee 0 → 31.20; `SteamExact` 35.40 → 35.40; proceeds of 31.20 at seller fee 8 → 28.70; 30.85 at 6 → 29.00; 32.10 at 10 → 28.89; `SteamExact` 35.40 with default rates → 30.79; `SteamExact` 0.02 → `null`. Data (in-memory configuration): values read; missing section → zeros and unconfirmed; `FeeModel` `SteamExact` read; a percentage of 100 or text throws `InvalidOperationException` naming the key.

**Acceptance.**
- [ ] No fee value appears in a `.cs` file outside the tests.
- [ ] Every case of step 3 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fee values themselves (connector fragments, workstream ING). The tools' provider keyed by slug (`contract:IToolMarketplaceFeeProvider`, workstream TLS). `MinimumFeeAmount`, which no formula uses yet.

### DAT-025 Price observation bulk writer

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:IPriceObservationWriter
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/PriceObservationWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/PriceObservationWriter/`
- Read first: `docs/07-data-model.md` sections 2.2 (table `price_observations`) and 3 ("Write rule"); `docs/06-architecture.md` section 2.4; `docs/01-decisions.md` TECH-3 and DATA-1; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The only code that inserts raw observations: multi-row `INSERT` statements of at most 1,000 rows per poll, duplicates ignored, so archiving can start on the first day. It works on shared hosting, where `LOAD DATA LOCAL INFILE` (which `MySqlBulkCopy` needs) is usually disabled (TECH-3).

**Steps.**
1. Create `PriceObservationRow.cs`: `readonly record struct PriceObservationRow(int VariantIdentifier, short MarketplaceIdentifier, DateTime ObservedAtUtc, decimal? Price, int? Quantity)`.
2. Create `IPriceObservationWriter.cs`: `Task<int> WriteAsync(IReadOnlyCollection<PriceObservationRow> rows, CancellationToken cancellationToken)` returning the number of rows inserted.
3. Create `PriceObservationWriter.cs`: open a connection from `MySqlDataSource`; split the rows into chunks of at most `Data:BulkInsertRowsPerStatement` (default 1,000) and, inside one transaction per call, run one parameterised `INSERT INTO price_observations (...) VALUES (...), (...) ... ON DUPLICATE KEY UPDATE price = price` per chunk (duplicates change nothing); return the number of rows inserted (rows affected for a duplicate are 0). `MySqlBulkCopy` is not used; it may replace this statement later only if the hosting probe (`operations:hosting-probe`) records that `LOAD DATA LOCAL INFILE` works on the simply.com database. An empty collection returns 0 without opening a connection. A row whose `ObservedAtUtc.Kind` is not `Utc` or that has seconds fractions throws `ArgumentException` before anything is written. Log the row count and the duration at `Debug`.
4. Create the registration extension `AddPriceObservationWriter` and `PriceObservationWriterModule.cs` (convention 8).
5. Integration tests (`PriceObservationWriterTests.cs`, collection `MySqlContainerCollection.Name`): 1,000 rows are inserted and counted; writing the same 1,000 rows again inserts 0 and leaves 1,000; a batch of 1,000 with 10 repeated keys inserts 990; a delisting row (`Price` null, `Quantity` 0) is stored with a null price; 50,000 rows are written in under 10 seconds (comment the reason for the slow test); a chunk never exceeds the configured row count (check with `StatementCounter`); a local-time row throws and nothing is written.

**Acceptance.**
- [ ] `price_observations` is written only by this writer's multi-row statements; the folder contains no `MySqlBulkCopy` and no `LOAD DATA`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Deciding whether an observation changed and the ingestion outlier rule (`contract:IObservationChangeWriter`, workstream ING). Listing summaries (DAT-026). Retention (DAT-029).

### DAT-026 Marketplace listing summary writer

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:IMarketplaceListingSummaryWriter
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/MarketplaceListingSummaryWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/MarketplaceListingSummaryWriter/`
- Read first: `docs/07-data-model.md` sections 2.2 (table `marketplace_listing_summaries`) and 3 ("Write rule"); `docs/06-architecture.md` section 2.4; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Read and upsert the latest state per variant and marketplace, the table every "now" price comes from.

**Steps.**
1. Create `ListingSummaryState.cs` (`readonly record struct (decimal? LowestPrice, int? Quantity)`) and `ListingSummaryRow.cs` (`record` with every column of the table except `last_changed_at_utc` and `last_seen_at_utc`, plus `bool HasChanged`).
2. Create `IMarketplaceListingSummaryWriter.cs`:
   - `Task<IReadOnlyDictionary<int, ListingSummaryState>> GetCurrentStatesAsync(short marketplaceIdentifier, CancellationToken cancellationToken)`: one `SELECT variant_identifier, lowest_price, quantity` for the marketplace (index `ix_marketplace_listing_summaries_marketplace_last_seen`).
   - `Task<int> UpsertAsync(short marketplaceIdentifier, IReadOnlyCollection<ListingSummaryRow> rows, DateTime seenAtUtc, CancellationToken cancellationToken)`: multi-row `INSERT … ON DUPLICATE KEY UPDATE` in statements of at most 1,000 rows inside one transaction. Every row sets `last_seen_at_utc = seenAtUtc`. Rows with `HasChanged` also set the price columns, `quantity`, `sales_count_last_24_hours`, `listing_url` and `last_changed_at_utc = seenAtUtc`; unchanged rows keep them. A new row is inserted with both times equal to `seenAtUtc`.
3. Create `MarketplaceListingSummaryWriter.cs`, the registration extension and the module (convention 8).
4. Integration tests (insert the parent `marketplaces`, `items` and `item_variants` rows the foreign keys need in the test class): a first upsert inserts; an unchanged second upsert moves only `last_seen_at_utc`; a changed row moves both times and the price; 2,500 rows are written in 3 statements; `GetCurrentStatesAsync` returns only the given marketplace; a delisting (`LowestPrice` null, `Quantity` 0) is stored.

**Acceptance.**
- [ ] No statement is executed once per row: the writer logs its statement count at `Debug`, and the 2,500-row test asserts 3 through a test logger.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Comparing a poll with the current state and matching names to variants (workstream ING: `contract:IObservationChangeWriter`, `contract:IVariantMatcher`). Raw observations (DAT-025).

### DAT-027 Hourly rollup writer

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IHourlyRollupWriter
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/HourlyRollupWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/HourlyRollupWriter/`
- Read first: `docs/07-data-model.md` sections 2.2 (tables `price_rollups_hourly`, `reference_price_hourly`) and 3 ("Hourly rollup"); `docs/06-architecture.md` section 4.2 (row `HourlyRollupJob`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Set-based upserts that turn raw observations into hourly rollups and record the hourly reference price.

**Steps.**
1. Create `IHourlyRollupWriter.cs`:
   - `Task<int> RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken)`: one `INSERT INTO price_rollups_hourly … SELECT … ON DUPLICATE KEY UPDATE` over `price_observations` with `observed_at_utc` in the range, grouped by variant, marketplace and hour. `open_price` is the first observation with a price, `high_price` and `low_price` the maximum and minimum price, `close_price` and `close_quantity` those of the last observation (a null close when it was a delisting), `observation_count` the count capped at 32,767. Use window functions (`FIRST_VALUE`, `ROW_NUMBER`) in a common table expression; both arguments must be whole hours.
   - `Task<int> SnapshotReferencePricesAsync(DateTime bucketStartUtc, CancellationToken cancellationToken)`: one `INSERT INTO reference_price_hourly … SELECT variant_identifier, @bucketStartUtc, price, marketplace_count, total_quantity FROM reference_prices WHERE price_changed_at_utc >= @bucketStartUtc AND price_changed_at_utc < @bucketStartUtc + INTERVAL 1 HOUR ON DUPLICATE KEY UPDATE …` (written only when the price changed in the hour).
2. Create `HourlyRollupWriter.cs`, the registration extension and the module (convention 8). Both methods return the affected row count and log it with the duration.
3. Integration tests (`HourlyRollupWriterTests.cs`): observations 10:05 price 30.00, 10:20 price 32.00, 10:40 price 31.00 quantity 4 → open 30.00, high 32.00, low 30.00, close 31.00, close quantity 4, count 3; an hour ending with a delisting has a null close and keeps its high and low; an hour with only a delisting has four null prices and count 1; running twice leaves the same rows; a later observation added to the hour updates the row on the next run; hours outside the range are untouched; `SnapshotReferencePricesAsync` writes a variant whose price changed at 10:59:59 into the 10:00 bucket and skips one changed at 11:00:00.

**Acceptance.**
- [ ] Each method executes exactly one SQL statement.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing the hour range and scheduling (`job:HourlyRollupJob`, workstream ING). `reference_price_daily` (`contract:IReferencePriceDailyWriter`, workstream ING). Retention (DAT-029).

### DAT-028 Daily rollup writer

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IDailyRollupWriter
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/DailyRollupWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/DailyRollupWriter/`
- Read first: `docs/07-data-model.md` sections 2.2 (table `price_rollups_daily`) and 3 ("Daily rollup"); `docs/06-architecture.md` section 4.2 (row `DailyRollupJob`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One set-based upsert that turns hourly rollups into daily rollups, kept forever.

**Steps.**
1. Create `IDailyRollupWriter.cs`: `Task<int> RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive, CancellationToken cancellationToken)`.
2. Create `DailyRollupWriter.cs`: one `INSERT INTO price_rollups_daily … SELECT … ON DUPLICATE KEY UPDATE` over `price_rollups_hourly` grouped by variant, marketplace and `DATE(bucket_start_utc)`: `open_price` of the first hour that has one, maximum `high_price`, minimum `low_price`, `close_price` and `close_quantity` of the last hour of the day, sum of `observation_count` capped at 32,767. The day is the calendar day in Coordinated Universal Time, so the close is the state at 00:00 of the next day.
3. Create the registration extension and the module (convention 8).
4. Integration tests (`DailyRollupWriterTests.cs`): hours 09:00 (open 30, high 32, low 30, close 31, count 3) and 17:00 (open 31, high 35, low 29, close 34, quantity 6, count 2) → open 30, high 35, low 29, close 34, quantity 6, count 5; a day whose last hour closed with a delisting has a null close; an hour at 23:00 belongs to its own day and one at 00:00 to the next; running twice leaves the same rows; a day without hourly rows gets no row.

**Acceptance.**
- [ ] The method executes exactly one SQL statement.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Scheduling (`job:DailyRollupJob`, workstream ING). `reference_price_daily` with its carried-forward rows (`contract:IReferencePriceDailyWriter`, workstream ING).

### DAT-029 Batched retention delete

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IRetentionDeleter
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/RetentionDeleter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/RetentionDeleter/`
- Read first: `docs/07-data-model.md` section 3 ("Retention"); `docs/01-decisions.md` TECH-3 and DATA-2; `docs/06-architecture.md` sections 4.2 (row `DataRetentionJob`) and 8 (keys `Retention:*`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One writer deletes expired rows of the price tables by date in small batches, so retention needs no partitioning (TECH-3). `DataRetentionJob` (workstream ING) calls it every night.

**Steps.**
1. `IRetentionDeleter.cs`: `Task<int> DeleteBatchAsync(RetentionTable table, DateTime cutoffUtc, int batchSize, CancellationToken cancellationToken)`; enumeration `RetentionTable` (`PriceObservations`, `PriceRollupsHourly`, `ReferencePriceHourly`). There is no value for `price_rollups_daily` or `reference_price_daily`, which are never deleted.
2. `RetentionDeleter.cs` (convention 8): one parameterised statement `DELETE FROM <table> WHERE <time column> < @cutoff ORDER BY <time column> LIMIT @batchSize` per call, in its own short transaction, with the time columns `observed_at_utc` and `bucket_start_utc`; returns rows deleted. Table and column names come from a fixed map in the class, never from input.
3. Registration `AddRetentionDeleter` and `RetentionDeleterModule.cs`.
4. Integration tests (`MySqlContainerCollection`): old rows go and young rows stay for each table; a batch size of 2 deletes 5 rows in three calls; `EXPLAIN` of each statement uses the time index (`ExplainAssert.CanUseIndexAsync`).

**Acceptance.**
- [ ] No statement in the folder touches `price_rollups_daily` or `reference_price_daily`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The schedule, the cutoffs from `Retention:*` and the loop until nothing is left (`job:DataRetentionJob`, workstream ING). Partitioning (an upgrade, architecture section 13).

### DAT-030 Slug allocation, rename and redirect resolution

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:ISlugAllocator, contract:RedirectResolver
- Depends on: milestone:launch-schema, DAT-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/UrlRedirects/`, `site/src/VirtualEconomyIndex.Data/Writers/SlugAllocator/`, `site/tests/VirtualEconomyIndex.Domain.Tests/UrlRedirects/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/SlugAllocator/`
- Read first: `docs/07-data-model.md` sections 2.4 (tables `slugs`, `url_redirects`) and 4; `docs/01-decisions.md` URL-5; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Unique, stable slugs per scope, a deliberate rename that leaves redirects, and one pure rule for following redirects, so a released URL never breaks.

**Steps.**
1. `Domain/UrlRedirects/RedirectRule.cs` (`record RedirectRule(string FromPath, string? ToPath, short StatusCode)`), `RedirectResolution.cs` (`record (short StatusCode, string? ToPath)`) and `RedirectResolver.cs`: `static RedirectResolution? Resolve(IReadOnlyDictionary<string, RedirectRule> rulesByFromPath, string path)`. No rule → `null`. A 301 chain is followed to its end (at most 5 hops) and answered with one 301 to the final path; a chain that ends in a 410 rule gives 410 with a `null` target; a loop or more than 5 hops gives `null`. Paths are compared ordinally.
2. `Data/Writers/SlugAllocator/ISlugAllocator.cs`:
   - `Task<Slug> AllocateAsync(string scopeKey, string displayName, string entityType, int entityIdentifier, CancellationToken cancellationToken)`: generate with `SlugGenerator` (DAT-002); when the slug exists in the scope (current or retired) or, for a root category scope, is reserved, try `WithSuffix` 2, 3, … until free; insert the `slugs` row with `is_current = 1`; return it. When the entity already has a current slug in the scope, return that one unchanged.
   - `Task<Slug> RenameAsync(string scopeKey, string entityType, int entityIdentifier, string newDisplayName, IReadOnlyList<RedirectRule> redirects, string reason, CancellationToken cancellationToken)`: set the current row to `is_current = 0`, allocate the new slug, upsert one `url_redirects` row per given rule with status 301, and re-point existing redirects whose `to_path` equals a given `FromPath`, so no chain is created.
3. `SlugAllocator.cs` uses `VirtualEconomyIndexDbContext` and joins the caller's transaction (it starts one only when none is active). Add the registration extension `AddSlugAllocator` and `SlugAllocatorModule.cs`.
4. Tests. Domain: direct 301; chain of two → one 301 to the end; chain ending in 410; loop → `null`; unknown path → `null`. Data (integration): two items named `AK-47 | Redline` in one scope get `ak-47-redline` and `ak-47-redline-2`; the same name in another scope gets `ak-47-redline`; a category named `Cases` at the root gets `cases-2`; allocating twice for one entity returns the same slug and one row; after a rename the old slug stays in `slugs` with `is_current = 0`, a third entity with the old name gets suffix `-2`, and the redirect row exists; renaming twice leaves both old paths pointing at the newest path.

**Acceptance.**
- [ ] A retired slug is never issued again (test).
- [ ] `RedirectResolver` has no dependency outside the Domain project.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Writing the entity's own `slug` column (the caller does it in the same transaction). The redirect middleware (workstream SEO, with `read-model:RedirectsQuery`). Calling `AllocateAsync` from the catalogue import (workstream ING).

### DAT-031 Search document builder

- Phase: 1
- Size: M
- Model: standard
- Provides: contract:ISearchDocumentBuilder
- Depends on: milestone:launch-schema
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/SearchDocumentBuilder/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/SearchDocumentBuilder/`
- Read first: `docs/07-data-model.md` section 2.4 (table `search_documents`); `docs/01-decisions.md` TECH-10 and section 5 (URL scheme); `docs/06-architecture.md` section 4.2 (row `SearchDocumentRefreshJob`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Build the rows of `search_documents` from the catalogue, marketplaces, indexes and content, and upsert them, so site search has one small table to query.

**Steps.**
1. Create `ISearchDocumentBuilder.cs`: `Task<int> RebuildAsync(SearchDocumentType documentType, CancellationToken cancellationToken)` returning the number of rows inserted or changed.
2. Create `SearchDocumentBuilder.cs`. For each type one set-based `INSERT INTO search_documents … SELECT … ON DUPLICATE KEY UPDATE` keyed by `(document_type, entity_identifier)`:
   - `Item`: every item whose class template is `Item`; title = item name; `search_text` = class name, category name, parent category name, rarity name and the labels of its variants, joined by spaces and cut to 1,000 characters; `url_path` `/{gameSlug}/items/{itemSlug}/`; `popularity_score` = liquidity score of the default variant, 0 when there is none.
   - `Container`: items with a `containers` row; `url_path` `/{gameSlug}/cases/{itemSlug}/`; `search_text` = container type and class name.
   - `Collection`: `url_path` `/{gameSlug}/collections/{slug}/`; `popularity_score` = number of items.
   - `Marketplace` (displayed only): `url_path` `/marketplaces/{slug}/`; `popularity_score` 1,000. `Index` (status `Live`): `url_path` `/indexes/{slug}/`; `popularity_score` 1,000.
   - `Content`: `content_pages` that are not drafts; title, `search_text` = description, `url_path` from the row; `popularity_score` 0.
   After the upsert delete the documents of that type whose entity no longer qualifies. `game_identifier` and `image_file_name` are copied where the source has them.
3. Create the registration extension `AddSearchDocumentBuilder` and `SearchDocumentBuilderModule.cs` (convention 8; this writer may use the context's connection).
4. Integration tests (`SearchDocumentBuilderTests.cs`, rows inserted by the test class): an item gets one document with the expected path and a `search_text` that contains its category and rarity names; a container item is typed `Container` and not `Item`; a draft content page gets no document; a second run returns 0 and changes nothing; renaming an item updates its document; an undisplayed marketplace loses its document; a full-text match for `redl` finds `AK-47 | Redline`.

**Acceptance.**
- [ ] Each document type is rebuilt with at most 2 SQL statements.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The schedule (`job:SearchDocumentRefreshJob`, workstream ING). The search query (DAT-065). Aliases typed by hand (a later schema task, data model section 6).

### DAT-032 Sample data: seeder and catalogue

- Phase: 0
- Size: L
- Model: standard
- Provides: contract:SampleDataSeeder
- Depends on: milestone:launch-schema, DAT-030, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Seeding/SampleData/Core/`, `site/src/VirtualEconomyIndex.Data/Seeding/SampleData/Catalogue/`, `site/tests/VirtualEconomyIndex.Data.Tests/Seeding/SampleData/Core/`, `site/tests/VirtualEconomyIndex.Data.Tests/Seeding/SampleData/Catalogue/`
- Read first: `docs/07-data-model.md` sections 2.1, 2.2 (table `marketplaces`), 2.3 (table `indexes`), 2.4 (table `slugs`) and 5 ("Sample data set"); `docs/06-architecture.md` section 9.1; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions" (well-known sample entities)

**Goal.** The deterministic sample data framework and its catalogue part, so local development and every integration test see the same small economy.

**Steps.**
1. In `Core/` create `SampleDataContext.cs` (`record (VirtualEconomyIndexDbContext Context, MySqlDataSource DataSource, DateTime NowUtc, Random Random)`; the random generator is `new Random(20261216)`), `ISampleDataPart.cs` (`int Order`, `Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken)`), `SampleDataSeeder.cs` (`Task<bool> SeedAsync(DateTime nowUtc, CancellationToken cancellationToken)`: returns `false` and writes nothing when `items` has rows; otherwise runs every registered part in `Order`), `SeedSampleDataHostCommand.cs` (`IHostCommand`, `Name` `seed-sample-data`; uses the current time; returns exit code 1 with a clear message in the `Production` environment), `SampleDataServiceCollectionExtensions.cs` (`AddSampleData`: registers the seeder, the command and every `ISampleDataPart` found in the Data assembly) and `SampleDataModule.cs`.
2. In `Catalogue/` create `SampleCatalogue.cs`, a static class that holds the catalogue as C# collection literals (no file is embedded, so no project file changes), and `CatalogueSampleDataPart.cs` (`Order` 100) that inserts it:
   - The quantities of data model section 5: 8 item classes used, 10 categories (among them `rifles` and `rifles/ak-47`), 5 rarities, 40 items (24 weapon skins, 2 knives, 5 stickers, 3 cases, 2 keys, 2 agents, 2 charms), about 200 variants, 2 collections, 3 containers with contents and rarity odds (79.92, 15.98, 3.20, 0.64, 0.26 percent).
   - The well-known entities with exactly the slugs of the read-model conventions: `ak-47-redline` (float range 0.10 to 0.70, 8 variants, default `field-tested`, market hash names such as `AK-47 | Redline (Field-Tested)` and `StatTrak™ AK-47 | Redline (Field-Tested)`), `kilowatt-case` with key `kilowatt-case-key`, `the-kilowatt-collection` (its items are exactly the contents of that case), `operation-phoenix-weapon-case` and `the-phoenix-collection` (both contain `ak-47-redline`, rarity `Classified`), `sticker-crown-foil`, `charm-lil-ava`. The other names are free; use real Counter-Strike 2 item names.
   - Weapon skins have one variant per exterior in their float range, normal and StatTrak; every other item has one variant `standard`. Attributes are written with `GameAttributeSerializer` (DAT-003).
   - Every slug is allocated through `ISlugAllocator`, so `slugs` is filled.
   - 4 `marketplaces` rows with connector names `Skinport`, `Waxpeer`, `BitSkins`, `SteamCommunityMarket`, slugs `skinport`, `waxpeer`, `bitskins`, `steam-community-market`, identifiers 1 to 4 in that order, all enabled, displayed and in the reference price; 2 `indexes` rows `cs2-100` (`VEI CS2 100`) and `cs2-case-index` (`VEI CS2 Case Index`), status `Live`, base value 1,000, base date 120 days before `NowUtc`.
3. Integration tests (own fresh container through `MySqlContainerFixture`): the counts above; the well-known slugs resolve; `items.default_variant_identifier` is set for every item; seeding twice returns `false` the second time and leaves the counts; two fresh databases seeded with the same `nowUtc` have identical `items` and `item_variants` rows; the host command refuses in `Production`.

**Acceptance.**
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Worker -- --seed-sample-data` fills an empty migrated database (record the row counts in the completion note).
- [ ] No sample data class is referenced outside `Seeding/SampleData/` and the tests.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Prices and history (DAT-033). Pages, content and accounts (DAT-034). The fixture (DAT-035).

### DAT-033 Sample data: prices, history, indexes

- Phase: 0
- Size: L
- Model: standard
- Provides: none
- Depends on: DAT-032, DAT-015, DAT-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Seeding/SampleData/Prices/`, `site/tests/VirtualEconomyIndex.Data.Tests/Seeding/SampleData/Prices/`
- Read first: `docs/07-data-model.md` sections 2.2, 2.3, 3 and 5 ("Sample data set"); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions" (well-known sample entities)

**Goal.** Deterministic prices and history for the sample catalogue, anchored at the supplied "now", with the pinned values the read-model tests assert.

**Steps.**
1. Create `PricesSampleDataPart.cs` (`Order` 200) and helper classes in the same folder. All random numbers come from `SampleDataContext.Random`, drawn in a fixed order (variants by identifier, then marketplaces by identifier, then time ascending).
2. Coverage: `marketplace_listing_summaries` for 90 percent of the variant and marketplace pairs, confirmed 5 minutes before now; the 5 variants of the 5 stickers (`sticker-crown-foil` among them) on Skinport only; the 2 charms and one key on no marketplace. Each variant has a base price (from `SampleCatalogue`) and each marketplace a factor (1.00, 0.99, 1.03, 1.13).
3. History, generated backwards from now as a random walk of at most 2 percent per day: 120 days of `price_rollups_daily` and `reference_price_daily` (one row per priced variant per day), 7 days of `price_rollups_hourly` and `reference_price_hourly`, 2 days of `price_observations` written through `IPriceObservationWriter`. Other tables are written with multi-row inserts.
4. `reference_prices` for every variant with a summary, consistent with its summaries (median, lowest and highest, count, total quantity, listed value), with the three change columns computed from the generated history and a liquidity score.
5. Pinned values, written after generation and overriding it: every value listed for `ak-47-redline` / `field-tested` and for `kilowatt-case` in the read-model conventions, including the history points behind the three changes (hourly bucket 24 hours earlier 31.40, daily close 7 days earlier 30.10, 30 days earlier 33.00); `sales_count_last_24_hours` 20 on SteamCommunityMarket.
6. Also write: `exchange_rates` for the seven selectable currencies for 120 days (EUR 0.92, GBP 0.79, DKK 6.86, PLN 3.98, BRL 5.45, TRY 35.10 with a small walk; USD exactly 1); `index_constituents` (20 weapon skin variants in `cs2-100`, the pinned variant among them, each with weight 0.05; the 3 cases in `cs2-case-index` with equal weights; effective from the base date; units and divisor consistent with the base value); 120 `Daily` final `index_values` per index and 48 `Hourly` values, ending at the pinned current value and previous close; `movers_snapshots` (10 gainers and 10 losers per window); `market_capitalisation_snapshots` for the game (120 daily closes and 48 hourly rows); `container_valuation_daily` for 90 days per container.
7. Integration tests (fresh container, seeded at 2027-01-01 12:00): every pinned value; row counts per table within the ranges above; `sticker-crown-foil` has exactly one summary and `charm-lil-ava` none; every `reference_prices.price` equals `ReferencePriceCalculator` (DAT-015) applied to that variant's summaries; two databases seeded with the same time are identical in `reference_price_daily`.

**Acceptance.**
- [ ] The whole seeder (parts 100 and 200) runs in under 20 seconds on the continuous integration runner.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Page states, content, accounts (DAT-034). Production index definitions (workstream ING).

### DAT-034 Sample data: pages, content, accounts, operations

- Phase: 0
- Size: L
- Model: standard
- Provides: none
- Depends on: DAT-032
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Seeding/SampleData/Site/`, `site/src/VirtualEconomyIndex.Data/Seeding/SampleData/Accounts/`, `site/tests/VirtualEconomyIndex.Data.Tests/Seeding/SampleData/Site/`, `site/tests/VirtualEconomyIndex.Data.Tests/Seeding/SampleData/Accounts/`
- Read first: `docs/07-data-model.md` sections 2.4, 2.5, 2.6 and 5 ("Sample data set"); `docs/01-decisions.md` SEO-2, MON-1 and MON-2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions" (well-known sample entities)

**Goal.** The sample rows for indexation, content, search, game updates, the link graph, crawler statistics, distribution, users and their retention features. These parts need only the catalogue, so they do not depend on the price part.

**Steps.**
1. `Site/SiteSampleDataPart.cs` (`Order` 300):
   - `release_cohorts`: cohort 1 becomes `Open`. `page_index_states`: one row per item, container, collection, the two category lists, the 4 marketplaces and the 2 indexes; 20 of them `Indexable` in cohort 1 with `sitemap_file_name` `items-cohort-1-1.xml` (`ak-47-redline`, `kilowatt-case` and `the-kilowatt-collection` among them), `sticker-crown-foil` `NoIndex` with a `data_quality_reason`, `charm-lil-ava` `Hidden`, the rest `NoIndex`. Paths follow the URL scheme of decisions section 5.
   - 6 `content_pages` with the URL paths of the read-model conventions: 2 articles, 1 glossary term, 1 methodology page related to index `cs2-100`, 1 update page, and 1 marketplace profile related to `skinport` whose URL path is `/marketplaces/skinport/`. The first four get an `Indexable` page state of type `Content`, the update page one of type `Update`; the profile shares the page state of its marketplace. 1 `url_redirects` row (the well-known redirect, status 301).
   - `search_documents`: one per item, container, collection, marketplace, index and content page.
   - 1 `game_updates` row `kilowatt-case-release` (`ContainerRelease`, `CatalogueImport`, `Published`, published 10 days before now, linked to the update content page, `index_value_before` 1,010.00) with 3 `game_update_entities` (the case, its collection, one item with a first observed price).
   - 1 `link_graph_reports` row for yesterday that passes; `inbound_link_count` 8 and `click_depth` 2 on the `Indexable` pages, except one page with 2 inbound links and one with depth 5; 30 `internal_links` rows, of which one each to a `Hidden`, a `Redirect` and a `NotFound` target.
   - 7 days of `crawler_hits_daily` for `Googlebot` and `Bingbot` (page type `Item`, status 200 and 404); 1 `indexation_checks` row for cohort 1 (`UrlInspection`, decision `Hold`).
   - 3 `distribution_posts` (`Sent`, `Held` with approval `Pending`, `Failed`); 2 `job_runs`; 1 `connector_health` row per marketplace.
2. `Accounts/AccountsSampleDataPart.cs` (`Order` 400):
   - Users `free@example.test` (identifier 1) and `plus@example.test` (identifier 2) inserted as `ApplicationUser` rows with normalised names; an `entitlements` row `Plus` for user 2; an email `notification_channels` row for each user and a verified Telegram channel for user 2.
   - For user 1: the default watchlist with one item entry (`ak-47-redline`), one variant entry (its `field-tested` variant, `value_when_added` 30.00) and one index entry (`cs2-100`, 1,000.00); 2 alerts: one-time `PriceBelow` 30.00 on the reference price of that variant with one channel; for user 2 a repeating `PriceAbove` 35.00 on the lowest ask with two channels, 1 `alert_events` row and its 2 `notification_outbox` rows (keys `alert:<alert>:<bucket>:<channel>`).
   - For user 1: 1 portfolio with 5 manual holdings, 30 days of `portfolio_valuation_daily`, sharing enabled with the well-known share token and a `share_card_snapshot` of `{"totalValue":123.45,"itemCount":5,"mostValuableItemName":"AK-47 | Redline","mostValuableItemValue":31.65,"change30DaysPercent":-4.09,"snapshotDate":"2027-01-01","steamName":null}`.
   - 1 finished `inventory_imports` row (status `Done`, the well-known result token, no user, 4 entries: 2 × the case, 1 × the pinned variant, 1 unmatched name; expires 24 hours after now); 1 `Confirmed` and 1 `PendingConfirmation` `newsletter_subscriptions` row (`Weekly`); 1 `api_keys` row; 1 `export_usage_counters` row for user 2 today with 3 exports; 5 `affiliate_clicks`.
3. Integration tests (fresh container, whole seeder at 2027-01-01 12:00): the counts above; exactly 20 `Indexable` programmatic pages in cohort 1; the well-known states, redirect, tokens and users; every foreign key holds (the seeder finished); seeding is repeatable.

**Acceptance.**
- [ ] Every table of data model sections 2.4 to 2.6 that section 5 lists under "Sample data set" has at least one row after seeding.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Passwords or sign-in (none exist, TECH-11). Billing rows beyond the entitlement. Real content files (workstream CNT).

### DAT-035 Database fixture with sample data

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:DatabaseFixture
- Depends on: DAT-009, DAT-033, DAT-034
- Locks: none
- Owned paths: `site/tests/Shared/DatabaseFixture/DatabaseFixture.cs`, `site/tests/Shared/DatabaseFixture/DatabaseCollection.cs`, `site/tests/Shared/DatabaseFixture/SampleConfiguration.cs`, `site/tests/Shared/DatabaseFixture/README.md`, `site/tests/VirtualEconomyIndex.Data.Tests/Fixture/DatabaseFixtureTests.cs`
- Read first: `docs/06-architecture.md` sections 8 and 12; `docs/07-data-model.md` section 5 ("Sample data set"); `docs/01-decisions.md` MON-1, MON-2 and PROD-5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The fixture every integration test of every workstream uses: one MySQL container per test assembly, migrated, with the sample data set at a fixed time.

**Steps.**
1. `DatabaseFixture.cs` (namespace `VirtualEconomyIndex.Testing`, `public sealed class DatabaseFixture : MySqlContainerFixture`): constant `SampleNowUtc` = 2027-01-01 12:00:00 Coordinated Universal Time; `FakeTimeProvider TimeProvider` set to it; `AfterMigrationsAsync` runs `SampleDataSeeder.SeedAsync(SampleNowUtc)`; `IConfiguration SampleConfiguration`; `ServiceProvider CreateServiceProvider(Action<IServiceCollection> configure)` registering the context with the statement counter, `MySqlDataSource`, the `TimeProvider`, logging and `SampleConfiguration` before calling `configure`; `Task ResetAsync()` that truncates every table except `games`, `item_classes`, `currencies`, `release_cohorts` and `operational_flags` with foreign key checks off, then seeds again.
2. `SampleConfiguration.cs`: builds the in-memory configuration with the connection string and these values: `Freshness` 15, 360, 4320; `ReferencePrice:OutlierFactor` 2.0; `Movers:MinimumPrice` 1.00 and `MinimumMarketplaces` 3; `LinkGraph:MinimumInboundLinks` 5 and `MaximumClickDepth` 3; `Caching:Policies:<Name>:DurationSeconds` per architecture section 3.3; `Marketplaces:<Name>` for the 4 sample marketplaces with the fees of the read-model conventions, `VerifiedOnDate` `2026-12-01` and a `SourceUrl`; `Plans` for `Free` (50 alerts, 3 portfolios, 1 watchlist, 200 entries, 90 history days, advertising, no export), `Plus` (500 alerts, unlimited portfolios, 10 watchlists, 500 entries, full history, 10 exports per day) and `Pro` (5,000 alerts, 100 exports per day, bulk export, webhooks), per MON-1 and MON-2; `Api:Tiers:Free` and `Pro` with example limits.
3. `DatabaseCollection.cs`: `[CollectionDefinition(Name)]`, `ICollectionFixture<DatabaseFixture>`, `Name = "Database"`. Because the files are shared as source (DAT-009), each test project that imports the targets file gets its own copy.
4. `README.md`: how another test project opts in (the import line), the collection name, `ResetAsync`, and the rule that tests which write must call `ResetAsync` in their class fixture disposal.
5. `DatabaseFixtureTests.cs`: 40 items exist; the pinned reference price is 31.65; `TimeProvider.GetUtcNow()` is the sample time; `CreateServiceProvider` resolves the context; after deleting all `items` dependants in a test and calling `ResetAsync` the 40 items are back; `SampleConfiguration["Plans:Free:MaximumAlerts"]` is `50`.

**Acceptance.**
- [ ] One container serves the whole `VirtualEconomyIndex.Data.Tests` assembly for tests in `DatabaseCollection.Name`; container start, migration and seeding take under 60 seconds.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `WebApplicationFactory` fixtures (`contract:SiteFixture`, workstream FND). Importing the targets file into other test projects.

### DAT-036 Query infrastructure

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:ICachedQuery, contract:PriceReadModel
- Depends on: milestone:skeleton, DAT-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Shared/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Queries.json`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Plans.json`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Shared/`
- Read first: `docs/06-architecture.md` sections 3.2, 3.3, 3.4 and 8 (keys `Caching:*`, `Freshness:*`, `Plans:*`, `Movers:*`, `LinkGraph:*`); `docs/07-data-model.md` section 7 (first paragraph and last paragraph); `docs/01-decisions.md` DATA-3, MON-1, MON-2, PROD-5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The shared pieces every read model uses: the cache wrapper, policy names, tag builders, the price record, freshness options, and the configuration fragments that the one Web host needs for queries.

**Steps.**
1. In `Queries/Shared/` (namespace `VirtualEconomyIndex.Data.Queries`) create:
   - `PriceReadModel.cs`: `public sealed record PriceReadModel(decimal Amount, string CurrencyCode, string? MarketplaceName, string? MarketplaceSlug, DateTime ObservedAtUtc)`.
   - `BreadcrumbEntryReadModel.cs` (`record (string Name, string Path)`), `SparklinePointReadModel.cs` (`record (DateOnly Date, decimal Value)`) and `PagedRequest.cs` (`record (int PageNumber, int PageSize)`; page number from 1, size from 1 to 500, otherwise `ArgumentOutOfRangeException`; property `Offset`).
   - `QueryCachePolicyNames.cs`: constants `Home`, `GameHub`, `ItemList`, `ItemPage`, `Marketplace`, `Index`, `Tool`, `Editorial`, `Sitemap`, `ShareCard`, equal to the output-cache policy names of architecture section 3.3.
   - `CacheTags.cs`: `Home` (`home`), `PricesAll` (`prices:all`), `Content` (`content`), `Sitemap` (`sitemap`), `ExchangeRates` (`exchange-rates`), and methods `Game(short)` (`game:{n}`), `Prices(short)` (`prices:{n}`), `Catalogue(short)` (`catalogue:{n}`), `Item(int)` (`item:{n}`), `Marketplace(short)` (`marketplace:{n}`), `Index(short)` (`index:{n}`).
   - `ICachedQuery.cs`: `Task<T?> GetOrCreateAsync<T>(string cacheKey, string policyName, IReadOnlyCollection<string> tags, Func<CancellationToken, Task<T?>> factory, CancellationToken cancellationToken) where T : class`.
   - `CachedQuery.cs` (`internal sealed`): uses `HybridCache` with local cache only; expiration `Caching:Policies:<policyName>:DurationSeconds`; stores the result in an envelope record so a `null` result is cached too; an unknown policy name throws `InvalidOperationException` naming the key.
   - `FreshnessOptions.cs` (`AgeingAfterMinutes`, `StaleAfterMinutes`, `ExpiredAfterMinutes`, validated ascending) with `PriceFreshnessRule ToRule()` (the rule record of DAT-001, built from the stale and expired limits).
   - `QueryInfrastructureServiceCollectionExtensions.cs`: `AddQueryInfrastructure(this IServiceCollection services, IConfiguration configuration)`, safe to call many times (`TryAdd`): `AddHybridCache()`, `ICachedQuery` as singleton, `FreshnessOptions` bound and validated, `TimeProvider.System` when none is registered. `QueryInfrastructureModule.cs` calls it.
2. `Configuration/Data.Queries.json`: `Caching:Policies:<Name>:DurationSeconds` for the ten policies with the origin durations of architecture section 3.3; `Freshness` 15, 360, 4320; `Movers:MinimumPrice` 1.00 and `Movers:MinimumMarketplaces` 3; `LinkGraph:MinimumInboundLinks` 5 and `MaximumClickDepth` 3 (the worker's own fragments may repeat these keys with the same values).
3. `Configuration/Data.Plans.json`: `Plans:Free`, `Plus`, `Pro`, `Metered49`, `Metered199`, `Metered499` with every limit named in data model section 2.6. Values follow MON-1 and MON-2 (the defaults of architecture section 8): `MaximumAlerts` 50, 500, 5000; `MaximumPortfolios` 3, then `null` (unlimited); `MaximumWatchlists` 1, 10, 10; `MaximumWatchlistEntries` 200, 500, 500; `HistoryDays` 90, then `null`; `HourlyHistoryDays` 0, 90, 90; `ShowAdvertising` true, false, false; `CanExportCsv` false, true, true; `CsvExportsPerDay` 0, 10, 100; `CanBulkExport` and `CanUseWebhooks` true for Pro only; `MaximumNotificationsPerChannelPerDay` 20, 20, 200; `ApiTierName` `Free`, `Free`, `Pro`. The metered plans take the Pro values with `ApiTierName` equal to their own name.
4. Unit tests: a second call with the same key does not run the factory; a `null` result is cached; `RemoveByTagAsync` on the `HybridCache` makes the next call run the factory; an unknown policy throws; both fragments parse and `Plans:Free:MaximumAlerts` is 50; `PagedRequest(3, 50).Offset` is 100; the tag strings equal architecture section 3.3.

**Acceptance.**
- [ ] The policy names and tag formats equal architecture section 3.3 character for character.
- [ ] No duration, limit or threshold is a constant in a `.cs` file.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Output caching of pages and `Cache-Control` headers (workstream SEO). The invalidation listener (`contract:CacheInvalidationListener`, workstream FND). `Api:Tiers:*` values (workstream API).

### DAT-037 Read model `GameList`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:GameListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/GameListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/GameListQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (tables `games`, `items`) and 7 (row `GameList`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The released games with their item counts, for navigation, the home page and the `{gameSlug:game}` route constraint.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `GameListReadModel(IReadOnlyList<GameListEntryReadModel> Games)`; entry: `GameIdentifier`, `Slug`, `Name`, `ShortName`, `ItemCount`. Only `is_released = 1`, ordered by `sort_order`, then `name`.
3. One statement: `games` with a correlated count of `items` (index `uq_items_game_identifier_slug`).
4. Cache: policy `GameHub`, tag `CacheTags.Home`.
5. Tests: one game `cs2` with `ItemCount` 40; an unreleased game inserted by the test is absent; at most 1 statement. Plan check: `SELECT COUNT(*) FROM items WHERE game_identifier = 1` on `items` with `uq_items_game_identifier_slug`.

**Acceptance.**
- [ ] `IGameListQuery` resolves after `AddGameListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The route constraint and navigation (workstreams FND and DES).

### DAT-038 Read model `HomePage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:HomePageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Home/HomePageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Home/HomePageQuery/`
- Read first: `docs/07-data-model.md` sections 2.2, 2.3 and 7 (row `HomePage`); `docs/02-product-specification.md` section 3.1; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Everything the full home page shows, in one read model.

**Steps.**
1. Create the files of the read-model conventions in area `Home`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `HomePageReadModel`: `Games` (slug, name, item count, latest listed capitalisation, its 24-hour change percent), `Indexes` (live indexes: slug, name, current value, previous close, change percent, `Sparkline` of the last 90 daily values), `Gainers` and `Losers` (top 5 of window `24-hours` across released games: item name and slug, variant label and slug, price, change percent), `TopItems` (50 items by `reference_prices.listed_value` of the default variant: name, slug, image, reference price, the three changes, listed value), `LatestContent` (3 newest non-draft `Article` pages: title, path, published date), `ItemCount`, `MarketplaceCount` (displayed marketplaces).
3. At most 8 statements. Capitalisation comes from `market_capitalisation_snapshots` (primary key, scope `Game`): the newest row and the newest row at least 24 hours older. Movers come from `movers_snapshots` (index `uq_movers_snapshots_game_window_direction_position`).
4. Cache: policy `Home`, tags `CacheTags.Home`, `CacheTags.PricesAll`.
5. Tests: one game; 2 indexes, `cs2-100` with value 1,042.37 and 90 sparkline points; 5 gainers ordered by position; 50 or fewer top items in descending listed value; 2 articles. Plan check: `SELECT * FROM movers_snapshots WHERE game_identifier = 1 AND window_key = '24-hours' AND direction = 'Gainers' ORDER BY position LIMIT 5` on `movers_snapshots`.

**Acceptance.**
- [ ] `IHomePageQuery` resolves after `AddHomePageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The static first home page, which needs no query (workstream WEB). Volume figures, which no table holds yet.

### DAT-039 Read model `GameHub`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:GameHubQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/GameHubQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/GameHubQuery/`
- Read first: `docs/07-data-model.md` sections 2.1, 2.3 and 7 (row `GameHub`); `docs/02-product-specification.md` section 3.2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The data of a game hub page `/{game}/`.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, CancellationToken cancellationToken)`.
2. Output: `GameHubReadModel`: `Game` (identifier, slug, name), `Categories` (path, name, item count, depth; ordered by `sort_order`, then path), `Indexes` (live indexes of the game: slug, name, value, change against the previous close), `CapitalisationSeries` (daily closes of scope `Game` for 30 days: date, listed value), `Gainers` and `Losers` (top 5, window `24-hours`), `NewestItems` (6 by `released_on` descending, class template `Item`), `NewestContainers` (6, with reference price and latest return ratio).
3. At most 7 statements. Categories use `uq_item_categories_game_identifier_path`. The top-items table of the hub is `read-model:ItemListQuery` with a `null` category.
4. Cache: policy `GameHub`, tags `CacheTags.Game(id)`, `CacheTags.Prices(id)`.
5. Tests: `cs2` has 10 categories including `rifles/ak-47`, 2 indexes, 30 capitalisation points in ascending date order, 5 gainers and 5 losers, 3 containers; unknown slug → `null`. Plan check: `SELECT * FROM item_categories WHERE game_identifier = 1 ORDER BY path` on `item_categories` with `uq_item_categories_game_identifier_path`.

**Acceptance.**
- [ ] `IGameHubQuery` resolves after `AddGameHubQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Release pages and guides on the hub (`read-model:GameUpdateListQuery`, `read-model:ContentListQuery`).

### DAT-040 Read model `ItemList`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:ItemListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ItemListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/ItemListQuery/`
- Read first: `docs/07-data-model.md` sections 2.1, 2.2 and 7 (row `ItemList`); `docs/02-product-specification.md` section 3.3; `docs/01-decisions.md` URL-4; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One page of a category or weapon list with prices, filtered and sorted in SQL on shared columns only.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, string? categoryPath, ItemListFilter filter, ItemListSort sort, PagedRequest page, CancellationToken cancellationToken)`. `ItemListFilter(string? RarityKey, decimal? MinimumPrice, decimal? MaximumPrice)`; `ItemListSort`: `MarketCapitalisationDescending` (default), `PriceAscending`, `PriceDescending`, `Change7DaysDescending`, `NameAscending`. A `null` category means the whole game.
2. Output: `ItemListReadModel`: `Game`, `Category` (path, name; `null` for the whole game), `Breadcrumb`, `Items`, `TotalCount`. Item: name, slug, image file name and source address, rarity name and colour, `ReferencePrice` (of the default variant), the three change percentages, marketplace count, total quantity, listed value, `Sparkline` (last 30 daily closes).
3. At most 5 statements: game and category; the category and its descendants by path prefix; count; the page (items joined to `reference_prices` through `default_variant_identifier`; items without a price sort last); sparklines for the page from `reference_price_daily` by primary key. Index: `ix_items_category_identifier`. Exterior, StatTrak and collection filters are not offered because they would need JSON (data model section 0).
4. Cache: policy `ItemList`, tags `CacheTags.Prices(id)`, `CacheTags.Catalogue(id)`.
5. Tests: `rifles/ak-47` contains `ak-47-redline` with reference price 31.65 and 30 sparkline points; `rifles` contains it too; price filter 31 to 32 keeps it and 100 to 200 gives `TotalCount` 0 with an empty list; `PriceAscending` is ascending; page 2 of size 5 does not repeat page 1; unknown category → `null`. Plan check: `SELECT identifier FROM items WHERE category_identifier IN (1, 2)` on `items` with `ix_items_category_identifier`.

**Acceptance.**
- [ ] `IItemListQuery` resolves after `AddItemListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Turning an empty filtered result into status 404 (URL-4, workstream WEB).

### DAT-041 Read model `ItemPage`

- Phase: 0
- Size: L
- Model: senior
- Provides: read-model:ItemPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ItemPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/ItemPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 to 2.4 and 7 (row `ItemPage`); `docs/02-product-specification.md` sections 2.1 and 3.4; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The canonical item page: the item, every variant with its numbers, and where the item is found.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)`.
2. Output: `ItemPageReadModel`: `Game`; `Item` (identifier, name, slug, description, image fields, released on, status, class key, template name, rarity name and colour, `AttributesJson`); `IndexState` (from `page_index_states` with page type `Item`; `Hidden` when no row); `Breadcrumb`; `DefaultVariantIdentifier`; `Variants` in `sort_order` (identifier, slug, label, `AttributesJson`, `ReferencePrice`, `LowestPrice` with its marketplace name and slug, marketplace count, spread percent, the three changes, liquidity score, total quantity, listed value); `Collections` (name, slug); `Containers` (name, slug, rarity name, is special item, drop probability); `IndexMemberships` (index slug and name, variant identifier, weight); `RelatedItems` (up to 8: 4 of the same deepest category, 2 of the same collection, 2 nearest in reference price within the item class; each name, slug, image, reference price).
3. At most 8 statements. Item by `uq_items_game_identifier_slug`; variants with `reference_prices` and `marketplaces` in one statement; memberships from `index_constituents` with `effective_to_date IS NULL`.
4. Cache: policy `ItemPage`, tags `CacheTags.Item(id)`, `CacheTags.Prices(gameId)`.
5. Tests: `ak-47-redline` has 8 variants, default `field-tested` with reference price 31.65, lowest 30.85 on Waxpeer, 4 marketplaces, spread 4.3760, liquidity 70; state `Indexable`; `Collections` holds `the-phoenix-collection`, `Containers` holds `operation-phoenix-weapon-case` with rarity `Classified`, `IndexMemberships` holds `cs2-100` with weight 0.05; at most 8 related items without itself; `charm-lil-ava` is returned with state `Hidden` and no prices; unknown slug → `null`. Plan check: `SELECT identifier FROM items WHERE game_identifier = 1 AND slug = 'ak-47-redline'` on `items` with `uq_items_game_identifier_slug`.

**Acceptance.**
- [ ] `IItemPageQuery` resolves after `AddItemPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The marketplace table (`read-model:MarketplaceComparisonQuery`) and the chart (`read-model:PriceHistoryQuery`). Deciding the HTTP status for `Hidden` (workstream WEB).

### DAT-042 Read model `VariantPage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:VariantPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, read-model:MarketplaceComparisonQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/VariantPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/VariantPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.1, 2.2 and 7 (row `VariantPage`); `docs/02-product-specification.md` section 3.5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One variant with its marketplace rows and period statistics.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, string itemSlug, string variantSlug, CancellationToken cancellationToken)`.
2. Output: `VariantPageReadModel`: `Game`, `Item` (identifier, name, slug, image fields), `Variant` (identifier, slug, label, `AttributesJson`, market hash name), `IndexState` (page type `Variant`), `ReferencePrice`, spread percent, liquidity score, the three changes, `Marketplaces` (the rows of `IMarketplaceComparisonQuery` for this variant), `Statistics`: one entry for each of 7, 30, 90 and 365 days with `Days`, `High`, `Low`, `Average` of the daily closes, `ChangePercent` against the close at the start of the period, and `HasFullPeriod`.
3. At most 4 statements of its own plus those of the comparison query. Variant by `uq_item_variants_item_identifier_slug`; the four statistics in one statement over `reference_price_daily` (primary key) with conditional aggregation.
4. Cache: policy `ItemPage`, tags `CacheTags.Item(itemId)`, `CacheTags.Prices(gameId)`.
5. Tests: `ak-47-redline` / `field-tested` has reference price 31.65, 4 marketplace rows, 7-day change 5.1495 and 30-day change −4.0909 in `Statistics`, `HasFullPeriod` false for 365 days (120 days of history); unknown variant → `null`. Plan check: `SELECT identifier FROM item_variants WHERE item_identifier = 1 AND slug = 'field-tested'` on `item_variants` with `uq_item_variants_item_identifier_slug`.

**Acceptance.**
- [ ] `IVariantPageQuery` resolves after `AddVariantPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The "compared with other variants" table, which the page takes from `read-model:ItemPageQuery`.

### DAT-043 Read model `MarketplaceComparison`

- Phase: 0
- Size: M
- Model: senior
- Provides: read-model:MarketplaceComparisonQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/MarketplaceComparisonQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/MarketplaceComparisonQuery/`
- Read first: `docs/07-data-model.md` sections 2.2 (tables `marketplaces`, `marketplace_listing_summaries`) and 7 (row `MarketplaceComparison`); `docs/01-decisions.md` PROD-1, PROD-5, MON-5, DATA-3; `docs/02-product-specification.md` section 2.3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The neutral marketplace table of a variant, ordered by what the buyer really pays (PROD-1).

**Steps.**
1. Create the files of the read-model conventions in area `Pricing`. Signature: `GetAsync(int variantIdentifier, CancellationToken cancellationToken)`; `null` when the variant does not exist, an empty row list when it has no price.
2. Output: `MarketplaceComparisonReadModel(int VariantIdentifier, IReadOnlyList<MarketplaceComparisonRowReadModel> Rows)`. Row: marketplace identifier, connector name, name, slug and type; `ListedAsk` (`PriceReadModel`, observed time = `last_seen_at_utc`); `BuyerFeePercent`; `TotalBuyerPrice`; `Quantity`; `HighestBuyOrderPrice`; `SellerProceeds`; `IsFeeConfirmed`; `ListingUrl`; `Freshness` (`Current` or `Stale`, DAT-001).
3. One statement: `marketplace_listing_summaries` by primary key prefix `variant_identifier`, joined to `marketplaces` and to `item_variants` (for the tags). Rows are dropped when the marketplace is not displayed, the price is `null`, or the row is expired (`Freshness:ExpiredAfterMinutes`). Fees come from `IMarketplaceFeeScheduleProvider`; totals and proceeds from `SellerProceedsCalculator` (DAT-024).
4. Order: `TotalBuyerPrice` ascending; ties by most recent observation, then `marketplaces.sort_order`. Affiliate status is not read and is not an input (MON-5).
5. Cache: policy `ItemPage`, tags `CacheTags.Item(itemId)`, `CacheTags.Prices(gameId)`.
6. Tests (pinned variant): order Skinport (ask 31.20, total 31.20), Waxpeer (30.85, total 31.47), BitSkins (32.10), SteamCommunityMarket (35.40); proceeds 28.70, 29.00, 28.89, 30.79; a summary made 7 hours old by the test is `Stale` and one 73 hours old is absent; an undisplayed marketplace is absent; at most 1 statement. Plan check: `SELECT * FROM marketplace_listing_summaries WHERE variant_identifier = 1` on `marketplace_listing_summaries` with `PRIMARY`.

**Acceptance.**
- [ ] `IMarketplaceComparisonQuery` resolves after `AddMarketplaceComparisonQuery`, and only the two owned folders changed.
- [ ] Every test of step 6 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Affiliate links and their labels (workstream MON). The order is that of PROD-1 (total buyer price), as specification section 3.3 now states.

### DAT-044 Read model `PriceHistory`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:PriceHistoryQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/PriceHistoryQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/PriceHistoryQuery/`
- Read first: `docs/07-data-model.md` sections 2.2, 3 (paragraphs "Hourly rollup" and "Daily rollup") and 7 (row `PriceHistory`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Ordered history points for charts, the API and data export, with gaps carried forward.

**Steps.**
1. Create the files of the read-model conventions in area `Pricing`. Signature: `GetAsync(int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken)`; granularity `Hourly` or `Daily`; `fromUtc` must be before `toUtc`.
2. Output: `PriceHistoryReadModel(int VariantIdentifier, short? MarketplaceIdentifier, PriceHistoryGranularity Granularity, IReadOnlyList<PriceHistoryPointReadModel> Points)`; point: `PeriodStartUtc`, `Open`, `High`, `Low`, `Close`, `Quantity`, `IsCarriedForward`.
3. Source: without a marketplace `reference_price_daily` or `reference_price_hourly` (the hourly table has one price, used for all four values); with a marketplace `price_rollups_daily` or `price_rollups_hourly`. All four are read by primary key. One statement for the range and one for the last row before `fromUtc`; a bucket without a row repeats the previous close with `IsCarriedForward` true; buckets before the first known value are left out. A third statement resolves the item and game for the tags and returns `null` for an unknown variant.
4. Cache: policy `ItemPage`, tags `CacheTags.Item(itemId)`, `CacheTags.Prices(gameId)`.
5. Tests (pinned variant): daily reference history of the last 30 days has 31 points in ascending order and the point of 25 December closes at 30.10; hourly history over a range where the test deletes two hours shows them carried forward; marketplace history of Skinport returns points; unknown variant → `null`; at most 3 statements. Plan check: `SELECT * FROM reference_price_daily WHERE variant_identifier = 1 AND price_date BETWEEN '2026-12-01' AND '2027-01-01'` on `reference_price_daily` with `PRIMARY`.

**Acceptance.**
- [ ] `IPriceHistoryQuery` resolves after `AddPriceHistoryQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Limiting the range to the visitor's entitlement (`HistoryDays`, 90 days on the free tier): the caller does it with `read-model:EntitlementsQuery`.

### DAT-045 Read model `ContainerList`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:ContainerListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ContainerListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/ContainerListQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (tables `containers`, `container_valuation_daily`) and 7 (row `ContainerList`); `docs/02-product-specification.md` section 3.6; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The case list with price, expected value and return.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, ContainerListSort sort, PagedRequest page, CancellationToken cancellationToken)`; sort `ReleasedOnDescending` (default), `NameAscending`, `PriceDescending`, `ReturnRatioDescending`.
2. Output: `ContainerListReadModel`: `Game`, `Containers`, `TotalCount`. Row: container identifier and type, item name, slug, image fields, released on, status, `ReferencePrice` (the item's default variant), 7-day and 30-day change, total quantity, `ExpectedValue`, `OpeningCost`, `ReturnRatio`, `ValuationDate` (newest `container_valuation_daily` row; `null` values when none), `Sparkline` (30 daily closes).
3. At most 4 statements. The newest valuation per container is read by primary key `(container_identifier, valuation_date)`.
4. Cache: policy `ItemList`, tags `CacheTags.Prices(id)`, `CacheTags.Catalogue(id)`.
5. Tests: 3 containers; `kilowatt-case` has price 0.90, expected value 2.88, opening cost 3.39, return ratio 0.8496; `ReturnRatioDescending` is descending with missing valuations last; unknown game → `null`. Plan check: `SELECT * FROM container_valuation_daily WHERE container_identifier = 1 ORDER BY valuation_date DESC LIMIT 1` on `container_valuation_daily` with `PRIMARY`.

**Acceptance.**
- [ ] `IContainerListQuery` resolves after `AddContainerListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The case index tile on the page (`read-model:IndexListQuery`).

### DAT-046 Read model `ContainerPage`

- Phase: 1
- Size: L
- Model: senior
- Provides: read-model:ContainerPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ContainerPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/ContainerPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (tables `containers`, `container_contents`, `container_rarity_odds`, `container_valuation_daily`) and 7 (row `ContainerPage`); `docs/02-product-specification.md` sections 3.6 and 4.1; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** A case page: the container, its key, its contents by rarity with odds and prices, and its valuation.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken)`; the slug is the slug of the container's item.
2. Output: `ContainerPageReadModel`: `Game`; `Container` (identifier, type, `AttributesJson`, item identifier, name, slug, image fields, released on, status); `IndexState` (page type `Container`); `ReferencePrice`; `Key` (name, slug, `ReferencePrice`; `null` when the container needs none); `Tiers` ordered by rarity `sort_order`: rarity key, name and colour, `TierProbability` (`container_rarity_odds`), `Items`: item identifier, name, slug, image, `IsSpecialItem`, `ItemProbability` (`drop_probability`, else tier probability ÷ items in the tier), `LowestVariantPrice`, `HighestVariantPrice`, `Variants` (identifier, label, `AttributesJson`, reference price amount); `Valuation` (expected value, opening cost, return ratio, priced content share, calculated time); `ValuationHistory` (90 days: date, expected value, opening cost); `Collections` (name, slug).
3. At most 7 statements. Contents by primary key of `container_contents`; all variants of all content items with their reference prices in one statement.
4. Cache: policy `ItemPage`, tags `CacheTags.Item(containerItemId)`, `CacheTags.Prices(gameId)`.
5. Tests: `kilowatt-case` has price 0.90, a key, 5 tiers whose probabilities sum to 1, item probabilities that sum to each tier's probability, valuation 2.88 / 3.39 / 0.8496, 90 history rows in ascending order; a weapon skin slug → `null`. Plan check: `SELECT * FROM container_contents WHERE container_identifier = 1` on `container_contents` with `PRIMARY`.

**Acceptance.**
- [ ] `IContainerPageQuery` resolves after `AddContainerPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calculating expected value (`calculator:CaseExpectedValue`; the stored valuation is shown). The calculator page with overrides (workstream TLS).

### DAT-047 Read model `CollectionList`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:CollectionListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/CollectionListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/CollectionListQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (tables `collections`, `collection_items`) and 7 (row `CollectionList` / `CollectionPage`); `docs/02-product-specification.md` section 3.7; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** All collections of a game with item count and total value.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, CancellationToken cancellationToken)`.
2. Output: `CollectionListReadModel`: `Game`, `Collections` ordered by `released_on` descending, then name: identifier, name, slug, image address, released on, `ItemCount`, `TotalValue` (sum of the reference prices of the items' default variants; `null` when none is priced).
3. At most 2 statements; collections by `uq_collections_game_identifier_slug`, items through the primary key of `collection_items`.
4. Cache: policy `ItemList`, tags `CacheTags.Prices(id)`, `CacheTags.Catalogue(id)`.
5. Tests: 2 collections; `the-kilowatt-collection` has `ItemCount` above 0 and a `TotalValue`; unknown game → `null`. Plan check: `SELECT identifier FROM collections WHERE game_identifier = 1 ORDER BY slug` on `collections` with `uq_collections_game_identifier_slug`.

**Acceptance.**
- [ ] `ICollectionListQuery` resolves after `AddCollectionListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The collection page (DAT-048).

### DAT-048 Read model `CollectionPage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:CollectionPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/CollectionPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/CollectionPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (tables `collections`, `collection_items`, `container_contents`) and 7 (row `CollectionList` / `CollectionPage`); `docs/02-product-specification.md` section 3.7; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One collection with its items by rarity and their prices.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken)`.
2. Output: `CollectionPageReadModel`: `Game`; `Collection` (identifier, name, slug, image address, released on); `IndexState` (page type `Collection`); `Tiers` ordered by rarity `sort_order` descending, each with rarity key, name, colour and `Items`: identifier, name, slug, image, `AttributesJson` (float range), `ReferencePrice` of the default variant, 30-day change, total quantity; `ItemCount`; `CheapestItem`, `MostExpensiveItem` (name, slug, price); `TotalValue`; `Containers` (name, slug of containers whose contents include an item of the collection).
3. At most 5 statements; items through the primary key of `collection_items`.
4. Cache: policy `ItemPage`, tags `CacheTags.Prices(gameId)`, `CacheTags.Catalogue(gameId)`.
5. Tests: `the-kilowatt-collection` lists its seeded items grouped by rarity, `TotalValue` equals the sum of the item prices, `kilowatt-case` is among `Containers`; unknown slug → `null`. Plan check: `SELECT item_identifier FROM collection_items WHERE collection_identifier = 1` on `collection_items` with `PRIMARY`.

**Acceptance.**
- [ ] `ICollectionPageQuery` resolves after `AddCollectionPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Trade-up paths (workstream TLS, `calculator:TradeUpContract`).

### DAT-049 Read model `Movers`

- Phase: 1
- Size: S
- Model: standard
- Provides: read-model:MoversQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/MoversQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/MoversQuery/`
- Read first: `docs/07-data-model.md` sections 2.3 (table `movers_snapshots`) and 7 (row `Movers`); `docs/02-product-specification.md` section 3.9; `docs/01-decisions.md` PROD-8; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The ranked gainers or losers of a game for one window.

**Steps.**
1. Create the files of the read-model conventions in area `Pricing`. Signature: `GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)`; `windowKey` is `24-hours`, `7-days` or `30-days` (`MoversWindowKeys`, DAT-006); another value throws `ArgumentException`.
2. Output: `MoversReadModel`: `Game`, `WindowKey`, `Direction`, `CalculatedAtUtc`, `Rows` by `position`: position, variant identifier, item name and slug, variant label and slug, image, `Price` (`PriceReadModel`, observed time = `calculated_at_utc`), `PreviousPrice`, `ChangePercent`, liquidity score. An empty snapshot gives an empty list.
3. At most 2 statements; `movers_snapshots` by `uq_movers_snapshots_game_window_direction_position`, joined to variants, items and `reference_prices`.
4. Cache: policy `ItemList`, tags `CacheTags.Prices(id)`, `CacheTags.Catalogue(id)`.
5. Tests: 10 gainers for `24-hours` with positions 1 to 10 and descending change; losers ascending; window `1-day` throws; unknown game → `null`. Plan check: `SELECT * FROM movers_snapshots WHERE game_identifier = 1 AND window_key = '7-days' AND direction = 'Losers'` on `movers_snapshots` with `uq_movers_snapshots_game_window_direction_position`.

**Acceptance.**
- [ ] `IMoversQuery` resolves after `AddMoversQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calculating movers and their eligibility (`job:MoversJob`, workstream ING). Minimum-price and category filters of the page, applied in memory by the page.

### DAT-050 Read model `MarketplaceList`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:MarketplaceListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Marketplaces/MarketplaceListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Marketplaces/MarketplaceListQuery/`
- Read first: `docs/07-data-model.md` sections 2.2 (tables `marketplaces`, `marketplace_listing_summaries`, `reference_prices`) and 7 (row `MarketplaceList`); `docs/02-product-specification.md` section 3.11; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** All displayed marketplaces with fees, coverage and how often each is cheapest.

**Steps.**
1. Create the files of the read-model conventions in area `Marketplaces`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `MarketplaceListReadModel(IReadOnlyList<MarketplaceListEntryReadModel> Marketplaces)` ordered by name. Entry: identifier, connector name, name, slug, website address, marketplace type, `Fees` (`MarketplaceFeeSettings` of DAT-024), `ItemCoverage` (variants with a current, priced summary), `CheapestCount` (rows of `reference_prices` whose `lowest_marketplace_identifier` is this marketplace), `CheapestShare` (that count ÷ all priced `reference_prices` rows, 4 decimals), `LastSeenAtUtc` (newest summary).
3. At most 3 statements. Coverage uses `ix_marketplace_listing_summaries_marketplace_last_seen` with the limit `now − Freshness:StaleAfterMinutes`.
4. Cache: policy `Marketplace`, tags `CacheTags.Marketplace(id)` for every listed marketplace.
5. Tests: 4 marketplaces; Waxpeer has buyer fee 2 and seller fee 6, confirmed; the four `CheapestShare` values sum to 1 within 0.0001; a marketplace set to `is_displayed = 0` by the test is absent. Plan check: `SELECT COUNT(*) FROM marketplace_listing_summaries WHERE marketplace_identifier = 1 AND last_seen_at_utc >= '2027-01-01 06:00:00'` on `marketplace_listing_summaries` with `ix_marketplace_listing_summaries_marketplace_last_seen`.

**Acceptance.**
- [ ] `IMarketplaceListQuery` resolves after `AddMarketplaceListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** "Median price against Steam" and cash-out methods of the specification, which no table holds (editorial content).

### DAT-051 Read model `MarketplacePage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:MarketplacePageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Marketplaces/MarketplacePageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Marketplaces/MarketplacePageQuery/`
- Read first: `docs/07-data-model.md` sections 2.2, 2.4 (table `content_pages`) and 7 (row `MarketplacePage`); `docs/02-product-specification.md` section 3.12; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One marketplace profile: fees, coverage, where it is cheapest and its editorial page.

**Steps.**
1. Create the files of the read-model conventions in area `Marketplaces`. Signature: `GetAsync(string marketplaceSlug, CancellationToken cancellationToken)`; `null` for an unknown or undisplayed marketplace.
2. Output: `MarketplacePageReadModel`: `Marketplace` (identifier, connector name, name, slug, website address, type, permission status); `IndexState` (page type `Marketplace`); `Fees` (`MarketplaceFeeSettings`, with `VerifiedOn`); `CoverageByGame` (game slug and name, current priced variants, all variants of the game); `CheapestShare` (as in DAT-050); `CheapestShareHistory` (an empty list: the data model has no table that stores this history; say so in an XML comment and in the completion note under "Follow-up needed"); `CheapestItems` (up to 20 variants where it has the lowest ask, largest saving first: item name and slug, variant label and slug, its price, the second-lowest price, the saving in percent); `ProfileContent` (title, description, source path, URL path, updated date of the `MarketplaceProfile` content page whose related entity is this marketplace; `null` when none); `OtherMarketplaces` (name, slug).
3. At most 6 statements; marketplace by `uq_marketplaces_slug`; coverage by `ix_marketplace_listing_summaries_marketplace_last_seen`.
4. Cache: policy `Marketplace`, tag `CacheTags.Marketplace(id)`.
5. Tests: `skinport` has seller fee 8, coverage for `cs2`, a profile content page, 3 other marketplaces, and every `CheapestItems` row has a saving of 0 or more; unknown slug → `null`. Plan check: `SELECT identifier FROM marketplaces WHERE slug = 'skinport'` on `marketplaces` with `uq_marketplaces_slug`.

**Acceptance.**
- [ ] `IMarketplacePageQuery` resolves after `AddMarketplacePageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading the Markdown body (workstream WEB content rendering). Affiliate links (workstream MON).

### DAT-052 Read model `MarketplaceVersus`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:MarketplaceVersusQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Marketplaces/MarketplaceVersusQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Marketplaces/MarketplaceVersusQuery/`
- Read first: `docs/07-data-model.md` sections 2.2 and 7 (row `MarketplaceVersus`); `docs/02-product-specification.md` section 3.13; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Two marketplaces side by side: fees, overlap and price difference.

**Steps.**
1. Create the files of the read-model conventions in area `Marketplaces`. Signature: `GetAsync(string firstSlug, string secondSlug, CancellationToken cancellationToken)`; `null` when either is unknown, undisplayed, or both are the same.
2. Output: `MarketplaceVersusReadModel`: `First`, `Second` (identifier, name, slug, type, `Fees`), `IsCanonicalOrder` (`firstSlug` sorts before `secondSlug` ordinally), `OverlapCount` (variants with a current price on both), `AveragePriceDifferencePercent` and `MedianPriceDifferencePercent` (second against first, 4 decimals; `null` without overlap), `CheaperCountFirst`, `CheaperCountSecond`, `SampleItems` (up to 50 overlapping variants with liquidity score of at least 50, largest absolute difference first: item name and slug, variant label, both prices, difference percent).
3. At most 4 statements. The overlap is a self-join of `marketplace_listing_summaries` on `variant_identifier`: the first side by `ix_marketplace_listing_summaries_marketplace_last_seen`, the second by primary key. The median is computed in memory from the difference column.
4. Cache: policy `Marketplace`, tags `CacheTags.Marketplace(firstId)`, `CacheTags.Marketplace(secondId)`.
5. Tests: `skinport` against `waxpeer` has an overlap above 100, the pinned variant counts for Waxpeer as cheaper, `IsCanonicalOrder` true and false when swapped (the figures mirror); same slug twice → `null`. Plan check: `SELECT variant_identifier FROM marketplace_listing_summaries WHERE marketplace_identifier = 1 AND last_seen_at_utc >= '2027-01-01 06:00:00'` on `marketplace_listing_summaries` with `ix_marketplace_listing_summaries_marketplace_last_seen`.

**Acceptance.**
- [ ] `IMarketplaceVersusQuery` resolves after `AddMarketplaceVersusQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The redirect of the reverse order (workstream WEB). The basket comparison of index constituents (a later task once the page needs it).

### DAT-053 Read model `IndexList`

- Phase: 1
- Size: S
- Model: standard
- Provides: read-model:IndexListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Indexes/IndexListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Indexes/IndexListQuery/`
- Read first: `docs/07-data-model.md` sections 2.3 (tables `indexes`, `index_values`) and 7 (row `IndexList` / `IndexPage`); `docs/02-product-specification.md` section 3.14; `docs/01-decisions.md` PROD-3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Every live index with its value, changes and sparkline.

**Steps.**
1. Create the files of the read-model conventions in area `Indexes`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `IndexListReadModel(IReadOnlyList<IndexListEntryReadModel> Indexes)` ordered by identifier. Entry: identifier, slug, name, game slug (`null` for a composite), `CurrentValue`, `CurrentValueAtUtc`, `PreviousCloseValue`, `Change24HoursPercent` (against the previous close), `Change7DaysPercent`, `Change30DaysPercent` (against the final daily value 7 and 30 days earlier), `Sparkline` (90 final daily values). Only status `Live`.
3. At most 2 statements; `index_values` by primary key with granularity `Daily`.
4. Cache: policy `Index`, tags `CacheTags.Index(id)` for every listed index.
5. Tests: 2 indexes; `cs2-100` has value 1,042.37, previous close 1,038.11, change 0.4104 percent and 90 sparkline points in ascending date order; an index set to `Draft` by the test is absent. Plan check: `SELECT * FROM index_values WHERE index_identifier = 1 AND granularity = 'Daily' AND period_start_utc >= '2026-10-01'` on `index_values` with `PRIMARY`.

**Acceptance.**
- [ ] `IIndexListQuery` resolves after `AddIndexListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The one-sentence definitions (resource files of workstream WEB).

### DAT-054 Read model `IndexPage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:IndexPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Indexes/IndexPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Indexes/IndexPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.3, 2.4 (table `content_pages`) and 7 (row `IndexList` / `IndexPage`); `docs/02-product-specification.md` sections 3.14 and 4.2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One index with its constituents, statistics and methodology link.

**Steps.**
1. Create the files of the read-model conventions in area `Indexes`. Signature: `GetAsync(string indexSlug, CancellationToken cancellationToken)`; `null` unless the index is `Live`.
2. Output: `IndexPageReadModel`: `Index` (identifier, slug, name, game slug, base value, base date, current value and time, previous close); `IndexState` (page type `Index`); `Constituents` by `position` (variant identifier, item name and slug, variant label and slug, weight, reference price amount, 24-hour change); `Statistics` (changes over 7 days, 30 days and 1 year, all-time high and low of the final daily values with their dates, constituent count, `LastRebalanceDate` = newest `effective_from_date`, `DailyCloseCount`); `LastFinalClose` (value and date); `MethodologyPath` (URL path of the non-draft `Methodology` content page whose related entity is this index; `null` when none); `OtherIndexes` (slug, name).
3. At most 6 statements. Current constituents by `ix_index_constituents_index_identifier_effective_to_date` with `effective_to_date IS NULL`; statistics in one aggregate statement over `index_values`.
4. Cache: policy `Index`, tag `CacheTags.Index(id)`.
5. Tests: `cs2-100` has 20 constituents whose weights sum to 1 within 0.000001, positions from 1, 120 daily closes, a methodology path, one other index; a missing 1-year change is `null`; unknown slug → `null`. Plan check: `SELECT * FROM index_constituents WHERE index_identifier = 1 AND effective_to_date IS NULL` on `index_constituents` with `ix_index_constituents_index_identifier_effective_to_date`.

**Acceptance.**
- [ ] `IIndexPageQuery` resolves after `AddIndexPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The chart series (`read-model:IndexValuesQuery`). Contribution to the daily change in points, computed by the page from weight and change.

### DAT-055 Read model `IndexValues`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:IndexValuesQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Indexes/IndexValuesQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Indexes/IndexValuesQuery/`
- Read first: `docs/07-data-model.md` sections 2.3 (table `index_values`) and 7 (row `IndexValues`); `docs/01-decisions.md` PROD-3 and PROD-6; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Ordered index values for charts, the API and embeds.

**Steps.**
1. Create the files of the read-model conventions in area `Indexes`. Signature: `GetAsync(short indexIdentifier, DateTime fromUtc, DateTime toUtc, IndexValueGranularity granularity, CancellationToken cancellationToken)`; granularity `Hourly` or `Daily` (DAT-006).
2. Output: `IndexValuesReadModel(short IndexIdentifier, IndexValueGranularity Granularity, IReadOnlyList<IndexValuePointReadModel> Values)`; point: `PeriodStartUtc`, `Value`, `OpenValue`, `HighValue`, `LowValue`, `CoveragePercent`, `IsFinal`. Ascending by time. Provisional daily rows are returned with `IsFinal` false.
3. At most 2 statements: the index exists (else `null`); the range by primary key.
4. Cache: policy `Index`, tag `CacheTags.Index(id)`.
5. Tests: 120 daily values for `cs2-100` over the last 120 days, ascending, all final; 48 hourly values over 2 days; an empty range gives an empty list; unknown identifier → `null`. Plan check: `SELECT * FROM index_values WHERE index_identifier = 1 AND granularity = 'Hourly' AND period_start_utc BETWEEN '2026-12-30' AND '2027-01-01'` on `index_values` with `PRIMARY`.

**Acceptance.**
- [ ] `IIndexValuesQuery` resolves after `AddIndexValuesQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Limiting hourly history by plan (`read-model:EntitlementsQuery`, `HourlyHistoryDays`).

### DAT-056 Read model `MarketCapitalisation`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:MarketCapitalisationQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Indexes/MarketCapitalisationQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Indexes/MarketCapitalisationQuery/`
- Read first: `docs/07-data-model.md` sections 2.3 (table `market_capitalisation_snapshots`) and 7 (row `MarketCapitalisation`); `docs/01-decisions.md` POS-3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Ordered capitalisation snapshots of a game, item class or category.

**Steps.**
1. Create the files of the read-model conventions in area `Indexes`. Signature: `GetAsync(CapitalisationScopeType scopeType, int scopeIdentifier, DateTime fromUtc, DateTime toUtc, bool dailyClosesOnly, CancellationToken cancellationToken)`.
2. Output: `MarketCapitalisationReadModel(CapitalisationScopeType ScopeType, int ScopeIdentifier, IReadOnlyList<MarketCapitalisationPointReadModel> Snapshots)`; point: `SnapshotAtUtc`, `IsDailyClose`, `ListedValue`, `EstimatedCapitalisation`, `VariantCount`, `PricedVariantCount`. Ascending by time. `null` when the scope has no snapshot at all.
3. At most 2 statements, both by primary key `(scope_type, scope_identifier, snapshot_at_utc)`.
4. Cache: policy `GameHub`; tag `CacheTags.Prices(gameId)` for scope `Game`, otherwise `CacheTags.PricesAll`.
5. Tests: scope `Game` 1 over 120 days with `dailyClosesOnly` gives 120 ascending rows; without it the 48 hourly rows are included; scope `Category` 9999 → `null`. Plan check: `SELECT * FROM market_capitalisation_snapshots WHERE scope_type = 'Game' AND scope_identifier = 1 AND snapshot_at_utc >= '2026-12-01'` on `market_capitalisation_snapshots` with `PRIMARY`.

**Acceptance.**
- [ ] `IMarketCapitalisationQuery` resolves after `AddMarketCapitalisationQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calculating snapshots (`job:MarketCapitalisationJob`).

### DAT-057 Read model `Statistics`

- Phase: 2
- Size: L
- Model: standard
- Provides: read-model:StatisticsQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Content/StatisticsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Content/StatisticsQuery/`
- Read first: `docs/07-data-model.md` section 7 (row `Statistics`) and the tables named below; `docs/02-product-specification.md` section 3.15; `docs/01-decisions.md` DATA-3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Named, dated figures for the five launch statistics pages. Content files refer to a figure by its key `<topic-slug>.<name>`.

**Steps.**
1. Create the files of the read-model conventions in area `Content`. Signature: `GetAsync(string topicSlug, CancellationToken cancellationToken)`; `null` for an unknown topic.
2. Output: `StatisticsReadModel(string TopicSlug, DateTime AsOfUtc, IReadOnlyList<StatisticsFigureReadModel> Figures)`; figure: `Key`, `decimal? Value`, `string? TextValue`, `StatisticsFigureUnit Unit` (`Money`, `Percent`, `Count`, `IndexValue`, `Text`), `DateOnly ValueDate`, `string SourceName` (the table the figure comes from). A figure without data is returned with `null` values, never left out.
3. One `internal` method per topic in its own file; keys, each prefixed with the topic slug and a dot. `cs2-market-size`: `listed-capitalisation`, `change-30-days`, `change-1-year`, `variants-tracked`, `priced-variants` (newest daily close of scope `Game` in `market_capitalisation_snapshots`). `cs2-case-prices`: `cases-tracked`, `median-case-price`, `cheapest-case-price`, `most-expensive-case-price`, `median-return-ratio`, `case-index-value` (`containers`, `reference_prices`, newest `container_valuation_daily`, index `cs2-case-index`). `most-expensive-cs2-skins`: `top-price`, `top-item-name`, `items-above-1000`, `items-above-10000` (`reference_prices` with at least 2 marketplaces). `cs2-marketplace-fees`: `marketplaces-tracked`, `lowest-seller-fee`, `highest-seller-fee`, `median-seller-fee` (confirmed fees of `IMarketplaceFeeScheduleProvider` only). `cs2-skin-price-trends`: `cs2-100-value`, `cs2-100-change-30-days`, `cs2-100-change-1-year`, `gainers-share-30-days` (share of priced variants with a positive 30-day change).
4. At most 4 statements per topic. Index slugs and the game slug are read from the topic definition class, not scattered literals.
5. Cache: policy `Editorial`, tags `CacheTags.Content`, `CacheTags.PricesAll`.
6. Tests: every topic returns all its keys; `cs2-market-size.variants-tracked` is above 0; `cs2-marketplace-fees.lowest-seller-fee` is 6 and `highest-seller-fee` 10; `cs2-skin-price-trends.cs2-100-value` is 1,042.37; `cs2-skin-price-trends.cs2-100-change-1-year` has a `null` value (120 days of history); unknown topic → `null`.

**Acceptance.**
- [ ] `IStatisticsQuery` resolves after `AddStatisticsQuery`, and only the two owned folders changed.
- [ ] Every test of step 6 passes, including the statement budget.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The chart and ranked table of each page (other read models through content short codes, workstream CNT). Hand-written text.

### DAT-058 Read model `ContentPage`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:ContentPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Content/ContentPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Content/ContentPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `content_pages`) and 7 (row `ContentPage` / `ContentList`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The metadata of one editorial page by its URL path, so the page can render the Markdown file.

**Steps.**
1. Create the files of the read-model conventions in area `Content`. Signature: `GetAsync(string urlPath, CancellationToken cancellationToken)`; the path has a leading and a trailing slash; `null` when no row exists or the row is a draft.
2. Output: `ContentPageReadModel`: identifier, `ContentType`, source path, URL path, title, description, author slug, game slug, related entity type and identifier, published on, updated on, content hash.
3. One statement by `uq_content_pages_url_path`.
4. Cache: policy `Editorial`, tag `CacheTags.Content`.
5. Tests: a seeded article path returns its title and source path; the same path without the trailing slash → `null`; a row set to draft by the test → `null`; at most 1 statement. Plan check: `SELECT * FROM content_pages WHERE url_path = '/learn/example/'` on `content_pages` with `uq_content_pages_url_path`.

**Acceptance.**
- [ ] `IContentPageQuery` resolves after `AddContentPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading and rendering the Markdown file (workstream WEB). Importing metadata (`job:ContentMetadataImportJob`).

### DAT-059 Read model `ContentList`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:ContentListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Content/ContentListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Content/ContentListQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `content_pages`) and 7 (row `ContentPage` / `ContentList`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** A page of editorial metadata of one content type, newest first.

**Steps.**
1. Create the files of the read-model conventions in area `Content`. Signature: `GetAsync(ContentType contentType, PagedRequest page, CancellationToken cancellationToken)`; never returns `null`.
2. Output: `ContentListReadModel(ContentType ContentType, IReadOnlyList<ContentListEntryReadModel> Pages, int TotalCount)`; entry: title, description, URL path, author slug, game slug, published on, updated on. Drafts are excluded. Order: `published_on` descending, then title; `GlossaryTerm` is ordered by title.
3. At most 2 statements (count and page). The table is small (under 2,000 rows) and has no index on `content_type`; a scan is accepted and no plan check is written.
4. Cache: policy `Editorial`, tag `CacheTags.Content`.
5. Tests: `Article` returns 2 entries newest first with `TotalCount` 2; page 2 of size 1 returns the older one; `Legal` returns an empty list with `TotalCount` 0; a draft is excluded.

**Acceptance.**
- [ ] `IContentListQuery` resolves after `AddContentListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Filtering by tag or game (not in the data model).

### DAT-060 Read model `UpdatePage`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:UpdatePageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Content/UpdatePageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Content/UpdatePageQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (tables `game_updates`, `game_update_entities`, `content_pages`) and 7 (row `UpdatePage`); `docs/02-product-specification.md` section 3.10; `docs/06-architecture.md` section 8 (keys `Movers:MinimumPrice`, `Movers:MinimumMarketplaces`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** A release page: the update, what it released with prices, and the market effect since.

**Steps.**
1. Create the files of the read-model conventions in area `Content`. Signature: `GetAsync(string gameSlug, string updateSlug, CancellationToken cancellationToken)`; `null` unless the update exists with status `Published`.
2. Output: `UpdatePageReadModel`: `Game`; `Update` (identifier, type, title, slug, source address, published time, end time, event mode times); `Content` (title, description, source path, URL path, author slug, published and updated dates; `null` without a content page); `Entities` (entity type and identifier, name, slug, image, `FirstObservedPrice`, `FirstObservedAtUtc`, `CurrentReferencePrice` of the default variant, `ChangeSinceFirstObservedPercent`; a collection has only name and slug); `IndexEffect` (index slug and name of the game's first live index, `ValueBefore` = `index_value_before`, `CurrentValue`, change percent; `null` without a stored value); `GainersSinceUpdate` and `LosersSinceUpdate` (5 each: variants whose `reference_price_daily` close on the update's date and current reference price both exist, with the two `Movers:*` minimums applied; name, slugs, both prices, change percent).
3. At most 6 statements; update by `uq_game_updates_game_identifier_slug`; entities by the primary key of `game_update_entities`; movers since the update join `reference_price_daily` on `ix_reference_price_daily_price_date`.
4. Cache: policy `Editorial`, tags `CacheTags.Content`, `CacheTags.Prices(gameId)`.
5. Tests: `kilowatt-case-release` has 3 entities, the case with a current reference price of 0.90, an index effect from 1,010.00 to 1,042.37 (3.2050 percent), at most 5 gainers in descending order; an update set to `Detected` by the test → `null`. Plan check: `SELECT * FROM game_updates WHERE game_identifier = 1 AND slug = 'kilowatt-case-release'` on `game_updates` with `uq_game_updates_game_identifier_slug`.

**Acceptance.**
- [ ] `IUpdatePageQuery` resolves after `AddUpdatePageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Detecting updates (`job:GameUpdateMonitorJob`). "Price pending" wording (workstream WEB).

### DAT-061 Read model `GameUpdateList`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:GameUpdateListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Content/GameUpdateListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Content/GameUpdateListQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `game_updates`) and 7 (row `GameUpdateList`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The newest published updates and the upcoming events of a game, for the "new" modules and the weekly email.

**Steps.**
1. Create the files of the read-model conventions in area `Content`. Signature: `GetAsync(string gameSlug, int limit, CancellationToken cancellationToken)`; `limit` from 1 to 50.
2. Output: `GameUpdateListReadModel`: `Game`; `Published` (status `Published` and `published_at_utc` not after now, newest first, at most `limit`); `Upcoming` (`published_at_utc` after now and status not `Ignored`, soonest first, at most `limit`). Entry: identifier, type, title, slug, published time, end time, `UrlPath` (of the linked content page; `null` when none), `IsEventModeActive`.
3. At most 3 statements, by `ix_game_updates_game_identifier_published_at_utc`.
4. Cache: policy `Editorial`, tag `CacheTags.Content`.
5. Tests: `cs2` has one published entry `kilowatt-case-release` with a URL path; a `Tournament` row inserted by the test 5 days ahead appears under `Upcoming` only; `limit` 0 throws; unknown game → `null`. Plan check: `SELECT * FROM game_updates WHERE game_identifier = 1 ORDER BY published_at_utc DESC LIMIT 5` on `game_updates` with `ix_game_updates_game_identifier_published_at_utc`.

**Acceptance.**
- [ ] `IGameUpdateListQuery` resolves after `AddGameUpdateListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The page of one update (DAT-060).

### DAT-062 Read model `AllItemsPage`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:AllItemsPageQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/AllItemsPageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/AllItemsPageQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `page_index_states`) and 7 (row `AllItemsPage`); `docs/01-decisions.md` section 5 (`/cs2/all-items/`) and SEO-2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The HTML sitemap of released item pages: every `Indexable` item of a game in alphabetical order.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, int pageNumber, CancellationToken cancellationToken)`; the page size is the constant 500 of data model section 7; a page beyond the last returns `null`, except page 1, which may be empty.
2. Output: `AllItemsPageReadModel`: `Game`, `PageNumber`, `PageCount`, `TotalCount`, `Items` (name, URL path) ordered by item name, then identifier.
3. At most 3 statements: game; count; page. `page_index_states` with `page_type = 'Item'` and `state = 'Indexable'` joined to `items` on `entity_identifier`, using `ix_page_index_states_page_type_entity_identifier`.
4. Cache: policy `ItemList`, tag `CacheTags.Catalogue(id)`.
5. Tests: page 1 lists the `Indexable` sample items in name order with `ak-47-redline` among them and without `sticker-crown-foil`; page 2 → `null`; unknown game → `null`. Plan check: `SELECT entity_identifier FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = 1` on `page_index_states` with `ix_page_index_states_page_type_entity_identifier`.

**Acceptance.**
- [ ] `IAllItemsPageQuery` resolves after `AddAllItemsPageQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** XML sitemaps (`read-model:SitemapFilesQuery`, `read-model:SitemapUrlsQuery`).

### DAT-063 Read model `ShareCard`

- Phase: 2
- Size: M
- Model: standard
- Provides: read-model:ShareCardQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Sharing/ShareCardQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Sharing/ShareCardQuery/`
- Read first: `docs/07-data-model.md` section 7 (row `ShareCard`); `docs/06-architecture.md` section 3.9; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**State on 2026-12-22.** Not built and probably not needed: the share cards read the models of the pages they belong to (note of DES-072). The project manager decides whether to close it.

**Goal.** The figures of a share-card image for an item, a case or an index.

**Steps.**
1. Create the files of the read-model conventions in area `Sharing`. Signature: `GetAsync(PageType pageType, int entityIdentifier, CancellationToken cancellationToken)`; supported types `Item` (item identifier), `Container` (container identifier) and `Index`; any other type throws `ArgumentOutOfRangeException`.
2. Output: `ShareCardReadModel`: `PageType`, `Name`, `GameName` (`null` for a composite index), `MainValue` (reference price of the default variant, or the index value), `IsIndexValue`, `Change30DaysPercent`, `Closes` (the last 30 daily closes or final daily index values, ascending: date, value), `MarketplaceCount` (`null` for an index; the page writes the source note from it), `AsOfUtc`. `null` when the entity does not exist, its page state is `Hidden`, or it has no value.
3. At most 3 statements; closes from `reference_price_daily` or `index_values` by primary key.
4. Cache: policy `ShareCard`, tag `CacheTags.Item(itemId)` or `CacheTags.Index(indexId)`.
5. Tests: item `ak-47-redline` → 31.65, change −4.0909, 30 closes, 4 marketplaces; index `cs2-100` → 1,042.37 with `IsIndexValue` true; container `kilowatt-case` → 0.90; `charm-lil-ava` → `null`; `PageType.Movers` throws. Plan check: `SELECT * FROM reference_price_daily WHERE variant_identifier = 1 ORDER BY price_date DESC LIMIT 30` on `reference_price_daily` with `PRIMARY`.

**Acceptance.**
- [ ] `IShareCardQuery` resolves after `AddShareCardQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Drawing the image (`ISvgRasteriser` and the card template, architecture section 3.9). The inventory value card (DAT-078).

### DAT-064 Read model `CalculatorPrices`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:CalculatorPricesQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/CalculatorPricesQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/CalculatorPricesQuery/`
- Read first: `docs/07-data-model.md` sections 2.1 (table `item_variants`), 2.2 and 7 (row `CalculatorPrices`); `docs/02-product-specification.md` section 5 (introduction and 5.3); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Current prices and fee settings for a list of variants, for the tools.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(CalculatorPricesRequest request, CancellationToken cancellationToken)`; `CalculatorPricesRequest(string GameSlug, IReadOnlyList<int> VariantIdentifiers, IReadOnlyList<string> MarketHashNames)`; together at most 200 entries, otherwise `ArgumentOutOfRangeException`; `null` for an unknown game.
2. Output: `CalculatorPricesReadModel`: `Variants` (identifier, market hash name, item name and slug, variant label and slug, `AttributesJson`, `ReferencePrice`, `Marketplaces`: marketplace name, slug and connector name, `LowestAsk` as `PriceReadModel`, quantity), `Fees` (one `MarketplaceFeeSettings` per displayed marketplace), `UnmatchedMarketHashNames`. Only current, displayed marketplace prices are returned.
3. At most 3 statements. Names are matched exactly through `uq_item_variants_game_identifier_market_hash_name`.
4. Cache: policy `Tool`, tag `CacheTags.Prices(gameId)`; the cache key uses a SHA-256 hash of the sorted identifiers and names.
5. Tests: the pinned variant by identifier and by its market hash name returns the same row with reference price 31.65 and 4 marketplace prices; an unknown name is listed as unmatched; 201 entries throw; the same request in another order hits the cache (the factory statement count stays 0 on the second call). Plan check: `SELECT identifier FROM item_variants WHERE game_identifier = 1 AND market_hash_name IN ('AK-47 | Redline (Field-Tested)')` on `item_variants` with `uq_item_variants_game_identifier_market_hash_name`.

**Acceptance.**
- [ ] `ICalculatorPricesQuery` resolves after `AddCalculatorPricesQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any calculation (calculators of workstream TLS). Inventory import (DAT-077).

### DAT-065 Read model `Search`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:SearchQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Search/SearchQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Search/SearchQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `search_documents`) and 7 (row `Search`); `docs/02-product-specification.md` section 3.20; `docs/01-decisions.md` TECH-10; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Ranked site search over `search_documents`: full-text score, then prefix match, then popularity.

**Steps.**
1. Create the files of the read-model conventions in area `Search`. Signature: `GetAsync(string text, string? gameSlug, SearchDocumentType? documentType, int limit, CancellationToken cancellationToken)`; the text is trimmed; under 2 or over 80 characters returns an empty result without a statement; `limit` from 1 to 50.
2. Output: `SearchReadModel(string Text, IReadOnlyList<SearchResultReadModel> Results)`; result: document type, entity identifier, title, URL path, image file name, game slug, `IsPrefixMatch`, `ReferencePrice` and `Change7DaysPercent` (item and container documents only; the default variant).
3. Statement 1 through `SqlQuery`: rows where `MATCH(title, search_text) AGAINST (@text IN NATURAL LANGUAGE MODE)` is above 0 or `title LIKE @prefix`, ordered by the full-text score descending, then prefix match first, then `popularity_score` descending, then title, limited to `limit`. The text is always a parameter; `%`, `_` and `\` are escaped in the prefix. Statement 2 loads prices for the item and container results. Indexes: `ft_search_documents_title_search_text` and `ix_search_documents_title`.
4. Not cached (the search page is not cached, architecture section 3.3).
5. Tests: `redline` and `redl` both return `AK-47 | Redline` first with price 31.65; `ak` (2 characters) returns AK-47 items; `kilowatt` returns the case and the collection; type `Container` returns only the case; `a` returns nothing with 0 statements; a text of `%` returns nothing and does not match every row; at most 2 statements. Plan check: `SELECT identifier FROM search_documents WHERE MATCH(title, search_text) AGAINST ('redline' IN NATURAL LANGUAGE MODE)` on `search_documents` with `ft_search_documents_title_search_text`.

**Acceptance.**
- [ ] `ISearchQuery` resolves after `AddSearchQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Filling the table (DAT-031). Suggestions endpoint and tabs (workstream WEB).

### DAT-066 Read model `PageIndexState`

- Phase: 0
- Size: S
- Model: fast
- Provides: read-model:PageIndexStateQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Site/PageIndexStateQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Site/PageIndexStateQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (tables `page_index_states`, `release_cohorts`) and 7 (row `PageIndexState`); `docs/01-decisions.md` SEO-2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The index state of one URL, for the robots meta tag and the 404 decision.

**Steps.**
1. Create the files of the read-model conventions in area `Site`. Signature: `GetAsync(string urlPath, CancellationToken cancellationToken)`; `null` when the path has no row.
2. Output: `PageIndexStateReadModel`: identifier, `PageType`, game identifier, entity identifier, URL path, `State` (`IndexState`), `PassesDataQuality`, `CohortNumber`, `CohortStatus`, `ReleasedAtUtc`, `IsPruned`, `ContentChangedAtUtc`, `SitemapFileName`.
3. One statement by `uq_page_index_states_url_path` with a left join to `release_cohorts`. The stored `state` is returned as it is; this query does not re-evaluate the rule.
4. Cache: policy `ItemList`, tag `CacheTags.Sitemap`.
5. Tests: `/cs2/items/ak-47-redline/` is `Indexable` in cohort 1 (`Open`); the path of `sticker-crown-foil` is `NoIndex` with no cohort; the path of `charm-lil-ava` is `Hidden`; `/nothing/` → `null`; at most 1 statement. Plan check: `SELECT * FROM page_index_states WHERE url_path = '/cs2/items/ak-47-redline/'` on `page_index_states` with `uq_page_index_states_url_path`.

**Acceptance.**
- [ ] `IPageIndexStateQuery` resolves after `AddPageIndexStateQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Evaluating or changing states (`job:IndexStateEvaluationJob`). The robots tag (workstream SEO).

### DAT-067 Read model `SitemapFiles`

- Phase: 0
- Size: S
- Model: fast
- Provides: read-model:SitemapFilesQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Site/SitemapFilesQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Site/SitemapFilesQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `page_index_states`) and 7 (row `SitemapFiles` / `SitemapUrls`); `docs/01-decisions.md` SEO-5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The sitemap files that exist, with their last modification time and size.

**Steps.**
1. Create the files of the read-model conventions in area `Site`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `SitemapFilesReadModel(IReadOnlyList<SitemapFileReadModel> Files)` ordered by file name; file: `FileName`, `LastModifiedUtc` (newest `content_changed_at_utc`), `UrlCount`.
3. One statement: `page_index_states` with `state = 'Indexable'` and a file name, grouped by `sitemap_file_name`, using `ix_page_index_states_state_sitemap_file_name`.
4. Cache: policy `Sitemap`, tag `CacheTags.Sitemap`.
5. Tests: one file `items-cohort-1-1.xml` with `UrlCount` 20; after the test sets one page to `NoIndex`, a query from a new service provider (empty cache) returns 19; at most 1 statement. Plan check: `SELECT sitemap_file_name, COUNT(*) FROM page_index_states WHERE state = 'Indexable' GROUP BY sitemap_file_name` on `page_index_states` with `ix_page_index_states_state_sitemap_file_name`.

**Acceptance.**
- [ ] `ISitemapFilesQuery` resolves after `AddSitemapFilesQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Assigning files (`job:SitemapAssignmentJob`). XML output (`ISitemapSectionProvider`, workstream SEO).

### DAT-068 Read model `SitemapUrls`

- Phase: 0
- Size: S
- Model: fast
- Provides: read-model:SitemapUrlsQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Site/SitemapUrlsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Site/SitemapUrlsQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `page_index_states`) and 7 (row `SitemapFiles` / `SitemapUrls`); `docs/01-decisions.md` SEO-5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The URLs of one sitemap file with accurate last modification times.

**Steps.**
1. Create the files of the read-model conventions in area `Site`. Signature: `GetAsync(string fileName, CancellationToken cancellationToken)`; `null` when no `Indexable` page has that file name.
2. Output: `SitemapUrlsReadModel(string FileName, IReadOnlyList<SitemapUrlReadModel> Urls)`; URL: `Path`, `LastModifiedUtc` (`content_changed_at_utc`); ordered by path.
3. One statement with `state = 'Indexable' AND sitemap_file_name = @fileName`, using `ix_page_index_states_state_sitemap_file_name`. A file holds at most 10,000 rows (SEO-5), so no paging.
4. Cache: policy `Sitemap`, tag `CacheTags.Sitemap`.
5. Tests: `items-cohort-1-1.xml` has 20 URLs in path order, each starting and ending with a slash; `NoIndex` and `Hidden` pages are never included; unknown file → `null`. Plan check: `SELECT url_path FROM page_index_states WHERE state = 'Indexable' AND sitemap_file_name = 'items-cohort-1-1.xml'` on `page_index_states` with `ix_page_index_states_state_sitemap_file_name`.

**Acceptance.**
- [ ] `ISitemapUrlsQuery` resolves after `AddSitemapUrlsQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** As DAT-067.

### DAT-069 Read model `Redirects`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:RedirectsQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-030
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Site/RedirectsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Site/RedirectsQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (table `url_redirects`) and 7 (row `Redirects`); `docs/01-decisions.md` URL-5; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Every redirect rule in one cached dictionary, for the redirect middleware.

**Steps.**
1. Create the files of the read-model conventions in area `Site`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `RedirectsReadModel(IReadOnlyDictionary<string, RedirectRule> RulesByFromPath)` with an ordinal comparer; `RedirectRule` is the Domain record of DAT-030, so the middleware can pass the dictionary to `RedirectResolver.Resolve`.
3. One statement reading the whole table (a full scan by primary key is intended; no plan check).
4. Cache: policy `Sitemap`, tag `CacheTags.Sitemap`.
5. Tests: the well-known redirect is present with status 301; `RedirectResolver.Resolve` on the model gives its target; a 410 row inserted by the test has a `null` target; lookups are case-sensitive; at most 1 statement.

**Acceptance.**
- [ ] `IRedirectsQuery` resolves after `AddRedirectsQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The middleware (workstream SEO). Writing redirects (DAT-030).

### DAT-070 Read model `ExchangeRates`

- Phase: 1
- Size: S
- Model: fast
- Provides: read-model:ExchangeRatesQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/ExchangeRatesQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/ExchangeRatesQuery/`
- Read first: `docs/07-data-model.md` sections 2.2 (tables `currencies`, `exchange_rates`) and 7 (row `ExchangeRates`); `docs/01-decisions.md` DATA-7 and URL-3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The latest rate of every selectable currency, for the currency script and the API.

**Steps.**
1. Create the files of the read-model conventions in area `Pricing`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `ExchangeRatesReadModel(IReadOnlyList<ExchangeRateReadModel> Rates)` ordered by `currencies.sort_order`, then code; rate: `CurrencyCode`, `Name`, `Symbol`, `DecimalPlaces`, `UnitsPerUnitedStatesDollar`, `RateDate`, `SourceName`. `USD` is always present with rate 1 and today's date. A selectable currency without any rate is left out.
3. At most 2 statements; the newest row per currency from `exchange_rates` by primary key `(currency_identifier, rate_date)`.
4. Cache: policy `Editorial`, tag `CacheTags.ExchangeRates`.
5. Tests: 7 currencies, `USD` exactly 1, `EUR` between 0.8 and 1.0 with the newest seeded date; a currency set to not selectable by the test is absent. Plan check: `SELECT * FROM exchange_rates WHERE currency_identifier = 2 ORDER BY rate_date DESC LIMIT 1` on `exchange_rates` with `PRIMARY`.

**Acceptance.**
- [ ] `IExchangeRatesQuery` resolves after `AddExchangeRatesQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Importing rates (`job:ExchangeRateImportJob`). Converting prices (client script, workstream DES).

### DAT-071 Read model `AccountState`

- Phase: 2
- Size: S
- Model: standard
- Provides: read-model:AccountStateQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, read-model:EntitlementsQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/AccountStateQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/AccountStateQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (tables `users`, `watchlists`, `watchlist_items`) and 7 (row `AccountState`); `docs/06-architecture.md` section 3.6; `docs/01-decisions.md` HOST-2 and MON-7; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The small personal state that the script on cached pages loads from `/account/state.json`.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, CancellationToken cancellationToken)`; `null` when the user does not exist.
2. Output: `AccountStateReadModel`: `DisplayName`, `PreferredCurrencyCode`, `PlanName`, `Entitlements` (the `EntitlementsReadModel` from `IEntitlementsQuery`), `WatchedItemIdentifiers`, `WatchedVariantIdentifiers`, `WatchedIndexIdentifiers` (over all watchlists of the user, each sorted ascending), `ActiveAlertCount` (states `Active` and `CoolingDown`).
3. At most 3 statements of its own (user; watchlist entries through `ix_watchlists_user_identifier`; alert count through `ix_alerts_user_identifier`) plus those of the entitlements query.
4. Not cached.
5. Tests: user 1 has plan `Free`, one watched item, one watched variant, one watched index (`cs2-100`), 1 active alert; user 2 has plan `Plus`; user 999 → `null`. Plan check: `SELECT identifier FROM watchlists WHERE user_identifier = 1` on `watchlists` with `ix_watchlists_user_identifier`.

**Acceptance.**
- [ ] `IAccountStateQuery` resolves after `AddAccountStateQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The endpoint, its JSON shape and the `advertising-free` cookie (workstream ACC and MON).

### DAT-072 Read model `Entitlements`

- Phase: 2
- Size: M
- Model: senior
- Provides: read-model:EntitlementsQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/EntitlementsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/EntitlementsQuery/`
- Read first: `docs/07-data-model.md` sections 2.6 (tables `entitlements`, `export_usage_counters` and the paragraph on plan limits) and 7 (row `Entitlements`); `docs/01-decisions.md` MON-1 and MON-2; `docs/06-architecture.md` section 8 (keys `Plans:*`, `Api:Tiers:*`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The plan of a user and every limit that follows from it, read from configuration, with today's export usage.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, CancellationToken cancellationToken)`; never returns `null`: no row, or a row whose `valid_until_utc` has passed, means plan `Free`.
2. Output: `EntitlementsReadModel`: `PlanName`, `SourceName`, `ValidUntilUtc`, and the limits `MaximumAlerts`, `int? MaximumPortfolios`, `MaximumWatchlists`, `MaximumWatchlistEntries`, `int? HistoryDays`, `HourlyHistoryDays`, `ShowAdvertising`, `CanExportCsv`, `CsvExportsPerDay`, `CanBulkExport`, `CanUseWebhooks`, `MaximumNotificationsPerChannelPerDay`, `ApiTierName`, `Api` (`RequestsPerDay`, `RequestsPerMinute`, `HistoryDays`, `MaximumKeys`; `null` when `Api:Tiers:<ApiTierName>` is absent), `CsvExportsToday`, `BulkExportsToday`, `CsvExportsRemainingToday`. `null` means unlimited.
3. Create `EntitlementsPlanOptions.cs` in this folder, bound per plan from `Plans:<PlanName>` with validation; a plan without its section throws `InvalidOperationException` naming the key. No limit has a default in code; the values ship in `Data.Plans.json` (DAT-036).
4. At most 2 statements, both by primary key (`entitlements`; `export_usage_counters` for today in Coordinated Universal Time).
5. Not cached.
6. Tests (sample configuration): user 1 → `Free`, 50 alerts, 3 portfolios, 1 watchlist of 200 entries, 90 history days, advertising shown, no export; user 2 → `Plus`, 500 alerts, unlimited portfolios, full history, no advertising, 10 exports per day of which 3 used and 7 remaining; an entitlement expired by the test falls back to `Free`; a `Pro` entitlement inserted by the test gives 5,000 alerts and the `Pro` API tier. Plan check: `SELECT * FROM entitlements WHERE user_identifier = 1` on `entitlements` with `PRIMARY`.

**Acceptance.**
- [ ] `IEntitlementsQuery` resolves after `AddEntitlementsQuery`, and only the two owned folders changed.
- [ ] Every test of step 6 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `IEntitlementService`, enforcement and upgrade prompts (workstream MON; placements only per PROD-10). Writing entitlements (billing webhooks).

### DAT-073 Read model `Watchlist`

- Phase: 2
- Size: M
- Model: standard
- Provides: read-model:WatchlistQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/WatchlistQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/WatchlistQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (tables `watchlists`, `watchlist_items`) and 7 (row `Watchlist`, `AlertList`, `Portfolio`); `docs/02-product-specification.md` sections 3.22 and 6.2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One watchlist of a user with current values and the change since each entry was added.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, long? watchlistIdentifier, CancellationToken cancellationToken)`; without an identifier the default watchlist; `null` when the list does not exist or belongs to another user.
2. Output: `WatchlistReadModel`: identifier, name, `IsDefault`, `EntryCount`, `Watchlists` (identifier and name of all lists of the user), `Entries` newest first. Entry: identifier, `TargetType` (`Item`, `Variant`, `Index`), target identifier, name (item name; item name with variant label; index name), URL path, image, `CurrentValue` (reference price of the item's default variant or of the variant, or the index value), the three change percentages (`null` for an index except 24 hours against the previous close), `ValueWhenAdded`, `ChangeSinceAddedPercent`, `AddedAtUtc`, `Note`.
3. At most 4 statements; the three target types are read with three left joins or one statement each.
4. Not cached.
5. Tests: user 1 has 3 entries of the three target types; the variant entry shows 31.65 against 30.00 when added (5.5000 percent); the index entry shows 1,042.37 against 1,000.00 (4.2370); user 2 asking for user 1's list → `null`. Plan check: `SELECT * FROM watchlist_items WHERE watchlist_identifier = 1` on `watchlist_items` with `uq_watchlist_items_watchlist_identifier_item_identifier`.

**Acceptance.**
- [ ] `IWatchlistQuery` resolves after `AddWatchlistQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Adding and removing entries and the entry limit (workstream ACC).

### DAT-074 Read model `AlertList`

- Phase: 2
- Size: M
- Model: standard
- Provides: read-model:AlertListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/AlertListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/AlertListQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (tables `alerts`, `alert_notification_channels`, `notification_channels`) and 7 (row `Watchlist`, `AlertList`, `Portfolio`); `docs/02-product-specification.md` section 6.3; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The alerts of a user with their target, state, price basis and channels.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, CancellationToken cancellationToken)`; never returns `null`.
2. Output: `AlertListReadModel`: `Alerts` newest first, `CountedAgainstLimit` (states `Active` and `CoolingDown`). Alert: identifier, `TargetType` (`Variant` or `Index`), target identifier, target name, URL path, `PriceBasis`, marketplace name (only with `LowestAsk` on one marketplace), `ConditionType`, `ThresholdValue`, `WindowKey`, `IsRepeating`, `CooldownMinutes`, `IsEnabled`, `State`, `PauseReason`, `LastTriggeredAtUtc`, `TriggerCount`, `CurrentValue` (reference price, lowest ask across or on the marketplace, or index value), `Channels` (channel identifier, `ChannelType`, `IsVerified`, `IsEnabled`). Channel addresses are not returned.
3. At most 3 statements: alerts by `ix_alerts_user_identifier` with their targets; channels for those alerts through the primary key of `alert_notification_channels`; current lowest asks where needed.
4. Not cached.
5. Tests: user 1 has one one-time `PriceBelow` alert on the reference price with 1 channel; user 2 has one repeating `PriceAbove` alert on `LowestAsk` with 2 channels and current value 30.85; a user without alerts gets an empty list and count 0. Plan check: `SELECT * FROM alerts WHERE user_identifier = 1` on `alerts` with `ix_alerts_user_identifier`.

**Acceptance.**
- [ ] `IAlertListQuery` resolves after `AddAlertListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Evaluating alerts (`job:AlertEvaluationJob`, workstream ACC). The history list (DAT-076).

### DAT-075 Read model `Portfolio`

- Phase: 2
- Size: M
- Model: standard
- Provides: read-model:PortfolioQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/PortfolioQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/PortfolioQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (tables `portfolios`, `portfolio_holdings`, `portfolio_valuation_daily`, `inventory_imports`) and 7 (row `Watchlist`, `AlertList`, `Portfolio`); `docs/02-product-specification.md` section 6.4; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** One portfolio of a user: holdings at current reference prices, totals, value history and sharing state.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, long? portfolioIdentifier, CancellationToken cancellationToken)`; without an identifier the user's oldest portfolio; `null` when it does not exist or belongs to another user.
2. Output: `PortfolioReadModel`: identifier, name, display currency code, `Portfolios` (identifier and name of all portfolios of the user), `Holdings` (identifier, variant identifier, item name and slug, variant label and slug, image, quantity, purchase price, purchased on, source name, note, `CurrentPrice`, `CurrentValue`, `GainPercent` against the purchase price), `TotalValue`, `TotalCost` (`null` unless every holding has a purchase price), `HoldingCount`, `PricedHoldingCount`, `ValuationHistory` (30 days: date, total value, total cost), `SteamIdentifier`, `LastImportStatus` and `LastImportCompletedAtUtc`, `IsShareEnabled`, `ShareToken`, `IsSteamNameShown`, `ShareCardCreatedAtUtc`.
3. At most 5 statements; holdings by `ix_portfolio_holdings_portfolio_identifier` joined to `reference_prices`; history by the primary key of `portfolio_valuation_daily`.
4. Not cached.
5. Tests: user 1's portfolio has 5 holdings, `TotalValue` equal to the sum of quantity × current price, 30 history rows, sharing enabled with the well-known token; user 2 asking for it → `null`; a user without a portfolio → `null`. Plan check: `SELECT * FROM portfolio_holdings WHERE portfolio_identifier = 1` on `portfolio_holdings` with `ix_portfolio_holdings_portfolio_identifier`.

**Acceptance.**
- [ ] `IPortfolioQuery` resolves after `AddPortfolioQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Editing holdings, imports and the portfolio limit (workstream ACC). Valuation (`job:PortfolioValuationJob`).

### DAT-076 Read model `AlertNotificationHistory`

- Phase: 2
- Size: S
- Model: standard
- Provides: read-model:AlertNotificationHistoryQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/AlertNotificationHistoryQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/AlertNotificationHistoryQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (tables `alert_events`, `notification_outbox`, `alerts`) and 7 (row `AlertNotificationHistory`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The newest alert notifications of a user with the delivery status per channel.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(long userIdentifier, int limit, CancellationToken cancellationToken)`; `limit` from 1 to 200 (the page passes 50); never returns `null`.
2. Output: `AlertNotificationHistoryReadModel(IReadOnlyList<AlertNotificationHistoryEntryReadModel> Events)` newest first. Entry: alert identifier, target name, `ConditionType`, `ThresholdValue`, `TriggerBucketUtc`, `ObservedValue`, `Deliveries` (`ChannelType`, `Status`, `SentAtUtc`, `AttemptCount`).
3. At most 2 statements: `alert_events` joined to `alerts` by `ix_alerts_user_identifier`, newest `limit` rows; then the user's `notification_outbox` rows (index `ix_notification_outbox_user_identifier`) whose `deduplication_key` starts with `alert:` and whose creation time is within the time span of those events. Outbox rows are matched to events in memory by the key prefix `alert:<alert>:<bucket>:` (data model, table `alert_events`). Recipient addresses and error text are not returned.
4. Not cached.
5. Tests: user 2 has 1 event with 2 deliveries; user 1 has none; `limit` 0 throws; an outbox row of another template for the same user is not attached. Plan check: `SELECT identifier FROM notification_outbox WHERE user_identifier = 2` on `notification_outbox` with `ix_notification_outbox_user_identifier`.

**Acceptance.**
- [ ] `IAlertNotificationHistoryQuery` resolves after `AddAlertNotificationHistoryQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sending (`job:NotificationDispatchJob`).

### DAT-077 Read model `InventoryImportResult`

- Phase: 2
- Size: M
- Model: standard
- Provides: read-model:InventoryImportResultQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/InventoryImportResultQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/InventoryImportResultQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (table `inventory_imports`) and 7 (row `InventoryImportResult`); `docs/02-product-specification.md` section 5.5 (outputs, states, worked example, privacy); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The result of one inventory read by its unguessable token, valued at current reference prices.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(string resultToken, CancellationToken cancellationToken)`; `null` when the token is unknown or the row has expired (`expires_at_utc` before now).
2. Output: `InventoryImportResultReadModel`: `Status`, `RequestedAtUtc`, `CompletedAtUtc`, `ItemCount`, `PricedItemCount`, `UnpricedItemCount`, `TotalValueAtImport` (the stored total), `CurrentTotalValue`, `Change24HoursPercent` and `Change7DaysPercent` of the same holdings, `TopItems` (10 by current value), `ValueByCategory` (top-level category name, value, share), `Holdings` (variant identifier or `null`, market hash name, item name and slug, quantity, `ReferencePriceAtImport`, `CurrentReferencePrice`, `CurrentValue`, 7-day change). For a status other than `Done` the lists are empty. The Steam identifier is not returned.
3. At most 3 statements: the row by `uq_inventory_imports_result_token`; variants, items, categories and `reference_prices` for the identifiers in the JSON result (parsed in C# with `System.Text.Json`, never in SQL), in one statement; one for the 7-day closes.
4. Not cached.
5. Tests: the well-known token → `Done`, 4 items, 3 priced, 1 unpriced, current total 33.45 (2 × 0.90 + 31.65), the unmatched name listed without a price; a row expired by the test → `null`; a `Queued` row inserted by the test returns its status and empty lists; unknown token → `null`. Plan check: `SELECT * FROM inventory_imports WHERE result_token = 'SampleResultToken00001'` on `inventory_imports` with `uq_inventory_imports_result_token`.

**Acceptance.**
- [ ] `IInventoryImportResultQuery` resolves after `AddInventoryImportResultQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fetching inventories and the queue (`job:InventoryImportJob`). The per-visitor limit (workstream TLS).

### DAT-078 Read model `SharedPortfolioCard`

- Phase: 2
- Size: S
- Model: fast
- Provides: read-model:SharedPortfolioCardQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/SharedPortfolioCardQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/SharedPortfolioCardQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (table `portfolios`, columns `is_share_enabled` to `share_card_created_at_utc`) and 7 (row `SharedPortfolioCard`); `docs/06-architecture.md` section 3.9; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The frozen public value card of a portfolio, visible only while its owner keeps sharing on.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(string shareToken, CancellationToken cancellationToken)`; `null` when the token is unknown, is not 22 characters, `is_share_enabled` is 0 or the snapshot is empty.
2. Output: `SharedPortfolioCardReadModel(decimal TotalValue, int ItemCount, string? MostValuableItemName, decimal? MostValuableItemValue, decimal? Change30DaysPercent, DateOnly SnapshotDate, string? SteamName, DateTime CreatedAtUtc)`. The first seven properties are the JSON document in `share_card_snapshot`, in camelCase (`totalValue`, `itemCount`, `mostValuableItemName`, `mostValuableItemValue`, `change30DaysPercent`, `snapshotDate`, `steamName`); this record is the contract the writer of the snapshot (workstream ACC) follows. `SteamName` is returned only when `is_steam_name_shown` is 1. No user or portfolio identifier is returned.
3. One statement by `uq_portfolios_share_token` (the column has binary collation, so the match is case-sensitive).
4. Not cached.
5. Tests: the well-known token → total 123.45, 5 items, most valuable `AK-47 | Redline`; the token in lower case → `null`; after the test sets `is_share_enabled` to 0 → `null`; at most 1 statement. Plan check: `SELECT * FROM portfolios WHERE share_token = 'SampleShareToken000001'` on `portfolios` with `uq_portfolios_share_token`.

**Acceptance.**
- [ ] `ISharedPortfolioCardQuery` resolves after `AddSharedPortfolioCardQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Creating and revoking the card (workstream ACC). The image (architecture section 3.9).

### DAT-079 Read model `NewsletterSubscription`

- Phase: 2
- Size: S
- Model: standard
- Provides: read-model:NewsletterSubscriptionQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Accounts/NewsletterSubscriptionQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Accounts/NewsletterSubscriptionQuery/`
- Read first: `docs/07-data-model.md` sections 2.5 (table `newsletter_subscriptions`) and 7 (row `NewsletterSubscription`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The newsletter subscriptions of a user, or the one subscription behind a confirmation or unsubscribe token.

**Steps.**
1. Create the files of the read-model conventions in area `Accounts`. Signature: `GetAsync(NewsletterSubscriptionLookup lookup, CancellationToken cancellationToken)`; `NewsletterSubscriptionLookup(long? UserIdentifier, string? ConfirmationTokenHash, string? UnsubscribeTokenHash)` with static factories `ForUser`, `ForConfirmationTokenHash`, `ForUnsubscribeTokenHash`; exactly one value is set, otherwise `ArgumentException`. The caller hashes the token (SHA-256, lower-case hexadecimal) before calling.
2. Output: `NewsletterSubscriptionReadModel(IReadOnlyList<NewsletterSubscriptionEntryReadModel> Subscriptions)`; entry: identifier, `ListName`, `Status`, `Email`, `SourceName`, `ConsentTextVersion`, `ConfirmationSentAtUtc`, `ConfirmedAtUtc`, `UnsubscribedAtUtc`, notification channel identifier. A user lookup returns all rows of the user (possibly none); a token lookup returns `null` when no row matches, else one row. Token hashes are never returned.
3. One statement, by `ix_newsletter_subscriptions_user_identifier`, `uq_newsletter_subscriptions_confirmation_token_hash` or `uq_newsletter_subscriptions_unsubscribe_token_hash`.
4. Not cached.
5. Tests: the seeded confirmed row is found by its unsubscribe token hash; the pending row by its confirmation token hash; an unknown hash → `null`; a lookup with two values throws; a user without subscriptions gets an empty list. Plan check: `SELECT * FROM newsletter_subscriptions WHERE unsubscribe_token_hash = 'x'` on `newsletter_subscriptions` with `uq_newsletter_subscriptions_unsubscribe_token_hash`.

**Acceptance.**
- [ ] `INewsletterSubscriptionQuery` resolves after `AddNewsletterSubscriptionQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Confirming, unsubscribing and sending (workstreams ACC and GRO).

### DAT-080 Read model `DistributionPostList`

- Phase: 2
- Size: S
- Model: fast
- Provides: read-model:DistributionPostListQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Operations/DistributionPostListQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Operations/DistributionPostListQuery/`
- Read first: `docs/07-data-model.md` sections 2.6 (table `distribution_posts`) and 7 (row `DistributionPostList`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** A page of automated social posts for the owner's review page and the manual queue.

**Steps.**
1. Create the files of the read-model conventions in area `Operations`. Signature: `GetAsync(DistributionPostState? state, string? channelName, PagedRequest page, CancellationToken cancellationToken)`; never returns `null`.
2. Output: `DistributionPostListReadModel(IReadOnlyList<DistributionPostEntryReadModel> Posts, int TotalCount)` ordered by `scheduled_at_utc` descending, then identifier descending. Entry: identifier, post type, channel name, text, image file name, alternative text, target address, related entity type and identifier, scheduled time, `State`, `ApprovalState`, hold reason, approved time, external post identifier, attempt count, sent time, last error.
3. At most 2 statements (count and page); with a state filter the index `ix_distribution_posts_state_scheduled_at_utc`, with only a channel filter `ix_distribution_posts_channel_name_sent_at_utc`.
4. Not cached.
5. Tests: no filter → 3 posts; state `Held` → 1 post with approval `Pending`; an unknown channel → empty list with `TotalCount` 0; page size 2 gives 2 then 1. Plan check: `SELECT * FROM distribution_posts WHERE state = 'Held' ORDER BY scheduled_at_utc DESC` on `distribution_posts` with `ix_distribution_posts_state_scheduled_at_utc`.

**Acceptance.**
- [ ] `IDistributionPostListQuery` resolves after `AddDistributionPostListQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Approving, sending and pausing (workstream GRO, `operational_flags`).

### DAT-081 Read model `IndexationDashboard`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:IndexationDashboardQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Operations/IndexationDashboardQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Operations/IndexationDashboardQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (tables `release_cohorts`, `indexation_checks`, `link_graph_reports`, `crawler_hits_daily`, `page_index_states`) and 7 (row `IndexationDashboard`); `docs/01-decisions.md` SEO-2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The owner's weekly indexation view: cohorts with their newest check, the newest link report and crawler activity.

**Steps.**
1. Create the files of the read-model conventions in area `Operations`. Signature: `GetAsync(CancellationToken cancellationToken)`; never returns `null`.
2. Output: `IndexationDashboardReadModel`: `Cohorts` by cohort number (number, size limit, status, opened time, page count, indexed page count, indexed share, `NewestCheck`: every column of the newest `indexation_checks` row of the cohort, or `null`); `NewestLinkGraphReport` (every column, or `null`); `CrawlerHits` (per crawler name and status code: request count of the last 7 and of the last 30 days, ending yesterday); `IndexablePageCount`; `IndexablePagesCrawledIn30Days`; `CrawledShare` (4 decimals; `null` when there is no `Indexable` page).
3. At most 5 statements. Newest check per cohort through `uq_indexation_checks_cohort_identifier_check_date`; crawler hits by primary key range on `hit_date`; page counts through `ix_page_index_states_state_sitemap_file_name`.
4. Not cached.
5. Tests: 5 cohorts, cohort 1 `Open` with a check whose decision is `Hold`, the others without a check; a link report that passes; `Googlebot` and `Bingbot` rows with 7-day counts not above the 30-day counts; `CrawledShare` between 0 and 1. Plan check: `SELECT * FROM indexation_checks WHERE cohort_identifier = 1 ORDER BY check_date DESC LIMIT 1` on `indexation_checks` with `uq_indexation_checks_cohort_identifier_check_date`.

**Acceptance.**
- [ ] `IIndexationDashboardQuery` resolves after `AddIndexationDashboardQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Running the checks (`job:IndexationWeeklyCheckJob`). The dashboard page and manual entry (workstream SEO).

### DAT-082 Read model `LinkGraphProblems`

- Phase: 1
- Size: M
- Model: standard
- Provides: read-model:LinkGraphProblemsQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, DAT-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Operations/LinkGraphProblemsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Operations/LinkGraphProblemsQuery/`
- Read first: `docs/07-data-model.md` sections 2.4 (tables `internal_links`, `page_index_states`, `link_graph_reports`) and 7 (row `LinkGraphProblems`); `docs/06-architecture.md` section 8 (keys `LinkGraph:MinimumInboundLinks`, `LinkGraph:MaximumClickDepth`); `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** The pages and links behind each count of the nightly link report.

**Steps.**
1. Create the files of the read-model conventions in area `Operations`. Signature: `GetAsync(LinkGraphProblemType problemType, PagedRequest page, CancellationToken cancellationToken)`; `LinkGraphProblemType`: `BelowMinimumInboundLinks`, `BeyondMaximumClickDepth`, `LinksToHiddenPages`, `LinksToRedirects`, `LinksToMissingPages`; never returns `null`.
2. Output: `LinkGraphProblemsReadModel(LinkGraphProblemType ProblemType, IReadOnlyList<LinkGraphProblemEntryReadModel> Entries, int TotalCount)`. Entry for the two page problems: page URL path, page type, inbound link count, click depth (`null` = unreachable, which counts as beyond the maximum). Entry for the three link problems: source URL path, target URL path, target status, link count.
3. The two thresholds are read with a small options class bound from `LinkGraph:*` (values ship in `Data.Queries.json`, DAT-036). Page problems: `page_index_states` with `state = 'Indexable'` (index `ix_page_index_states_state_sitemap_file_name`), ordered by URL path. Link problems: `internal_links` filtered by `target_status` and joined to the source page; the table has no index on `target_status`, and a scan is accepted for this owner-only view. At most 2 statements.
4. Not cached.
5. Tests: `BelowMinimumInboundLinks` returns the one page with 2 links; `BeyondMaximumClickDepth` the one page with depth 5; each link problem returns exactly one seeded link; page 2 is empty with `TotalCount` 1. Plan check: `SELECT url_path FROM page_index_states WHERE state = 'Indexable' AND inbound_link_count < 5` on `page_index_states` with `ix_page_index_states_state_sitemap_file_name`.

**Acceptance.**
- [ ] `ILinkGraphProblemsQuery` resolves after `AddLinkGraphProblemsQuery`, and only the two owned folders changed.
- [ ] Every test of step 5 passes, including the statement budget and the plan check.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Crawling and counting (`job:LinkGraphJob`).

### DAT-083 SVG rasteriser

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:ISvgRasteriser
- Depends on: milestone:launch-schema
- Locks: packages
- Owned paths: `site/src/VirtualEconomyIndex.Data/Imaging/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Imaging.json`, `site/src/VirtualEconomyIndex.Data/VirtualEconomyIndex.Data.csproj`, `site/Directory.Packages.props`, `site/tests/VirtualEconomyIndex.Data.Tests/Imaging/`
- Read first: `docs/06-architecture.md` sections 3.9 and 8 (keys `ShareCards:MaximumConcurrentRenders`, `ShareCards:FontDirectory`); `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One service that turns an SVG document into a PNG, used by the web host for share cards and by the worker for the chart images of automated posts.

**Steps.**
1. Add `PackageVersion` entries for `Svg.Skia`, `SkiaSharp` (its Windows native assets cover `win-x86`) and `SkiaSharp.NativeAssets.Linux.NoDependencies` (only so tests run on the Linux continuous integration runner) to `site/Directory.Packages.props` and `PackageReference` items to the Data project file. Verify, as architecture section 3.9 asks: the versions run on `net10.0` in a self-contained `win-x86` publish (HOST-1), that `libSkiaSharp.dll` for x86 is in the publish output, and that rendering works under IIS on simply.com (the hosting probe, `operations:hosting-probe`, or the first publish shows it); record the versions and the result in the completion note.
2. Create `Imaging/ISvgRasteriser.cs` exactly as architecture section 3.9 prints it.
3. Create `Imaging/ShareCardOptions.cs` (`ShareCards:MaximumConcurrentRenders` from 1 to 16, `ShareCards:FontDirectory`, validated) and `Configuration/Data.Imaging.json` with the defaults 2 and `fonts`.
4. Create `Imaging/SkiaSvgRasteriser.cs` (`internal sealed`, singleton): loads every `.ttf` and `.otf` file of `FontDirectory` (relative to `AppContext.BaseDirectory`) into a private font collection once; never uses system fonts; renders the SVG at the requested pixel size and encodes PNG; a `SemaphoreSlim` of `MaximumConcurrentRenders` limits parallel renders; a caller that waits longer than 5 seconds gets `TimeoutException`; an invalid SVG throws `FormatException`. A missing font directory logs one warning and renders with the built-in default typeface.
5. Create `Imaging/ImagingServiceCollectionExtensions.cs` (`AddImaging`) and `Imaging/ImagingModule.cs`.
6. Tests (`SkiaSvgRasteriserTests.cs`, no database): a 1200 by 630 SVG with a rectangle and text gives a PNG (signature bytes) of exactly that size; 1200 by 675 likewise; an invalid document throws `FormatException`; with a limit of 1, a second render waits for the first; one render of the test card takes under 150 milliseconds after a warm-up render (comment the reason for the timing test).

**Acceptance.**
- [ ] The interface equals architecture section 3.9 character for character.
- [ ] The tests pass on the Linux continuous integration runner (the native library loads), and `dotnet publish -r win-x86 --self-contained` puts the x86 native library in the output.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The card template and the font files (`component:ShareCard`, workstream DES). The image routes and their caching (workstreams WEB and ACC). Chart images of posts (`contract:IChartImageRenderer`, workstream GRO). The figures on a card (DAT-063).

### DAT-084 Migration `Dat084AddValidation`

- Phase: 0
- Size: M
- Model: standard
- Provides: table:validation
- Depends on: DAT-014
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Validation/`, `site/src/VirtualEconomyIndex.Data/Configurations/Validation/`, `site/src/VirtualEconomyIndex.Data/Migrations/*Dat084AddValidation*`, `site/src/VirtualEconomyIndex.Data/Migrations/VirtualEconomyIndexDbContextModelSnapshot.cs`, `site/tests/VirtualEconomyIndex.Domain.Tests/Validation/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Dat084AddValidation/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSchema/ExpectedSchema.cs`
- Read first: `docs/07-data-model.md` sections 0, 2.7 and 6; `docs/tasks/VAL-validation.md` section "Schema requested from DAT"; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The two tables of the validation experiments exist, so the event counter and the demand-test forms (workstream VAL) can be built in phase 1.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Validation`: `ValidationEventCount` (table `validation_event_counts`; no `Identifier` and no `CreatedAtUtc`; properties `DateOnly EventDate`, `string ExperimentKey`, `string ArmKey`, `string EventName`, `long EventCount`) and `ValidationSignUp` (table `validation_sign_ups`; `long Identifier`, `string ExperimentKey`, `string ArmKey`, `string NormalizedEmail`, `string? ChoiceKeys`, `string PageType`, `DateTime CreatedAtUtc`, `DateTime? NotifiedAtUtc`, `DateTime DeleteAfterUtc`). `PageType` stays a `string`.
2. Create `ValidationEventCountConfiguration.cs` and `ValidationSignUpConfiguration.cs` in `Data/Configurations/Validation/` by convention 4: the four-column primary key of `validation_event_counts` in the order of the data model; `uq_validation_sign_ups_experiment_key_normalized_email`; `ix_validation_sign_ups_delete_after_utc`; binary collation on `experiment_key`, `arm_key` and `event_name`; lengths and nullability of data model section 2.7. No foreign keys.
3. Rebase on `main`, then `dotnet ef migrations add Dat084AddValidation --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`. The migration creates the two tables and nothing else.
4. Add the two tables with their primary keys to `Migrations/LaunchSchema/ExpectedSchema.cs` (76 tables after this task), so the conformance test of DAT-014 still passes.
5. Unit test `ValidationEntityShapeTests.cs` with the reflection checks of DAT-004 step 5. Integration tests in `Migrations/Dat084AddValidation/Dat084AddValidationMigrationTests.cs` (collection `MySqlContainerCollection.Name`): both tables exist; running `INSERT INTO validation_event_counts (...) VALUES (...) ON DUPLICATE KEY UPDATE event_count = event_count + 1` twice for one key leaves one row with `event_count` 2; a second `validation_sign_ups` row with the same experiment key and normalised email is rejected; the same email under another experiment key is accepted.

**Acceptance.**
- [ ] Exactly one new migration named `Dat084AddValidation` exists; the model has no pending changes.
- [ ] Neither table has a column for an address, a cookie value or a user identifier.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The endpoints, the form and the retention service (VAL-004, VAL-005). Sample data.

### DAT-085 Migration `Dat085AddGrowthAndDistribution`

- Phase: 1
- Size: L
- Model: standard
- Provides: table:growth-and-distribution
- Depends on: DAT-084
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Distribution/`, `site/src/VirtualEconomyIndex.Data/Configurations/Distribution/`, `site/src/VirtualEconomyIndex.Data/Migrations/*Dat085AddGrowthAndDistribution*`, `site/src/VirtualEconomyIndex.Data/Migrations/VirtualEconomyIndexDbContextModelSnapshot.cs`, `site/tests/VirtualEconomyIndex.Domain.Tests/Distribution/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Dat085AddGrowthAndDistribution/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSchema/ExpectedSchema.cs`
- Read first: `docs/07-data-model.md` sections 0, 2.6 (table `distribution_posts`), 2.8 and 6; `docs/tasks/GRO-growth-and-distribution.md` section "Schema requested from DAT"; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The tables of data model section 2.8 exist and `distribution_posts` has its two added columns, so the distribution core, the bots, the newsletter, the visit beacon and the growth dashboard (workstreams GRO, ACC and WEB) have their schema.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Distribution`, one entity per table of section 2.8: `DistributionSetting`, `BotInstallation`, `BotChannelSubscription`, `BotWatch`, `NewsletterIssue`, `VisitCounter`, `GrowthIndicatorSnapshot`. The tables that state their own primary key (`distribution_settings`, `visit_counters`, `growth_indicator_snapshots`) have no `Identifier` and no `CreatedAtUtc`. Create the enumerations, one file each, with exactly the values of the data model: `BotPlatform` (2), `BotSubscriptionType` (3), `BotWatchConditionType` (2), `NewsletterIssueState` (4), `GrowthIndicatorSourceName` (2), `GrowthReviewSignal` (3). `VisitCounter.SourceKey`, `GrowthIndicatorSnapshot.IndicatorKey` and `NewsletterIssue.Edition` stay `string`. Create `DistributionSettingNames.cs` with one constant per name listed in the data model.
2. Add to the existing `DistributionPost` class (DAT-007) the properties `string LanguageCode` and `DateTime? HoldNotifiedAtUtc`. Change nothing else in the files of DAT-007.
3. Create one configuration per new entity in `Data/Configurations/Distribution/` by convention 4, with the keys and indexes of the data model; `bot_watches.variant_identifier` has a foreign key to `item_variants` (restrict); `last_delivered_post_identifier` and `last_sent_subscription_identifier` have none; `body_html` and `body_text` use column type `mediumtext`; `value` and `target_value` of `growth_indicator_snapshots` are `decimal(20,4)`. In `DistributionPostConfiguration` (DAT-012) add `language_code` (`varchar(10)`, not null, default `en`) and `hold_notified_at_utc` (nullable).
4. Rebase on `main`, then `dotnet ef migrations add Dat085AddGrowthAndDistribution --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`. The migration creates seven tables and adds two columns; it is expand-only (data model section 6).
5. Add the seven tables with their primary keys to `Migrations/LaunchSchema/ExpectedSchema.cs` (83 tables after this task).
6. Extend `DistributionEntityShapeTests.cs` to the new classes. Integration tests in `Migrations/Dat085AddGrowthAndDistribution/Dat085AddGrowthAndDistributionMigrationTests.cs` (collection `MySqlContainerCollection.Name`): the seven tables exist; an existing `distribution_posts` row inserted without `language_code` reads back `en`; `visit_counters` and `growth_indicator_snapshots` have the two-column primary keys of the data model; a second `bot_installations` row with the same platform and external identifier is rejected; a second `newsletter_issues` row with the same date and edition is rejected; deleting a variant that has a `bot_watches` row is rejected.

**Acceptance.**
- [ ] Exactly one new migration named `Dat085AddGrowthAndDistribution` exists; the model has no pending changes; no earlier migration file changed.
- [ ] `visit_counters` has exactly the columns `visit_date`, `source_key` and `visit_count`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `distribution_posts`, `operational_flags` and `newsletter_subscriptions` themselves (DAT-012, DAT-013). Stores, jobs and bots (workstream GRO). The visit counter writer (DAT-086). Sample data for the new tables.

### DAT-086 Visit counter writer

- Phase: 1
- Size: S
- Model: fast
- Provides: contract:IVisitCounterWriter
- Depends on: DAT-085, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/VisitCounterWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/VisitCounterWriter/`
- Read first: `docs/07-data-model.md` section 2.8 (table `visit_counters`); `docs/06-architecture.md` section 2.4; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** One call adds visits to the counter of a day and a source, which is all the page-view counter (WEB-057) and the visit beacon (WEB-052) may store.

**Steps.**
1. Create `IVisitCounterWriter.cs`: `Task IncrementAsync(DateOnly visitDate, string sourceKey, CancellationToken cancellationToken)`. It runs one statement: `INSERT INTO visit_counters (visit_date, source_key, visit_count) VALUES (@visitDate, @sourceKey, 1) ON DUPLICATE KEY UPDATE visit_count = visit_count + 1`. Also `Task AddAsync(DateOnly visitDate, string sourceKey, long count, CancellationToken cancellationToken)`, the same statement with `@count` (used by the page-view counter to flush its in-memory counts; a count below 1 writes nothing). An empty source key or one longer than 32 characters throws `ArgumentException`.
2. Create `VisitCounterWriter.cs`, `VisitCounterWriterServiceCollectionExtensions.cs` (`AddVisitCounterWriter`) and `VisitCounterWriterModule.cs` (convention 8).
3. Integration tests: the first call inserts a row with count 1; a second call for the same day and key gives 2; another key or day gets its own row; 20 parallel calls for one key give 20; `AddAsync` with 37 adds 37; an empty key throws.

**Acceptance.**
- [ ] The writer receives and stores nothing but the date, the source key and the count.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The beacon endpoint and the source classification (WEB-052). The page-view counter middleware (WEB-057). The share calculation (GRO-034).

### DAT-087 Crawler hit writer

- Phase: 1
- Size: S
- Model: standard
- Provides: contract:ICrawlerHitWriter
- Depends on: DAT-012, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/CrawlerHitWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/CrawlerHitWriter/`
- Read first: `docs/06-architecture.md` sections 2.4 and 9.7 ("Crawler hit recorder"); `docs/07-data-model.md` section 2.4 (`crawler_hits_daily`, `page_index_states.url_path`, `page_type` and `last_crawled_at_utc`); `docs/01-decisions.md` SEO-8 and TECH-3; this file, section "Conventions for every task in this file"

**Goal.** Three set-based calls let the crawler hit recorder (SEO-038) find page types, add a flush of crawler hits to the daily counts and move the last crawl time of pages forward, without storing anything about the client (decision SEO-8). The table `crawler_hits_daily` already exists (migration `LaunchSiteOperations`, DAT-012) and fits as it is, so no migration is needed.

**Steps.**
1. Create the records `CrawlerHitAggregate.cs` (`DateOnly HitDate`, `string CrawlerName`, `string PageType`, `short StatusCode`, `int RequestCount`, `int MedianResponseMilliseconds`, `int Percentile95ResponseMilliseconds`, `long ResponseBytes`) and `CrawledPage.cs` (`string UrlPath`, `DateTime CrawledAtUtc`).
2. Create `ICrawlerHitWriter.cs` with three methods:
   - `Task<IReadOnlyDictionary<string, string>> GetPageTypesAsync(IReadOnlyCollection<string> urlPaths, CancellationToken cancellationToken)`: `SELECT url_path, page_type FROM page_index_states WHERE url_path IN (...)` in batches of at most `Data:BulkInsertRowsPerStatement` (1,000) paths; returns only the paths found (ordinal comparison); an empty input sends no statement.
   - `Task AddAsync(IReadOnlyList<CrawlerHitAggregate> aggregates, CancellationToken cancellationToken)`: multi-row `INSERT INTO crawler_hits_daily (...) VALUES (...) AS incoming ON DUPLICATE KEY UPDATE` of at most 1,000 rows per statement, each statement its own short transaction (architecture section 2.4). The update sets, in this order (MySQL applies the assignments from left to right, so `request_count` must be assigned last): `median_response_milliseconds = ROUND((median_response_milliseconds * request_count + incoming.median_response_milliseconds * incoming.request_count) / (request_count + incoming.request_count))`, `percentile_95_response_milliseconds = GREATEST(percentile_95_response_milliseconds, incoming.percentile_95_response_milliseconds)`, `response_bytes = response_bytes + incoming.response_bytes`, `request_count = request_count + incoming.request_count` (the merge rule of architecture section 9.7, item 3). Aggregates with a `RequestCount` below 1 are skipped; a crawler name longer than 50 characters or a page type longer than the column throws `ArgumentException` before any statement runs.
   - `Task AdvanceLastCrawledAsync(IReadOnlyCollection<CrawledPage> pages, CancellationToken cancellationToken)`: one set-based `UPDATE page_index_states AS page JOIN (VALUES ROW(@path0, @time0), ...) AS crawled (url_path, crawled_at_utc) ON page.url_path = crawled.url_path SET page.last_crawled_at_utc = GREATEST(COALESCE(page.last_crawled_at_utc, crawled.crawled_at_utc), crawled.crawled_at_utc)` per batch of at most 1,000 pages. Times are cut to whole seconds (`DATETIME(0)`). The time never moves backwards; unknown paths change nothing.
3. Create `CrawlerHitWriter.cs` (`internal sealed`, takes `MySqlDataSource` and `ILogger`; it reads no clock), `CrawlerHitWriterServiceCollectionExtensions.cs` (`AddCrawlerHitWriter`, registered as a singleton because the recorder that uses it is a singleton; the writer holds no state) and `CrawlerHitWriterModule.cs` (convention 8).
4. Integration tests (`[Trait("Category", "Integration")]`, `DatabaseFixture`; rows the tests insert use the crawler name prefix `Test` and are deleted by the test): a first `AddAsync` inserts the row; a second for the same key adds counts and bytes, gives the request-weighted median (for example 10 requests at 100 and 30 at 200 give 175) and the larger 95th percentile; 1,500 aggregates are written in two statements; the same call twice doubles the counts (the recorder never repeats a flush, so this is the expected behaviour, documented in the interface comment); `GetPageTypesAsync` returns a page of the sample data (the test reads one `page_index_states` row first) with its page type and leaves out an unknown path; `AdvanceLastCrawledAsync` sets a null `last_crawled_at_utc`, moves a value forward and never backwards; a crawler name of 51 characters throws.

**Acceptance.**
- [ ] The writer receives and stores no client address, user agent or query string; its records have no such field.
- [ ] No statement runs once per row (convention 8).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The middleware, the queue, the flush and crawler verification (SEO-038). Any migration: the table keeps the columns of data model section 2.4. Retention of `crawler_hits_daily` (none; the table stays small).

### DAT-088 Migration `Dat088AddSourceHistory`

- Phase: 0
- Size: M
- Model: standard
- Provides: table:source-history
- Depends on: DAT-085
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Domain/SourceHistory/`, `site/src/VirtualEconomyIndex.Data/Configurations/SourceHistory/`, `site/src/VirtualEconomyIndex.Data/Migrations/*Dat088AddSourceHistory*`, `site/src/VirtualEconomyIndex.Data/Migrations/VirtualEconomyIndexDbContextModelSnapshot.cs`, `site/tests/VirtualEconomyIndex.Domain.Tests/SourceHistory/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Dat088AddSourceHistory/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSchema/ExpectedSchema.cs`, `site/src/VirtualEconomyIndex.Domain/Pricing/Entities/ReferencePriceDaily.cs`, `site/src/VirtualEconomyIndex.Data/Configurations/Pricing/ReferencePriceDailyConfiguration.cs`, `site/tests/VirtualEconomyIndex.Data.Tests/Configurations/Pricing/` (only to keep existing reference price daily tests passing)
- Read first: `docs/01-decisions.md` DATA-1, DATA-5, DATA-10, PROD-5; `docs/07-data-model.md` sections 0, 2.2 (`reference_price_daily`) and 6; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Backfilled history has its own storage, one row per source, and `reference_price_daily` records whether a day comes from our own archive or from a backcast (DATA-10), so imported history never mixes with our observations.

**Steps.**
1. `VariantIdentifier` is `int` everywhere, like `ItemVariant.Identifier` (corrected 2026-12-20; the earlier text said `long`, which cannot be a foreign key to an `INT` key). This task text is the specification of both tables; `docs/07-data-model.md` will be updated by a later documentation change. Create, namespace `VirtualEconomyIndex.Domain.SourceHistory`: `SourcePriceDaily` (`int VariantIdentifier`, `string SourceName`, `DateOnly PriceDate`, `SourcePriceKind PriceKind`, `decimal PriceAmount`, `string CurrencyCode`, `int? Volume`, `DateTime ImportedAtUtc`), `SourceSalesStatistic` (`int VariantIdentifier`, `string SourceName`, `short WindowDays`, `decimal? MinimumPrice`, `decimal? MaximumPrice`, `decimal? AveragePrice`, `decimal? MedianPrice`, `int Volume`, `string CurrencyCode`, `DateTime ObservedAtUtc`) and the enumerations `SourcePriceKind` (`MedianSale`, `AverageSale`, `LowestAsk`) and `HistoryBasis` (`Archive`, `Backcast`), one file each.
2. Configurations by convention 4. `source_price_daily`: primary key `(variant_identifier, source_name, price_date, price_kind)`, IX `(source_name, price_date)`, `source_name VARCHAR(50)`, `price_kind VARCHAR(16)`, `price_amount DECIMAL(18,4)`, `currency_code CHAR(3)`, foreign key to `item_variants` (restrict). `source_sales_statistics`: primary key `(variant_identifier, source_name, window_days)`, decimals `DECIMAL(18,4)`, `currency_code CHAR(3)`, foreign key to `item_variants` (restrict). Add to the existing `reference_price_daily` configuration the column `history_basis VARCHAR(16) NOT NULL DEFAULT 'Archive'` and the property `HistoryBasis HistoryBasis` on its entity; change nothing else in that file.
3. Rebase on `main`, then `dotnet ef migrations add Dat088AddSourceHistory --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web`. Expand-only (data model section 6).
4. Add the two tables to `ExpectedSchema.cs`.
5. Integration tests in `Migrations/Dat088AddSourceHistory/` (collection `MySqlContainerCollection.Name`): both tables exist with their primary keys; an existing `reference_price_daily` row reads back `Archive`; a second `source_price_daily` row with the same key is rejected; deleting a variant that has a `source_price_daily` row is rejected.

**Acceptance.**
- [ ] Exactly one new migration named `Dat088AddSourceHistory`; no pending model changes; no earlier migration file changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The writer (DAT-089), the import job and clients (ING-061 to ING-066), and any change to `price_observations`. Retention: both tables are kept forever (they are small: one row per variant per source per day).

### DAT-089 Source history writer

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:ISourceHistoryWriter
- Depends on: DAT-088, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Writers/SourceHistoryWriter/`, `site/tests/VirtualEconomyIndex.Data.Tests/Writers/SourceHistoryWriter/`
- Read first: `docs/01-decisions.md` DATA-10, TECH-3; `docs/06-architecture.md` section 2.4; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Set-based upserts for imported daily series and window statistics, so the import job writes thousands of rows per step without one statement per row.

**Steps.**
1. `ISourceHistoryWriter.cs`: `Task UpsertDailyAsync(IReadOnlyList<SourcePriceDaily> rows, CancellationToken cancellationToken)`, `Task UpsertStatisticsAsync(IReadOnlyList<SourceSalesStatistic> rows, CancellationToken cancellationToken)`, `Task<IReadOnlyDictionary<string, long>> GetVariantIdentifiersAsync(string gameSlug, IReadOnlyCollection<string> marketHashNames, CancellationToken cancellationToken)` (names not found are left out).
2. `SourceHistoryWriter.cs` (`internal sealed`, `MySqlDataSource`): multi-row `INSERT ... AS incoming ON DUPLICATE KEY UPDATE` of at most `Data:BulkInsertRowsPerStatement` rows, each statement its own short transaction. A repeated import of the same day replaces the price, volume and import time.
3. Service collection extension and module by convention 8.
4. Integration tests: insert, repeat (no new rows, values replaced), 2,500 rows in three statements, unknown names left out.

**Acceptance.**
- [ ] No statement runs once per row.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Reading the tables for pages (WEB-059) and the backcast (ING-066).


### DAT-090 Migration `Dat090AddInternalLinkCandidates`

- Phase: 0
- Size: S
- Model: standard
- Provides: table:internal-link-candidates
- Depends on: DAT-088
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Site/InternalLinkCandidate.cs`, `site/src/VirtualEconomyIndex.Data/Configurations/Site/InternalLinkCandidateConfiguration.cs`, `site/src/VirtualEconomyIndex.Data/Migrations/*Dat090AddInternalLinkCandidates*`, `site/src/VirtualEconomyIndex.Data/Migrations/VirtualEconomyIndexDbContextModelSnapshot.cs`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Dat090AddInternalLinkCandidates/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSchema/ExpectedSchema.cs`
- Read first: `docs/07-data-model.md` sections 0, 2.4 (`internal_links`) and 6; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"; ING-052 step 2

**Goal.** The link graph job (ING-052) can write the links it finds during a run into a staging table under the run's identifier, and publish them to `internal_links` in its final step, so readers never see a half-built graph. Added 2026-12-20 because `internal_links` has no column for a run identifier and its primary key cannot hold two graphs side by side.

**Steps.**
1. Create `InternalLinkCandidate` (namespace `VirtualEconomyIndex.Domain.Site`) with the same properties as `InternalLink` plus `long JobRunIdentifier`.
2. Configuration by convention 4: table `internal_link_candidates`, primary key `(job_run_identifier, source_page_identifier, target_url_path)`, the other columns typed exactly like `internal_links`, no foreign keys (rows are temporary). Change nothing in `internal_links`.
3. `dotnet ef migrations add Dat090AddInternalLinkCandidates` (expand-only), and add the table to `ExpectedSchema.cs`.
4. Integration tests (collection `MySqlContainerCollection.Name`): the table exists with its primary key; two runs can hold the same source and target.

**Acceptance.**
- [ ] Exactly one new migration; no pending model changes; no earlier migration changed.
- [ ] Rule 9 build and unit tests pass locally; integration tests pass in CI.

**Out of scope.** The job itself (ING-052) and any change to `internal_links` or its readers. Retention: ING-052 deletes a run's rows when it publishes them.

### DAT-091 Read model `TradeUpContract`

- Phase: 1
- Size: S
- Model: standard
- Provides: read-model:TradeUpContractQuery
- Depends on: milestone:launch-schema, DAT-035, DAT-036, read-model:GameListQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/TradeUpContractQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/TradeUpContractQuery/`
- Read first: `docs/02-product-specification.md` section 5.6; `docs/07-data-model.md` sections 2.1 and 2.2; `docs/tasks/DAT-data-platform.md` sections "Conventions for every task in this file" and "Read-model conventions"

**Goal.** Everything the trade-up calculator page (TLS-018) needs for ten inputs in a handful of statements. `VariantPageReadModel` has no rarity, collection or float range, and reading ten variants through it costs 30 or more statements. Added 2026-12-22.

**Steps.**
1. Create the files of the read-model conventions in area `Catalogue`. Signature: `GetAsync(string gameSlug, IReadOnlyCollection<string> variantReferences, CancellationToken cancellationToken)`. A reference is `{itemSlug}.{variantSlug}` or the exact market hash name. More than 10 references throw `ArgumentOutOfRangeException`; an unknown game gives `null`.
2. `Inputs`, one per distinct reference: the reference, item name and slug, variant label and slug, collection, rarity name and rank (`rarities.sort_order`), StatTrak and Souvenir flags, exterior, float range and `ReferencePrice`. A reference that matches nothing, or an item without a rarity, a collection, an exterior or a float range, is left out. An item in several collections counts for the one with the lowest identifier.
3. `Candidates`: every item exactly one rarity rank above an input, in the collection of that input and of the item class of the inputs, once per collection, with its float range and the exterior, StatTrak flag and `ReferencePrice` of each variant that is not a Souvenir.
4. At most 3 statements besides the cached game list: inputs by slugs, inputs by market hash name, candidates.
5. Cache: policy `Tool`, tags `CacheTags.Prices(gameId)` and `CacheTags.Catalogue(gameId)`; the key uses a SHA-256 hash of the sorted references.
6. Tests: the sample Phoenix collection gives the Redline above the Sergeant and the Asiimov, but not the knife, above the Redline; a market hash name finds the same variant as its slugs; unknown references are left out; ten references stay within 3 statements and cost none the second time; 11 references throw. Unit tests cover the step from rows to the model.

**Acceptance.**
- [ ] `ITradeUpContractQuery` resolves after `AddTradeUpContractQuery`, and only the two owned folders changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Any probability or price arithmetic (`calculator:TradeUpContract`). Covert inputs for knives and gloves. Any migration.

### DAT-092 Read model `HigherOrLowerItems`

- Phase: 1
- Size: S
- Model: standard
- Provides: read-model:HigherOrLowerItemsQuery
- Depends on: DAT-035, DAT-036, DAT-088
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/HigherOrLowerItemsQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/HigherOrLowerItemsQuery/`
- Read first: `docs/01-decisions.md` DATA-3, DATA-10; `docs/07-data-model.md` section 2.2 (`reference_price_daily`); `docs/tasks/DAT-data-platform.md` section "Read-model conventions"

**Goal.** The "Higher or lower" page (WEB-060) gets the items it can ask about, with the closing reference price of one finished day, so a round does not change while people play it. Added 2026-12-22 (project manager, growth plan "fun to browse", item 2).

**Steps.**
1. `IHigherOrLowerItemsQuery.GetAsync(HigherOrLowerItemsRequest, ...)`: the newest day in the requested range with `Archive` rows; the default variant of each item with a picture, a closing price, and at least the requested price, marketplace count and quantity; highest listed value first, at most the requested count. An item that lost its current price before the end of that day is left out, because the rollup carries its last price forward. The path of the item page is null while that page is `Hidden`.
2. At most 3 statements, none when cached (policy `Tool`). Every limit is an input; the page's configuration owns the values.
3. Integration tests: every limit, a day built from imported history is skipped, a hidden page, an unknown game, a range without prices, the statement count.

**Acceptance.**
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The rules of the game and the page (WEB-060).

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### DAT-093 Trade-up: keep a result without a float range

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: DAT-091, TLS-018
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/TradeUpContractQuery/`
- Read first: tasks DAT-091 and TLS-018

**Goal.** Added 2026-12-22 (project manager). `TradeUpContractQuery` leaves out a possible result whose float range is unknown. The other results then get too high a chance and the expected value is wrong.

**Steps.**
1. Keep the result and mark that its float range is unknown.
2. The page counts it in the odds, says that its exterior is unknown and withholds the expected value, as it does for a result without a price.
3. Tests with one such result.

**Acceptance.**
- [ ] The chances add up to 100 percent with the unknown result among them.
- [ ] No expected value is shown while a result is unknown.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Finding the missing float ranges.
