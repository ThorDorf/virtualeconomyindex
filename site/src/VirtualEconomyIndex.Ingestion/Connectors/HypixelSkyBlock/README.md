# Hypixel SkyBlock connector

- Host: `https://api.hypixel.net/`, no key. Source record, terms and conditions: `docs/expansion/sources/hypixel-skyblock.md`.
- One request per poll returns every product of the Bazaar. The price is the cheapest offer (`buy_summary`), in SkyBlock Coins (`SKYCOINS`), never converted (decision URL-3).
- A product without an offer, or that was bought instantly fewer than `MinimumWeeklyPurchases` times in seven days, has no price.
- Ten identifiers of the source contain a colon (`LOG:2`). They are stored with a hyphen (`LOG-2`), because a colon separates levels in configuration.
- The game renames things and keeps the identifiers (`DRAGON_HUNTER` is Gravity). Names were compared with the wiki (hypixelskyblock.minecraft.wiki) on 2026-12-22. An item that is live keeps its address when it is renamed.
- An answer older than `MaximumMinutesBehind` fails the poll, so that old prices do not look new.
- `HypixelSkyBlockCatalogueImportJob` takes names and categories from `Ingestion.Game.HypixelSkyBlock.json`. A new product is counted as unmatched in the log until it is added there. The 60 `FACTION_RABBIT` products, the unnamed `SLEEPY_HOLLOW`, the old Looting VI and VII that nobody trades, three books of level 0, and doubles of listed items are left out on purpose.
