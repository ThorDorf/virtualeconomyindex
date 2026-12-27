# Path of Exile and Path of Exile 2 connectors

- Host: `https://web.poecdn.com/`, no key. Documentation: https://www.pathofexile.com/developer/docs/reference ("Currency Exchange").
- Source record, terms and attribution: `docs/expansion/sources/path-of-exile.md`.

## Two games

`PathOfExileConnector` and `PathOfExile2Connector` are the same code (`PathOfExileExchangeConnector`) with their own configuration: `Ingestion.PathOfExile.json` and `Ingestion.PathOfExile2.json`. The import jobs work the same way. Path of Exile 2 has the realm `poe2` in its address, is priced in Exalted Orbs (`POEEXALTED`) and has its own leagues. It asks for at most 3 hours per poll and 2 days of history per run, half as many as the first game, so after a start its window is complete after eight polls. What follows names the first game; the second has the same files with a 2.

## Behaviour

- One request is one full hour of trades, for all leagues. The connector keeps the last 24 hours in memory and requests only what is missing, at most `MaximumHoursPerPoll` hours per poll, so after a start the window is complete after a few polls (two for Path of Exile 2). Until then there are prices but no 24-hour volume.
- The price of an item is what was paid on average, weighted by amount, in the last hour with trades. Trades for Divine Orbs count at that hour's price of a Divine Orb. Prices are in Chaos Orbs (`POECHAOS`) and never converted (decision URL-3).
- The Chaos Orb itself is the unit and has no price.
- `PathOfExileCatalogueImportJob` takes names and categories from `CatalogueImport:PathOfExile:Items` (`Ingestion.Game.PathOfExile.json`), because the source has none. An item that is not listed is counted as unmatched and appears in the log.
- `PathOfExileHistoryImportJob` imports one hour of every day since the start of the league.

## When a new league starts

1. The prices of the old league are still in the database, and one line through both leagues would be wrong. Before the switch, write a migration that deletes this game's rows from `source_price_daily`, `reference_price_daily`, `reference_price_hourly` and `reference_prices`, and the values of `poe-currency`. **Not built yet** (`docs/tasks/done/EXP-033.md`). Path of Exile 2 has no index yet.
2. Set `League` (spelled as in the data) and `LeagueStartsOn` (the first full day) in `Ingestion.PathOfExile.json`.
3. Lower `Movers:Games:<game>:MinimumTradedDays` in `Worker.MoversJob.json`: it counts the days of the new league, so with 28 the lists of rises and falls stay empty for four weeks. 6 is enough after the first week; put it back to 28 after a month.
4. Add new items to `Ingestion.Game.PathOfExile.json`; the poll logs those it does not know.

Until the switch the page keeps the last prices for 6 hours and then shows none.

Every address stays as it is.
