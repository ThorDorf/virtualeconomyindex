# DAT: Data platform

## Purpose

This workstream builds the two projects everything else stands on:

- `VirtualEconomyIndex.Domain`: value objects, enumerations, entity classes, slug generation, and the pure formulas for reference price, spread, change, liquidity score, market capitalisation, case expected value and index value. No packages, no dependencies.
- `VirtualEconomyIndex.Data`: entity configurations, the four launch migrations, bulk and rollup writers, partition maintenance, the sample data set, the shared MySQL test fixture, and every read model of `docs/07-data-model.md` section 7.

Owned paths (decisions section 11): `site/src/VirtualEconomyIndex.Domain/` (except `Calculators/`, which belongs to workstream TLS), `site/src/VirtualEconomyIndex.Data/`, and the matching folders under `site/tests/VirtualEconomyIndex.Domain.Tests/`, `site/tests/VirtualEconomyIndex.Data.Tests/` and `site/tests/Shared/DatabaseFixture/`.

Order of work: DAT-001 to DAT-009 are small prerequisites that run in parallel. DAT-010 to DAT-014 are the **serial schema chain**; each holds the `schema` lock and the last one provides `milestone:launch-schema`. Everything after DAT-014 runs in parallel, subject to the stated dependencies.

## What the skeleton is assumed to provide

`milestone:skeleton` (workstream FND) is assumed to provide the following. A task that finds one of these missing stops and reports; it does not create it.

- The solution `site/VirtualEconomyIndex.slnx`, all projects and test projects, central package versions for `MySql.EntityFrameworkCore`, `MySqlConnector`, `Microsoft.EntityFrameworkCore.Design`, xUnit.
- `site/src/VirtualEconomyIndex.Data/Context/VirtualEconomyIndexDbContext.cs`, which calls `ApplyConfigurationsFromAssembly` and applies the `snake_case` column naming convention (data model section 0). It has **no `DbSet` properties**; all code in this workstream uses `context.Set<TEntity>()`, so no task edits the context.
- `site/src/VirtualEconomyIndex.Data/Composition/` with `IFeatureModule`, `ModuleDiscovery` and `DatabaseMigrator` (architecture sections 2.3 and 9.1), plus `contract:IPostMigrationStep` (see DAT-029).
- The connection string `ConnectionStrings:VirtualEconomyIndex` and the local MySQL container.

## Conventions for every task in this file

1. **Namespace.** The namespace is the project name plus the area folder only: `VirtualEconomyIndex.Domain.Pricing`, `VirtualEconomyIndex.Data.Queries.Catalogue`, `VirtualEconomyIndex.Data.Writers`. Deeper folders (`Entities/`, `ReferencePriceCalculation/`, `ItemPageQuery/`) exist only so parallel tasks own separate paths; they are not part of the namespace. If the build reports rule IDE0130 for this, put `#pragma warning disable IDE0130` on the first line of the file.
2. **One public type per file**, file name equals type name (architecture section 2.2). No abbreviated identifiers (TECH-14).
3. **Entities** are plain classes with `{ get; set; }` properties, no behaviour, no attributes. The key property is `Identifier` unless the table has a composite key. Money columns are `decimal`; enumerations are C# `enum` properties stored by name; `DATETIME` columns are `DateTime` with the suffix `Utc`; `DATE` columns are `DateOnly`; JSON columns are `string?` properties named `AttributesJson` (column `attributes`) or as stated.
4. **Entity configurations** are one `internal sealed class <Entity>Configuration : IEntityTypeConfiguration<<Entity>>` per file in `Data/Configurations/<Area>/`. Each calls `builder.ToTable("<table name of the data model>")` explicitly, sets every length, precision (`HasPrecision(18, 4)`), column type and nullability from the data model, `HasConversion<string>().HasMaxLength(32)` for enumerations, and `UseCollation("utf8mb4_0900_bin")` on exact-match text columns. Object names: unique key `uq_<table>_<columns joined by _>`, index `ix_<table>_<columns>`, foreign key `fk_<table>_<column>`; the primary key keeps the MySQL name `PRIMARY`. Catalogue references use `DeleteBehavior.Restrict`; user-owned tables use `DeleteBehavior.Cascade` on the user.
5. **Tests.** Unit tests need no database. Integration tests carry `[Trait("Category", "Integration")]` and use the shared fixture (DAT-009, DAT-035). Time comes from `TimeProvider`; tests use `FakeTimeProvider`.
6. **Commands** every task runs before its pull request: `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.

## Read-model conventions

Every read-model task (DAT-037 to DAT-065) follows this section; the task states only what differs.

- **Folder.** `site/src/VirtualEconomyIndex.Data/Queries/<Area>/<Name>Query/`, tests in `site/tests/VirtualEconomyIndex.Data.Tests/Queries/<Area>/<Name>Query/`. A task owns only these two folders.
- **Files.** `I<Name>Query.cs` (public interface, one method `GetAsync(<inputs>, CancellationToken cancellationToken)` returning `Task<<Name>ReadModel?>`); `<Name>Query.cs` (`internal sealed`, constructor receives `VirtualEconomyIndexDbContext`, `ICachedQuery`, `TimeProvider` and any options stated); `<Name>ReadModel.cs` (public `sealed record`); one file per nested record, each name starting with `<Name>`; `<Name>QueryServiceCollectionExtensions.cs` with `public static IServiceCollection Add<Name>Query(this IServiceCollection services, IConfiguration configuration)` registering the query as scoped; `<Name>QueryModule.cs`, an `IFeatureModule` that calls it.
- **Implementation.** `AsNoTracking` LINQ projections or `context.Database.SqlQuery<T>` through the context only (never a separate connection, so the statement counter sees every statement). No lazy loading, no statement inside a loop, at most the stated number of SQL statements. SQL never filters or sorts on a JSON column.
- **Prices.** Every price is a `PriceReadModel` (DAT-036). For a reference price `MarketplaceName` and `MarketplaceSlug` are `null` and `ObservedAtUtc` is `reference_prices.calculated_at_utc`.
- **Caching.** `GetAsync` wraps its work in `ICachedQuery.GetOrCreateAsync` with the cache key `<Name>:<inputs joined by ':'>`, the policy name stated in the task (a constant of `QueryCachePolicyNames`) and the tags stated in the task (built with `CacheTags`). Account read models are not cached.
- **Not found.** Return `null` when the game, entity or page does not exist. The page turns `null` into status 404.
- **Tests (integration, sample data at 2027-01-01 12:00 Coordinated Universal Time).** One class `<Name>QueryTests` in collection `DatabaseCollection.Name`, resolving the query with `DatabaseFixture.CreateServiceProvider(services => services.Add<Name>Query(configuration))`. Always include: (a) the found case with the assertions stated in the task; (b) the not-found case returns `null`; (c) `fixture.StatementCounter` shows at most the stated number of statements; (d) the plan check: `ExplainAssert.CanUseIndexAsync(context, "<plan check statement>", "<table>", "<index>")` passes for the statement given in the task.
- **Well-known sample entities** used in assertions (created by DAT-032 to DAT-034): game `cs2`; item `ak-47-redline` (8 variants, default variant `field-tested`); pinned variant `ak-47-redline` / `field-tested` with lowest asks Skinport 31.20, Waxpeer 30.85, BitSkins 32.10, SteamCommunityMarket 35.40, reference price 31.20 from 3 marketplaces; container `kilowatt-case`; collection `the-kilowatt-collection`; indexes `vei-cs2-100` and `vei-cs2-case-index`; category paths `rifles` and `rifles/ak-47`; item `sticker-crown-foil` (one marketplace only, `NoIndex`); item `charm-lil-ava` (no price, `Hidden`); users `free@example.test` and `plus@example.test`.

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| DAT-001 | Pricing value objects | 0 | `contract:Money`, `contract:PercentageChange` |
| DAT-002 | Slug value object and slug generator | 0 | `contract:SlugGenerator` |
| DAT-003 | Catalogue enumerations, variant dimensions and Counter-Strike 2 attribute records | 0 | `contract:VariantDimensions` |
| DAT-004 | Catalogue entities | 0 | none |
| DAT-005 | Marketplace and price entities | 0 | none |
| DAT-006 | Index, movers and capitalisation entities | 0 | none |
| DAT-007 | Site and operations entities | 0 | `contract:IndexState` |
| DAT-008 | Account and money entities | 0 | none |
| DAT-009 | MySQL container fixture | 0 | `contract:MySqlContainerFixture` |
| DAT-010 | Migration `LaunchCatalogue` | 0 | `table:catalogue` |
| DAT-011 | Migration `LaunchMarketData` | 0 | `table:marketplaces-and-prices`, `table:indexes-movers-capitalisation` |
| DAT-012 | Migration `LaunchSiteOperations` | 0 | `table:urls-indexation-search-content` |
| DAT-013 | Migration `LaunchAccounts` | 0 | `table:accounts-and-retention-features`, `table:money-api-operations` |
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
| DAT-024 | Marketplace fee schedule and seller proceeds | 1 | `calculator:SellerProceeds`, `contract:IMarketplaceFeeScheduleProvider` |
| DAT-025 | Price observation bulk writer | 0 | `contract:IPriceObservationWriter` |
| DAT-026 | Marketplace listing summary writer | 0 | `contract:IMarketplaceListingSummaryWriter` |
| DAT-027 | Hourly rollup writer | 0 | `contract:IHourlyRollupWriter` |
| DAT-028 | Daily rollup writer | 0 | `contract:IDailyRollupWriter` |
| DAT-029 | Partition maintenance | 0 | `contract:IPartitionMaintenance` |
| DAT-030 | Slug allocation and rename with redirects | 0 | `contract:ISlugAllocator` |
| DAT-031 | Search document builder | 1 | `contract:ISearchDocumentBuilder` |
| DAT-032 | Sample data: seeder and catalogue | 0 | `contract:SampleDataSeeder` |
| DAT-033 | Sample data: prices, history, indexes | 0 | none |
| DAT-034 | Sample data: pages, content, accounts | 0 | none |
| DAT-035 | Database fixture with sample data | 0 | `contract:DatabaseFixture` |
| DAT-036 | Query infrastructure | 0 | `contract:ICachedQuery`, `contract:PriceReadModel` |
| DAT-037 | Read model `GameList` | 0 | `read-model:GameListQuery` |
| DAT-038 | Read model `HomePage` | 1 | `read-model:HomePageQuery` |
| DAT-039 | Read model `GameHub` | 1 | `read-model:GameHubQuery` |
| DAT-040 | Read model `ItemList` | 1 | `read-model:ItemListQuery` |
| DAT-041 | Read model `ItemPage` | 1 | `read-model:ItemPageQuery` |
| DAT-042 | Read model `VariantPage` | 1 | `read-model:VariantPageQuery` |
| DAT-043 | Read model `MarketplaceComparison` | 1 | `read-model:MarketplaceComparisonQuery` |
| DAT-044 | Read model `PriceHistory` | 1 | `read-model:PriceHistoryQuery` |
| DAT-045 | Read model `ContainerList` | 1 | `read-model:ContainerListQuery` |
| DAT-046 | Read model `ContainerPage` | 1 | `read-model:ContainerPageQuery` |
| DAT-047 | Read models `CollectionList` and `CollectionPage` | 1 | `read-model:CollectionListQuery`, `read-model:CollectionPageQuery` |
| DAT-048 | Read model `Movers` | 1 | `read-model:MoversQuery` |
| DAT-049 | Read model `MarketplaceList` | 1 | `read-model:MarketplaceListQuery` |
| DAT-050 | Read model `MarketplacePage` | 1 | `read-model:MarketplacePageQuery` |
| DAT-051 | Read model `MarketplaceVersus` | 1 | `read-model:MarketplaceVersusQuery` |
| DAT-052 | Read models `IndexList` and `IndexPage` | 1 | `read-model:IndexListQuery`, `read-model:IndexPageQuery` |
| DAT-053 | Read model `IndexValues` | 1 | `read-model:IndexValuesQuery` |
| DAT-054 | Read model `MarketCapitalisation` | 1 | `read-model:MarketCapitalisationQuery` |
| DAT-055 | Read model `Statistics` | 2 | `read-model:StatisticsQuery` |
| DAT-056 | Read models `ContentPage` and `ContentList` | 0 | `read-model:ContentPageQuery`, `read-model:ContentListQuery` |
| DAT-057 | Read model `UpdatePage` | 1 | `read-model:UpdatePageQuery` |
| DAT-058 | Read model `CalculatorPrices` | 1 | `read-model:CalculatorPricesQuery` |
| DAT-059 | Read model `Search` | 1 | `read-model:SearchQuery` |
| DAT-060 | Read model `PageIndexState` | 0 | `read-model:PageIndexStateQuery` |
| DAT-061 | Read models `SitemapFiles` and `SitemapUrls` | 0 | `read-model:SitemapFilesQuery`, `read-model:SitemapUrlsQuery` |
| DAT-062 | Read model `Redirects` | 0 | `read-model:RedirectsQuery` |
| DAT-063 | Read model `ExchangeRates` | 1 | `read-model:ExchangeRatesQuery` |
| DAT-064 | Read model `AccountState` | 2 | `read-model:AccountStateQuery` |
| DAT-065 | Read models `Watchlist`, `AlertList` and `Portfolio` | 2 | `read-model:WatchlistQuery`, `read-model:AlertListQuery`, `read-model:PortfolioQuery` |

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
4. Add `public static readonly IReadOnlySet<string> ReservedTopLevelCategorySlugs` containing `items`, `cases`, `collections`, `movers`, `updates`, `tools`, and `public static bool IsReservedTopLevelCategorySlug(Slug slug)`.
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
3. Create enumerations, one file each: `MarketplaceType` (`PeerToPeer`, `OperatorStock`, `CommunityMarket`, `InGameExchange`), `PermissionStatus` (`NotAsked`, `Asked`, `Granted`, `Refused`), `CurrencyType` (`Fiat`, `GameCurrency`).
4. Navigation properties: `MarketplaceListingSummary.Marketplace`, `ReferencePrice.LowestMarketplace`, `Marketplace.QuoteCurrency`, `ExchangeRate.Currency`. None on the four partitioned entities.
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
2. Create enumerations, one file each: `IndexStatus` (`Draft`, `Live`, `Retired`), `IndexValueGranularity` (`FiveMinute`, `Daily`), `MoversDirection` (`Gainers`, `Losers`), `CapitalisationScopeType` (`Game`, `ItemClass`, `Category`). `MoversSnapshot.WindowKey` stays a `string` (`24h`, `7d`, `30d`); create `MoversWindowKeys.cs` with the three constants and `IsValid(string windowKey)`.
3. Navigation: `IndexConstituent.Index` (type `MarketIndex`), `MarketIndex.Constituents`.
4. Unit test `IndexEntityShapeTests.cs` with the reflection checks of DAT-004 step 5, and `MoversWindowKeysTests.cs`.

**Acceptance.**
- [ ] 5 entity classes, 4 enumerations and `MoversWindowKeys` exist; every column of section 2.3 has a property.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index formulas (DAT-022, DAT-023). Configurations and the migration (DAT-011).

### DAT-007 Site and operations entities

- Phase: 0
- Size: M
- Model: fast
- Provides: contract:IndexState
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Site/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Site/`
- Read first: `docs/07-data-model.md` sections 0, 2.4 and 2.6 (tables `job_runs`, `connector_health`, `cache_invalidation_events`); `docs/01-decisions.md` SEO-2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for URLs, indexation, search, content and operations, including the `IndexState` enumeration and the pure state rule every page depends on.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Site`: `SlugRecord` (table `slugs`), `UrlRedirect`, `ReleaseCohort`, `PageIndexState`, `SearchDocument`, `ContentPage`, `JobRun`, `ConnectorHealth`, `CacheInvalidationEvent`.
2. Create enumerations, one file each: `IndexState` (`Hidden`, `NoIndex`, `Indexable`), `PageType` (the eleven values of `page_index_states.page_type`), `ReleaseCohortStatus` (`Planned`, `Open`, `Closed`), `SearchDocumentType` (six values), `ContentType` (eight values), `JobRunStatus` (`Running`, `Succeeded`, `Failed`, `Skipped`), `CircuitState` (`Closed`, `Open`, `HalfOpen`).
3. Create `IndexStateRule.cs`: `public static class` with `IndexState Evaluate(bool hasEverHadPrice, bool passesDataQuality, ReleaseCohortStatus? cohortStatus, bool isEditorialOrStatic, bool wasReleasedBefore)`. Rule (data model section 2.4, "State rule", and architecture job `IndexStateEvaluationJob`): editorial or static → `Indexable`; never had a price and not released before → `Hidden`; `passesDataQuality` and cohort status `Open` or `Closed` → `Indexable`; otherwise `NoIndex`.
4. Create `ScopeKeys.cs`: `public static class` building `slugs.scope_key` values: `ForItems(short gameIdentifier)` → `game:<n>:item`, `ForCollections` → `game:<n>:collection`, `ForUpdates` → `game:<n>:update`, `ForVariants(int itemIdentifier)` → `item:<n>:variant`, `ForCategories(short gameIdentifier, int? parentCategoryIdentifier)` → `game:<n>:category:<parent or root>`, constants `Marketplaces` = `global:marketplace`, `Indexes` = `global:index`, `Content` = `global:content`.
5. Unit tests: `IndexStateRuleTests.cs` with one case per branch, including "released before and price lost → `NoIndex`, never `Hidden`"; `ScopeKeysTests.cs`; `SiteEntityShapeTests.cs` with the reflection checks of DAT-004 step 5.

**Acceptance.**
- [ ] 9 entity classes, 7 enumerations, `IndexStateRule` and `ScopeKeys` exist.
- [ ] `IndexStateRule` has a test for each of its four outcomes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The data-quality rules and cohort logic (workstream SEO and job `IndexStateEvaluationJob`, workstream ING). Configurations and migrations (DAT-010, DAT-012).

### DAT-008 Account and money entities

- Phase: 0
- Size: M
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Accounts/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Accounts/`
- Read first: `docs/07-data-model.md` sections 0, 2.5 and 2.6; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** Entity classes for accounts, retention features, billing, the API and affiliate clicks. The Identity user class itself is not here because Domain has no packages; it is created in DAT-013.

**Steps.**
1. Create, namespace `VirtualEconomyIndex.Domain.Accounts`: `MagicLinkToken`, `NotificationChannel`, `Watchlist`, `WatchlistItem`, `Alert`, `AlertEvent`, `NotificationOutboxMessage` (table `notification_outbox`), `Portfolio`, `PortfolioHolding`, `PortfolioValuationDaily`, `Subscription`, `Entitlement`, `BillingWebhookEvent`, `ApiKey`, `ApiUsageCounter`, `AffiliateClick`. The user key is `long UserIdentifier`; there is no navigation property to a user class.
2. Create enumerations, one file each: `NotificationChannelType` (`Email`, `Telegram`, `Discord`, `WebPush`, `Webhook`), `AlertConditionType` (five values), `NotificationOutboxStatus` (`Pending`, `Sending`, `Sent`, `Failed`, `Cancelled`), `HoldingSourceName` (`Manual`, `InventoryImport`), `BillingPeriod` (`Monthly`, `Yearly`), `SubscriptionStatus` (`Trialing`, `Active`, `PastDue`, `Cancelled`, `Expired`), `PlanName` (`Free`, `Plus`, `Pro`), `EntitlementSourceName` (`Subscription`, `Manual`, `Promotion`).
3. JSON columns: `NotificationOutboxMessage.PayloadJson` (column `payload`), `BillingWebhookEvent.PayloadJson` (column `payload`).
4. Navigation: `Watchlist.Items`, `Portfolio.Holdings`, `Alert.NotificationChannel`.
5. Unit test `AccountEntityShapeTests.cs` with the reflection checks of DAT-004 step 5.

**Acceptance.**
- [ ] 16 entity classes and 8 enumerations exist; every column of sections 2.5 and 2.6 (except the Identity tables and the three operations tables) has a property.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `ApplicationUser` and the Identity tables (DAT-013). `JobRun`, `ConnectorHealth`, `CacheInvalidationEvent` (DAT-007). Any business rule for alerts or billing (workstreams ACC, MON).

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
3. Create `MySqlContainerFixture.cs` (namespace `VirtualEconomyIndex.Testing`, `public class MySqlContainerFixture : IAsyncLifetime`): starts image `mysql:8.4` with database `virtualeconomyindex`, command arguments `--local-infile=1 --character-set-server=utf8mb4 --collation-server=utf8mb4_0900_ai_ci`; exposes `string ConnectionString` (container connection string plus `AllowLoadLocalInfile=true`), `StatementCountingInterceptor StatementCounter`, `VirtualEconomyIndexDbContext CreateContext()` (options `UseMySQL(ConnectionString)` with the interceptor added), `MySqlConnector.MySqlConnection CreateBulkConnection()`. `InitializeAsync` starts the container and calls `CreateContext().Database.MigrateAsync()`. Protected virtual `Task AfterMigrationsAsync()` is called afterwards and does nothing here.
4. Create `StatementCountingInterceptor.cs`: a `DbCommandInterceptor` counting executed commands; members `int Count`, `void Reset()`, `IReadOnlyList<string> CommandTexts`.
5. Create `ExplainAssert.cs`: `public static Task CanUseIndexAsync(VirtualEconomyIndexDbContext context, string sql, string tableName, string indexName)` runs `EXPLAIN <sql>` and passes when the row for `tableName` names `indexName` in `key` or `possible_keys` (`PRIMARY` for the primary key); otherwise it throws `Xunit.Sdk.XunitException` with the whole plan. Add `IsPartitionedAsync(context, tableName)` returning the partition names from `information_schema.partitions`.
6. In `site/tests/VirtualEconomyIndex.Data.Tests/Fixture/` create `MySqlContainerCollection.cs` (`[CollectionDefinition(Name)]`, `ICollectionFixture<MySqlContainerFixture>`, constant `Name = "MySqlContainer"`) and `MySqlContainerFixtureTests.cs` (trait `Category=Integration`): the container reports a version starting with `8.4`; `SELECT @@local_infile` is 1; the migrations history table exists; `StatementCounter` counts one statement for one `SELECT 1`.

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
3. Rebase on `main`, then run `dotnet ef migrations add LaunchCatalogue --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`. Open the generated file and confirm the database character set and collation: add as the first statement `migrationBuilder.Sql("ALTER DATABASE CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;")`.
4. Integration tests in `Migrations/LaunchCatalogue/LaunchCatalogueMigrationTests.cs` (collection `MySqlContainerCollection.Name`): all 16 tables exist in `information_schema.tables`; `item_variants.market_hash_name` has collation `utf8mb4_0900_bin`; unique key `uq_items_game_identifier_slug` exists; inserting two items with the same game and slug fails; seed counts are 1 game, 12 item classes, 31 currencies of which 7 selectable; deleting a game that has items fails (restrict).

**Acceptance.**
- [ ] Exactly one new migration named `LaunchCatalogue` exists and `dotnet ef migrations has-pending-model-changes --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker` reports none.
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

**Goal.** The second launch migration: marketplaces, all price tables including the four partitioned tables created with raw SQL, exchange rates, indexes, movers and capitalisation.

**Steps.**
1. Create configurations in `Data/Configurations/Pricing/` for `Marketplace`, `MarketplaceListingSummary`, `PriceObservation`, `PriceRollupHourly`, `PriceRollupDaily`, `ReferencePrice`, `ReferencePriceHourly`, `ReferencePriceDaily`, `ExchangeRate` and in `Data/Configurations/Indexes/` for `MarketIndex` (table `indexes`), `IndexConstituent`, `IndexValue`, `MoversSnapshot`, `MarketCapitalisationSnapshot`. `MoversSnapshot.Position` maps to column `position`; `IndexConstituent.Position` likewise.
2. The four partitioned entities (`PriceObservation`, `PriceRollupHourly`, `PriceRollupDaily`, `ReferencePriceHourly`) are mapped with their composite keys and `builder.ToTable("<name>", table => table.ExcludeFromMigrations())`, and declare no foreign keys.
3. Edit `MarketplaceVariantMappingConfiguration.cs` to add the foreign key to `marketplaces` (restrict).
4. Rebase on `main`, then `dotnet ef migrations add LaunchMarketData --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`.
5. In the migration `Up`, after the generated code, add one `migrationBuilder.Sql` per partitioned table with the exact columns, primary key and secondary index of data model section 2.2 (index names `ix_price_observations_observed_at_utc`, `ix_price_rollups_hourly_bucket_start_utc`, `ix_price_rollups_daily_bucket_date`; `reference_price_hourly` has no secondary index), `ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci`, and `PARTITION BY RANGE COLUMNS(<partition column>) (PARTITION partition_future VALUES LESS THAN (MAXVALUE))`. Only `partition_future` is created here; dated partitions are created by partition maintenance (DAT-029) at the end of every `--migrate`. In `Down` drop the four tables.
6. Decision TECH-3 overrides data model section 3 on one point: `price_observations` gets **daily** partitions (named `partition_<year>_<month>_<day>`), the other three get monthly partitions (`partition_<year>_<month>`). This changes nothing in this migration (only `partition_future` exists) but state it in a comment above the SQL.
7. Integration tests in `Migrations/LaunchMarketData/LaunchMarketDataMigrationTests.cs`: all 14 tables exist; each of the four partitioned tables has exactly the partition `partition_future` (`ExplainAssert.IsPartitionedAsync`); none of the four has a row in `information_schema.referential_constraints`; inserting the same `(variant_identifier, marketplace_identifier, observed_at_utc)` twice with `INSERT IGNORE` leaves one row; `reference_prices.listed_value` is `decimal(20,4)`; `index_values` primary key is `(index_identifier, granularity, period_start_utc)`; `movers_snapshots` rejects a duplicate `(game_identifier, window_key, direction, position)`.

**Acceptance.**
- [ ] Exactly one new migration named `LaunchMarketData` exists; the model has no pending changes.
- [ ] `SHOW CREATE TABLE price_observations` shows `PARTITION BY RANGE COLUMNS(observed_at_utc)` and no foreign key.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Creating dated partitions and retention (DAT-029). Rows of `marketplaces` and `indexes` (job `MarketplaceConfigurationSyncJob`, workstream ING).

### DAT-012 Migration `LaunchSiteOperations`

- Phase: 0
- Size: M
- Model: standard
- Provides: table:urls-indexation-search-content
- Depends on: DAT-011, DAT-007
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Configurations/Site/`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchSiteOperations/`
- Read first: `docs/07-data-model.md` sections 0, 2.4, 2.6 (tables `job_runs`, `connector_health`, `cache_invalidation_events`), 5 and 6; `docs/01-decisions.md` TECH-10 and SEO-2; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The third launch migration: release cohorts, page index states, search documents with the `ngram` full-text index, content pages and the three operations tables.

**Steps.**
1. Create configurations in `Data/Configurations/Site/` for `ReleaseCohort`, `PageIndexState`, `SearchDocument`, `ContentPage`, `JobRun`, `ConnectorHealth`, `CacheInvalidationEvent`. `connector_health` has primary key `connector_name` and no `identifier`. `page_index_states.url_path` uses collation `utf8mb4_0900_bin`. Index names: `ix_page_index_states_page_type_entity_identifier`, `ix_page_index_states_state_sitemap_file_name`, `ix_page_index_states_cohort_identifier_search_engine_is_indexed`, `ix_search_documents_title`, `ix_job_runs_job_name_started_at_utc`.
2. Seed `release_cohorts` with `HasData`: identifiers and cohort numbers 1, 2, 3; size limits 300, 1500, 5000; status `Planned`; counts 0; indexed share 0; `created_at_utc` 2026-12-16 00:00:00.
3. Rebase on `main`, then `dotnet ef migrations add LaunchSiteOperations --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`.
4. In `Up`, after the generated code, add `migrationBuilder.Sql("ALTER TABLE search_documents ADD FULLTEXT INDEX ft_search_documents_title_search_text (title, search_text) WITH PARSER ngram;")`; in `Down` drop that index before the table.
5. Integration tests in `Migrations/LaunchSiteOperations/LaunchSiteOperationsMigrationTests.cs`: the 7 tables exist; `information_schema.statistics` has index `ft_search_documents_title_search_text` of type `FULLTEXT`; after inserting a search document titled `AK-47 | Redline`, `SELECT COUNT(*) FROM search_documents WHERE MATCH(title, search_text) AGAINST('redl' IN BOOLEAN MODE)` is 1; a second `page_index_states` row with the same `url_path` fails; `release_cohorts` has 3 rows with sizes 300, 1500, 5000.

**Acceptance.**
- [ ] Exactly one new migration named `LaunchSiteOperations` exists; the model has no pending changes.
- [ ] The full-text index exists with the `ngram` parser (`SHOW CREATE TABLE search_documents`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `slugs` and `url_redirects` (already in DAT-010). Filling these tables (jobs in workstream ING; sample data in DAT-034).

### DAT-013 Migration `LaunchAccounts`

- Phase: 0
- Size: L
- Model: senior
- Provides: table:accounts-and-retention-features, table:money-api-operations
- Depends on: DAT-012, DAT-008
- Locks: schema, packages
- Owned paths: `site/src/VirtualEconomyIndex.Data/Identity/`, `site/src/VirtualEconomyIndex.Data/Configurations/Accounts/`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `site/src/VirtualEconomyIndex.Data/VirtualEconomyIndex.Data.csproj`, `site/Directory.Packages.props`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/LaunchAccounts/`
- Read first: `docs/07-data-model.md` sections 0, 2.5, 2.6 and 6; `docs/06-architecture.md` section 2.4; `docs/01-decisions.md` TECH-11; `docs/tasks/DAT-data-platform.md` section "Conventions for every task in this file"

**Goal.** The fourth launch migration: ASP.NET Core Identity tables with `long` keys under the documented names, and all account, billing, API and affiliate tables.

**Steps.**
1. Ensure `Microsoft.AspNetCore.Identity.EntityFrameworkCore` has a `PackageVersion` in `site/Directory.Packages.props` (add only when absent) and a `PackageReference` in the Data project file.
2. Create `Data/Identity/ApplicationUser.cs` (`public sealed class ApplicationUser : IdentityUser<long>` with added properties `DisplayName`, `PreferredCurrencyCode`, `LastSignedInAtUtc`, `MarketingConsentAtUtc`, `CreatedAtUtc`) and `ApplicationRole.cs` (`IdentityRole<long>`). The context is not changed to `IdentityDbContext`; the Identity entity types are added to the model by the configurations below, which is all `UserStore<ApplicationUser, ApplicationRole, VirtualEconomyIndexDbContext, long>` needs.
3. Create in `Data/Configurations/Accounts/`: `ApplicationUserConfiguration` (table `users`, `Id` → column `identifier`, `LockoutEnd` → `lockout_end_utc` as `datetime(0)` with a `DateTimeOffset`-to-UTC-`DateTime` converter, `UQ uq_users_normalized_user_name`, `IX ix_users_normalized_email`, string lengths of the data model), `ApplicationRoleConfiguration` (`roles`), `UserExternalLoginConfiguration` (`IdentityUserLogin<long>` → `user_external_logins`, `UserId` → `user_identifier`), `UserTokenConfiguration` (`user_tokens`), `UserClaimConfiguration` (`user_claims`), `UserRoleConfiguration` (`user_roles`), `RoleClaimConfiguration` (`role_claims`). In every Identity table `Id` maps to `identifier`, `UserId` to `user_identifier`, `RoleId` to `role_identifier`.
4. Create one configuration per entity of DAT-008 (16 files) with every key and index of the data model. Foreign keys to `users` cascade, except `notification_outbox.user_identifier` and `subscriptions.user_identifier` (`SetNull`). `alerts` gets the check constraint `ck_alerts_exactly_one_target`: `(variant_identifier IS NULL) <> (index_identifier IS NULL)`. `alerts.cooldown_minutes` defaults to 1440. `entitlements` has primary key `user_identifier`. JSON columns use column type `json`.
5. Rebase on `main`, then `dotnet ef migrations add LaunchAccounts --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`.
6. Integration tests in `Migrations/LaunchAccounts/LaunchAccountsMigrationTests.cs`: all 23 tables exist (7 Identity, 16 others); a `UserManager<ApplicationUser>` built on the fixture context creates a user, adds an external login (`Steam`, a 17-digit key) and finds the user by that login; deleting the user removes its watchlists, alerts and portfolios and sets `subscriptions.user_identifier` to null; an alert with both or neither target is rejected; `alert_events` rejects a duplicate `(alert_identifier, trigger_bucket_utc)`; `notification_outbox` rejects a duplicate `deduplication_key`.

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
1. Create `Migrations/LaunchSchema/ExpectedSchema.cs` in the test project: a static list of every table name of data model section 2 (the Identity tables `users`, `user_external_logins`, `user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims` included), and for each table its primary key columns in order.
2. Create `LaunchSchemaConformanceTests.cs` (collection `MySqlContainerCollection.Name`): (a) the set of base tables in the database, excluding the migrations history table, equals the expected list exactly; (b) every primary key matches; (c) every table has engine `InnoDB` and collation `utf8mb4_0900_ai_ci`; (d) every column whose name ends with `_utc` has type `datetime` with precision 0; (e) every `DECIMAL` column named `price`, `*_price`, `expected_value` or `opening_cost` is `decimal(18,4)`; (f) no column or table name contains the fragments `_id`, `_qty`, `_amt`, `_num` or `_dt` (TECH-14); (g) the four partitioned tables have no foreign keys and every other table that has a column ending in `_identifier` referencing a seeded parent has at least the documented foreign keys (assert the total count of foreign keys is at least 60 and list them in the failure message).
3. Add test `SeedDataTests.cs`: games 1, item classes 12, currencies 31, release cohorts 3; applying migrations a second time changes nothing.
4. Add test `EmptyDatabaseMigrationTests.cs`: start a second, fresh container, apply migrations one at a time in order with `IMigrator.MigrateAsync(<name>)`, then migrate down to `0` and up again without error.
5. Run `dotnet ef migrations has-pending-model-changes --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`. Only when a test of step 2 or this command shows a difference from the data model, add one corrective migration named `Dat014LaunchSchemaCorrections` (a merged migration is never edited) and list each correction in the completion note.

**Acceptance.**
- [ ] The conformance, seed and empty-database tests pass against `mysql:8.4`.
- [ ] `has-pending-model-changes` reports no changes.
- [ ] The completion note lists the final table count and any correction made.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** New tables or columns not in the data model. Dated partitions (DAT-029). Sample data (DAT-032 to DAT-034).

