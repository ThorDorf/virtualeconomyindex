# Data model

Date: 2026-12-16. Database: MySQL 8.4, InnoDB, database `virtualeconomyindex`, character set `utf8mb4`, collation `utf8mb4_0900_ai_ci` (TECH-3). This document agrees with `docs/01-decisions.md`; the architecture is in `docs/06-architecture.md`.

## 0. Conventions

- **Names.** Tables are plural `snake_case`; columns are `snake_case`; no abbreviations (TECH-14). C# properties are PascalCase (`ObservedAtUtc`); one convention in `VirtualEconomyIndexDbContext.OnModelCreating` converts every table and column name to `snake_case`, so no package and no per-column mapping is needed. The key property is named `Identifier`.
- **Identifiers.** Signed `SMALLINT`, `INT` or `BIGINT` with `AUTO_INCREMENT` (signed types avoid provider differences). Unless a table states another primary key, it has `identifier` as primary key and `created_at_utc DATETIME(0) NOT NULL`; these two columns are not repeated below.
- **Time.** `DATETIME(0)` in Coordinated Universal Time, suffix `_utc`; calendar days are `DATE` in Coordinated Universal Time.
- **Money.** `DECIMAL(18,4)`. Prices are in United States dollars for every launch marketplace. For a later marketplace that quotes in a game currency, prices are in `marketplaces.quote_currency_identifier`.
- **Enumerations.** Stored as the C# enumeration name in `VARCHAR(32)`.
- **Booleans.** `TINYINT(1)`, prefix `is_`, `has_`, `allows_` or `passes_`.
- **Exact-match text** (market hash names, slugs, paths, hashes) uses column collation `utf8mb4_0900_bin`.
- **Multiple games (URL-1, POS-6).** Shared tables hold only concepts every economy has. Game-specific attributes live in a **JSON column `attributes`** on `games`, `items`, `item_variants` and `containers`, with one documented C# record per game and table (`Domain/Catalogue/<GameName>/`). There is no typed attribute table. Rule: SQL never filters or sorts on JSON at request time; anything a list must filter on is a shared column (`rarity_identifier`, `category_identifier`, `item_class_identifier`) or the category tree. For Counter-Strike 2, `item_variants.attributes` is `{"exterior":"FieldTested","isStatTrak":true,"isSouvenir":false}` and `items.attributes` is `{"weaponName":"AK-47","finishName":"Redline","minimumFloat":0.1,"maximumFloat":0.7}`.
- **Foreign keys** are declared everywhere except on the high-volume price tables of section 3 (`price_observations`, `price_rollups_hourly`, `price_rollups_daily`, `reference_price_hourly`), whose integrity the ingestion pipeline enforces; leaving them out keeps bulk inserts and batched deletes cheap and keeps partitioning possible later. User-owned tables cascade on user deletion; catalogue references restrict.

## 1. Entity overview

```
games ─┬─ item_classes ─┐
       ├─ item_categories (tree by path) ─┐
       ├─ rarities ─────────────────────┐ │
       └─ items ◄───────────────────────┴─┴── collection_items ── collections
            │  └─ containers ── container_contents, container_rarity_odds, container_valuation_daily
            └─ item_variants ── marketplace_variant_mappings ── marketplaces
                 │
                 ├─ marketplace_listing_summaries (latest, per marketplace)
                 ├─ price_observations ─► price_rollups_hourly ─► price_rollups_daily
                 ├─ reference_prices (latest) ─► reference_price_hourly, reference_price_daily
                 ├─ index_constituents ── indexes ── index_values
                 ├─ movers_snapshots, market_capitalisation_snapshots
                 └─ watchlist_items, alerts, portfolio_holdings ── users

currencies ── exchange_rates
slugs, url_redirects, page_index_states ── release_cohorts, search_documents, content_pages
page_index_states ── internal_links, link_graph_reports, indexation_checks; crawler_hits_daily
games ── game_updates ── game_update_entities
users ── user_external_logins, magic_link_tokens, notification_channels, watchlists ── watchlist_items,
         alerts ── alert_notification_channels, alert_events, notification_throttle_counters,
         portfolios ── portfolio_holdings, portfolio_valuation_daily, inventory_imports,
         newsletter_subscriptions, subscriptions, entitlements, export_usage_counters,
         api_keys ── api_usage_counters
notification_outbox, billing_webhook_events, affiliate_clicks, account_deletions
distribution_posts, operational_flags, distribution_settings
bot_installations, bot_channel_subscriptions, bot_watches, newsletter_issues
visit_counters, growth_indicator_snapshots
validation_event_counts, validation_sign_ups
job_runs, job_state, application_log, connector_health, cache_invalidation_events
```

## 2. Tables

"UQ" is a unique key, "IX" an index, "FK" a foreign key to the table named by the column (`game_identifier` → `games`).

### 2.1 Catalogue

**`games`** (`identifier SMALLINT`). UQ `slug`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `slug` | `VARCHAR(32)` | no | URL segment, for example `cs2` |
| `name`, `short_name` | `VARCHAR(100)`, `VARCHAR(32)` | no | Display names |
| `source_game_key` | `VARCHAR(32)` | yes | Key at the sources, for example Steam application `730` |
| `economy_type` | `VARCHAR(32)` | no | `SteamCommunityMarket`, `InGameExchange`, `TradingCards` |
| `native_currency_identifier` | `SMALLINT` | yes | FK `currencies`; game currency, when there is one |
| `is_released` | `TINYINT(1)` | no | Visible on the site |
| `sort_order` | `SMALLINT` | no | |
| `attributes` | `JSON` | yes | Game-specific settings |

**`item_classes`** (`identifier SMALLINT`). UQ `(game_identifier, class_key)`. Drives the page template.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `game_identifier` | `SMALLINT` | no | FK |
| `class_key` | `VARCHAR(32)` | no | `WeaponSkin`, `Knife`, `Gloves`, `Sticker`, `Agent`, `Charm`, `Container`, `Key`, `Patch`, `MusicKit`, `Graffiti`, `Other` |
| `name`, `plural_name` | `VARCHAR(100)` | no | |
| `template_name` | `VARCHAR(32)` | no | `Item` or `Container` |
| `sort_order` | `SMALLINT` | no | |

**`item_categories`** (`identifier INT`). UQ `(game_identifier, path)`. The URL tree `/cs2/{category}/{subcategory}/`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `game_identifier` | `SMALLINT` | no | FK |
| `parent_category_identifier` | `INT` | yes | FK self; null at the top level |
| `item_class_identifier` | `SMALLINT` | yes | FK; set when all items share a class |
| `path` | `VARCHAR(161)` | no | `rifles` or `rifles/ak-47`; depth at most 2 |
| `slug` | `VARCHAR(80)` | no | Last segment of `path` |
| `name` | `VARCHAR(100)` | no | |
| `item_count` | `INT` | no | Maintained by the catalogue import |
| `sort_order` | `SMALLINT` | no | |

**`rarities`** (`identifier SMALLINT`). UQ `(game_identifier, rarity_key)`. Columns: `game_identifier SMALLINT` FK; `rarity_key VARCHAR(32)`; `name VARCHAR(100)`; `colour_hex CHAR(7)`; `sort_order SMALLINT`. All not null.

**`items`** (`identifier INT`). UQ `(game_identifier, source_key)`, UQ `(game_identifier, slug)`. IX `(category_identifier)`, `(item_class_identifier)`, `(rarity_identifier)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `game_identifier` | `SMALLINT` | no | FK |
| `item_class_identifier` | `SMALLINT` | no | FK |
| `category_identifier` | `INT` | yes | FK; deepest category |
| `rarity_identifier` | `SMALLINT` | yes | FK |
| `source_key` | `VARCHAR(100)` | no | Stable key from the catalogue source |
| `name` | `VARCHAR(200)` | no | For example `AK-47 \| Redline` |
| `slug` | `VARCHAR(80)` | no | Section 4 |
| `description` | `TEXT` | yes | |
| `image_source_url` | `VARCHAR(500)` | yes | Original image address |
| `image_file_name` | `VARCHAR(120)` | yes | Our stored copy, when mirrored |
| `released_on` | `DATE` | yes | |
| `status` | `VARCHAR(32)` | no | `Active`, `Discontinued`, `Untradable` (page is kept, URL-5) |
| `default_variant_identifier` | `INT` | yes | FK `item_variants`; used for list prices |
| `attributes` | `JSON` | yes | Game-specific |
| `updated_at_utc` | `DATETIME(0)` | no | |

**`item_variants`** (`identifier INT`). UQ `(item_identifier, slug)`, UQ `(game_identifier, market_hash_name)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `item_identifier` | `INT` | no | FK |
| `game_identifier` | `SMALLINT` | no | FK; copied from the item for the unique key |
| `market_hash_name` | `VARCHAR(255)` binary collation | yes | Steam market hash name; null for games without one |
| `slug` | `VARCHAR(80)` | no | For example `stattrak-field-tested`; `standard` when the item has one variant |
| `label` | `VARCHAR(100)` | no | For example `StatTrak Field-Tested` |
| `sort_order` | `SMALLINT` | no | Order on the item page |
| `estimated_supply` | `BIGINT` | yes | Units in existence. Verify a permitted source; null until then |
| `supply_source` | `VARCHAR(100)` | yes | |
| `status` | `VARCHAR(32)` | no | As `items.status` |
| `attributes` | `JSON` | yes | Exterior, StatTrak, Souvenir for Counter-Strike 2 |

Finish phases that share one market hash name (Doppler phases) are not separate variants at launch.

**`marketplace_variant_mappings`**. Primary key `(marketplace_identifier, external_item_identifier)`. IX `(variant_identifier)`. Columns: `marketplace_identifier SMALLINT` FK; `external_item_identifier VARCHAR(100)` binary collation; `variant_identifier INT` FK. For sources that do not use market hash names.

**`containers`** (`identifier INT`). UQ `(item_identifier)`. Columns: `item_identifier INT` FK (the tradable case item); `container_type VARCHAR(32)` (`Case`, `Capsule`, `Package`, `Terminal`); `key_item_identifier INT` null, FK `items`; `attributes JSON` null (for Counter-Strike 2: StatTrak chance, exterior distribution).

**`container_contents`**. Primary key `(container_identifier, item_identifier)`. Columns: both FK; `rarity_identifier SMALLINT` null FK; `is_special_item TINYINT(1)` (knives, gloves); `drop_probability DECIMAL(12,10)` null (explicit per-item odds, when published).

**`container_rarity_odds`**. Primary key `(container_identifier, rarity_identifier)`. Columns: `probability DECIMAL(12,10)`; `source_url VARCHAR(500)`. An item's chance is its rarity's probability divided by the number of items of that rarity, unless `drop_probability` is set.

**`container_valuation_daily`**. Primary key `(container_identifier, valuation_date)`. Columns: `expected_value DECIMAL(18,4)`; `opening_cost DECIMAL(18,4)` (container plus key); `return_ratio DECIMAL(8,4)`; `priced_content_share DECIMAL(5,4)`; `calculated_at_utc`.

**`collections`** (`identifier INT`). UQ `(game_identifier, source_key)`, UQ `(game_identifier, slug)`. Columns: `game_identifier`; `source_key VARCHAR(100)`; `name VARCHAR(200)`; `slug VARCHAR(80)`; `image_source_url VARCHAR(500)` null; `released_on DATE` null.

**`collection_items`**. Primary key `(collection_identifier, item_identifier)`; IX `(item_identifier)`.

### 2.2 Marketplaces and prices

**`marketplaces`** (`identifier SMALLINT`). UQ `connector_name`, UQ `slug`. Rows are upserted from configuration by `MarketplaceConfigurationSyncJob`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `connector_name` | `VARCHAR(50)` | no | Equals `Connectors:<Name>` and `Marketplaces:<Name>`; **fees are read from `Marketplaces:<Name>:Fees`**, not stored here |
| `slug`, `name`, `website_url` | `VARCHAR(80)`, `VARCHAR(100)`, `VARCHAR(255)` | no | |
| `marketplace_type` | `VARCHAR(32)` | no | `PeerToPeer`, `OperatorStock`, `CommunityMarket`, `InGameExchange`, `PriceAggregator` (a source that publishes prices of other marketplaces, for example Scryfall in the pilot of POS-6) |
| `quote_currency_identifier` | `SMALLINT` | no | FK `currencies` |
| `is_enabled` | `TINYINT(1)` | no | Polling on |
| `is_displayed` | `TINYINT(1)` | no | Shown on pages and API |
| `includes_in_reference_price` | `TINYINT(1)` | no | |
| `allows_api_redistribution` | `TINYINT(1)` | no | Default 0 (DATA-5) |
| `permission_status` | `VARCHAR(32)` | no | `NotAsked`, `Asked`, `Granted`, `Refused` (DATA-6) |
| `sort_order` | `SMALLINT` | no | Tie-break only; never ranks prices (MON-5) |

**`marketplace_listing_summaries`**. Primary key `(variant_identifier, marketplace_identifier)`. IX `(marketplace_identifier, last_seen_at_utc)`, `(last_changed_at_utc)`. The latest state per series; the only price table page queries read for "now".

| Column | Type | Null | Meaning |
|---|---|---|---|
| `lowest_price` | `DECIMAL(18,4)` | yes | Lowest ask; null when not listed |
| `quantity` | `INT` | yes | Listings available |
| `median_price`, `highest_buy_order_price` | `DECIMAL(18,4)` | yes | When the source gives them |
| `sales_count_last_24_hours` | `INT` | yes | |
| `listing_url` | `VARCHAR(500)` | yes | Deep link |
| `last_changed_at_utc` | `DATETIME(0)` | no | Last price or quantity change |
| `last_seen_at_utc` | `DATETIME(0)` | no | Last poll that contained the variant (DATA-3) |
| `reported_at_utc` | `DATETIME(0)` | yes | When a player saw the price, for sources whose prices are uploaded by players; pages show this time instead of `last_seen_at_utc`, and a price reported longer ago than `Freshness:ReportExpiredAfterMinutes` is not shown |

**`price_observations`** — plain InnoDB table, not partitioned (TECH-3; section 3). Primary key `(variant_identifier, marketplace_identifier, observed_at_utc)`; IX `(observed_at_utc)`, used by the retention delete. No `identifier`, no `created_at_utc`, no foreign keys.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `variant_identifier` | `INT` | no | |
| `marketplace_identifier` | `SMALLINT` | no | |
| `observed_at_utc` | `DATETIME(0)` | no | |
| `price` | `DECIMAL(18,4)` | yes | Null = no longer listed |
| `quantity` | `INT` | yes | |

**`price_rollups_hourly`** — plain InnoDB table, not partitioned. Primary key `(variant_identifier, marketplace_identifier, bucket_start_utc)`; IX `(bucket_start_utc)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `bucket_start_utc` | `DATETIME(0)` | no | Start of the hour |
| `open_price`, `high_price`, `low_price` | `DECIMAL(18,4)` | yes | From priced observations in the bucket; null when none |
| `close_price` | `DECIMAL(18,4)` | yes | Last observation; null when it was a delisting |
| `close_quantity` | `INT` | yes | |
| `observation_count` | `SMALLINT` | no | |

**`price_rollups_daily`** — plain InnoDB table, not partitioned. Same columns with `bucket_date DATE` in place of `bucket_start_utc`. Primary key `(variant_identifier, marketplace_identifier, bucket_date)`; IX `(bucket_date)`.

**`reference_prices`**. Primary key `(variant_identifier)`. One neutral price per variant (rule in architecture section 8, `ReferencePrice:*`).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `price` | `DECIMAL(18,4)` | yes | Median of eligible lowest asks: marketplaces with a current price (observed within `Freshness:StaleAfterMinutes`, PROD-5), the Steam Community Market included whenever its connector is enabled for display (PROD-2), after asks more than `ReferencePrice:OutlierFactor` (2) times away from the median are excluded (PROD-4). Recalculated every 5 minutes (PROD-3) |
| `lowest_price`, `highest_price` | `DECIMAL(18,4)` | yes | Cheapest and dearest marketplace |
| `lowest_marketplace_identifier` | `SMALLINT` | yes | FK |
| `marketplace_count` | `TINYINT` | no | Sources used |
| `spread_percent` | `DECIMAL(9,4)` | yes | `(lowest ask − highest bid) ÷ lowest ask × 100`; null when no bid exists (product specification section 4) |
| `total_quantity` | `INT` | no | Sum over marketplaces |
| `listed_value` | `DECIMAL(20,4)` | no | Sum of price × quantity |
| `change_percent_24_hours`, `change_percent_7_days`, `change_percent_30_days` | `DECIMAL(9,4)` | yes | Against history |
| `liquidity_score` | `TINYINT` | yes | 0 to 100; methodology page defines it |
| `price_changed_at_utc`, `calculated_at_utc` | `DATETIME(0)` | no | |

**`reference_price_hourly`** — plain InnoDB table, not partitioned. Primary key `(variant_identifier, bucket_start_utc)`; IX `(bucket_start_utc)`, used by the retention delete. Columns: `price DECIMAL(18,4)` null; `marketplace_count TINYINT`; `total_quantity INT`. Written only when the price changed in the hour.

**`reference_price_daily`**. Primary key `(variant_identifier, price_date)`; IX `(price_date)`. Columns: `open_price`, `high_price`, `low_price`, `close_price DECIMAL(18,4)` null; `marketplace_count TINYINT`; `total_quantity INT`; `listed_value DECIMAL(20,4)`. One row per variant per day with a price (carried forward when unchanged, so history charts and indexes need no gap filling).

**`currencies`** (`identifier SMALLINT`). UQ `code`. Columns: `code VARCHAR(10)`; `name VARCHAR(100)`; `symbol VARCHAR(8)`; `currency_type VARCHAR(32)` (`Fiat`, `GameCurrency`); `decimal_places TINYINT`; `game_identifier SMALLINT` null FK; `is_selectable TINYINT(1)` (shown in the currency selector, URL-3); `sort_order SMALLINT`.

**`exchange_rates`**. Primary key `(currency_identifier, rate_date)`. Columns: `units_per_united_states_dollar DECIMAL(18,8)`; `source_name VARCHAR(50)` (`EuropeanCentralBank`, DATA-7); `imported_at_utc`. The European Central Bank quotes against the euro; the import job divides by the dollar rate.

### 2.3 Indexes, movers, capitalisation

**`indexes`** (`identifier SMALLINT`). UQ `slug`, UQ `configuration_key`. Rows are upserted from `Indexes:Definitions`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `slug`, `name` | `VARCHAR(80)`, `VARCHAR(100)` | no | For example `cs2-100`, `VEI CS2 100` (POS-3; slugs in product specification section 3.14) |
| `configuration_key` | `VARCHAR(80)` | no | Key under `Indexes:Definitions` |
| `game_identifier` | `SMALLINT` | yes | FK; null for a composite index |
| `base_value`, `base_date` | `DECIMAL(18,4)`, `DATE` | no | 1,000 on the base date (PROD-3) |
| `divisor` | `DECIMAL(30,10)` | no | Adjusted at each rebalance so the value is continuous |
| `current_value`, `previous_close_value` | `DECIMAL(18,4)` | yes | |
| `current_value_at_utc` | `DATETIME(0)` | yes | |
| `status` | `VARCHAR(32)` | no | `Draft`, `Live`, `Retired` |

**`index_constituents`**. Primary key `(index_identifier, effective_from_date, variant_identifier)`; IX `(index_identifier, effective_to_date)`. Columns: `effective_to_date DATE` null (null = current); `units DECIMAL(24,10)` (multiplier applied to the price); `weight DECIMAL(12,10)` (share at rebalance); `position SMALLINT`.

**`index_values`**. Primary key `(index_identifier, granularity, period_start_utc)`. Columns: `granularity VARCHAR(16)` (`Hourly`, `Daily`; index values are calculated hourly and closed daily at 00:00 Coordinated Universal Time, PROD-3); `period_start_utc DATETIME(0)`; `value DECIMAL(18,4)` (rounded to two decimals before it is stored, PROD-3); `open_value`, `high_value`, `low_value DECIMAL(18,4)` null (daily rows); `coverage_percent DECIMAL(5,2)`; `constituent_count SMALLINT`; `is_final TINYINT(1)` (the daily close; a daily row with `is_final = 0` is a provisional close held by the quality gate of `Distribution:QualityGate:*`). `Hourly` rows are kept 90 days; `Daily` rows forever.

**`movers_snapshots`** (`identifier BIGINT`). UQ `(game_identifier, window_key, direction, position)`. Only the latest snapshot exists. Columns: `game_identifier`; `window_key VARCHAR(8)` (`24-hours`, `7-days`, `30-days`; TECH-14); `direction VARCHAR(8)` (`Gainers`, `Losers`); `position SMALLINT`; `variant_identifier INT` FK; `price`, `previous_price DECIMAL(18,4)`; `change_percent DECIMAL(9,4)`; `calculated_at_utc`.

**`market_capitalisation_snapshots`**. Primary key `(scope_type, scope_identifier, snapshot_at_utc)`. Columns: `scope_type VARCHAR(16)` (`Game`, `ItemClass`, `Category`); `scope_identifier INT`; `snapshot_at_utc`; `is_daily_close TINYINT(1)`; `listed_value DECIMAL(22,4)`; `estimated_capitalisation DECIMAL(22,4)` null (needs `estimated_supply`); `variant_count`, `priced_variant_count INT`. Hourly rows are kept 90 days; daily closes forever.

### 2.4 URLs, indexation, search, content

**`slugs`** (`identifier INT`). UQ `(scope_key, slug)`; IX `(entity_type, entity_identifier)`. Registry of every slug ever issued. Columns: `scope_key VARCHAR(120)` (for example `game:1:item`, `item:5321:variant`, `global:marketplace`); `slug VARCHAR(80)`; `entity_type VARCHAR(32)`; `entity_identifier INT`; `is_current TINYINT(1)`.

**`url_redirects`** (`identifier INT`). UQ `from_path`. Columns: `from_path VARCHAR(255)` binary collation; `to_path VARCHAR(255)` null; `status_code SMALLINT` (301, or 410 with null target); `reason VARCHAR(200)`.

**`release_cohorts`** (`identifier SMALLINT`). UQ `cohort_number`. Columns: `cohort_number SMALLINT`; `size_limit INT`; `status VARCHAR(32)` (`Planned`, `Open`, `Closed`); `opened_at_utc` null; `page_count`, `indexed_page_count INT`; `indexed_share DECIMAL(5,4)`; `share_checked_at_utc` null.

**`page_index_states`** (`identifier INT`). UQ `url_path`; IX `(page_type, entity_identifier)`, `(state, sitemap_file_name)`, `(cohort_identifier, search_engine_is_indexed)`. One row per programmatic or editorial page (SEO-2).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `page_type` | `VARCHAR(32)` | no | `Item`, `Variant`, `Container`, `Collection`, `ItemList`, `Marketplace`, `MarketplaceComparison`, `Index`, `Movers`, `Statistics`, `Update`, `Content`, `Tool`, `Static` |
| `game_identifier` | `SMALLINT` | yes | FK |
| `entity_identifier` | `INT` | yes | Row in the table of that page type |
| `url_path` | `VARCHAR(255)` binary | no | With leading and trailing slash |
| `state` | `VARCHAR(16)` | no | `Hidden`, `NoIndex`, `Indexable` |
| `passes_data_quality` | `TINYINT(1)` | no | Rule for the type passed (SEO-1) |
| `data_quality_reason` | `VARCHAR(200)` | yes | Why it failed |
| `release_priority` | `INT` | no | Higher first when a cohort fills. Written by `DemandScoreJob`: the entry tier of the page type (search playbook section 2.4: hubs, containers and collections before items) × 1,000,000 + `demand_score` × 1,000,000 |
| `demand_score` | `DECIMAL(7,6)` | yes | 0 to 1; weights in `DemandScore:Weights:*` (search playbook section 2.4). Null for page types without one |
| `demand_score_calculated_at_utc` | `DATETIME(0)` | yes | |
| `game_update_identifier` | `INT` | yes | FK `game_updates`; set when the page entered under the release-day exception (at most `IndexationGate:MaximumReleaseDayPages`, 60, per update) |
| `cohort_identifier` | `SMALLINT` | yes | FK; set when released |
| `released_at_utc` | `DATETIME(0)` | yes | |
| `sitemap_file_name` | `VARCHAR(120)` | yes | Stable once set (SEO-5) |
| `content_changed_at_utc` | `DATETIME(0)` | no | Sitemap `lastmod`; at most one change per day for price pages |
| `index_now_submitted_at_utc` | `DATETIME(0)` | yes | |
| `search_engine_coverage_state` | `VARCHAR(64)` | yes | From Search Console |
| `search_engine_is_indexed` | `TINYINT(1)` | yes | |
| `search_engine_checked_at_utc` | `DATETIME(0)` | yes | |
| `search_engine_first_indexed_at_utc` | `DATETIME(0)` | yes | First check that reported the page as indexed |
| `search_impressions_last_90_days`, `search_impressions_last_180_days`, `search_clicks_last_180_days` | `INT` | yes | From the Search Console Search Analytics API, written by `IndexationWeeklyCheckJob`; inputs of the pruning rules |
| `search_performance_imported_at_utc` | `DATETIME(0)` | yes | |
| `inbound_link_count` | `INT` | yes | Links from `Indexable` pages, written by `LinkGraphJob` |
| `click_depth` | `TINYINT` | yes | Clicks from the home page; null when unreachable |
| `links_checked_at_utc` | `DATETIME(0)` | yes | |
| `last_crawled_at_utc` | `DATETIME(0)` | yes | Last verified Googlebot request, written by the crawler hit recorder through `ICrawlerHitWriter` (architecture section 9.7; decision SEO-8); it only moves forward |
| `data_quality_failed_since_date` | `DATE` | yes | First day of the current run of failed data-quality checks; null while passing |
| `pruned_at_utc` | `DATETIME(0)` | yes | Set by `PagePruningJob`; while set the state is `NoIndex` |
| `prune_reason` | `VARCHAR(32)` | yes | `FailedDataQuality`, `NotIndexedWithoutImpressions`, `IndexedWithoutClicks` (search playbook section 2.7) |

State rule: `Hidden` when the entity has never had a price; `Indexable` when `passes_data_quality = 1` and `cohort_identifier` refers to a cohort that is `Open` or `Closed`; otherwise `NoIndex`. Editorial and static pages are `Indexable` on publication; they are the ungated cohort 0 of SEO-2, stored with a null `cohort_identifier`. Release-day pages (at most 60 per release) join the currently open cohort without counting toward its `size_limit`. A page with `pruned_at_utc` set is `NoIndex` whatever the other columns say; it keeps its URL and re-enters only by a deliberate release into a later cohort, which clears the column. A page is not made `Indexable` while its `inbound_link_count` is below `LinkGraph:MinimumInboundLinks` (5).

**`search_documents`** (`identifier INT`). UQ `(document_type, entity_identifier)`; `FULLTEXT (title, search_text) WITH PARSER ngram`; IX `(title)` for prefix matching (TECH-10). Columns: `document_type VARCHAR(32)` (`Item`, `Container`, `Collection`, `Marketplace`, `Index`, `Content`, `Game`, `ItemList`); `entity_identifier INT`; `game_identifier SMALLINT` null; `title VARCHAR(200)`; `search_text VARCHAR(1000)` (aliases, category, weapon names); `url_path VARCHAR(255)`; `image_file_name VARCHAR(120)` null; `popularity_score INT` (ranking tie-break). Must never be partitioned (full-text indexes are not allowed on partitioned tables).

**`content_pages`** (`identifier INT`). UQ `source_path`, UQ `url_path`. Metadata of Markdown files in `/content`; the body stays in the file. Columns: `content_type VARCHAR(32)` (`Article`, `GlossaryTerm`, `Methodology`, `MarketplaceProfile`, `Statistics`, `Update`, `Legal`, `Author`, `Page`: company pages of `content/pages/` at `/{slug}/`); `source_path VARCHAR(255)`; `url_path VARCHAR(255)`; `title VARCHAR(200)`; `description VARCHAR(320)`; `author_slug VARCHAR(80)` null; `game_identifier SMALLINT` null; `related_entity_type VARCHAR(32)` null; `related_entity_identifier INT` null; `published_on DATE` null; `updated_on DATE`; `is_draft TINYINT(1)`; `content_hash CHAR(64)`.

**`game_updates`** (`identifier INT`). UQ `(game_identifier, source_name, source_key)`, UQ `(game_identifier, slug)`; IX `(game_identifier, published_at_utc)`. One row per game update or event; the record behind a release page `/{game}/updates/{slug}/` and behind event mode. Written by `GameUpdateMonitorJob` (news feed), by `CatalogueImportJob` (a new container or collection) and by hand (scheduled events).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `game_identifier` | `SMALLINT` | no | FK |
| `update_type` | `VARCHAR(32)` | no | `GameUpdate`, `ContainerRelease`, `CollectionRelease`, `Tournament`, `Sale`, `Other` |
| `source_name` | `VARCHAR(32)` | no | `SteamNewsFeed`, `CatalogueImport`, `Manual` |
| `source_key` | `VARCHAR(100)` | no | Identifier of the post at the source, or the catalogue `source_key` |
| `source_url` | `VARCHAR(500)` | yes | Official post |
| `title` | `VARCHAR(200)` | no | |
| `slug` | `VARCHAR(80)` | no | Section 4; scope `game:<identifier>:update` |
| `published_at_utc` | `DATETIME(0)` | no | Time at the source; for a scheduled event its start |
| `ends_at_utc` | `DATETIME(0)` | yes | Scheduled events only |
| `detected_at_utc` | `DATETIME(0)` | no | When we first saw it |
| `event_mode_started_at_utc`, `event_mode_ended_at_utc` | `DATETIME(0)` | yes | Event mode window (growth playbook section 3.5) |
| `content_page_identifier` | `INT` | yes | FK `content_pages`; the release page, once its Markdown file exists |
| `status` | `VARCHAR(32)` | no | `Detected`, `Drafted`, `Published`, `Ignored` |
| `index_value_before` | `DECIMAL(18,4)` | yes | Headline index value at detection, for the "market effect" section |

**`game_update_entities`**. Primary key `(game_update_identifier, entity_type, entity_identifier)`; IX `(entity_type, entity_identifier)`. What an update released. Columns: `game_update_identifier INT` FK; `entity_type VARCHAR(32)` (`Item`, `Container`, `Collection`); `entity_identifier INT`; `first_observed_price DECIMAL(18,4)` null; `first_observed_at_utc` null (the "first observed price" of product specification section 3.10; filled when 2 marketplaces list the item).

**`internal_links`**. Primary key `(source_page_identifier, target_url_path)`; IX `(target_page_identifier)`. The internal link graph of the last nightly crawl of our own rendered pages; `LinkGraphJob` replaces the whole table in one transaction. Columns: `source_page_identifier INT` (a `page_index_states` row); `target_url_path VARCHAR(255)` binary collation; `target_page_identifier INT` null (null when the path has no `page_index_states` row); `target_status VARCHAR(16)` (`Available`, `Hidden`, `Redirect`, `NotFound`); `link_count SMALLINT`.

**`link_graph_reports`**. Primary key `(report_date)`. The orphan report of search playbook section 6.6; one row per nightly run, kept forever. Columns: `crawled_page_count`, `indexable_page_count`, `pages_below_minimum_inbound_links_count`, `pages_beyond_maximum_click_depth_count`, `links_to_hidden_pages_count`, `links_to_redirects_count`, `links_to_missing_pages_count`, `unlinked_sitemap_url_count INT`; `passes_check TINYINT(1)` (every count is zero); `calculated_at_utc`. The affected pages are found through `page_index_states.inbound_link_count`, `click_depth` and `internal_links.target_status`.

**`crawler_hits_daily`**. Primary key `(hit_date, crawler_name, page_type, status_code)`. Aggregates of crawler requests recorded by the web application itself (the crawler hit recorder, architecture section 9.7; decision SEO-8: the application cannot read the IIS access logs of the simply.com suite), added flush by flush through `ICrawlerHitWriter`; no address and no user agent string is stored. `median_response_milliseconds` and `percentile_95_response_milliseconds` are merged approximations of the day's values (architecture section 9.7, item 3). Columns: `hit_date DATE`; `crawler_name VARCHAR(50)` (the key under `CrawlerLogs:Crawlers`, for example `Googlebot`, `Bingbot`, `GPTBot`; `Unverified` for a request whose user agent names a crawler but fails verification); `page_type VARCHAR(32)` (as `page_index_states.page_type`, plus `Other`); `status_code SMALLINT`; `request_count INT`; `median_response_milliseconds`, `percentile_95_response_milliseconds INT`; `response_bytes BIGINT`.

**`indexation_checks`** (`identifier INT`). UQ `(cohort_identifier, check_date)`. One row per cohort per weekly check (search playbook section 2.5), written by `IndexationWeeklyCheckJob`; the owner can correct or complete a row by hand from the Search Console reports.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `cohort_identifier` | `SMALLINT` | no | FK `release_cohorts` |
| `check_date` | `DATE` | no | The Monday of the check |
| `source_name` | `VARCHAR(32)` | no | `UrlInspection` (derived from `page_index_states.search_engine_*`) or `ManualEntry` (figures typed from the Page indexing report) |
| `submitted_page_count`, `indexed_page_count`, `crawled_not_indexed_page_count`, `discovered_not_indexed_page_count` | `INT` | no | Pruned pages are subtracted from all four |
| `indexed_share`, `crawled_not_indexed_share` | `DECIMAL(5,4)` | no | |
| `spot_check_page_count`, `spot_check_indexed_page_count` | `INT` | yes | The 200-page spot check |
| `cohort_age_days` | `INT` | no | |
| `crawler_error_share` | `DECIMAL(5,4)` | yes | Googlebot responses with status 5xx or 429 in 7 days, from `crawler_hits_daily` |
| `median_crawler_response_milliseconds` | `INT` | yes | Same source |
| `passes_link_graph_check` | `TINYINT(1)` | yes | Newest `link_graph_reports.passes_check` |
| `passes_core_web_vitals`, `passes_search_engine_update_check` | `TINYINT(1)` | yes | Entered by hand; null = not yet entered, which blocks opening |
| `passes_all_checks` | `TINYINT(1)` | no | |
| `decision` | `VARCHAR(32)` | no | `OpenNextCohort`, `Hold`, `Stall` |
| `note` | `VARCHAR(500)` | yes | |

### 2.5 Accounts and retention features

**`users`** (`identifier BIGINT`) — ASP.NET Core Identity user. UQ `normalized_user_name`; IX `normalized_email`. Identity columns: `user_name`, `normalized_user_name`, `email`, `normalized_email VARCHAR(256)`; `email_confirmed`; `security_stamp`, `concurrency_stamp VARCHAR(64)`; `lockout_end_utc`; `lockout_enabled`; `access_failed_count`; the password, telephone and two-factor columns exist and stay unused. Added columns: `display_name VARCHAR(60)`; `preferred_currency_code VARCHAR(10)`; `last_signed_in_at_utc` null; `marketing_consent_at_utc` null; `time_zone_name VARCHAR(64)` null (time zone database name, for example `Europe/Copenhagen`; null = Coordinated Universal Time); `quiet_hours_start_local`, `quiet_hours_end_local TIME` null (notifications are held until the end; both null = no quiet hours); `inactivity_warning_sent_at_utc` null (set by `InactiveAccountDeletionJob`, cleared at the next sign-in).

**`user_external_logins`**. Primary key `(login_provider, provider_key)`; IX `(user_identifier)`. Columns: `login_provider VARCHAR(64)` (`Steam`, `Google`); `provider_key VARCHAR(128)` (Steam identifier or Google subject); `provider_display_name VARCHAR(100)` null; `provider_avatar_url VARCHAR(500)` null (Steam only; refreshed at sign-in, not archived); `user_identifier BIGINT` FK. The remaining Identity tables (`user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims`) are created with their standard columns.

**`magic_link_tokens`** (`identifier BIGINT`). UQ `token_hash`; IX `(expires_at_utc)`. Columns: `email VARCHAR(256)`; `user_identifier BIGINT` null FK; `token_hash CHAR(64)`; `expires_at_utc`; `consumed_at_utc` null.

**`notification_channels`** (`identifier BIGINT`). IX `(user_identifier)`. Columns: `user_identifier` FK; `channel_type VARCHAR(32)` (`Email`, `Telegram`, `Discord`, `WebPush`, `Webhook`); `address VARCHAR(1000)` (email, chat identifier, URL or push subscription JSON); `is_verified`, `is_enabled TINYINT(1)`; `verified_at_utc` null; `verification_token_hash CHAR(64)` null and `verification_expires_at_utc` null (the one-time Telegram start token or the email confirmation); `consecutive_failure_count TINYINT` (3 disables the channel and sends one email, `Alerts:ChannelFailureLimit`); `disabled_reason VARCHAR(32)` null (`User`, `DeliveryFailures`, `PlanLimit`).

**`watchlists`** (`identifier BIGINT`): `user_identifier` FK; `name VARCHAR(60)`; `is_default TINYINT(1)`.

**`watchlist_items`** (`identifier BIGINT`). UQ `(watchlist_identifier, item_identifier)`, `(watchlist_identifier, variant_identifier)`, `(watchlist_identifier, index_identifier)`. One watchlist entry, which points at an item (the Watch button on an item or case page), a variant or an index. The number of rows per watchlist is limited by the entitlement `MaximumWatchlistEntries`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `watchlist_identifier` | `BIGINT` | no | FK, cascade |
| `item_identifier` / `variant_identifier` / `index_identifier` | `INT` / `INT` / `SMALLINT` | yes | FK each; exactly one is set (`CHECK` constraint) |
| `added_at_utc` | `DATETIME(0)` | no | |
| `value_when_added` | `DECIMAL(18,4)` | yes | Reference price (of the item's default variant, or of the variant) or index value at that time, for "change since added" |
| `note` | `VARCHAR(200)` | yes | |

**`alerts`** (`identifier BIGINT`). IX `(user_identifier)`, `(is_enabled, variant_identifier)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `user_identifier` | `BIGINT` | no | FK |
| `variant_identifier` / `index_identifier` | `INT` / `SMALLINT` | yes | Exactly one is set |
| `price_basis` | `VARCHAR(16)` | no | `ReferencePrice` (default) or `LowestAsk` (product specification section 6.3). Index alerts use `ReferencePrice` |
| `marketplace_identifier` | `SMALLINT` | yes | Only with `LowestAsk`: watch one marketplace. Null = across all eligible marketplaces |
| `condition_type` | `VARCHAR(32)` | no | `PriceAbove`, `PriceBelow`, `ChangePercentAbove`, `ChangePercentBelow`, `AllTimeHigh`, `AllTimeLow`, `BackInStock` (the alert types of product specification section 6.3; `BackInStock` is reserved and not offered at launch) |
| `threshold_value` | `DECIMAL(18,4)` | yes | |
| `window_key` | `VARCHAR(8)` | yes | For change conditions |
| `is_repeating` | `TINYINT(1)` | no | 0 = one-time (default): the alert stops in state `Triggered`. 1 = repeating |
| `cooldown_minutes` | `INT` | no | Default 1440 (`Alerts:DefaultCooldownMinutes`); repeating alerts only |
| `is_enabled` | `TINYINT(1)` | no | |
| `state` | `VARCHAR(32)` | no | `Active`, `Triggered`, `CoolingDown`, `Paused`, `ChannelFailed`. Only `Active` and `CoolingDown` count against the alert limit |
| `pause_reason` | `VARCHAR(32)` | yes | `User` or `PlanLimit` (paused on downgrade, newest first) |
| `is_armed` | `TINYINT(1)` | no | Throttle state: a repeating alert is disarmed when it fires and is armed again only after the value has moved back across the threshold by `Alerts:RearmPercent` (2) percent |
| `cooldown_ends_at_utc` | `DATETIME(0)` | yes | Throttle state: no trigger before this time |
| `last_triggered_at_utc` | `DATETIME(0)` | yes | |
| `last_observed_value` | `DECIMAL(18,4)` | yes | Value of the basis at the last evaluation, to detect a crossing |
| `trigger_count` | `INT` | no | |

The channels of an alert are rows of `alert_notification_channels`; an alert has one or more. (This table replaces the single column `alerts.notification_channel_identifier` of the first draft of this document.)

**`alert_notification_channels`**. Primary key `(alert_identifier, notification_channel_identifier)`; IX `(notification_channel_identifier)`. Both FK, cascade. No other columns.

**`notification_throttle_counters`**. Primary key `(user_identifier, channel_type, usage_date)`. Columns: `user_identifier BIGINT` FK; `channel_type VARCHAR(32)`; `usage_date DATE`; `sent_count INT`; `suppressed_count INT` (alert notifications above the entitlement `MaximumNotificationsPerChannelPerDay`, merged into one summary message); `summary_sent_at_utc` null.

**`alert_events`** (`identifier BIGINT`). UQ `(alert_identifier, trigger_bucket_utc)`. Columns: `alert_identifier` FK; `trigger_bucket_utc DATETIME(0)` (trigger time floored to the cooldown); `observed_value DECIMAL(18,4)`; `notification_outbox_identifier BIGINT` null (the first outbox row; one outbox row is written per channel, with deduplication key `alert:<alert>:<bucket>:<channel>`).

**`notification_outbox`** (`identifier BIGINT`). UQ `deduplication_key`; IX `(status, next_attempt_at_utc)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `user_identifier` | `BIGINT` | yes | FK, set null on deletion |
| `channel_type` | `VARCHAR(32)` | no | |
| `recipient_address` | `VARCHAR(1000)` | no | |
| `template_name` | `VARCHAR(64)` | no | Folder under `Notifications/Templates/` |
| `payload` | `JSON` | no | Template values |
| `deduplication_key` | `VARCHAR(190)` | no | For example `alert:812:2027-01-05T12:00` |
| `status` | `VARCHAR(32)` | no | `Pending`, `Sending`, `Sent`, `Failed`, `Cancelled` |
| `attempt_count` | `TINYINT` | no | |
| `next_attempt_at_utc` | `DATETIME(0)` | no | |
| `sent_at_utc` | `DATETIME(0)` | yes | |
| `last_error` | `VARCHAR(500)` | yes | |

**`portfolios`** (`identifier BIGINT`). IX `(user_identifier)`, `(steam_identifier)`; UQ `share_token`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `user_identifier` | `BIGINT` | no | FK |
| `name` | `VARCHAR(60)` | no | |
| `display_currency_code` | `VARCHAR(10)` | no | |
| `steam_identifier` | `VARCHAR(20)` | yes | The linked Steam account (17 digits). Set = the portfolio is re-imported daily by `PortfolioInventoryRefreshJob` |
| `game_identifier` | `SMALLINT` | yes | FK; the game whose inventory is imported |
| `last_inventory_import_identifier` | `BIGINT` | yes | FK `inventory_imports`; the last good import (kept when a later one fails) |
| `last_import_requested_at_utc` | `DATETIME(0)` | yes | Manual refresh at most once per `Inventory:ManualRefreshMinutes` (60) |
| `is_share_enabled` | `TINYINT(1)` | no | Opt-in flag of the public value card; default 0. 0 makes `/share/{token}/` answer 404 at once |
| `share_token` | `CHAR(22)` binary collation | yes | 22 random base-62 characters; a new token is issued each time the card is created |
| `is_steam_name_shown` | `TINYINT(1)` | no | "Show my Steam name"; default 0 |
| `share_card_snapshot` | `JSON` | yes | The frozen card content: total value, item count, most valuable item, 30-day change, date, and the Steam name when shown. The card does not update |
| `share_card_created_at_utc` | `DATETIME(0)` | yes | |

**`inventory_imports`** (`identifier BIGINT`). UQ `result_token`; IX `(steam_identifier, game_identifier, requested_at_utc)`, `(status, requested_at_utc)`, `(expires_at_utc)`. A queued or finished read of one public Steam inventory, for the inventory value tool and for linked portfolios. `InventoryImportJob` processes the queue; one fetch per profile per `Inventory:CacheMinutes` (60), later requests reuse the newest row.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `steam_identifier` | `VARCHAR(20)` | no | |
| `game_identifier` | `SMALLINT` | no | FK |
| `user_identifier` | `BIGINT` | yes | FK, cascade; null for a visitor who is not signed in |
| `portfolio_identifier` | `BIGINT` | yes | FK, cascade; set for a linked portfolio |
| `result_token` | `CHAR(22)` binary collation | no | The only way to reach an anonymous result (`?result={token}`) |
| `status` | `VARCHAR(32)` | no | `Queued`, `Fetching`, `Done`, `PrivateInventory`, `NotFound`, `SourceUnavailable`, `Failed` |
| `requested_at_utc`, `completed_at_utc` | `DATETIME(0)` | no, yes | |
| `item_count`, `priced_item_count`, `unpriced_item_count` | `INT` | yes | |
| `total_value` | `DECIMAL(20,4)` | yes | At the reference prices of `completed_at_utc` |
| `result` | `JSON` | yes | Array of `{ "variantIdentifier", "marketHashName", "quantity", "referencePrice" }`; `variantIdentifier` is null for an unmatched name. At most `Inventory:MaximumHoldings` (5,000) entries |
| `requester_address_hash` | `CHAR(64)` | yes | Daily-salted hash as in `affiliate_clicks`, for the limit of 5 profiles per visitor per hour |
| `expires_at_utc` | `DATETIME(0)` | yes | `requested_at_utc` + `Inventory:AnonymousResultHours` (24) when `user_identifier` is null; null otherwise. `DataRetentionJob` deletes expired rows |

A finished import of a linked portfolio replaces that portfolio's `portfolio_holdings` rows with `source_name = InventoryImport` in one transaction; manual holdings are untouched.

**`newsletter_subscriptions`** (`identifier BIGINT`). UQ `(normalized_email, list_name)`, UQ `confirmation_token_hash`, UQ `unsubscribe_token_hash`; IX `(user_identifier)`, `(list_name, status)`. Marketing consent is separate from alert email (growth playbook section 4.2).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `email`, `normalized_email` | `VARCHAR(256)` | no | |
| `user_identifier` | `BIGINT` | yes | FK, set null on account deletion (the proof of consent is kept, see below) |
| `list_name` | `VARCHAR(32)` | no | `Weekly`, `DailyDigest` |
| `notification_channel_identifier` | `BIGINT` | yes | FK, set null; `DailyDigest` only, when the digest goes to Telegram or Discord instead of email |
| `status` | `VARCHAR(32)` | no | Double opt-in state: `PendingConfirmation`, `Confirmed`, `Unsubscribed`, `Bounced` |
| `source_name` | `VARCHAR(32)` | no | `AlertForm`, `InventoryResult`, `Onboarding`, `Settings`, `Footer` |
| `consent_text_version` | `VARCHAR(32)` | no | Which wording the visitor accepted |
| `confirmation_token_hash` | `CHAR(64)` | yes | SHA-256 of the token in the confirmation email; cleared on confirmation |
| `confirmation_sent_at_utc`, `confirmed_at_utc`, `unsubscribed_at_utc` | `DATETIME(0)` | yes | |
| `unsubscribe_token_hash` | `CHAR(64)` | no | SHA-256 of the token in the one-click unsubscribe link |
| `last_clicked_at_utc` | `DATETIME(0)` | yes | Clicks, not opens; drives re-engagement |
| `re_engagement_email_count` | `TINYINT` | no | 1 after 60 days without a click, 2 after 90, then automatic unsubscribe |

An unconfirmed row is deleted after `Newsletter:ConfirmationExpiryHours` (72). An `Unsubscribed` row is kept `Retention:NewsletterConsentProofDays` (730) as proof of consent, then deleted.

**`portfolio_holdings`** (`identifier BIGINT`), IX `(portfolio_identifier)`, `(variant_identifier)`: `portfolio_identifier`, `variant_identifier` FK; `quantity DECIMAL(18,4)`; `purchase_price DECIMAL(18,4)` null; `purchased_on DATE` null; `source_name VARCHAR(32)` (`Manual`, `InventoryImport`); `note VARCHAR(200)` null. **`portfolio_valuation_daily`**: primary key `(portfolio_identifier, valuation_date)`; `total_value DECIMAL(20,4)`; `total_cost DECIMAL(20,4)` null; `holding_count`, `priced_holding_count INT`.

### 2.6 Money, API, operations

**`subscriptions`** (`identifier BIGINT`). UQ `(provider_name, provider_subscription_identifier)`; IX `(user_identifier)`. Columns: `user_identifier BIGINT` null (set null on account deletion); `provider_name VARCHAR(32)`; `provider_customer_identifier`, `provider_subscription_identifier VARCHAR(100)`; `plan_name VARCHAR(32)`; `billing_period VARCHAR(16)` (`Monthly`, `Yearly`); `status VARCHAR(32)` (`Trialing`, `Active`, `PastDue`, `Paused`, `Cancelled`, `Expired`; `Trialing` is reserved and unused, because MON-2 offers no trial); `currency_code VARCHAR(10)`; `current_period_ends_at_utc`; `cancels_at_period_end TINYINT(1)`; `updated_at_utc`.

**`entitlements`**. Primary key `(user_identifier)`. Columns: `plan_name VARCHAR(32)` (`Free`, `Plus`, `Pro`); `source_name VARCHAR(32)` (`Subscription`, `Manual`, `Promotion`); `subscription_identifier BIGINT` null; `valid_until_utc` null; `updated_at_utc`. No row means `Free`. `plan_name` is `Free`, `Plus`, `Pro`, or a metered plan `Metered49`, `Metered199`, `Metered499`.

The limits of a plan are not columns: they are read from `Plans:<PlanName>` (architecture section 8) and returned by the `Entitlements` read model (section 7). The limits are: `MaximumAlerts`, `MaximumPortfolios`, `MaximumWatchlists`, `MaximumWatchlistEntries` (per watchlist), `HistoryDays` (history depth of daily points; null = full), `HourlyHistoryDays`, `ShowAdvertising`, `CanExportCsv`, `CsvExportsPerDay`, `CanBulkExport`, `CanUseWebhooks`, `MaximumNotificationsPerChannelPerDay`, `ApiTierName` and, through `Api:Tiers:<TierName>`, `RequestsPerDay`, `RequestsPerMinute`, `HistoryDays` and `MaximumKeys` of the API.

**`export_usage_counters`**. Primary key `(user_identifier, usage_date)`. Columns: `user_identifier BIGINT` FK, cascade; `usage_date DATE`; `csv_export_count`, `bulk_export_count INT`. The export endpoints increment the row and refuse with status 429 above `CsvExportsPerDay`.

**`billing_webhook_events`** (`identifier BIGINT`). UQ `(provider_name, provider_event_identifier)`. Columns: `provider_name VARCHAR(32)`; `provider_event_identifier VARCHAR(100)`; `event_type VARCHAR(100)`; `payload JSON`; `processed_at_utc` null; `processing_error VARCHAR(500)` null.

**`api_keys`** (`identifier BIGINT`). UQ `key_hash`; IX `(user_identifier)`. Columns: `user_identifier` FK; `name VARCHAR(60)`; `key_prefix CHAR(12)`; `key_hash CHAR(64)`; `tier_name VARCHAR(32)`; `last_used_on DATE` null; `revoked_at_utc` null.

**`api_usage_counters`**. Primary key `(api_key_identifier, usage_date)`. Columns: `usage_date DATE`; `request_count`, `rejected_count BIGINT`. One row per key per day, because the plan limits are daily (monetisation plan section 8).

**`affiliate_clicks`** (`identifier BIGINT`). IX `(marketplace_identifier, clicked_at_utc)`. Columns: `clicked_at_utc`; `marketplace_identifier` FK; `variant_identifier INT` null; `page_type VARCHAR(32)`; `placement VARCHAR(32)`; `is_affiliate_link TINYINT(1)`; `address_hash CHAR(64)` (SHA-256 of address plus a salt that changes daily and is never stored); `country_code CHAR(2)` null (ISO 3166-1; null at launch, because without Cloudflare no country header exists (HOST-2); filled from `CF-IPCountry` once the Cloudflare upgrade of architecture section 13 is on); `device_class VARCHAR(16)` (`Desktop`, `Mobile`, `Tablet`, `Unknown`; derived from the request's client hints or user agent, which itself is not stored). IX `(clicked_at_utc, country_code, device_class)` for the monthly revenue report.

**`job_runs`** (`identifier BIGINT`). IX `(job_name, started_at_utc)`. Columns: `job_name VARCHAR(100)`; `started_at_utc`; `finished_at_utc` null; `status VARCHAR(32)` (`Running`, `Succeeded`, `Failed`, `Skipped`); `processed_count`, `failed_count INT`; `summary VARCHAR(1000)` null; `error_text TEXT` null; `host_name VARCHAR(100)`. One row per job step: a job runs in bounded steps inside the scheduled `/jobs/run` calls (TECH-4; architecture section 4.1), so a long run has several rows. A row left in `Running` by a recycle of the application is set to `Failed` at the next call.

**`job_state`**. Primary key `(job_name VARCHAR(100))`. One row per job: the progress that survives a recycle of the application between `/jobs/run` calls (TECH-4). Written only by the job runner (architecture section 4.1), with parameterised SQL and no entity used by the runner. The reserved name `JobRunEndpoint` holds the last call of `/jobs/run`. Columns: `saved_state TEXT` null (the opaque state, usually JSON, returned by the last successful step, at most 4,000 characters: a cursor, a page number or a file position; null when no run is in progress); `has_pending_work TINYINT(1)` (1 when the last successful step said the run is not complete); `current_run_started_at_utc` null (start of the first step of the unfinished run); `last_completed_run_started_at_utc`, `last_completed_at_utc` null; `last_step_started_at_utc`, `last_step_finished_at_utc` null (the last step, whatever its result); `remaining_count INT` null (the backlog the job reported); `consecutive_failure_count INT` (reset to 0 by a successful step); `last_summary VARCHAR(1000)` null (the last step result, or the last call's summary for `JobRunEndpoint`); `created_at_utc`, `updated_at_utc`. Rows are never deleted by retention; a row of a job that no longer exists is harmless.

**`application_log`** (`identifier BIGINT`, auto-increment). IX `(logged_at_utc)`. Warnings and errors of the application, because shared hosting has no console to read (HOST-7); written by the `ApplicationLogLoggerProvider` of architecture section 9.7 at `Logging:Database:MinimumLevel` (`Warning`) and above, and shown on `/owner/status/`. Columns: `logged_at_utc DATETIME(6)`; `level VARCHAR(16)` (`Warning`, `Error`, `Critical`); `category VARCHAR(200)` (the logger category); `message TEXT`; `exception_text TEXT` null; `trace_identifier VARCHAR(100)` null (the request's trace identifier, which ties the entry to a request); `job_name VARCHAR(100)` null; `connector_name VARCHAR(100)` null; `job_run_identifier BIGINT` null (no foreign key). No email address, token, key or full client address is ever written. Rows older than `Retention:ApplicationLogDays` (14) are deleted by `DataRetentionJob`.

**`connector_health`**. Primary key `(connector_name VARCHAR(50))`. Columns: `last_attempt_at_utc`, `last_success_at_utc` null; `last_status_code SMALLINT` null; `consecutive_failure_count INT`; `last_error VARCHAR(500)` null; `last_fetched_count`, `last_matched_count`, `last_unmatched_count`, `last_changed_count`, `last_rejected_count INT` (the last is the number of observations rejected by the ingestion outlier rule, PROD-4); `circuit_state VARCHAR(16)`; `resume_cursor VARCHAR(500)` null.

**`cache_invalidation_events`** (`identifier BIGINT`). Columns: `tag VARCHAR(100)`; `purges_edge TINYINT(1)`; `edge_purged_at_utc` null. Rows older than 1 day are deleted. `purges_edge` and `edge_purged_at_utc` are written but not acted on at launch; they serve the edge purge of the Cloudflare upgrade (architecture sections 3.4 and 13).

**`account_deletions`** (`identifier BIGINT`). IX `(user_identifier)`, `(deleted_at_utc)`. The account deletion log; it holds identifiers only and no foreign key. Columns: `user_identifier BIGINT` (the identifier the deleted user had); `deleted_at_utc`; `reason VARCHAR(32)` (`UserRequest`, `Inactivity`, `OwnerAction`). Written in the transaction that deletes the user. After a restore from one of simply.com's backups (HOST-6), every user listed here is deleted again before the site is opened (data sources document section 8.1; the procedure belongs to the operations workstream). Rows are kept `Retention:AccountDeletionLogDays` (400), longer than the oldest backup.

**`distribution_posts`** (`identifier BIGINT`). UQ `deduplication_key`; IX `(state, scheduled_at_utc)`, `(channel_name, sent_at_utc)`. The log of automated social posts (growth playbook section 5.1); the C# record is `DistributionPost`. The columns `language_code` and `hold_notified_at_utc` are added by the migration of section 2.8, not by `LaunchSiteOperations`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `post_type` | `VARCHAR(32)` | no | `DailyIndexClose`, `TopMovers`, `AllTimeExtreme`, `NewReleasePage`, `WeeklyRecap`, `EventChart` (keys of `Distribution:PostTypes`) |
| `channel_name` | `VARCHAR(32)` | no | `X`, `Bluesky`, `Telegram`, `Discord` (keys of `Distribution:Channels`) |
| `text` | `VARCHAR(1000)` | no | |
| `image_file_name` | `VARCHAR(200)` | yes | File in `Storage:GeneratedImagesDirectory` (`App_Data/generated-images` in the web space) |
| `alternative_text` | `VARCHAR(1000)` | yes | |
| `target_url` | `VARCHAR(500)` | yes | With its campaign parameters |
| `related_entity_type`, `related_entity_identifier` | `VARCHAR(32)`, `INT` | yes | For example `Index`, `GameUpdate` |
| `scheduled_at_utc` | `DATETIME(0)` | no | A post is not sent more than `Distribution:MaximumDelayMinutes` (120) after this |
| `state` | `VARCHAR(32)` | no | `Draft`, `Held`, `Sent`, `Failed`, `Cancelled` |
| `approval_state` | `VARCHAR(32)` | no | `NotRequired`, `Pending`, `Approved`, `Rejected`. A `Held` post is sent only after `Approved` |
| `hold_reason` | `VARCHAR(200)` | yes | Which quality-gate rule held it, or `ManualQueue` |
| `approved_at_utc` | `DATETIME(0)` | yes | |
| `external_post_identifier` | `VARCHAR(100)` | yes | The platform's identifier of the sent post |
| `attempt_count` | `TINYINT` | no | `Failed` after `Distribution:MaximumAttempts` (3) |
| `sent_at_utc` | `DATETIME(0)` | yes | |
| `last_error` | `VARCHAR(500)` | yes | |
| `deduplication_key` | `VARCHAR(190)` | no | Content key, channel name and language code joined by `:`, for example `DailyIndexClose:2027-01-05:X:en` |
| `language_code` | `VARCHAR(10)` | no | Default `en` (section 2.8) |
| `hold_notified_at_utc` | `DATETIME(0)` | yes | When the owner was sent the approval request for a `Held` post (section 2.8) |

**`operational_flags`**. Primary key `(flag_name VARCHAR(64))`. Switches the owner sets at run time without a deploy. Columns: `is_set TINYINT(1)`; `updated_at_utc`; `updated_by VARCHAR(64)` (for example `TelegramControlBot`). Launch flag: `DistributionPaused` (the `/pause` and `/resume` commands; checked before every send).

### 2.7 Validation

Tables of the validation experiments (decisions EVD-6 and EVD-7; rules in `docs/14-assumptions-evidence-and-validation.md` section 5). They hold no cookie value, no address and no user identifier. Created by the migration `Dat084AddValidation` (section 6); capability `table:validation`.

**`validation_event_counts`**. Primary key `(event_date, experiment_key, arm_key, event_name)`. One counter per day, experiment, arm and event, incremented with `INSERT ... ON DUPLICATE KEY UPDATE`. No `identifier` and no `created_at_utc`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `event_date` | `DATE` | no | Day in Coordinated Universal Time |
| `experiment_key` | `VARCHAR(40)` binary collation | no | Key under `Validation:Experiments` |
| `arm_key` | `VARCHAR(40)` binary collation | no | Arm name; for arrivals `<utm_source>-<utm_campaign>` |
| `event_name` | `VARCHAR(40)` binary collation | no | For example `exposure`, `sign-up`, `arrival` |
| `event_count` | `BIGINT` | no | |

**`validation_sign_ups`** (`identifier BIGINT`). UQ `(experiment_key, normalized_email)`; IX `(delete_after_utc)`. One row per address and demand test ("coming soon, notify me" forms).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `experiment_key` | `VARCHAR(40)` binary collation | no | |
| `arm_key` | `VARCHAR(40)` binary collation | no | |
| `normalized_email` | `VARCHAR(256)` | no | Upper-case form, as `users.normalized_email` |
| `choice_keys` | `VARCHAR(200)` | yes | Ticked choices, joined by commas |
| `page_type` | `VARCHAR(32)` | no | Page type the form was shown on |
| `notified_at_utc` | `DATETIME(0)` | yes | When the one promised message was sent |
| `delete_after_utc` | `DATETIME(0)` | no | `created_at_utc` plus 12 months; the retention service deletes the row after this time |

### 2.8 Growth and distribution

Tables of the growth playbook sections 4.2, 5 and 16 that are not in sections 2.5 and 2.6. Created by the migration `Dat085AddGrowthAndDistribution` (section 6), which also adds the columns `language_code` and `hold_notified_at_utc` to `distribution_posts`. The capability `table:growth-and-distribution` covers these tables together with `distribution_posts`, `operational_flags` (section 2.6) and `newsletter_subscriptions` (section 2.5). Entity classes are in `Domain/Distribution/`. Enumerations are stored by name in `VARCHAR(32)`.

**`distribution_settings`**. Primary key `(setting_name VARCHAR(64))`. Run-time values of the distribution jobs that are not a switch (switches are `operational_flags`; the pause state is the flag `DistributionPaused`). Columns: `value VARCHAR(500)`; `updated_at_utc`; `updated_by VARCHAR(100)`. Names in use: `EventMode`, `EventModeStartedAtUtc`, `ControlBotUpdateOffset`, `TelegramBotUpdateOffset`, `AllTimeHighOrLowLastHour`. No `identifier` and no `created_at_utc`.

**`bot_installations`** (`identifier BIGINT`). UQ `(platform, external_identifier)`. Columns: `platform VARCHAR(32)` (`Discord`, `Telegram`); `external_identifier VARCHAR(32)` binary collation (server or chat identifier); `installed_at_utc`; `removed_at_utc` null; `last_active_at_utc`.

**`bot_channel_subscriptions`** (`identifier BIGINT`). UQ `(platform, channel_identifier, subscription_type)`. Columns: `platform VARCHAR(32)`; `server_identifier`, `channel_identifier VARCHAR(32)` binary collation; `subscription_type VARCHAR(32)` (`DailyIndexClose`, `TopMovers`, `NewReleasePage`); `created_by_identifier VARCHAR(32)`; `last_delivered_post_identifier BIGINT` null (a `distribution_posts` identifier; no foreign key).

**`bot_watches`** (`identifier BIGINT`). IX `(platform, chat_identifier)`, `(variant_identifier)`. Price watches of a Telegram chat that is not linked to an account. Columns: `platform VARCHAR(32)`; `chat_identifier VARCHAR(32)` binary collation; `variant_identifier INT` FK (restrict); `condition_type VARCHAR(32)` (`PriceAbove`, `PriceBelow`); `threshold_value DECIMAL(18,4)`; `last_triggered_at_utc` null.

**`newsletter_issues`** (`identifier BIGINT`). UQ `(issue_date, edition)`. One generated issue of the weekly email. Columns: `issue_date DATE`; `edition VARCHAR(32)` (`Weekly`); `subject VARCHAR(200)`; `body_html MEDIUMTEXT`; `body_text MEDIUMTEXT`; `state VARCHAR(32)` (`Draft`, `Approved`, `Sent`, `Cancelled`); `last_sent_subscription_identifier BIGINT` null (resume point; no foreign key); `sent_at_utc` null; `delivered_count`, `unique_click_count INT` null.

**`visit_counters`**. Primary key `(visit_date, source_key)`. The first-party visit counter: one number per day and source, with no cookie, address or identifier (growth playbook section 16). Columns: `visit_date DATE`; `source_key VARCHAR(32)` binary collation (`Email`, `Alert`, `Extension`, `Bot`, `WebPush`, `SignedIn`, written by the visit beacon through `IVisitCounterWriter`; `AllPageViews`, every counted public page view, written by the first-party page-view counter through the same writer (HOST-7; architecture section 9.7). The same counter also writes the visit estimate of WEB-061: `VisitPages`, `VisitEntries`, both also per kind of page (`VisitPages:Item`), `VisitOpenedFrom:{kind}`, `GamesStarted` and `QuestionsAnswered`. The earlier key `AllCloudflare` and `VisitTotalsImportJob`, which read Cloudflare Web Analytics, are removed with Cloudflare (HOST-2)); `visit_count BIGINT`. No `identifier` and no `created_at_utc`.

**`growth_indicator_snapshots`**. Primary key `(week_start_date, indicator_key)`. The weekly growth dashboard. Columns: `week_start_date DATE` (a Monday); `indicator_key VARCHAR(64)`; `value DECIMAL(20,4)` null; `target_value DECIMAL(20,4)` null; `source_name VARCHAR(32)` (`Calculated`, `Manual`); `review_signal VARCHAR(32)` (`None`, `Stop`, `DoubleDown`). No `identifier` and no `created_at_utc`.

## 3. Partitioning, retention and rollups (DATA-2)

**No partitioning at launch (TECH-3).** `price_observations`, `price_rollups_hourly`, `reference_price_hourly` and `price_rollups_daily` are plain InnoDB tables, created by Entity Framework Core like every other table. Each has a secondary index on its time column (`observed_at_utc`, `bucket_start_utc`, `bucket_date`) so retention and time-range reads do not scan the table. Removed: the daily and monthly partitions, `partition_future`, `PartitionMaintenanceJob` and the `Partitioning:*` keys. Partitioning is an upgrade with its own trigger (architecture section 13); the tables already meet its rules (the time column is part of every primary key, no foreign keys, no full-text index), so the upgrade is an `ALTER TABLE` and needs no change to these definitions.

**Retention** (`DataRetentionJob`, daily 03:30; architecture section 4.2): a nightly batched delete by date. Each statement is `DELETE FROM <table> WHERE <time column> < <cutoff> ORDER BY <time column> LIMIT <Retention:DeleteBatchSize>` (10,000), repeated in short separate transactions until no row is left, so no long lock is held. The job runs in steps of at most `Jobs:StepBudgetSeconds` (45) inside the scheduled `/jobs/run` calls (TECH-4): it saves the table it was working on in `job_state` and resumes from that saved state at the next call until every table is done for the day. The tables `job_runs`, `application_log` (`Retention:ApplicationLogDays`, 14) and the other operational tables of section 2.6 are pruned the same way.

1. `price_observations`: rows older than `Retention:RawObservationDays` (14) days.
2. `price_rollups_hourly`, `reference_price_hourly`: rows older than `Retention:HourlyRollupDays` (90) days. Queries for the free tier filter to 90 days (MON-1).
3. `price_rollups_daily`, `reference_price_daily`: never deleted.

At launch volume a night deletes about one day of raw rows (under 1 million) and one day of hourly rows, which takes minutes at most, spread over a few calls. The job logs rows deleted and the time taken per table; a nightly run whose steps take longer than 30 minutes in total is the trigger for partitioning.

**Write rule.** An observation is written only when price or quantity differs from `marketplace_listing_summaries`; a delisting is one row with `price NULL, quantity 0`. The insert is a multi-row `INSERT ... ON DUPLICATE KEY UPDATE` of at most 1,000 rows that changes nothing on a duplicate primary key (TECH-3; `MySqlBulkCopy` only if `LOAD DATA LOCAL INFILE` proves to work on the simply.com database), so a repeated poll, or a step repeated after a recycle, is harmless.

**Hourly rollup.** For each `(variant, marketplace, hour)` with at least one observation: `open_price` = first priced observation, `high_price` / `low_price` = maximum / minimum, `close_price` and `close_quantity` = last observation, `observation_count` = count. Recomputed from raw rows for every hour since the previous successful run minus one hour, by upsert.

**Daily rollup.** For each `(variant, marketplace, day)` with at least one hourly row: open of the first hour, maximum high, minimum low, close of the last hour, sum of counts. Recomputed for the current and previous day every hour. The daily close is the state at 00:00 Coordinated Universal Time. Hours and days without change have no row; readers carry the previous close forward. `reference_price_daily` is the exception: it has a row for every day.

**Estimates (DATA-2).** Assumptions (verify after 7 days of ingestion from the table sizes shown on `/owner/status/`): 60 percent of series change on a day; a changing series has 6 changed observations and 4 changed hours a day; InnoDB row cost including the primary key, the time index and fill factor of about 90 bytes (raw), 120 bytes (rollups), 80 to 90 bytes (reference).

Series are (variant, marketplace) pairs that a source actually lists. Phase 0 is the three keyless sources of MIN-4 (Skinport, White.market, Steam Community Market) over about 20,000 Counter-Strike 2 variants; phase 1 adds Waxpeer, BitSkins and Market.CSGO.

| Table | Phase 0: about 50,000 series | Phase 1: about 100,000 series | Full scale of DATA-2: 100,000 items, 15 marketplaces, about 450,000 series |
|---|---|---|---|
| `price_observations` (14 days) | 2.5 million rows, 0.25 GB | 5 million rows, 0.45 GB | 38 million rows, 3.5 GB |
| `price_rollups_hourly` (90 days) | 11 million rows, 1.3 GB | 22 million rows, 2.6 GB | 160 million rows, 19 GB |
| `reference_price_hourly` (90 days) | 4 million rows, 0.35 GB | 4 million rows, 0.35 GB | 22 million rows, 2 GB |
| `price_rollups_daily` (grows) | 11 million rows, 1.3 GB a year | 22 million rows, 2.6 GB a year | 99 million rows, 12 GB a year |
| `reference_price_daily` (grows) | 7 million rows, 0.6 GB a year | 7 million rows, 0.6 GB a year | 36 million rows, 3.5 GB a year |
| Everything else | under 0.3 GB | under 0.3 GB | under 3 GB |
| **Total** | **under 1 GB in the first month, about 2.5 GB at 90 days, then about 2 GB more per year** | **about 5 GB at 90 days, then about 3 GB more per year** | **about 40 to 45 GB in the first year, then about 15 GB more per year** |

These figures use deliberately high change rates; DATA-2's "1 to 2 GB with the launch sources" holds only if real change rates are about half of the assumptions, which the first week of ingestion shows. Either way the launch volume is far below the full-scale figure, which is the measured trigger for a larger database or another host (DATA-2; architecture section 10). The first foundation task verifies the size limit of the simply.com plan (TECH-3); `/owner/status/` shows database size against it, and 70 percent of the limit is a trigger of architecture section 10. `price_rollups_hourly` is the largest table; if size grows faster than estimated, the first remedies are a shorter `Retention:HourlyRollupDays` (a decision change to DATA-2) or `ROW_FORMAT=COMPRESSED KEY_BLOCK_SIZE=8` on it if the simply.com database allows it (verify that and the gain on a copy first).

## 4. Slug rules (URL-5)

Generation (`Domain/Slugs/SlugGenerator.cs`), applied to the display name:

1. Normalise to Unicode form D and remove combining marks (`ö` → `o`).
2. Lower-case with the invariant culture.
3. Remove `™`, `★`, `'` and `’`; replace `&` with `and`.
4. Replace every run of characters outside `a-z` and `0-9` with one hyphen.
5. Trim hyphens; cut at 80 characters on a hyphen boundary.
6. If the result is empty (a name with no Latin characters), use `<entity-type>-<identifier>`.

Examples: `AK-47 | Redline` → `ak-47-redline`; `★ Karambit | Doppler` → `karambit-doppler`; variant StatTrak Field-Tested → `stattrak-field-tested`; Souvenir Factory New → `souvenir-factory-new`; an item with one variant → `standard`.

Uniqueness: within its scope (`slugs.scope_key`): items, collections, updates per game; variants per item; categories per parent; marketplaces, indexes, content globally per type. On a collision append `-2`, `-3`, … in order of `source_key`. Top-level category slugs may not equal `items`, `cases`, `collections`, `movers`, `updates`, `tools` or `all-items`.

Stability: a slug is assigned once, inside the transaction that creates the entity, and inserted into `slugs`. The catalogue import never regenerates a slug when a name changes. A deliberate rename (a `schema: no` data task) sets the old `slugs` row to `is_current = 0`, inserts the new one, and inserts `url_redirects` rows for every affected path with status 301. A retired slug is never issued to another entity. An item that leaves the game keeps its row, slug and page with `status = Discontinued`.

## 5. Seed and reference data

| Data | How it arrives |
|---|---|
| `games` (row `cs2`), `item_classes` for it, `currencies` (United States dollar, euro, pound, Danish krone, Polish zloty, Brazilian real, Turkish lira, and the other European Central Bank currencies), `release_cohorts` 1 to 5 (300, 1,500, 5,000, 10,000, 20,000 pages added; SEO-2) | Migration (`InsertData`) |
| `games` row of the second-vertical pilot (`mtg`, or `osrs` as the fallback; POS-6), its `item_classes` and the pilot cohort `release_cohorts` 90 (size limit 500, outside the sequence of SEO-2) | Migration of the pilot task in `docs/tasks/EXP-expansion.md` |
| `marketplaces`, `indexes` | `MarketplaceConfigurationSyncJob`, from configuration at start |
| `rarities`, `item_categories`, `items`, `item_variants`, `containers` and contents, `collections`, `slugs` | `CatalogueImportJob` |
| `container_rarity_odds` | `CatalogueImportJob` from a versioned JSON file in `Ingestion/Catalogue/CounterStrike2/` (verify the published odds) |
| `exchange_rates`, all price tables | Worker jobs |
| `content_pages`, `search_documents`, `page_index_states`, `game_updates`, `internal_links`, `link_graph_reports`, `indexation_checks`, `distribution_posts`, `inventory_imports` | Worker jobs |
| `crawler_hits_daily` (and `page_index_states.last_crawled_at_utc`) | The crawler hit recorder of the web host, through `ICrawlerHitWriter` |
| `operational_flags` (row `DistributionPaused`, not set) | Migration (`InsertData`) |
| `validation_event_counts`, `validation_sign_ups` | The validation endpoints of the web host |
| `distribution_settings`, `bot_installations`, `bot_channel_subscriptions`, `bot_watches`, `newsletter_issues`, `growth_indicator_snapshots` | Worker jobs and bots in `Worker/Distribution/` |
| `visit_counters` | The visit beacon endpoint and the page-view counter, both through `IVisitCounterWriter` |

**Sample data set** (`Data/Seeding/SampleData/`, loaded by `--seed-sample-data` and by the test fixture). Deterministic: fixed JSON for the catalogue and a price generator seeded with 20261216, anchored at a supplied "now" (tests use 2027-01-01 12:00; local development uses the current time).

- 1 game; 8 item classes; 10 categories; 5 rarities; 40 items (24 weapon skins, 2 knives, 5 stickers, 3 cases, 2 keys, 2 agents, 2 charms); about 200 variants; 2 collections; 3 containers with contents and odds.
- 4 marketplaces (`Skinport`, `Waxpeer`, `BitSkins`, `SteamCommunityMarket`); summaries for 90 percent of series; 5 variants with one marketplace only, 3 with none (to exercise `NoIndex` and `Hidden`).
- 2 days of raw observations, 7 days of hourly rollups, 120 days of daily rollups and reference prices.
- 2 indexes with 120 daily values; movers; capitalisation snapshots; exchange rates for 120 days.
- Cohort 1 open with 20 `Indexable` pages; 1 redirect; 6 content pages; search documents.
- 2 users (`free@example.test`, `plus@example.test`), 1 watchlist with one item entry, one variant entry and one index entry, 2 alerts (one one-time on the reference price with one channel, one repeating on the lowest ask with two channels), 1 portfolio with 5 holdings and a shared value card, 1 finished inventory import, 1 confirmed and 1 pending newsletter subscription, 1 API key.
- 1 game update with 3 released entities and its release page; 3 distribution posts (`Sent`, `Held`, `Failed`); 7 days of `crawler_hits_daily`; 1 `link_graph_reports` row; 1 `indexation_checks` row for cohort 1.

## 6. Migration policy (REPO-4)

- The launch schema is created in the foundation wave by four migrations, written one after another by four data-platform tasks marked `schema: yes`: `LaunchCatalogue` (section 2.1, `currencies`, `slugs`, `url_redirects`), `LaunchMarketData` (2.2, 2.3), `LaunchSiteOperations` (2.4, `job_runs`, `connector_health`, `cache_invalidation_events`, `distribution_posts`, `operational_flags`), `LaunchAccounts` (2.5, and the rest of 2.6).
- Two later migrations complete the schema of this document, each written by one data-platform task marked `schema: yes` after the four launch migrations: `Dat084AddValidation` (section 2.7) and `Dat085AddGrowthAndDistribution` (section 2.8 and the two added columns of `distribution_posts`). `milestone:launch-schema` means the four launch migrations; features that need sections 2.7 or 2.8 wait for `table:validation` or `table:growth-and-distribution`.
- Names: `dotnet ef migrations add <PascalCaseName> --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web` (Web is the only host, architecture section 2.1). Later migrations are named `<TaskIdentifierWithoutHyphen><Description>`, for example `Dat031AddItemAliases`.
- Only one `schema: yes` task is in progress at a time. It rebases on `main` immediately before creating the migration so the model snapshot never conflicts. A merged migration is never edited.
- Migrations run at application start and are expand-only (architecture section 9.4). A column or table is removed in a later pull request than the code that stopped using it.
- Full-text indexes and column collations are added with `migrationBuilder.Sql`. Each migration has an integration test that applies all migrations to an empty MySQL 8.4 container.
- Feature tasks that need a new table ask for a schema task; they do not create migrations themselves.

## 7. Read models

Each row is one interface `I<Name>Query` with one method `GetAsync` in `Data/Queries/<Area>/`, returning an immutable record `<Name>ReadModel` (or `null` when not found). Every price in a read model is a `PriceReadModel(Amount, CurrencyCode, MarketplaceName, MarketplaceSlug, ObservedAtUtc)` (DATA-3). Page tasks depend on these names.

| Query | Inputs | Output (main fields) | Used by |
|---|---|---|---|
| `GameList` | — | released games with slug, name, item count | navigation, home, route constraint |
| `HomePage` | — | games with capitalisation and change, headline indexes with sparkline points, top movers, latest content | `/` |
| `GameHub` | `gameSlug` | game, categories with counts, indexes, capitalisation series (30 days), movers (top 5 each), newest items and containers | `/{game}/` |
| `ItemList` | `gameSlug`, `categoryPath`, filter (rarity, price range), sort, page | category, breadcrumb, items (name, slug, image, rarity, reference price, 7-day change, marketplace count, sparkline), total count | list pages |
| `ItemPage` | `gameSlug`, `itemSlug` | item, index state, breadcrumb, variants with reference price, lowest price and marketplace, spread, changes; collections and containers containing it; index memberships; related items | item page |
| `VariantPage` | `gameSlug`, `itemSlug`, `variantSlug` | variant, index state, per-marketplace rows (listed ask, buyer fee, total buyer price, quantity, fee-adjusted proceeds, observed time, listing address), statistics for 7, 30, 90, 365 days | variant page |
| `MarketplaceComparison` | `variantIdentifier` | per-marketplace rows as above, ordered by total buyer price ascending (listed ask plus the buyer fee of `Marketplaces:<Name>:Fees`; a row whose buyer fee is not confirmed has no total and is placed by its listed ask), ties by most recent observation; affiliate status is not an input (PROD-1, MON-5) | item and variant pages, API |
| `PriceHistory` | `variantIdentifier`, optional `marketplaceIdentifier`, `fromUtc`, `toUtc`, granularity | ordered points (time, open, high, low, close, quantity), carried forward | charts, API, account data endpoint |
| `ContainerList` | `gameSlug`, sort, page | containers with price, expected value, return ratio | `/{game}/cases/` |
| `ContainerPage` | `gameSlug`, `containerSlug` | container, key, contents by rarity with odds and prices, expected value, return ratio, valuation history (90 days) | case page |
| `CollectionList` / `CollectionPage` | `gameSlug` / plus `collectionSlug` | collections with item count and total value / items by rarity with prices | collection pages |
| `Movers` | `gameSlug`, `windowKey`, direction | ranked rows with prices and change | movers pages, hub, API |
| `MarketplaceList` | — | displayed marketplaces with fees, item coverage, share of cheapest prices | `/marketplaces/` |
| `MarketplacePage` | `marketplaceSlug` | marketplace, fees with verification date, coverage per game, cheapest-share history, profile content | marketplace page |
| `MarketplaceVersus` | `firstSlug`, `secondSlug` | both marketplaces, fee comparison, overlap count, average price difference, sample items | comparison page |
| `IndexList` / `IndexPage` | — / `indexSlug` | indexes with value and change / index, constituents with weights, statistics, methodology path | index pages |
| `IndexValues` | `indexIdentifier`, `fromUtc`, `toUtc`, granularity | ordered values | charts, API, embeds |
| `MarketCapitalisation` | scope, `fromUtc`, `toUtc` | ordered snapshots | hub, statistics, API |
| `Statistics` | `topicSlug` | named figures with date and source | statistics pages |
| `ContentPage` / `ContentList` | `urlPath` / `contentType`, page | metadata and source path / list of metadata | editorial pages |
| `UpdatePage` | `gameSlug`, `updateSlug` | content metadata, the `game_updates` row, the items, containers and collections released (`game_update_entities`) with first observed price, current reference price and change, index change and top movers since the update | release pages |
| `GameUpdateList` | `gameSlug`, limit | newest published updates and upcoming events | hub and home "new" modules, weekly email |
| `AllItemsPage` | `gameSlug`, order, choices, page | every served item, most valuable first, cheapest first or by name, 500 links per page, total count; on its own what it can be narrowed down to, with counts | `/{game}/all-items/` |
| `ShareCard` | `pageType`, `entityIdentifier` | name, main value, 30-day change, last 30 daily closes, source note, date | share-card images (`og:image`) |
| `CalculatorPrices` | list of `variantIdentifier` or market hash names | reference price, per-marketplace price and fee settings | tools |
| `Search` | `text`, optional `gameSlug`, limit | ranked documents that hold every word (named game or list, exact title, whole words, start of the title, parts of words, search text; then the most valuable). Only where there are none: similar titles, with the full-text index as candidates | `/search/`, suggestions |
| `PageIndexState` | `urlPath` | state and cohort | SEO plumbing |
| `SitemapFiles` / `SitemapUrls` | — / `fileName` | file names with last modification / paths with last modification | sitemaps |
| `Redirects` | — | all redirect rows | redirect middleware |
| `ExchangeRates` | — | latest rate per selectable currency | currency script, API |
| `AccountState` | `userIdentifier` | display name, plan, entitlements, watched item, variant and index identifiers | `/account/state.json` |
| `Entitlements` | `userIdentifier` | plan name and every limit listed under `entitlements` in section 2.6, with today's `export_usage_counters` | `IEntitlementService`, account pages, export endpoints |
| `Watchlist`, `AlertList`, `Portfolio` | `userIdentifier` (and the list or portfolio identifier) | the user's rows joined to current reference prices; watchlist entries carry their target type and change since added; alerts carry their channels, state and price basis | account pages |
| `AlertNotificationHistory` | `userIdentifier`, limit (50) | the newest `alert_events` with outbox status per channel | `/account/alerts/` |
| `InventoryImportResult` | `resultToken` | status, totals, top items, value by category, holdings with current reference price and change | inventory value tool |
| `SharedPortfolioCard` | `shareToken` | the `share_card_snapshot` of a portfolio with `is_share_enabled = 1`; null otherwise | `/share/{token}/` and its image |
| `NewsletterSubscription` | `userIdentifier` or token hash | list, status, dates | settings, confirm and unsubscribe pages |
| `DistributionPostList` | state, channel, page | posts with state, approval state and external identifier | owner's review page, manual queue |
| `IndexationDashboard` | — | cohorts with their newest `indexation_checks` row, newest `link_graph_reports` row, crawler hits of 7 and 30 days per crawler and status, share of indexable pages crawled in 30 days | owner's weekly dashboard |
| `LinkGraphProblems` | problem type, page | pages below the inbound-link minimum or beyond the click depth; links to hidden, redirected or missing targets | owner's weekly dashboard |

Cache durations and tags for each read model equal those of the page type that uses it (architecture section 3.3); account read models, `InventoryImportResult`, `SharedPortfolioCard` and the owner's dashboard read models are not cached.
