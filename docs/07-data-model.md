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
- **Foreign keys** are declared everywhere except on partitioned tables (MySQL does not support them there). User-owned tables cascade on user deletion; catalogue references restrict.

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
users ── user_external_logins, magic_link_tokens, notification_channels, watchlists, alerts ── alert_events,
         portfolios ── portfolio_holdings, portfolio_valuation_daily, subscriptions, entitlements,
         api_keys ── api_usage_counters
notification_outbox, billing_webhook_events, affiliate_clicks
job_runs, connector_health, cache_invalidation_events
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
| `marketplace_type` | `VARCHAR(32)` | no | `PeerToPeer`, `OperatorStock`, `CommunityMarket`, `InGameExchange` |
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

**`price_observations`** — partitioned (section 3). Primary key `(variant_identifier, marketplace_identifier, observed_at_utc)`; IX `(observed_at_utc)`. No `identifier`, no `created_at_utc`, no foreign keys.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `variant_identifier` | `INT` | no | |
| `marketplace_identifier` | `SMALLINT` | no | |
| `observed_at_utc` | `DATETIME(0)` | no | |
| `price` | `DECIMAL(18,4)` | yes | Null = no longer listed |
| `quantity` | `INT` | yes | |

**`price_rollups_hourly`** — partitioned. Primary key `(variant_identifier, marketplace_identifier, bucket_start_utc)`; IX `(bucket_start_utc)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `bucket_start_utc` | `DATETIME(0)` | no | Start of the hour |
| `open_price`, `high_price`, `low_price` | `DECIMAL(18,4)` | yes | From priced observations in the bucket; null when none |
| `close_price` | `DECIMAL(18,4)` | yes | Last observation; null when it was a delisting |
| `close_quantity` | `INT` | yes | |
| `observation_count` | `SMALLINT` | no | |

**`price_rollups_daily`** — partitioned. Same columns with `bucket_date DATE` in place of `bucket_start_utc`. Primary key `(variant_identifier, marketplace_identifier, bucket_date)`; IX `(bucket_date)`.

**`reference_prices`**. Primary key `(variant_identifier)`. One neutral price per variant (rule in architecture section 8, `ReferencePrice:*`).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `price` | `DECIMAL(18,4)` | yes | Median of eligible lowest asks |
| `lowest_price`, `highest_price` | `DECIMAL(18,4)` | yes | Cheapest and dearest marketplace |
| `lowest_marketplace_identifier` | `SMALLINT` | yes | FK |
| `marketplace_count` | `TINYINT` | no | Sources used |
| `spread_percent` | `DECIMAL(9,4)` | yes | `(lowest ask − highest bid) ÷ lowest ask × 100`; null when no bid exists (product specification section 4) |
| `total_quantity` | `INT` | no | Sum over marketplaces |
| `listed_value` | `DECIMAL(20,4)` | no | Sum of price × quantity |
| `change_percent_24_hours`, `change_percent_7_days`, `change_percent_30_days` | `DECIMAL(9,4)` | yes | Against history |
| `liquidity_score` | `TINYINT` | yes | 0 to 100; methodology page defines it |
| `price_changed_at_utc`, `calculated_at_utc` | `DATETIME(0)` | no | |

**`reference_price_hourly`** — partitioned. Primary key `(variant_identifier, bucket_start_utc)`. Columns: `price DECIMAL(18,4)` null; `marketplace_count TINYINT`; `total_quantity INT`. Written only when the price changed in the hour.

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
| `base_value`, `base_date` | `DECIMAL(18,4)`, `DATE` | no | 1000 on the base date |
| `divisor` | `DECIMAL(30,10)` | no | Adjusted at each rebalance so the value is continuous |
| `current_value`, `previous_close_value` | `DECIMAL(18,4)` | yes | |
| `current_value_at_utc` | `DATETIME(0)` | yes | |
| `status` | `VARCHAR(32)` | no | `Draft`, `Live`, `Retired` |

**`index_constituents`**. Primary key `(index_identifier, effective_from_date, variant_identifier)`; IX `(index_identifier, effective_to_date)`. Columns: `effective_to_date DATE` null (null = current); `units DECIMAL(24,10)` (multiplier applied to the price); `weight DECIMAL(12,10)` (share at rebalance); `position SMALLINT`.

**`index_values`**. Primary key `(index_identifier, granularity, period_start_utc)`. Columns: `granularity VARCHAR(16)` (`FiveMinute`, `Daily`); `period_start_utc DATETIME(0)`; `value DECIMAL(18,4)`; `open_value`, `high_value`, `low_value DECIMAL(18,4)` null (daily rows); `coverage_percent DECIMAL(5,2)`; `constituent_count SMALLINT`; `is_final TINYINT(1)` (the daily close). `FiveMinute` rows are kept 90 days; `Daily` rows forever.

**`movers_snapshots`** (`identifier BIGINT`). UQ `(game_identifier, window_key, direction, position)`. Only the latest snapshot exists. Columns: `game_identifier`; `window_key VARCHAR(8)` (`24-hours`, `7-days`, `30-days`; TECH-14); `direction VARCHAR(8)` (`Gainers`, `Losers`); `position SMALLINT`; `variant_identifier INT` FK; `price`, `previous_price DECIMAL(18,4)`; `change_percent DECIMAL(9,4)`; `calculated_at_utc`.

**`market_capitalisation_snapshots`**. Primary key `(scope_type, scope_identifier, snapshot_at_utc)`. Columns: `scope_type VARCHAR(16)` (`Game`, `ItemClass`, `Category`); `scope_identifier INT`; `snapshot_at_utc`; `is_daily_close TINYINT(1)`; `listed_value DECIMAL(22,4)`; `estimated_capitalisation DECIMAL(22,4)` null (needs `estimated_supply`); `variant_count`, `priced_variant_count INT`. Hourly rows are kept 90 days; daily closes forever.

### 2.4 URLs, indexation, search, content

**`slugs`** (`identifier INT`). UQ `(scope_key, slug)`; IX `(entity_type, entity_identifier)`. Registry of every slug ever issued. Columns: `scope_key VARCHAR(120)` (for example `game:1:item`, `item:5321:variant`, `global:marketplace`); `slug VARCHAR(80)`; `entity_type VARCHAR(32)`; `entity_identifier INT`; `is_current TINYINT(1)`.

**`url_redirects`** (`identifier INT`). UQ `from_path`. Columns: `from_path VARCHAR(255)` binary collation; `to_path VARCHAR(255)` null; `status_code SMALLINT` (301, or 410 with null target); `reason VARCHAR(200)`.

**`release_cohorts`** (`identifier SMALLINT`). UQ `cohort_number`. Columns: `cohort_number SMALLINT`; `size_limit INT`; `status VARCHAR(32)` (`Planned`, `Open`, `Closed`); `opened_at_utc` null; `page_count`, `indexed_page_count INT`; `indexed_share DECIMAL(5,4)`; `share_checked_at_utc` null.

**`page_index_states`** (`identifier INT`). UQ `url_path`; IX `(page_type, entity_identifier)`, `(state, sitemap_file_name)`, `(cohort_identifier, search_engine_is_indexed)`. One row per programmatic or editorial page (SEO-2).

| Column | Type | Null | Meaning |
|---|---|---|---|
| `page_type` | `VARCHAR(32)` | no | `Item`, `Variant`, `Container`, `Collection`, `ItemList`, `Marketplace`, `MarketplaceComparison`, `Index`, `Content`, `Tool`, `Static` |
| `game_identifier` | `SMALLINT` | yes | FK |
| `entity_identifier` | `INT` | yes | Row in the table of that page type |
| `url_path` | `VARCHAR(255)` binary | no | With leading and trailing slash |
| `state` | `VARCHAR(16)` | no | `Hidden`, `NoIndex`, `Indexable` |
| `passes_data_quality` | `TINYINT(1)` | no | Rule for the type passed (SEO-1) |
| `data_quality_reason` | `VARCHAR(200)` | yes | Why it failed |
| `release_priority` | `INT` | no | Higher first when a cohort fills (listed value rank) |
| `cohort_identifier` | `SMALLINT` | yes | FK; set when released |
| `released_at_utc` | `DATETIME(0)` | yes | |
| `sitemap_file_name` | `VARCHAR(120)` | yes | Stable once set (SEO-5) |
| `content_changed_at_utc` | `DATETIME(0)` | no | Sitemap `lastmod`; at most one change per day for price pages |
| `index_now_submitted_at_utc` | `DATETIME(0)` | yes | |
| `search_engine_coverage_state` | `VARCHAR(64)` | yes | From Search Console |
| `search_engine_is_indexed` | `TINYINT(1)` | yes | |
| `search_engine_checked_at_utc` | `DATETIME(0)` | yes | |

State rule: `Hidden` when the entity has never had a price; `Indexable` when `passes_data_quality = 1` and `cohort_identifier` refers to a cohort that is `Open` or `Closed`; otherwise `NoIndex`. Editorial and static pages are `Indexable` on publication; they are the ungated cohort 0 of SEO-2, stored with a null `cohort_identifier`. Release-day pages (at most 60 per release) join the currently open cohort without counting toward its `size_limit`.

**`search_documents`** (`identifier INT`). UQ `(document_type, entity_identifier)`; `FULLTEXT (title, search_text) WITH PARSER ngram`; IX `(title)` for prefix matching (TECH-10). Columns: `document_type VARCHAR(32)` (`Item`, `Container`, `Collection`, `Marketplace`, `Index`, `Content`); `entity_identifier INT`; `game_identifier SMALLINT` null; `title VARCHAR(200)`; `search_text VARCHAR(1000)` (aliases, category, weapon names); `url_path VARCHAR(255)`; `image_file_name VARCHAR(120)` null; `popularity_score INT` (ranking tie-break). Not partitioned (full-text indexes are not allowed on partitioned tables).

**`content_pages`** (`identifier INT`). UQ `source_path`, UQ `url_path`. Metadata of Markdown files in `/content`; the body stays in the file. Columns: `content_type VARCHAR(32)` (`Article`, `GlossaryTerm`, `Methodology`, `MarketplaceProfile`, `Statistics`, `Update`, `Legal`, `Author`); `source_path VARCHAR(255)`; `url_path VARCHAR(255)`; `title VARCHAR(200)`; `description VARCHAR(320)`; `author_slug VARCHAR(80)` null; `game_identifier SMALLINT` null; `related_entity_type VARCHAR(32)` null; `related_entity_identifier INT` null; `published_on DATE` null; `updated_on DATE`; `is_draft TINYINT(1)`; `content_hash CHAR(64)`.

### 2.5 Accounts and retention features

**`users`** (`identifier BIGINT`) — ASP.NET Core Identity user. UQ `normalized_user_name`; IX `normalized_email`. Identity columns: `user_name`, `normalized_user_name`, `email`, `normalized_email VARCHAR(256)`; `email_confirmed`; `security_stamp`, `concurrency_stamp VARCHAR(64)`; `lockout_end_utc`; `lockout_enabled`; `access_failed_count`; the password, telephone and two-factor columns exist and stay unused. Added columns: `display_name VARCHAR(60)`; `preferred_currency_code VARCHAR(10)`; `last_signed_in_at_utc` null; `marketing_consent_at_utc` null.

**`user_external_logins`**. Primary key `(login_provider, provider_key)`; IX `(user_identifier)`. Columns: `login_provider VARCHAR(64)` (`Steam`, `Google`); `provider_key VARCHAR(128)` (Steam identifier or Google subject); `provider_display_name VARCHAR(100)` null; `user_identifier BIGINT` FK. The remaining Identity tables (`user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims`) are created with their standard columns.

**`magic_link_tokens`** (`identifier BIGINT`). UQ `token_hash`; IX `(expires_at_utc)`. Columns: `email VARCHAR(256)`; `user_identifier BIGINT` null FK; `token_hash CHAR(64)`; `expires_at_utc`; `consumed_at_utc` null.

**`notification_channels`** (`identifier BIGINT`). IX `(user_identifier)`. Columns: `user_identifier` FK; `channel_type VARCHAR(32)` (`Email`, `Telegram`, `Discord`, `WebPush`, `Webhook`); `address VARCHAR(1000)` (email, chat identifier, URL or push subscription JSON); `is_verified`, `is_enabled TINYINT(1)`; `verified_at_utc` null.

**`watchlists`** (`identifier BIGINT`): `user_identifier` FK; `name VARCHAR(60)`; `is_default TINYINT(1)`. **`watchlist_items`**: primary key `(watchlist_identifier, variant_identifier)`; `added_at_utc`; `note VARCHAR(200)` null.

**`alerts`** (`identifier BIGINT`). IX `(user_identifier)`, `(is_enabled, variant_identifier)`.

| Column | Type | Null | Meaning |
|---|---|---|---|
| `user_identifier` | `BIGINT` | no | FK |
| `variant_identifier` / `index_identifier` | `INT` / `SMALLINT` | yes | Exactly one is set |
| `marketplace_identifier` | `SMALLINT` | yes | Null = reference price |
| `condition_type` | `VARCHAR(32)` | no | `PriceAbove`, `PriceBelow`, `ChangePercentAbove`, `ChangePercentBelow`, `AllTimeHigh`, `AllTimeLow`, `BackInStock` (the alert types of product specification section 6.3; `BackInStock` is reserved and not offered at launch) |
| `threshold_value` | `DECIMAL(18,4)` | yes | |
| `window_key` | `VARCHAR(8)` | yes | For change conditions |
| `notification_channel_identifier` | `BIGINT` | no | FK |
| `cooldown_minutes` | `INT` | no | Default 1440 |
| `is_enabled` | `TINYINT(1)` | no | |
| `last_triggered_at_utc` | `DATETIME(0)` | yes | |

**`alert_events`** (`identifier BIGINT`). UQ `(alert_identifier, trigger_bucket_utc)`. Columns: `alert_identifier` FK; `trigger_bucket_utc DATETIME(0)` (trigger time floored to the cooldown); `observed_value DECIMAL(18,4)`; `notification_outbox_identifier BIGINT` null.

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

**`portfolios`** (`identifier BIGINT`): `user_identifier` FK; `name VARCHAR(60)`; `display_currency_code VARCHAR(10)`. **`portfolio_holdings`** (`identifier BIGINT`), IX `(portfolio_identifier)`, `(variant_identifier)`: `portfolio_identifier`, `variant_identifier` FK; `quantity DECIMAL(18,4)`; `purchase_price DECIMAL(18,4)` null; `purchased_on DATE` null; `source_name VARCHAR(32)` (`Manual`, `InventoryImport`); `note VARCHAR(200)` null. **`portfolio_valuation_daily`**: primary key `(portfolio_identifier, valuation_date)`; `total_value DECIMAL(20,4)`; `total_cost DECIMAL(20,4)` null; `holding_count`, `priced_holding_count INT`.

### 2.6 Money, API, operations

**`subscriptions`** (`identifier BIGINT`). UQ `(provider_name, provider_subscription_identifier)`; IX `(user_identifier)`. Columns: `user_identifier BIGINT` null (set null on account deletion); `provider_name VARCHAR(32)`; `provider_customer_identifier`, `provider_subscription_identifier VARCHAR(100)`; `plan_name VARCHAR(32)`; `billing_period VARCHAR(16)` (`Monthly`, `Yearly`); `status VARCHAR(32)` (`Trialing`, `Active`, `PastDue`, `Paused`, `Cancelled`, `Expired`; `Trialing` is reserved and unused, because MON-2 offers no trial); `currency_code VARCHAR(10)`; `current_period_ends_at_utc`; `cancels_at_period_end TINYINT(1)`; `updated_at_utc`.

**`entitlements`**. Primary key `(user_identifier)`. Columns: `plan_name VARCHAR(32)` (`Free`, `Plus`, `Pro`); `source_name VARCHAR(32)` (`Subscription`, `Manual`, `Promotion`); `subscription_identifier BIGINT` null; `valid_until_utc` null; `updated_at_utc`. No row means `Free`.

**`billing_webhook_events`** (`identifier BIGINT`). UQ `(provider_name, provider_event_identifier)`. Columns: `provider_name VARCHAR(32)`; `provider_event_identifier VARCHAR(100)`; `event_type VARCHAR(100)`; `payload JSON`; `processed_at_utc` null; `processing_error VARCHAR(500)` null.

**`api_keys`** (`identifier BIGINT`). UQ `key_hash`; IX `(user_identifier)`. Columns: `user_identifier` FK; `name VARCHAR(60)`; `key_prefix CHAR(12)`; `key_hash CHAR(64)`; `tier_name VARCHAR(32)`; `last_used_on DATE` null; `revoked_at_utc` null.

**`api_usage_counters`**. Primary key `(api_key_identifier, usage_date)`. Columns: `usage_date DATE`; `request_count`, `rejected_count BIGINT`. One row per key per day, because the plan limits are daily (monetisation plan section 8).

**`affiliate_clicks`** (`identifier BIGINT`). IX `(marketplace_identifier, clicked_at_utc)`. Columns: `clicked_at_utc`; `marketplace_identifier` FK; `variant_identifier INT` null; `page_type VARCHAR(32)`; `placement VARCHAR(32)`; `is_affiliate_link TINYINT(1)`; `address_hash CHAR(64)` (SHA-256 of address plus a salt that changes daily and is never stored).

**`job_runs`** (`identifier BIGINT`). IX `(job_name, started_at_utc)`. Columns: `job_name VARCHAR(100)`; `started_at_utc`; `finished_at_utc` null; `status VARCHAR(32)` (`Running`, `Succeeded`, `Failed`, `Skipped`); `processed_count`, `failed_count INT`; `summary VARCHAR(1000)` null; `error_text TEXT` null; `host_name VARCHAR(100)`.

**`connector_health`**. Primary key `(connector_name VARCHAR(50))`. Columns: `last_attempt_at_utc`, `last_success_at_utc` null; `last_status_code SMALLINT` null; `consecutive_failure_count INT`; `last_error VARCHAR(500)` null; `last_fetched_count`, `last_matched_count`, `last_unmatched_count`, `last_changed_count INT`; `circuit_state VARCHAR(16)`; `resume_cursor VARCHAR(500)` null.

**`cache_invalidation_events`** (`identifier BIGINT`). Columns: `tag VARCHAR(100)`; `purges_edge TINYINT(1)`; `edge_purged_at_utc` null. Rows older than 1 day are deleted.

## 3. Partitioning, retention and rollups (DATA-2)

**Partitioned tables:** `price_observations` (by `observed_at_utc`), `price_rollups_hourly` and `reference_price_hourly` (by `bucket_start_utc`), `price_rollups_daily` (by `bucket_date`). All use `PARTITION BY RANGE COLUMNS(<column>)`. `price_observations` has one partition per day named `partition_<year>_<month>_<day>` (`VALUES LESS THAN` the next day), so that the 14-day retention is a partition drop (TECH-3). The three rollup tables have one partition per calendar month named `partition_<year>_<month>` (`VALUES LESS THAN` the first day of the next month). Every table has a last partition `partition_future VALUES LESS THAN (MAXVALUE)` so an insert can never fail for a missing partition.

MySQL rules that shape these tables: the partition column must be part of the primary key and of every unique key; partitioned InnoDB tables cannot have foreign keys; they cannot have full-text indexes. Integrity for these tables is enforced by the ingestion pipeline. Entity Framework Core cannot express partitioning, so the migration creates these four tables with `migrationBuilder.Sql`.

**Maintenance** (`PartitionMaintenanceJob`, daily 03:00, and at the end of every `--migrate`):

1. For each rollup table, ensure a partition exists for the current month and the next `Partitioning:MonthsCreatedAhead` (3) months; for `price_observations`, for today and the next `Partitioning:DaysCreatedAhead` (7) days: `ALTER TABLE … REORGANIZE PARTITION partition_future INTO (PARTITION partition_2027_04 VALUES LESS THAN ('2027-05-01'), PARTITION partition_future VALUES LESS THAN (MAXVALUE))`. Log at `Critical` when `partition_future` contains rows.
2. `price_observations`: drop each daily partition whose upper bound is older than `Retention:RawObservationDays` (14) days. No row-by-row delete is needed.
3. `price_rollups_hourly`, `reference_price_hourly`: drop a partition when its upper bound is older than 90 days. Rows therefore live 90 to 120 days; queries for the free tier filter to 90 days (MON-1).
4. `price_rollups_daily`: never dropped.

**Write rule.** An observation is written only when price or quantity differs from `marketplace_listing_summaries`; a delisting is one row with `price NULL, quantity 0`. Bulk insert ignores duplicate primary keys, so a repeated poll is harmless.

**Hourly rollup.** For each `(variant, marketplace, hour)` with at least one observation: `open_price` = first priced observation, `high_price` / `low_price` = maximum / minimum, `close_price` and `close_quantity` = last observation, `observation_count` = count. Recomputed from raw rows for every hour since the previous successful run minus one hour, by upsert.

**Daily rollup.** For each `(variant, marketplace, day)` with at least one hourly row: open of the first hour, maximum high, minimum low, close of the last hour, sum of counts. Recomputed for the current and previous day every hour. The daily close is the state at 00:00 Coordinated Universal Time. Hours and days without change have no row; readers carry the previous close forward. `reference_price_daily` is the exception: it has a row for every day.

**Estimates.** Assumptions (verify after 7 days of ingestion from the sizes `PartitionMaintenanceJob` logs): 6 changed observations and 4 changed hours per series per day; 60 percent of series change on a day; InnoDB row cost including the primary key and fill factor of about 75 bytes (raw, with its index), 105 bytes (rollups), 60 to 90 bytes (reference).

| Table | Launch: 30,000 variants, 120,000 series | Full scale of DATA-2: 100,000 variants, 450,000 series |
|---|---|---|
| `price_observations` (14 days) | 10 million rows, 0.8 GB | 38 million rows, 3 GB |
| `price_rollups_hourly` (90 to 120 days) | 43 to 58 million rows, 5 to 6 GB | 160 to 215 million rows, 17 to 22 GB |
| `price_rollups_daily` (per year) | 26 million rows, 2.8 GB | 99 million rows, 10.5 GB |
| `reference_price_hourly` | 25 million rows, 1.5 GB | 85 million rows, 5 GB |
| `reference_price_daily` (per year) | 11 million rows, 1 GB | 36 million rows, 3.3 GB |
| Everything else | under 1 GB | under 3 GB |
| **Total after year one** | **about 12 GB** | **about 40 to 45 GB, then about 14 GB per year** |

These totals are the figures quoted in DATA-2 (MySQL without compression). Both fit the 160 GB disk of HOST-1. If the disk fills faster than estimated, set `ROW_FORMAT=COMPRESSED KEY_BLOCK_SIZE=8` on `price_rollups_hourly` (verify the gain on a copy first).

## 4. Slug rules (URL-5)

Generation (`Domain/Slugs/SlugGenerator.cs`), applied to the display name:

1. Normalise to Unicode form D and remove combining marks (`ö` → `o`).
2. Lower-case with the invariant culture.
3. Remove `™`, `★`, `'` and `’`; replace `&` with `and`.
4. Replace every run of characters outside `a-z` and `0-9` with one hyphen.
5. Trim hyphens; cut at 80 characters on a hyphen boundary.
6. If the result is empty (a name with no Latin characters), use `<entity-type>-<identifier>`.

Examples: `AK-47 | Redline` → `ak-47-redline`; `★ Karambit | Doppler` → `karambit-doppler`; variant StatTrak Field-Tested → `stattrak-field-tested`; Souvenir Factory New → `souvenir-factory-new`; an item with one variant → `standard`.

Uniqueness: within its scope (`slugs.scope_key`): items, collections, updates per game; variants per item; categories per parent; marketplaces, indexes, content globally per type. On a collision append `-2`, `-3`, … in order of `source_key`. Top-level category slugs may not equal `items`, `cases`, `collections`, `movers`, `updates` or `tools`.

Stability: a slug is assigned once, inside the transaction that creates the entity, and inserted into `slugs`. The catalogue import never regenerates a slug when a name changes. A deliberate rename (a `schema: no` data task) sets the old `slugs` row to `is_current = 0`, inserts the new one, and inserts `url_redirects` rows for every affected path with status 301. A retired slug is never issued to another entity. An item that leaves the game keeps its row, slug and page with `status = Discontinued`.

## 5. Seed and reference data

| Data | How it arrives |
|---|---|
| `games` (row `cs2`), `item_classes` for it, `currencies` (United States dollar, euro, pound, Danish krone, Polish zloty, Brazilian real, Turkish lira, and the other European Central Bank currencies), `release_cohorts` 1 to 5 (300, 1,500, 5,000, 10,000, 20,000 pages added; SEO-2) | Migration (`InsertData`) |
| `marketplaces`, `indexes` | Worker, from configuration at start |
| `rarities`, `item_categories`, `items`, `item_variants`, `containers` and contents, `collections`, `slugs` | `CatalogueImportJob` |
| `container_rarity_odds` | `CatalogueImportJob` from a versioned JSON file in `Ingestion/Catalogue/CounterStrike2/` (verify the published odds) |
| `exchange_rates`, all price tables | Worker jobs |
| `content_pages`, `search_documents`, `page_index_states` | Worker jobs |

**Sample data set** (`Data/Seeding/SampleData/`, loaded by `--seed-sample-data` and by the test fixture). Deterministic: fixed JSON for the catalogue and a price generator seeded with 20261216, anchored at a supplied "now" (tests use 2027-01-01 12:00; local development uses the current time).

- 1 game; 8 item classes; 10 categories; 5 rarities; 40 items (24 weapon skins, 2 knives, 5 stickers, 3 cases, 2 keys, 2 agents, 2 charms); about 200 variants; 2 collections; 3 containers with contents and odds.
- 4 marketplaces (`Skinport`, `Waxpeer`, `BitSkins`, `SteamCommunityMarket`); summaries for 90 percent of series; 5 variants with one marketplace only, 3 with none (to exercise `NoIndex` and `Hidden`).
- 2 days of raw observations, 7 days of hourly rollups, 120 days of daily rollups and reference prices.
- 2 indexes with 120 daily values; movers; capitalisation snapshots; exchange rates for 120 days.
- Cohort 1 open with 20 `Indexable` pages; 1 redirect; 6 content pages; search documents.
- 2 users (`free@example.test`, `plus@example.test`), 1 watchlist, 2 alerts, 1 portfolio with 5 holdings, 1 API key.

## 6. Migration policy (REPO-4)

- The launch schema is created in the foundation wave by four migrations, written one after another by four data-platform tasks marked `schema: yes`: `LaunchCatalogue` (section 2.1, `currencies`, `slugs`, `url_redirects`), `LaunchMarketData` (2.2, 2.3; includes the raw SQL for partitioned tables), `LaunchSiteOperations` (2.4, `job_runs`, `connector_health`, `cache_invalidation_events`), `LaunchAccounts` (2.5, 2.6).
- Names: `dotnet ef migrations add <PascalCaseName> --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker`. Later migrations are named `<TaskIdentifierWithoutHyphen><Description>`, for example `Dat031AddItemAliases`.
- Only one `schema: yes` task is in progress at a time. It rebases on `main` immediately before creating the migration so the model snapshot never conflicts. A merged migration is never edited.
- Migrations are expand-only within a release (architecture section 9.4). A column or table is removed in a later release than the code that stopped using it.
- Full-text indexes, partitions and column collations are added with `migrationBuilder.Sql`. Each migration has an integration test that applies all migrations to an empty MySQL 8.4 container.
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
| `VariantPage` | `gameSlug`, `itemSlug`, `variantSlug` | variant, index state, per-marketplace rows (price, quantity, fee-adjusted proceeds, observed time, listing address), statistics for 7, 30, 90, 365 days | variant page |
| `MarketplaceComparison` | `variantIdentifier` | per-marketplace rows as above | item and variant pages, API |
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
| `UpdatePage` | `gameSlug`, `updateSlug` | content metadata plus the items and containers released | release pages |
| `CalculatorPrices` | list of `variantIdentifier` or market hash names | reference price, per-marketplace price and fee settings | tools |
| `Search` | `text`, optional `gameSlug`, limit | ranked documents (full-text score, then prefix match, then popularity) | `/search/`, suggestions |
| `PageIndexState` | `urlPath` | state and cohort | SEO plumbing |
| `SitemapFiles` / `SitemapUrls` | — / `fileName` | file names with last modification / paths with last modification | sitemaps |
| `Redirects` | — | all redirect rows | redirect middleware |
| `ExchangeRates` | — | latest rate per selectable currency | currency script, API |
| `AccountState` | `userIdentifier` | display name, plan, entitlements, watched variant identifiers | `/account/state.json` |
| `Watchlist`, `AlertList`, `Portfolio` | `userIdentifier` (and the list or portfolio identifier) | the user's rows joined to current reference prices | account pages |

Cache durations and tags for each read model equal those of the page type that uses it (architecture section 3.3); account read models are not cached.
