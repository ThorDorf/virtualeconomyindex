# Jobs: phase 0 operator checklist

Jobs run only inside a `GET /jobs/run?key=<Owner:Key>` call (URL cron, every 5 minutes); one job by hand: add `&job=<JobName>`.

## Phase 0 jobs and their order at first start

| Job | Schedule | Writes |
|---|---|---|
| `MarketplaceConfigurationSyncJob` | at the first call, then every call | `marketplaces` rows from `Marketplaces:*` and `Connectors:*` |
| `CatalogueImportJob` | at the first call, then 21600 | `items`, `item_variants`, `rarities`, `slugs`, containers, collections |
| `ConnectorPollingJob:<ConnectorName>` | `Jobs:ConnectorPollingJob:<ConnectorName>:IntervalSeconds` | `price_observations`, `marketplace_listing_summaries`, `connector_health` |
| `HourlyRollupJob` | 600 | `price_rollups_hourly`, `reference_price_hourly` |
| `DailyRollupJob` | 3600 | `price_rollups_daily`, `reference_price_daily` |
| `DataRetentionJob` | daily 03:30 | deletes rows past `Retention:*` |

The pipeline order is the order of the table, as `Jobs/PipelineProof/PricesFlowingTests` proves. At the first call every
job is due at the same moment, so the runner takes them by name: `CatalogueImportJob` first, then the polling jobs, and
`MarketplaceConfigurationSyncJob` after them. A switched-on polling job therefore fails once ("no marketplaces row") and
succeeds at the next call. `CatalogueImportJob` fails until `Connectors:ByMykelCatalogue:Enabled` is true or a last good
copy is in `Storage:CatalogueDataDirectory`; a poll before the catalogue exists only counts unmatched names.

## Switching a connector on or off

The kill switch is `Connectors:<ConnectorName>:Enabled`, read at every step. ByMykel catalogue, Skinport, White.market,
Waxpeer, Market.CSGO and CSFloat ship with `true`: they are the keyless sources that give PROD-5 its 3 marketplaces with a current
price. Every other fragment ships with `false`.

| Connector | Phase | Kill switch | Fragment (`site/src/VirtualEconomyIndex.Ingestion/Configuration/`) |
|---|---|---|---|
| ByMykel catalogue | 0 | `Connectors:ByMykelCatalogue:Enabled` | `Ingestion.ByMykelCatalogue.json` |
| Skinport | 0 | `Connectors:Skinport:Enabled` | `Ingestion.Skinport.json` |
| White.market | 0 | `Connectors:WhiteMarket:Enabled` | `Ingestion.WhiteMarket.json` |
| Steam Community Market | 0 | `Connectors:SteamCommunityMarket:Enabled` | `Ingestion.SteamCommunityMarket.json` |
| Waxpeer | 1 | `Connectors:Waxpeer:Enabled` | `Ingestion.Waxpeer.json` |
| BitSkins | 1 | `Connectors:BitSkins:Enabled` | not built yet |
| Market.CSGO | 1 | `Connectors:MarketCsgo:Enabled` | `Ingestion.MarketCsgo.json` |
| CSFloat | 2 | `Connectors:CsFloat:Enabled` | `Ingestion.CsFloat.json` |
| DMarket | 2 | `Connectors:DMarket:Enabled` | not built yet |
| European Central Bank | with the currency selector | `Connectors:EuropeanCentralBank:Enabled` | `Ingestion.EuropeanCentralBank.json` |

Either way is live within minutes (HOST-5): merge a change of `Enabled` in the fragment to `main`, or add the GitHub
secret `CONNECTORS__<CONNECTORNAME>__ENABLED` (`true` or `false`), which the publish workflow writes into `web.config`
and which overrides the fragment, then re-run the publish workflow. In an emergency the same variable can be edited in
`web.config` through the simply.com file manager; merge the same change too, because the next publish overwrites it.
`Connectors:<ConnectorName>:DisplayEnabled` hides a source's prices without stopping requests.
**`SteamCommunityMarket` stays off** until the owner has re-read the Steam Subscriber Agreement (DATA-4). It is the first
connector switched off on any complaint.

## Health

```sql
SELECT * FROM connector_health ORDER BY connector_name;
SELECT run.job_name, run.started_at_utc, run.finished_at_utc, run.status, run.processed_count, run.failed_count, run.summary
FROM job_runs AS run
WHERE run.identifier = (SELECT MAX(newest.identifier) FROM job_runs AS newest WHERE newest.job_name = run.job_name)
ORDER BY run.job_name;
SELECT marketplace.connector_name, COUNT(summary.variant_identifier) AS fresh_summaries, MAX(summary.last_seen_at_utc) AS newest_seen_at_utc
FROM marketplaces AS marketplace
LEFT JOIN marketplace_listing_summaries AS summary ON summary.marketplace_identifier = marketplace.identifier
    AND summary.last_seen_at_utc >= UTC_TIMESTAMP() - INTERVAL 360 MINUTE  -- ReferencePrice:MaximumAgeMinutes
GROUP BY marketplace.connector_name ORDER BY marketplace.connector_name;
```
