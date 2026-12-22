# How to add a game

- Task: EXP-001 (`docs/tasks/EXP-expansion.md`).
- Date: 2026-12-20.
- Basis: the code on `main` at commit `b4f8124` under `site/src/`, including the pilot's connector (EXP-042) and catalogue import (EXP-043); the gap list of the multi-game readiness review (`docs/expansion/multi-game-readiness.md`, EXP-047, written at commit `02adb75`); the completion notes of the ING catalogue and connector tasks in `docs/tasks/done/` (ING-002 to ING-021, ING-060, ING-061) and of EXP-041 to EXP-043.
- Purpose: the repeatable procedure for adding one economy, written once so the later tasks of `docs/tasks/EXP-expansion.md` are mechanical. It describes what the code does today. Where a step needs something the code cannot do yet, the step says so and names the gap in section 11; the gap is not worked around here.

`docs/01-decisions.md` wins over this guide. This guide changes no code and no other document (task EXP-001, "Out of scope").

**How to read the paths.** Every path in backticks that contains a slash and does not start with `/` names a file or folder that exists on `main`. A path with a placeholder in angle brackets (`<GameName>`, `<ConnectorName>`, `<game>`, `<source>`) or a `*` is a pattern for a file the game's task creates; it does not exist yet. A path that starts with `/` is a URL path of the site, not a file.

**Words used.**

| Word | Meaning | Example |
|---|---|---|
| Game slug, `<game>` | `games.slug`, the URL segment (rule E5, decision URL-5). Permanent once released | `mtg` |
| Game name, `<GameName>` | The game's full name in PascalCase, with no abbreviation (TECH-14), for folders, classes and fragments | `MagicTheGathering`, `OldSchoolRuneScape`, `FinalFantasy14` |
| Connector name, `<ConnectorName>` | `IMarketplaceConnector.ConnectorName`, the section `Connectors:<ConnectorName>` and `marketplaces.connector_name` | `Scryfall` |
| Task number, `<NNN>` | The three digits of the EXP task that writes the file | `044` |
| Built | On `main` at the basis commit | |
| Planned | Specified in a task file, not on `main` yet; the guide cites the task | |
| Single-source game | A game whose prices come from one source (product specification section 2.7, "Single-exchange games") | every economy of POS-6 except the Steam Community Market games |

## Overview

The five recipe steps of `docs/tasks/EXP-expansion.md` ("Order of expansion") map to the ten sections below. Each row names the files one game adds; nothing else is edited (rule E7: each connector folder, content folder, configuration fragment and migration is owned by exactly one task).

| Recipe step | Section | Files the game adds | Lock |
|---|---|---|---|
| 1. Source verification | 1 | `docs/expansion/sources/<source>.md` | none |
| 2. Connector | 2 | `site/src/VirtualEconomyIndex.Ingestion/Connectors/<ConnectorName>/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.<ConnectorName>.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/` | none |
| 3. Catalogue, game row, slugs, category and hub configuration, index | 3 to 8 | `site/src/VirtualEconomyIndex.Worker/Jobs/<GameName>CatalogueImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<GameName>CatalogueImportJob.json`, `site/src/VirtualEconomyIndex.Domain/Catalogue/<GameName>/`, `site/src/VirtualEconomyIndex.Data/Migrations/*Exp<NNN>Add<GameName>*`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.<GameName>.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.<GameName>.json`, and the matching test folders | `schema` for the migration |
| 4. Content batch | 9 | `content/<game>/` | none |
| 5. Cohort release | 10 | `site/src/VirtualEconomyIndex.Data/Migrations/*Exp<NNN>Release<GameName>*`, `docs/expansion/releases/<game-name-in-words>.md` | `schema` |

Order of work for one game: 1, then 2 (a build task never starts before its verification task is done, rule E1), then 3 to 8 (the migration of section 4 before the catalogue import can write rows), then 9, then 10 once rule E6 holds. Archiving (step 2 switched on) starts as soon as the verification record allows it, because history cannot wait (DATA-1; `docs/08-data-sources-and-compliance.md` section 4.1).

## 1. Source verification record

**Built example.** `docs/expansion/sources/scryfall.md` (EXP-041), `docs/expansion/sources/guild-wars-2.md` (EXP-048), `docs/expansion/sources/runescape-wiki.md` (EXP-008), `docs/expansion/sources/steam-community-market-games.md` (EXP-002), `docs/expansion/sources/universalis.md` (EXP-049), `docs/expansion/sources/warframe-market.md` (EXP-050), `docs/expansion/sources/game-currencies.md` (EXP-013).

**What to read.** `docs/08-data-sources-and-compliance.md` section 1 (rules DATA-1, DATA-3 to DATA-7, the rules every connector obeys in 1.2, the four risk classes in 1.3), the source's row of section 4 ("Licence position" and "Ask first"), section 4.1 for a pilot source, and `docs/expansion/owner-permissions.md` (the owner's recorded answers; a verification task still reads the current terms).

**Rules.**

1. One record per source, named `docs/expansion/sources/<source>.md` with the source's name in lower-case words joined by hyphens (`guild-wars-2.md`, `runescape-wiki.md`). A source that serves several games has one record (the RuneScape wiki covers `osrs` and `rs3`).
2. The task owns only that file. It changes no code.
3. Nothing is guessed. A page that cannot be read is written "not verified: <reason>", with the date. A "no" or "no reply" on an "ask first" source blocks the chain (rule E1).
4. The record ends with the values the connector task copies into its fragment: `TermsUrl`, `TermsReviewedOnDate`, `BaseAddress`, endpoints, batch size, the published limit and our rate, the price unit and the attribution text.

**Template.** Copy this into `docs/expansion/sources/<source>.md` and fill every line.

```markdown
# <Source name> terms record (<game names>)

Task: EXP-<NNN>. Date of the record: <yyyy-MM-dd>. Decisions applied: DATA-1, DATA-3, DATA-4, DATA-5, DATA-6<, others>.

**Verdict: <permitted | permitted with conditions | blocked>.** <One or two sentences: why, and what stays off until when.>

## How this record was made

- <Tool used, date, whether pages were live or stored copies.>
- Nothing was guessed: where a page could not be read the result is written "not verified" with the reason.

## Owner permission

<The row of `docs/expansion/owner-permissions.md` for this source with its date, or "no row; none needed because section 4 of `docs/08-data-sources-and-compliance.md` says No in the Ask first column", or "no row; the chain waits for <OWN task>".>

## Sources read

| Page | URL | Result |
|---|---|---|
| <Terms of use> | <https://…> | <Read on <date> / not verified: <reason>> |
| <API documentation per endpoint> | <https://…> | <…> |

## Verify results

One row per "Verify" cell of the source's row in `docs/08-data-sources-and-compliance.md` section 4 (and section 4.1 for a pilot source).

| Item | Result |
|---|---|
| <Endpoint needs no key> | <Verified / not verified: <reason>> |
| <Published rate limit> | <…> |
| <Price unit and currency> | <…> |
| <Whether the source publishes history (DATA-10), and its endpoint> | <…> |
| <Images and names: publisher rules> | <…> |

## Conditions

1. <Risk class of `docs/08-data-sources-and-compliance.md` section 1.3 and what it means for `DisplayEnabled`.>
2. <Request rate: ours, below the published limit; batch size; behaviour on 429.>
3. <Images: used or not.>
4. <Attribution wording and brand rules of `docs/08-data-sources-and-compliance.md` section 5.>
5. <Paid tier: rule E3 and DATA-5.>
6. <Archiving from the first run (DATA-1); history backfill (DATA-10).>

## Values for the connector (EXP-<NNN>)

| Key | Value |
|---|---|
| `TermsUrl` | <…> |
| `TermsReviewedOnDate` | <yyyy-MM-dd, or "not set: the terms were not read"> |
| `BaseAddress` | <…> |
| Endpoints | <…> |
| Batch size | <…> |
| Published limit; ours | <…> |
| Price unit | <…> |
| `AttributionText` | <…> |
| Game keys at this source | <one per game slug> |
```

A pilot source also gets a question file when points stay open (template 7.2 of `docs/08-data-sources-and-compliance.md` section 7; example `docs/expansion/sources/scryfall-permission-question.md`).

## 2. Connector

**Built example.** `site/src/VirtualEconomyIndex.Ingestion/Connectors/Scryfall/` (EXP-042), a one-game source with a large file prepared over several steps. The Counter-Strike 2 connectors (`site/src/VirtualEconomyIndex.Ingestion/Connectors/Skinport/`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/WhiteMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/SteamCommunityMarket/` and others) are the examples of a connector that fits in one step.

**Procedure.** The connector procedure C1 to C8 of `docs/tasks/ING-ingestion-and-calculation.md` ("Connector procedure") and the checklist of `docs/06-architecture.md` section 5.3 apply unchanged (rule E2). The files, as built:

| File | Content |
|---|---|
| `Connectors/<ConnectorName>/README.md` | Documentation URL, terms URL, date read, one line per "Verify" item, price unit, price basis (C2) |
| `Connectors/<ConnectorName>/<ConnectorName>Connector.cs` | Implements `IMarketplaceConnector` and `INamedConnector` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/IMarketplaceConnector.cs`, `site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/INamedConnector.cs`); creates its client with `IHttpClientFactory.CreateClient(ConnectorName)`; no database access, no currency conversion, `ObservedAtUtc` from `TimeProvider` (C6) |
| `Connectors/<ConnectorName>/<ConnectorName>ResponseParser.cs` and one record per response element | Pure parser; a malformed row is skipped and counted; every row checked with `MarketplaceObservationValidator` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/MarketplaceObservationValidator.cs`) |
| `Connectors/<ConnectorName>/<ConnectorName>ServiceCollectionExtensions.cs` | `Add<ConnectorName>Connector` calls `services.AddMarketplaceConnector<<ConnectorName>Connector>(configuration)` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Http/MarketplaceConnectorServiceCollectionExtensions.cs`), which binds `Connectors:<ConnectorName>` as named `ConnectorOptions` and builds the named client: base address, `User-Agent` from `Ingestion:UserAgent`, pause handler, resilience handler, token bucket, automatic decompression |
| `Connectors/<ConnectorName>/<ConnectorName>Module.cs` | A three-line `IFeatureModule` that calls the extension (architecture section 2.3) |
| `Configuration/Ingestion.<ConnectorName>.json` | The shape of C4: `Connectors:<ConnectorName>` with every key of `ConnectorOptions` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/ConnectorOptions.cs`) and `Enabled: false`; `Marketplaces:<ConnectorName>` (`Name`, `Slug`, `WebsiteUrl`, `MarketplaceType`, `QuoteCurrencyCode`, fees, affiliate keys); `Jobs:ConnectorPollingJob:<ConnectorName>` written as nested objects. Example: `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Scryfall.json` |
| `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/` | `<ConnectorName>ConnectorTests` with `ConnectorTestHarness` (`site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Testing/ConnectorTestHarness.cs`) and `RecordedResponseHandler` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Testing/RecordedResponseHandler.cs`); fixtures in the folder's `Fixtures` subfolder (C3, C7); a configuration test that loads the fragment and asserts `Enabled` is false (example `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Scryfall/ScryfallConfigurationTests.cs`) |

**Choose the connector's shape.**

| Source | Shape | Example |
|---|---|---|
| One response per poll, or pages with a cursor, inside one `/jobs/run` step (`Jobs:StepBudgetSeconds`, 45) | `IMarketplaceConnector` only. `ConnectorCapabilities(ReturnsCompleteSnapshot, RequiresItemList)` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/ConnectorCapabilities.cs`). A cursor source returns `NextResumeCursor` on its observations; the job stores it in `connector_health` | `Skinport`, `SteamCommunityMarket` |
| One large file that cannot be downloaded and read in one step (decision DATA-9) | Also `ISnapshotPreparingConnector` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Snapshots/ISnapshotPreparingConnector.cs`), `ReturnsCompleteSnapshot` true. Files go to `IConnectorDataDirectory.GetDirectory("<ConnectorName>")` (`site/src/VirtualEconomyIndex.Ingestion/Shared/Snapshots/IConnectorDataDirectory.cs`), under `Storage:ConnectorDataDirectory`. The cursor is at most 500 characters. Take `Lazy<IConnectorDataDirectory>` in the constructor and register as `ScryfallServiceCollectionExtensions` does, so `ConnectorPollingFragmentTests` (`site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Polling/ConnectorPollingFragmentTests.cs`) still builds every connector without `IHostEnvironment` | `Scryfall` (`site/src/VirtualEconomyIndex.Ingestion/Connectors/Scryfall/ScryfallServiceCollectionExtensions.cs`) |

**What the polling job does with it (built).** `ConnectorPollingJobSource` (`site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Polling/ConnectorPollingJobSource.cs`) creates one job per registered `IMarketplaceConnector`, named `ConnectorPollingJob:<ConnectorName>`; nothing is registered centrally. Each step of `ConnectorPollingJob` (`site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Polling/ConnectorPollingJob.cs`):

1. reads the kill switch `Connectors:<ConnectorName>:Enabled`;
2. loads the `games` row of `ConnectorPolling:DefaultGameSlug` (`cs2`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ConnectorPollingJob.json`) and the `marketplaces` row whose `connector_name` is the connector's name (created by `MarketplaceConfigurationSyncJob` from `Marketplaces:<ConnectorName>`);
3. builds `ConnectorFetchContext(GameSlug, SourceGameKey, PollStartedAtUtc, RequestedMarketHashNames, ResumeCursor)` from that game row (`site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/ConnectorFetchContext.cs`);
4. matches each observation by `VariantMatcher` (`site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Matching/VariantMatcher.cs`): first `MarketHashName` against `item_variants.market_hash_name` of that game, then `ExternalItemIdentifier` against `marketplace_variant_mappings` of that marketplace;
5. writes changes through `ObservationChangeWriter` (`site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Writing/ObservationChangeWriter.cs`); a price not in `USD` without an `exchange_rates` row is counted "unconvertible" and not written.

**Rules for a connector of a new game, given the code as built.**

1. **A source without market hash names** (every expansion source): fill `MarketplaceObservation.MarketHashName` with the source's item name (the validator refuses an empty one) and `ExternalItemIdentifier` with the source's stable identifier. The catalogue import (section 3) leaves `item_variants.market_hash_name` null and writes one `marketplace_variant_mappings` row per variant, so matching goes through the mapping. This is what `ScryfallConnector` and `MagicTheGatheringCatalogueImportJob` do. Gap G3.
2. **The game the connector polls is `ConnectorPolling:DefaultGameSlug` for every connector.** A connector of a one-game source ignores `GameSlug` and `SourceGameKey` and reads its game's key from its own options (Scryfall needs none). A connector that serves several games (Skinport, the Steam crawler for Rust, Dota 2 and Team Fortress 2) cannot poll a second game today: one kill switch, one interval and one resume cursor per connector. Gaps G1 and G2. EXP-003 waits for G1.
3. **Prices in a game currency** (coins, gold, ISK) are dropped as unconvertible today. A connector may emit them with the source's currency code (C6: no conversion in the connector), but nothing is stored until G4 is decided and built.
4. **Kill switch.** The fragment ships `Enabled: false` and, until the verification record allows display, `DisplayEnabled: false` (example: `Ingestion.Scryfall.json`). Archiving is switched on later by setting `Connectors__<ConnectorName>__Enabled` in the production settings that the publish workflow writes into `web.config` (architecture section 5.2, HOST-5).
5. **History backfill** (DATA-10). A source that publishes history gets an `ISourceHistoryClient` (`site/src/VirtualEconomyIndex.Ingestion/History/Contract/ISourceHistoryClient.cs`; example `site/src/VirtualEconomyIndex.Ingestion/History/SkinportSalesHistory/`) in the same connector task or its own task. The per-item series is requested by market hash name, which expansion sources do not have (gap G3). The import job is ING-062 (planned).

## 3. Catalogue import

**As built there is no game-neutral catalogue contract.** `CatalogueImportJob` (`site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJob/CatalogueImportJob.cs`) imports one game, `CatalogueImport:GameSlug` (`cs2`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.CatalogueImportJob.json`), from one source contract, `ICounterStrike2CatalogueSource` (`site/src/VirtualEconomyIndex.Ingestion/Catalogue/CounterStrike2/ICounterStrike2CatalogueSource.cs`); its steps (`ICatalogueImportStep`, `site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJob/ICatalogueImportStep.cs`) take a `CounterStrike2CatalogueSnapshot`. The job does not select a source per game, so the question of task step 1 ("which contract a new catalogue source implements and how `CatalogueImportJob` selects it per game") has no answer in the code. The pilot therefore added a second job of its own, and that is the procedure a new game follows until gap G5 is decided.

**Procedure as built (the pilot's pattern, EXP-043).** One job per game, in its own folder:

| File | Content | Pilot example |
|---|---|---|
| `site/src/VirtualEconomyIndex.Worker/Jobs/<GameName>CatalogueImportJob/<GameName>CatalogueImportJob.cs` | An `IBackgroundJob` named `<GameName>CatalogueImportJob`. Each step: return `Completed(0, 0, "game missing")` while no `games` row has the configured slug (so the job can merge before the migration of section 4); find the source's `marketplaces` row; read the catalogue; write in one transaction per step, in this order: rarities, top-level categories, batches of items (item, its variants, its `marketplace_variant_mappings` row), then `item_categories.item_count`. Never delete a row, never change a slug (URL-5). Save progress in `SavedState` (at most 4,000 characters) | `site/src/VirtualEconomyIndex.Worker/Jobs/MagicTheGatheringCatalogueImportJob/MagicTheGatheringCatalogueImportJob.cs` |
| `<GameName>CatalogueImportJobOptions.cs` | Bound from `CatalogueImport:<GameName>` with `ValidateDataAnnotations().ValidateOnStart()`: `GameSlug`, `ItemClassKey`, `MarketplaceSlug`, `BatchSize` (at most 1,000), `Rarities:<key>` (`Name`, `ColourHex`, `SortOrder`), and the source's own keys | `MagicTheGatheringCatalogueImportJobOptions.cs` in the same folder |
| `<GameName>CatalogueImportJobState.cs` | The saved state record | `MagicTheGatheringCatalogueImportJobState.cs` |
| `<GameName>CatalogueImportJobServiceCollectionExtensions.cs`, `<GameName>CatalogueImportJobModule.cs` | Binds the options, registers the job with `services.AddBackgroundJob<…>()` | same folder |
| `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<GameName>CatalogueImportJob.json` | `Jobs:<GameName>CatalogueImportJob` (`Enabled: false`, a schedule) and `CatalogueImport:<GameName>` | `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.MagicTheGatheringCatalogueImportJob.json` |
| `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/<GameName>CatalogueImportJob/` | Integration tests on the database fixture: first import, second import changes nothing, slugs stable, mappings written | `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/MagicTheGatheringCatalogueImportJob/` |

Shared services the job uses (all built): `ISlugAllocator` (`site/src/VirtualEconomyIndex.Data/Writers/SlugAllocator/ISlugAllocator.cs`) with the scope keys of `ScopeKeys` (`site/src/VirtualEconomyIndex.Domain/Site/ScopeKeys.cs`: `ForItems`, `ForCategories`, `ForVariants`, `ForCollections`); `GameAttributeSerializer` (`site/src/VirtualEconomyIndex.Domain/Catalogue/Attributes/GameAttributeSerializer.cs`) for the JSON `attributes` columns; `ICacheInvalidationEventWriter` (`site/src/VirtualEconomyIndex.Worker/Shared/CacheInvalidation/ICacheInvalidationEventWriter.cs`); `CatalogueImportException` (`site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJob/CatalogueImportException.cs`) for a source that fails its checks.

Where the catalogue comes from:

- **The price file is the catalogue** (Scryfall, and most single-source economies): the import reads the connector's downloaded file through the connector's data folder (`CatalogueImport:<GameName>:ConnectorDirectoryName`, `DownloadedFilePattern`), or a frozen list derived from it (the pilot's `pilot-cards.json`, written by the host command in `site/src/VirtualEconomyIndex.Worker/Jobs/MagicTheGatheringCatalogueImportJob/SelectMagicPilotCardsHostCommand.cs`). Parsing the source format lives in `site/src/VirtualEconomyIndex.Domain/Catalogue/<GameName>/` (pilot: `site/src/VirtualEconomyIndex.Domain/Catalogue/MagicTheGathering/ScryfallCardLineParser.cs`).
- **A separate catalogue source** (Counter-Strike 2's ByMykel files; the Steam game catalogue of EXP-003, planned): a source client in `site/src/VirtualEconomyIndex.Ingestion/Catalogue/<GameName>/` registered with `AddConnectorHttpClient` (example `site/src/VirtualEconomyIndex.Ingestion/Catalogue/CounterStrike2/`), read by the game's own import job.
- **A data file shipped with the code** is not copied to the output folder today: `site/Directory.Build.targets` copies only `Configuration/*.json`. The pilot list and `site/src/VirtualEconomyIndex.Ingestion/Catalogue/CounterStrike2/ContainerRarityOdds.json` are both stuck on this (completion notes of EXP-043, ING-005 and ING-021). Gap G20.

The job ships switched off and is switched on in production together with the connector.

## 4. Game row and `item_classes` migration

A `games` row arrives only by migration, with `is_released = 0` (rule E4; `docs/07-data-model.md` sections 2.1 and 5). The task holds the `schema` lock.

1. Rebase on `main` immediately before creating the migration (data model section 6). Create it from inside `site/`: `dotnet ef migrations add Exp<NNN>Add<GameName> --project src/VirtualEconomyIndex.Data --startup-project src/VirtualEconomyIndex.Web`. The name follows `<TaskIdentifierWithoutHyphen><Description>` (examples on `main`: `site/src/VirtualEconomyIndex.Data/Migrations/20261217205454_Dat084AddValidation.cs`, `site/src/VirtualEconomyIndex.Data/Migrations/20261218150616_Dat085AddGrowthAndDistribution.cs`).
2. The migration only inserts rows, with `migrationBuilder.InsertData`; it adds no table and no column, and it does not touch `HasData` in `site/src/VirtualEconomyIndex.Data/Configurations/Catalogue/GameConfiguration.cs` or `ItemClassConfiguration.cs`, which belong to workstream DAT and hold the Counter-Strike 2 seed.
3. Rows:

| Table | Columns to set | Rule |
|---|---|---|
| `games` | `identifier` (next free; `cs2` is 1), `slug` (section 5), `name`, `short_name`, `source_game_key` (null when the sources key the game by their own endpoint), `economy_type` (`SteamCommunityMarket`, `InGameExchange` or `TradingCards`, `site/src/VirtualEconomyIndex.Domain/Catalogue/Entities/EconomyType.cs`), `native_currency_identifier` (null until G4), `is_released` 0, `sort_order`, `attributes` null, `created_at_utc` | One row per game |
| `item_classes` | `game_identifier`, `class_key` (free text, for example `Card`), `name`, `plural_name`, `template_name` (`Item` or `Container`, `site/src/VirtualEconomyIndex.Domain/Catalogue/Entities/ItemClassTemplate.cs`), `sort_order` | One row per class the catalogue import names in `CatalogueImport:<GameName>:ItemClassKey` |
| `currencies` | a `GameCurrency` row (`site/src/VirtualEconomyIndex.Domain/Pricing/Entities/CurrencyType.cs`) | Only for an `InGameExchange` game, and only after G4 is decided (EXP-010 step 1 asks for it) |
| `release_cohorts` | `cohort_number`, `size_limit`, `status` `Planned`, counts 0 | Only when the game gets its own cohort; the pilot uses 90 (EXP-044). The numbering of other game cohorts is gap G6 |

4. Test: add the new rows to the expected seed data of the migration test and apply all migrations to an empty MySQL 8.4 container, in `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Exp<NNN>Add<GameName>/` (pattern: `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Dat085AddGrowthAndDistribution/`). Oracle's MySQL provider omits `COLLATE` in `CREATE TABLE`; an insert-only migration is not affected.
5. Marketplace rows are not inserted by migration: `MarketplaceConfigurationSyncJob` (`site/src/VirtualEconomyIndex.Worker/Jobs/MarketplaceConfigurationSyncJob/MarketplaceConfigurationSyncJob.cs`) creates the `marketplaces` row from `Marketplaces:<ConnectorName>` of the connector's fragment, and the `indexes` rows from `Indexes:Definitions` (section 8).

While `is_released` is 0, every page under `/<game>/` answers 404: the route constraint `GameSlugRouteConstraint` (`site/src/VirtualEconomyIndex.Web/Seo/GameSlugRouteConstraint.cs`) matches only the slugs that `GameSlugCache` (`site/src/VirtualEconomyIndex.Web/Seo/Routing/GameSlugCache.cs`) reads through `IGameListQuery`, which lists released games only (`site/src/VirtualEconomyIndex.Data/Queries/Catalogue/GameListQuery/GameListQuery.cs`). A test that needs the pages releases the game in its own test database, as EXP-044 step 5 does. EXP-004's acceptance ("`/rust/` returns the hub with `noindex`" while unreleased) contradicts this; gap G19.

## 5. Slug rules

**Game slug.** Lower-case letters and digits, at most 32 characters (`games.slug VARCHAR(32)`), what people search for (URL-1). The slugs of rule E5 are fixed in `docs/tasks/EXP-expansion.md`: `rust`, `dota2`, `tf2`, `osrs`, `rs3`, `eve`, `gw2`, `ffxiv`, `poe`, `warframe`, `mtg`, `pokemon`; the owner confirms them in the pull request of this guide ("Decisions needed"). A game slug never changes after the game's release task (URL-5). A game slug must not equal a first path segment the site already uses (the literal folders of architecture section 3.1, for example `learn`, `glossary`, `methodology`, `marketplaces`, `indexes`, `currencies`, `statistics`, `pricing`, `about`, `press`, `contact`, `authors`, `legal`, `account`, `owner`, `share`, `style-guide`, `search`, `errors`, plus `sitemaps` and `jobs`). None of the twelve slugs below does.

**Entity slugs** are generated, never typed (`docs/07-data-model.md` section 4; `site/src/VirtualEconomyIndex.Domain/Slugs/SlugGenerator.cs`):

| Entity | Scope (`ScopeKeys`) | Rule |
|---|---|---|
| Item | `ForItems(gameIdentifier)`: per game | From the display name; on a collision `-2`, `-3`, … in order of `source_key`. Two games may both have `/…/items/fire/` |
| Variant | `ForVariants(itemIdentifier)`: per item | `standard` when the item has one variant (the pilot's `StandardVariantName`) |
| Category | `ForCategories(gameIdentifier, parentCategoryIdentifier)`: per parent | A top-level slug may not be one of `SlugGenerator.ReservedTopLevelCategorySlugs`: `items`, `cases`, `collections`, `movers`, `updates`, `tools`, `all-items`. The allocator appends `-2` to a reserved slug; choose category names that do not produce one |
| Collection, update | `ForCollections`, `ForUpdates`: per game | as items |

A slug is allocated once, with `ISlugAllocator.AllocateAsync`, inside the transaction that creates the row; the import inserts the row with a placeholder slug (`~<n>`), allocates, writes the slug, then commits (completion notes of ING-020 and EXP-043). A rename is a separate data task with `RenameAsync` and redirects.

**`source_key`** is the stable key of the catalogue source (`items` UQ `(game_identifier, source_key)`): the pilot uses the oracle identifier for items; the source's own identifier of the priced unit goes into `marketplace_variant_mappings.external_item_identifier`.

## 6. Category tree and hub configuration

**Category tree (built).** The tree is the game's import code, not configuration: `item_categories` rows with `path` of depth at most 2 ("rifles" and "rifles/ak-47" in Counter-Strike 2), created by the import job.

- Counter-Strike 2: `CategoryImportStep` (`site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJob/Steps/CategoryImportStep.cs`) from the plan of `CatalogueImportPlanBuilder`.
- Pilot: the seven top-level categories of `MagicTheGatheringCardTypes` (`site/src/VirtualEconomyIndex.Domain/Catalogue/MagicTheGathering/MagicTheGatheringCardTypes.cs`), a fixed mapping from the first card type of the type line to a category name, in a fixed order. A card whose type has no category gets no category.

For a new game: put the mapping from source data to category name in `site/src/VirtualEconomyIndex.Domain/Catalogue/<GameName>/` as a pure class with its tests; the import job creates exactly those categories, sets `item_class_identifier` when every item of the category shares a class, and recounts `item_count` at the end. Anything a list must filter or sort on is a shared column (`category_identifier`, `rarity_identifier`, `item_class_identifier`), never the JSON `attributes` (data model section 0).

**Rarities (built).** Each import writes `rarities` from its own configuration, because no source gives colours and sort orders: `CatalogueImport:Rarities:<key>` for Counter-Strike 2, `CatalogueImport:MagicTheGathering:Rarities:<key>` for the pilot (`Name`, `ColourHex`, `SortOrder`). A game without rarities writes none; `items.rarity_identifier` is nullable.

**Hub configuration (not built).** The game tasks own a fragment `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.<GameName>.json` (EXP-004, EXP-010, EXP-029, EXP-044), but no key of it is specified or read by any code, and there is no Counter-Strike 2 fragment to copy: the game hub (WEB-017, WEB-018) and list pages (WEB-019) are planned, not built. Until gap G9 defines the section, a game task writes only the keys that its own code reads (connector game keys, intervals from the verification record) and stops and reports if its task asks for hub keys. What the planned pages will need per game is listed in G9.

## 7. Page reuse under `/{game}/`

Decision URL-1: new games reuse every template under `/{game}/`. The routes are in `docs/06-architecture.md` section 3.1; every game route is `/{gameSlug:game}/…`, so a new game needs no route change. The state of each template:

| Route | Template | State | Works for a new game unchanged? |
|---|---|---|---|
| `/{game}/` | Game hub, WEB-017 and WEB-018 | Planned | Needs G8 (texts), G9 (per-game settings); cases, collections and movers sections must be omitted for a game without them (SEO-2 point 3: no placeholder) |
| `/{game}/{category}/`, `/{game}/{category}/{subcategory}/` | Item list, WEB-019 | Planned | Needs G12 (filters per game) |
| `/{game}/items/{item}/` | Item page, WEB-020 to WEB-023 | Planned | Needs G13 (variant selector from `IVariantAttributes.GetDimensions()`, omitted for one `standard` variant); the wear range of WEB-022 is Counter-Strike 2 only |
| `/{game}/items/{item}/{variant}/` | Variant page, WEB-024 | Planned | A game with one variant per item has no variant pages |
| `/{game}/cases/…`, `/{game}/collections/…` | WEB-026 to WEB-031 | Planned | Only for games with containers or collections (`containers`, `collections` rows) |
| `/{game}/movers/…` | WEB-032 | Planned | Needs G7 for a single-source game |
| `/{game}/updates/{update}/` | Content type `update` (`site/src/VirtualEconomyIndex.Worker/Jobs/ContentMetadataImportJob/ContentFileMapper.cs`) | Built (mapping) | Yes: the URL uses the file's `game` |
| `/{game}/tools/{tool}/` | `site/src/VirtualEconomyIndex.Web/Pages/Tools/` | Built per tool | Each tool is its own page file; a tool for another game is a new TLS task |
| `/{game}/all-items/` | `AllItemsPage` | Planned | Yes, by game |

Built parts that already work per game: titles and descriptions take the game as a token but their texts say "skin" and "exterior" (`site/src/VirtualEconomyIndex.Web/Resources/Seo/Patterns/PagePatternBuilder.resx`, `site/src/VirtualEconomyIndex.Web/Resources/Seo/Patterns/ImageAlternativeTextBuilder.resx`; gap G8); item images use one global mode, `Images:Mode` `SteamHotLink` (`site/src/VirtualEconomyIndex.Web/Configuration/Web.Images.json`; gap G14); a game without permitted images uses `Placeholder` once G14 makes the mode per game; the header game menu lists the entries of `NavigationArea.HeaderGameMenu` providers (`site/src/VirtualEconomyIndex.Web/Components/Navigation/NavigationArea.cs`), and no provider exists yet.

**Game-specific attribute records.** Every game has one record per table in `site/src/VirtualEconomyIndex.Domain/Catalogue/<GameName>/`, implementing the interfaces of `site/src/VirtualEconomyIndex.Domain/Catalogue/Attributes/`:

| Column | Interface | Counter-Strike 2 | Pilot |
|---|---|---|---|
| `items.attributes` | `IItemAttributes` (marker) | `CounterStrike2ItemAttributes` | `MagicTheGatheringCard` |
| `item_variants.attributes` | `IVariantAttributes` with `GetDimensions()` returning `VariantDimensionValue` (key, value, label, order); the variant selector is built from it | `CounterStrike2VariantAttributes` (exterior, StatTrak, Souvenir) | `MagicTheGatheringPrinting` (one dimension `finish`) |
| `containers.attributes` | `IContainerAttributes` (marker) | `CounterStrike2ContainerAttributes` | none |

Records use `namespace VirtualEconomyIndex.Domain.Catalogue;` (with `#pragma warning disable IDE0130`, as the built records do), are serialised with `GameAttributeSerializer`, and override equality when they hold a list (`MagicTheGatheringCard.Equals`), because the import compares old and new attributes to count "changed". Folders: `site/src/VirtualEconomyIndex.Domain/Catalogue/CounterStrike2/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/MagicTheGathering/`.

## 8. Index definition under `Indexes:Definitions`

**Built.** An index is configuration plus one selection rule. `IndexDefinitionOptions` (`site/src/VirtualEconomyIndex.Worker/Jobs/IndexCalculationJob/Contracts/IndexDefinitionOptions.cs`) binds `Indexes:Definitions:<IndexSlug>` with `Name`, `GameSlug`, `SelectionRule`, `ConstituentCount`, `Weighting`, `RebalanceDayOfMonth`, `BaseValue` (1000), `BaseDateUtc`, and the rule's own keys under `Rule`. `MarketplaceConfigurationSyncJob` creates the `indexes` row (a definition with an empty `BaseDateUtc` that is not `DirectValue` is skipped until the date is set; completion note of ING-015). `IndexCalculationJob` (`site/src/VirtualEconomyIndex.Worker/Jobs/IndexCalculationJob/IndexCalculationJob.cs`) values every index; the rebalance calls the `IIndexSelectionRule` (`site/src/VirtualEconomyIndex.Worker/Jobs/IndexCalculationJob/Contracts/IIndexSelectionRule.cs`) whose `SelectionRuleName` equals the definition's `SelectionRule`. Shared settings are in `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexCalculationJob.json` (`Indexes:MinimumCoveragePercent` 90, `DecimalPlaces` 2).

**Procedure.**

1. One fragment per game, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.<GameName>.json` (RuneScape's two games share `Worker.Indexes.RuneScape.json`, EXP-010), with the definitions of the "Decisions needed" table (slug `<game>-100`, name "VEI <short name> 100").
2. `BaseDateUtc` stays empty; a later one-line pull request sets it on the first day the full constituent set has 14 days of history (EXP-005 step 3). No value is published before.
3. `SelectionRule` names an existing rule class. The only planned rule, `VeiCs2100` (ING-037), selects Counter-Strike 2 classes (`WeaponSkin`, `Knife`, `Gloves`) and requires `MinimumMarketplaces` 3; the game tasks own only the fragment, so they have no rule to name. Gap G18.
4. A single-source game's index cannot meet `MinimumMarketplaces` 3 or the distribution gate `Distribution:QualityGate:MinimumLiveMarketplaces` 3 (gap G7), and an index in a game currency needs G4.

## 9. Content batch under `content/<game>/`

**Built.** `ContentMetadataImportJob` reads `content/**/*.md` (`Content:Directory`) and maps each file by its front matter `type`, not by its folder (`site/src/VirtualEconomyIndex.Worker/Jobs/ContentMetadataImportJob/ContentFileMapper.cs`): `article` and `guide` → `/learn/{slug}/`, `glossary` → `/glossary/{slug}/`, `methodology` → `/methodology/{slug}/`, `statistics` → `/statistics/{slug}/`, `update` → `/{game}/updates/{slug}/`; `tool` and `page` are skipped; any other type is invalid. The `game` field is required and stored as the page's game unless it is `all`; the code accepts any value.

**Procedure.**

1. Folder `content/<game>/`, named by the game slug, holding every file of the game's batch (rule E7; the tasks own content/rust/, content/mtg/ and so on, which do not exist yet). Copy each file from `content/_templates/` and follow `content/README.md`.
2. Front matter `game: <game>`; `author` and `reviewer` from `content/authors/`; `machine-assisted: true` for drafted text; `status: draft` until the review (PROD-7).
3. A standard batch (EXP-006 step 1): one hub introduction, one methodology page for the game's index, five articles, ten glossary terms. Slugs of articles, glossary terms and methodology pages are global (`/learn/…`, `/glossary/…`), so prefix a term that exists for another game with the game's words (for example `rust-skin-market` rather than `skin-market`).
4. Brand rules of `docs/08-data-sources-and-compliance.md` section 5: nominative use of game names, no publisher logos; the footer disclaimer covers the publisher.
5. A senior model reviews each batch in a separate pull request; acceptance is "`ContentMetadataImportJob` reads every file with no invalid entry".

**What does not work yet** (gap G10): `content/README.md` section 1 has no per-game folder and section 2 allows `game` to be only `cs2` or `all`; there is no content type for a hub introduction or a data-source text, so the hub.md of content/mtg/ that EXP-044 step 4 asks for would be imported as invalid; tools text maps to `/cs2/tools/{slug}/`.

## 10. Cohort release and its record

**Preconditions (rule E6).** The game's hub and item pages pass their data-quality rules: at least 30 days of history (our archive, backfilled history or both, PROD-5 as amended 2026-12-20) and, for a single-source game, the rule of `docs/02-product-specification.md` section 2.7 built by EXP-045 (planned); the content batch is merged; every "verify" point of the source record has an answer; display is allowed (`DisplayEnabled` true in the release task).

**Procedure as planned** (EXP-007, EXP-012, EXP-046; the jobs are planned: `IndexStateEvaluationJob` ING-040, `SitemapAssignmentJob` ING-042, cohort release ING-050, single-source step EXP-045):

1. Migration `Exp<NNN>Release<GameName>` (schema lock): `games.is_released` = 1 for the game; for a game with its own cohort, the cohort row's `status` and `opened_at_utc`. Test in `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Exp<NNN>Release<GameName>/`.
2. Configuration fragment of the release task: `Connectors:<ConnectorName>:DisplayEnabled` true; for a single-source game, its entry of `IndexationGate:SingleSourceGames:<game>` (EXP-045).
3. After the publish and the next runs of `IndexStateEvaluationJob`, `LinkGraphJob` and `SitemapAssignmentJob` in production (there is no staging, MIN-3), check the counts and write the record.
4. Entry order inside the game (search playbook section 2.4): hubs (game hub, category lists), then containers, then items by demand score (`DemandScoreJob`).

Which cohort the pages enter is not settled: POS-6 says each economy releases "in its own cohort", rule E6 says new games "enter the open cohort", and the cohort fill of ING-050 does not look at the game. Gap G6 and "Decisions needed".

**Release record template.** `docs/expansion/releases/<game-name-in-words>.md` (the names the tasks fix: `steam-community-market-games.md`, `runescape.md`, `guild-wars-2.md`, `second-vertical-pilot.md`, …):

```markdown
# Release: <game name> (`/<game>/`)

Task: EXP-<NNN>. Release date: <yyyy-MM-dd> (migration Exp<NNN>Release<GameName> published).

## Preconditions (rule E6)

| Condition | Evidence | Result |
|---|---|---|
| Source record complete, display allowed | `docs/expansion/sources/<source>.md`, verdict and date | <yes/no> |
| Owner permission where required | `docs/expansion/owner-permissions.md` row, date | <…> |
| Data-quality rule passes | <rule used: PROD-5 or the single-source rule of EXP-045>; pages passing by type on <date> | <…> |
| History | items with at least 30 days of `reference_price_daily` on <date> | <…> |
| Content batch merged | pull request <link>; review pull request <link> | <…> |
| Template gaps | none blocking in <gap list> | <…> |

## Cohort

- Cohort number: <n>; size limit: <n>; own cohort or shared: <…>.
- Sitemap file names: <for example `<game>-items-cohort-<nn>-1`>.
- Counts of cohorts 1 to 5 before and after the first job run: <table>.

## Pages after the first job run (<yyyy-MM-dd>)

| Page type | Hidden | NoIndex | Indexable |
|---|---|---|---|
| ItemList | | | |
| Item | | | |
| Variant | | | |
| Container | | | |
| Collection | | | |
| Index | | | |

## Checks on the live site

- `/<game>/` answers 200 and appears in the game menu: <yes/no, date>.
- Every price shows its source and age (DATA-3); attribution text and link present: <…>.
- No advertising slot, affiliate link or paid feature on pages built on a section 4 source (rule E3): <…>.
- Sitemap file listed in the sitemap index and holds only this game's URLs: <…>.

## Follow-up

- <Index base date to set on <date>; composite index rebalance note; anything else.>
```

## 11. Gaps

Everything the built code cannot yet do for a second game. G1 to G17 are the gaps of the readiness review (`docs/expansion/multi-game-readiness.md`), each restated with what changed since that review was written at commit `02adb75`; none of them is closed on `main`. G18 to G21 are new. Each is a proposed follow-up task for the workstream named; where a gap needs a design choice, the choice is left to the owner or the reviewer of that task (rule 3 of `CLAUDE.md`).

| Id | Workstream | Gap and state on `main` | Proposed follow-up task | Blocks |
|---|---|---|---|---|
| G1 | ING | One connector polls one game. Now built: `ConnectorPollingJob` uses `ConnectorPolling:DefaultGameSlug` (`cs2`) for every connector, one job `ConnectorPollingJob:<ConnectorName>`, one `Enabled`, one interval and one resume cursor per connector; `JobScheduleReader` (`site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleReader.cs`) takes everything after `ConnectorPollingJob:` as the connector name. Consequence for one-game sources such as Scryfall: their observations are matched by name against Counter-Strike 2 variants first and only then by mapping, so a card whose name equals a Counter-Strike 2 market hash name would be written to the Counter-Strike 2 variant | Per-game polling as proposed in the review: `Connectors:<ConnectorName>:Games:<GameSlug>` (`Enabled`, `PollingIntervalSeconds`, `SourceGameKey`), one job per connector and game, resume cursor per connector and game; plus a per-connector default game so a one-game connector matches only its own game | EXP-003, EXP-004; the pilot's correctness (name collision) |
| G2 | DAT and ING | `games.source_game_key` is one key per game; Waxpeer reads `csgo` from its own options | One task with G1 | EXP-003 |
| G3 | ING | Contract assumes market hash names. Interim rule now built and used by the pilot: the source's item name in `MarketHashName`, its identifier in `ExternalItemIdentifier`, matched through `marketplace_variant_mappings`. Still open: `ConnectorFetchContext` requests items only by name (`RequestedMarketHashNames`), and `ISourceHistoryClient.GetDailySeriesAsync` takes a market hash name | Allow an empty `MarketHashName` when `ExternalItemIdentifier` is set; add requested external identifiers to the fetch context and the history contract | EXP-028 (item list by identifier), history backfill of every expansion source |
| G4 | ING, DAT, WEB; owner decision first | Prices in a game currency are dropped as unconvertible (`ObservationChangeWriter`); URL-3 says prices in HTML are dollars | Owner amends URL-3 (see "Decisions needed"), then store, reference-price and display prices in the marketplace's quote currency | EXP-009, EXP-010, EXP-015, EXP-028, EXP-030, EXP-034 |
| G5 | ING and DAT | No game-neutral catalogue contract. Now built as option (a) of the review without its shared writer: `MagicTheGatheringCatalogueImportJob` repeats the upserts of rarities, categories, items, variants, slugs and mappings | Choose (a) one job per game with the shared upserts moved into one Data writer, or (b) a game-neutral snapshot contract that `CatalogueImportJob` selects per game; then build it. This guide's section 3 follows whatever is chosen | Every later game's catalogue task (duplication grows with each copy) |
| G6 | ING, SEO, EXP | Cohorts have no game; ING-050 (planned) fills the open cohort from every passing page; rule E6 contradicts POS-6; the numbering of game cohorts beyond the pilot's 90 is not fixed. New since the review: SEO-2 as amended on 2026-12-20 has no weekly schedule, while E6 still requires "the weekly indexation check allows it" | Correct rule E6 after the owner decides (see "Decisions needed"); ING-050 excludes pages of unreleased games and of games with their own cohort | Every release task |
| G7 | ING | Every threshold of movers, market capitalisation, index selection, variant and container gates and the distribution gate needs 2 or 3 marketplaces and is global | Per-game overrides next to `IndexationGate:SingleSourceGames:<game>` (EXP-045) | Index definitions and movers of every single-source game |
| G8 | SEO | Pattern texts say "skin", "Skins" and "every exterior" for every game (`PagePatternBuilder.resx`, `ImageAlternativeTextBuilder.resx`) | Item-noun tokens per game; a description without exterior for one-variant items | EXP-044 (its smoke test forbids "exterior") |
| G9 | WEB | No game configuration section is specified; `Ingestion.Game.<GameName>.json` is named by the game tasks but has no keys and no reader | Specify a section `Games:<GameSlug>` (item noun, category order, which hub sections appear, where the hub introduction comes from), ship the Counter-Strike 2 fragment with WEB-017, and fix the fragment's file name and project | EXP-004, EXP-010, EXP-029, EXP-044 step 3 |
| G10 | CNT and WEB | `content/README.md` allows `game` `cs2` or `all` and has no per-game folder; no type for a hub introduction or a data-source text; tool text maps to `/cs2/tools/…`. The importer itself accepts any `game` and maps by type | Amend `content/README.md`; add the two types to `ContentFileMapper` and to the hub's reader | EXP-044 step 4, every content batch |
| G11 | EXP | EXP-044 and EXP-046 expect sitemap file `items-cohort-90-…`; ING-042 builds `{game}-items-cohort-…` | Correct the two task texts | EXP-044, EXP-046 |
| G12 | WEB | Planned list filters decide by category path only | `AppliesTo` also receives the game slug (WEB-019 text) | EXP-044 smoke test |
| G13 | WEB | WEB-008 calls `ToolCatalogue.GetTools("cs2")`; WEB-020's selector is specified by its Counter-Strike 2 example | Read the game from configuration; build the selector from `GetDimensions()` and omit it for one `standard` variant | EXP-044 |
| G14 | WEB and DES | One global image mode and host (`Web.Images.json`) | `Images:Games:<GameSlug>:Mode` and base address, falling back to the global keys | The first game with images from another host |
| G15 | DAT and TLS | Steam fee default as a constant (`site/src/VirtualEconomyIndex.Domain/Calculators/SteamMarketFee/SteamMarketFeeRates.cs`); fees per marketplace, not per game | `Marketplaces:<Name>:Fees:Games:<GameSlug>` override | Steam games' tools (EXP-004 onward) |
| G16 | DAT | `marketplace_variant_mappings` is keyed by marketplace and external identifier, without game | State "one identifier space per marketplace" in the data model, or add the game when a multi-game identifier source appears | none today |
| G17 | DAT | The sample data set has one game (`site/src/VirtualEconomyIndex.Data/Seeding/SampleData/`) | Add a second, unreleased single-source game | Multi-game tests of every later task |
| G18 | ING | The only planned selection rule, `VeiCs2100` (ING-037), names Counter-Strike 2 item classes and requires 3 marketplaces; game index tasks (EXP-005, EXP-010 step 3, EXP-029 step 2) own only a configuration fragment, so they have no rule to name | A game-neutral rule whose item classes, minimum marketplaces, value basis (listed capitalisation or traded value) and thresholds come from the definition's `Rule` section; or give each game's index task a rule class among its owned paths | EXP-005, EXP-010, EXP-026, EXP-029, EXP-031, EXP-035 |
| G19 | EXP | EXP-004 acceptance "With sample data, `/rust/` returns the hub with `noindex`" while `is_released` is 0; the built route constraint answers 404 for an unreleased game, and EXP-044's acceptance expects that 404 | Correct EXP-004 to the built rule: 404 until release; the smoke test releases the game in its own test database, as EXP-044 step 5 does | EXP-004 |
| G20 | FND | Only `Configuration/*.json` is copied to the output (`site/Directory.Build.targets`), so data files a game ships with its code are missing at run time (pilot `pilot-cards.json`; `ContainerRarityOdds.json` since ING-005) | One copy rule for data files of jobs and catalogue sources, or one `<Content Include>` line per file in the project files (each project file is outside the game tasks' owned paths) | EXP-043 follow-up (pilot import), ING-021 odds step |
| G21 | ING | `ConnectorPollingJob` requests the item list (`RequiresItemList`) and the variant match index of the default game only; an item-list source of another game would receive Counter-Strike 2 names | Part of G1 | EXP-028, any item-list source |

## Decisions needed

The owner confirms or decides these in the pull request of this guide. None of them is decided here.

**1. Game slugs (rule E5).** Confirm, before the first release task of each game, after which they never change:

| Game | Slug | Game name for code | Economy type |
|---|---|---|---|
| Rust | `rust` | `Rust` | `SteamCommunityMarket` |
| Dota 2 | `dota2` | `Dota2` | `SteamCommunityMarket` |
| Team Fortress 2 | `tf2` | `TeamFortress2` | `SteamCommunityMarket` |
| Old School RuneScape | `osrs` | `OldSchoolRuneScape` | `InGameExchange` |
| RuneScape 3 | `rs3` | `RuneScape3` | `InGameExchange` |
| EVE Online | `eve` | `EveOnline` | `InGameExchange` |
| Guild Wars 2 | `gw2` | `GuildWars2` | `InGameExchange` |
| Final Fantasy XIV | `ffxiv` | `FinalFantasy14` | `InGameExchange` |
| Path of Exile | `poe` | `PathOfExile` | `InGameExchange` |
| Path of Exile 2 | `poe2` | `PathOfExile2` | `InGameExchange` |
| Warframe | `warframe` | `Warframe` | `InGameExchange` |
| Magic: The Gathering | `mtg` | `MagicTheGathering` | `TradingCards` |
| Pokémon cards | `pokemon` | `PokemonCards` | `TradingCards` |

The game names for code are those the task file already uses in owned paths. The economy types are those the game tasks give (EXP-004, EXP-010, EXP-029, EXP-044); EVE Online, Final Fantasy XIV, Path of Exile and Warframe are listed as `InGameExchange` because their sources are in-game markets (`docs/08-data-sources-and-compliance.md` section 4), which their game tasks should confirm.

**2. Index slugs and names of `docs/tasks/EXP-expansion.md`.** Confirm:

| Slug | Name | Task | Note |
|---|---|---|---|
| `rust-100` | VEI Rust 100 | EXP-005 | Renamed to a 50 if fewer than 100 items qualify (EXP-005 step 4) |
| `dota2-100` | VEI Dota 2 100 | EXP-005 | same |
| `tf2-100` | VEI TF2 100 | EXP-005 | same |
| `osrs-100` | VEI OSRS 100 | EXP-010 | In game gold: needs decision 4 |
| `rs3-100` | VEI RS3 100 | EXP-010 | same |
| `eve-100` | VEI EVE 100 | EXP-026 | same (ISK) |
| `gw2-100` | VEI GW2 100 | EXP-029 | same (gold) |
| `ffxiv-100` | VEI FFXIV 100 | EXP-031 | same (gil) |
| `poe-currency` | VEI PoE Currency Index | EXP-033 | A currency basket, not a top-100 |
| `warframe-100` | VEI Warframe 100 | EXP-035 | same (platinum) |
| `mtg-100` | VEI MTG 100 | EXP-037 | After gate B; not in the pilot |
| `pokemon-100` | VEI Pokémon 100 | EXP-039 | |
| `composite` | VEI Composite | EXP-018 | Cross-game |

**3. Eligibility of single-source games (amendment of PROD-5).** PROD-5 requires at least 3 marketplaces with a current price for an item or variant page to be eligible for the index; every POS-6 economy after the Steam games has one source. The product specification section 2.7 and `docs/08-data-sources-and-compliance.md` section 4.1 state a rule (30 days of history and a current price from the one official source), and EXP-045 builds it for item pages, but `docs/01-decisions.md` does not state it, and EXP-010 step 4 stops until it does. Proposed amendment: add the single-source rule to PROD-5, and state whether it also applies to the thresholds of gap G7 (movers, market capitalisation, index selection, distribution gate) and to "current" for a source that publishes once a day (EXP-041, "Points for the owner").

**4. Prices in game currencies (amendment of URL-3).** URL-3 says prices in HTML and structured data are in United States dollars. The RuneScape, Guild Wars 2, EVE Online, Final Fantasy XIV and Warframe sources quote coins, gold, ISK, gil or platinum, and no permitted source gives a real-money rate for most of them (`docs/08-data-sources-and-compliance.md` section 4.1, Old School RuneScape point 5). Decide whether pages of an `InGameExchange` game show prices in the game's currency, and how structured data states them (gap G4).

**5. Which cohort a new game enters.** POS-6 says each economy releases "in its own cohort"; rule E6 says new games "enter the open cohort" and requires "the weekly indexation check", which SEO-2 as amended on 2026-12-20 no longer has. Decide own cohort or shared cohort, the numbering of game cohorts (the pilot uses 90, outside SEO-2's sequence), and whether game cohorts count toward the sizes of SEO-2; then rule E6 is corrected (gap G6).

**6. Catalogue import per game (gap G5).** Choose one job per game with a shared Data writer, or one game-neutral catalogue contract selected by `CatalogueImportJob`. This is a design choice for workstreams ING and DAT, listed here because it changes section 3 of this guide and every later catalogue task.
