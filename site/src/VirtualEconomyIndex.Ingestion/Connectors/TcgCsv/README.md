# TCGCSV connector (Pokémon cards)

- Host: `https://tcgcsv.com/`, no key. Source record, permission and rules: `docs/expansion/sources/pokemon-cards.md`.
- Marketplace shown to visitors: TCGplayer, whose market prices these are.

## Not seen live

The host cannot be reached from the build environment. The fixtures (`*-constructed.json`, `*-constructed.ppmd.7z`) are written by hand from the documentation, with invented prices. The archive fixture is packed by the real 7-Zip program with PPMd, as the source says its own are.

Check after the first deployment, before the game shows itself: the owner status page names about 200 sets read, one card has the market price TCGplayer shows, and one day of history is imported without a warning.

## Behaviour

- A poll first asks for the time of the newest build. A new build is read over several steps into `cards.jsonl` in the connector's folder; until it is complete, and between builds, polls repeat the prices of the last complete file.
- A set without a usable answer is tried in 3 steps; then its former prices stay. With more than 10 such sets the reading fails. When the newest build is over 3 days old, polls fail and prices expire.
- One price per product and finish, matched by `<product>:<finish>`. A finish without a market price, sealed products, code cards and the sets in `ExcludedSets` are left out.
- `PokemonCardsCatalogueImportJob` reads the same file and chooses the cards (`CatalogueImport:PokemonCards`): the 15 most valuable of a set from 3 dollars. A card once followed stays, so a list can grow.
- When the source refuses its archive (403), only the history import waits, 24 hours at a time. The archive has an HTTP client of its own, so the daily prices go on.
- `PokemonCardsHistoryImportJob` imports the archive for the main finish of each card, oldest day first (`HistoryImport:PokemonCards`). A card followed later has history from then on only.
- It is switched off: `Connectors:TcgCsv:Enabled` and `DisplayEnabled` are false until the owner has decided about the source's terms.
