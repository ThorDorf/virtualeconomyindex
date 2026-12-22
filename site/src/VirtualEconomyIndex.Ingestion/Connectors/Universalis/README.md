# Universalis (Final Fantasy XIV)

Lowest market board prices per data centre, uploaded by players. Terms and limits: `docs/expansion/sources/universalis.md`.

- One connector class per data centre, each a marketplace of its own. Another data centre is a one-line class plus its entries under `Universalis:DataCentres`, `Connectors`, `Marketplaces` and `Jobs` in `Configuration/Ingestion.Universalis.json`, and its slug in `FinalFantasy14:MarketplaceSlugs`.
- The external identifier is the item number of the game, with `-hq` for high quality.
- A price uploaded more than `MaximumPriceAgeHours` ago is returned as no price.
- A group of items the source fails for is left out; a poll that is cut short goes on where it stopped (`resume_cursor`).
- `IUniversalisItemClient` reads the item list (names from XIVAPI) and past sales. Buyer names in the sales are never read.
