# ByMykel catalogue source client (Counter-Strike 2)

Downloads the ByMykel CSGO-API JSON files, validates them, keeps the last good copy on disk and returns one typed snapshot (`ICounterStrike2CatalogueSource`).

- Documentation and data: https://github.com/ByMykel/CSGO-API (files at `https://raw.githubusercontent.com/ByMykel/CSGO-API/<GitReference>/public/api/en/<file>`)
- Terms: https://github.com/ByMykel/CSGO-API/blob/main/LICENSE (the `TermsUrl` of the fragment)
- Date read: 2026-12-17
- Fixtures: cut from `main` on 2026-12-17; head commit of `main` at that time `e25fb37722787b8a66b6c91d3d6f56eb45ff60c7` (`PinnedCommit`).
- Price unit and price basis: not applicable, the data set has no prices.
- Risk class 3. Kill switch: `Connectors:ByMykelCatalogue:Enabled` (false in the fragment; then only the last good copy is served).

## Verify results

| Item | Result |
|---|---|
| (a) File paths and branch | Confirmed. `main/public/api/en/<file>.json` answered HTTP 200 for `skins`, `skins_not_grouped`, `crates`, `collections`, `stickers`, `agents`, `keychains`, `keys`, `patches`, `music_kits` and `graffiti`. |
| (b) Field names | Confirmed, with the corrections below. Every file is a JSON array. |
| (c) Licence | `LICENSE` is the MIT licence, "Copyright (c) 2023 ByMykel". It covers the maintainer's work; item names and images remain Valve's property. The attribution text is in the fragment. |
| (d) `image` | A full URL, not an icon hash: `https://community.akamai.steamstatic.com/economy/image/<icon hash>` without a size suffix (some collection and charm images are `https://raw.githubusercontent.com/ByMykel/counter-strike-image-tracker/...`). The host differs from the one in data sources section 2.2 (`community.cloudflare.steamstatic.com`); WEB-006 and the image provider must cope with both. Images are stored as given and hot-linked, never downloaded. |

### Field names (as of the fixtures)

- `skins.json` (2,246 records): `id` (`skin-<hash>`), `name`, `weapon{id,weapon_id,name}`, `category{id,name}`, `pattern{id,name}`, `rarity{id,name,color}`, `min_float`, `max_float` (null on vanilla knives), `stattrak`, `souvenir`, `genuine`, `wears[]`, `collections[{id,name,image}]`, `crates[{id,name,image}]`, `image`.
- `skins_not_grouped.json` (22,608 records): the skin fields plus `skin_id`, `wear{id,name}`, `phase` (Doppler phases), `market_hash_name` (null on 1 record: the Genuine P250 | X-Ray variants), `image`.
- `crates.json` (486 records): `id` (`crate-<definition index>`), `name`, `type` (`Case`, `Souvenir`, `Sticker Capsule`, `Autograph Capsule`, `Souvenir Highlight`, `Music Kit Box`, `Patch Capsule`, `Pins`, `Graffiti` or null), `market_hash_name`, `rarity`, `contains[]` and `contains_rare[]` (each `{id,name,rarity,image}`), `first_sale_date`, `image`. **A crate has no key field**: the key is found in `keys.json`, whose records list `crates[]`; the client copies it to `CatalogueContainer.KeySourceKey`.
- `collections.json` (110 records): `id` (`collection-...`), `name`, `release_date`, `crates[]`, `contains[]` (skins), `image`.
- `stickers.json`, `agents.json`, `keychains.json`, `keys.json`, `patches.json`, `music_kits.json`, `graffiti.json`: `id`, `name`, `market_hash_name` (null on many stickers and music kits), `rarity`, `image`, and where they apply `collections[]` and `crates[]`.

## Container type mapping (the task names the four values but not the mapping)

`Case` is a case. A type that contains `Souvenir` is a package. A record without a type is a terminal when its name contains "Terminal" and a package otherwise. Every other type is a capsule.

## Findings the reviewer must read

1. **Duplicate market hash names are merged (decision DATA-8, task ING-059).** At the pinned commit 1,322 market hash names occur on more than one record of `skins_not_grouped.json` (3,154 records): the Doppler and Gamma Doppler phases share one name, and 1,200 names are shared by two skins (for example two `Bayonet | Blue Steel` skins with different paint indexes, one for the legacy model). When the snapshot is built, the first record in file order keeps the variant and later records with the same non-null name are dropped from `Variants`. Records with a null name are never merged, and a skin whose variants were all dropped stays in `Skins`. The number of names that had duplicates and of records dropped is logged once per snapshot at Information. Validation no longer has a duplicate rule; the content hash and the record counts of the last good copy still cover the raw files, so they include the dropped records.
2. `ContainerRarityOdds.json` is not copied to the output folder: that needs a line in `VirtualEconomyIndex.Ingestion.csproj`, which this task does not own. `ContainerRarityOddsFile.Load(path)` works from any path; `LoadFromOutputDirectory()` needs `<None Update="Catalogue/CounterStrike2/ContainerRarityOdds.json" CopyToOutputDirectory="PreserveNewest" />`. `sourceUrl` and `verifiedOnDate` are empty: the official odds page was not reachable from the agent's environment (not verified).
3. Data sources section 2.1 says the files are fetched every 6 hours; the task sets `PollingIntervalSeconds` to 86400. The interval belongs to ING-020; the key is stored as the task states.
4. `MaximumShrinkPercent` is applied per file: a download with more than that percentage fewer records than the last good copy in any file is rejected.

## Last good copy

`LastGoodCopyDirectory` holds the eleven raw files and `manifest.json` (content hash, retrieval time, record count per file). Every file is written through a temporary file and moved into place, the manifest last. A copy whose files do not match the manifest's hash is never used.
