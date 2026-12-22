# Albion Online Data Project

Lowest offers of seven cities on the European server, uploaded by players. Terms, limits and measurements: `docs/expansion/sources/albion-online.md`.

- One connector class per city, each a marketplace. One request covers all cities, so the first city that is polled reads the prices and the others share them (`AlbionOnlinePriceSnapshot`). A round that is cut short is continued by the next poll.
- All requests use the client, and so the request limit, of the connector `AlbionOnlineData:RequestConnectorName`.
- An offer nobody has seen for `MaximumPriceAgeHours` is left out. The time a player saw a price goes to `marketplace_listing_summaries.reported_at_utc` and is what the item page shows.
- `IAlbionOnlineTradeClient` reads the daily trades: the median of the city averages and the units of all cities.

## Renewing the item list

The source knows identifiers only. Names, tiers and categories come with the site in `AlbionOnlineItems.json`. After an update of the game:

1. Download `formatted/items.txt` and `items.json` from https://github.com/ao-data/ao-bin-dumps into an empty folder.
2. Run `python3 infrastructure/albion_online_items.py <folder>`. It asks the source which items were traded in the last half year and takes some minutes, because the source limits requests.
3. Look at the difference, run the tests and publish. `AlbionOnlineCatalogueImportJob` adds the new items. It does not yet add a new enchantment level to an item that exists; the shared catalogue writer writes the versions of an item once.
