# TCGCSV connectors (Pokémon cards, Yu-Gi-Oh! cards)

- Host: `https://tcgcsv.com/`, no key. Source records, permission and rules: `docs/expansion/sources/pokemon-cards.md` and `docs/expansion/sources/yu-gi-oh-cards.md`.
- One small class per card game (`TcgCsvConnector`, `TcgCsvYuGiOhConnector`) on `TcgCsvCardConnector`. A game has its own settings (`Connectors:<name>`), its own snapshot folder and its own marketplace row, because a complete price list ends the listings that are missing from it. They share the archive (`TcgCsvArchive`).
- Another card game needs a class, a line in `TcgCsvServiceCollectionExtensions`, a settings file, a catalogue import job and an entry in `HistoryImport:TradingCards:Games`.
- Marketplace shown to visitors: TCGplayer, whose market prices these are.

## Fixtures

`*-recorded.json` are shortened real answers of 22 December 2026 (Yu-Gi-Oh!). `*-constructed.json` (Pokémon) are written by hand from the documentation, with invented prices. The archive fixture holds both and is packed with py7zr and PPMd (order 8, 16 megabytes), as the source's own files are, seven bytes of settings included.

## Behaviour

- A poll first asks for the time of the newest build. A new build is read over several steps into `cards.jsonl` in the connector's folder; until it is complete, and between builds, polls repeat the prices of the last complete file.
- A set without a usable answer is tried in 3 steps; then its former prices stay. With more than 10 such sets the reading fails. When the newest build is over 3 days old, polls fail and prices expire.
- One price per product and finish, matched by `<product>:<finish>`. A finish without a market price, code cards and the cards of the sets in `ExcludedSets` are left out.
- Sealed products are read when `IncludeSealedProducts` is on: products without a number and without any card field (rarity, type, HP). A set of `SealedProductSets` is read for them although its cards are excluded; names with a word of `ExcludedSealedProductWords` are left out.
- `PokemonCardsCatalogueImportJob` and `YuGiOhCardsCatalogueImportJob` read the same file and choose the cards (`CatalogueImport:<PokemonCards or YuGiOhCards>`): the most valuable of a set, from 3 dollars. A card once followed stays, so a list can grow.
- When the source refuses its archive (403), only the history import waits, 24 hours at a time. The archive has an HTTP client of its own, so the daily prices go on.
- `TradingCardsHistoryImportJob` imports the archive for the main finish of each card, oldest day first (`HistoryImport:TradingCards`). A day is downloaded once for all games that wait for it. A card followed later has history from then on only.
- The prices of one game are switched off with `Connectors:<name>:Enabled` and `DisplayEnabled`, without a new build.
