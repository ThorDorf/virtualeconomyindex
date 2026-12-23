# EXP - Expansion to new economies

This file holds two things: the second-vertical pilot of phase 1 (decision POS-6; tasks EXP-041 to EXP-046, written in detail), and the work of phases 4 and 5: every economy after Counter-Strike 2, plus the language waves of decision URL-6.

**Order of expansion (POS-6, owner decision of 2026-12-18).** Other economies no longer wait for phases 4 and 5 or for gate B. The owner chose on 2026-12-18 to build breadth beside the Counter-Strike 2 core in one shared queue: source verification, connectors, game rows, archiving and releases of further economies are phase 1 tasks whose dependencies alone decide when they start; the game-currency board and the cross-game composite index are phase 2; translation stays in phases 4 and 5 (rule E9). Order of delivery: Old School RuneScape and RuneScape 3, Guild Wars 2, EVE Online, Rust, Dota 2 and Team Fortress 2, then Final Fantasy XIV, Warframe, the full Magic catalogue after the pilot, Path of Exile and Pokémon cards, then the game-currency board. The chains of different games no longer depend on each other; each game's chain depends only on its own source, on the guide EXP-001, on the pilot's game configuration (`operations:pilot-game-configured`) and on shared capabilities. Counter-Strike 2 phase 0 and 1 work keeps priority in every batch: the orchestrator runs at most four tasks of this file at a time. The owner's permission answers for the expansion sources are recorded in `docs/expansion/owner-permissions.md`.

The tasks of phases 4 and 5 are coarser than in other workstreams. Most are size `L` and say "to be split before execution" in their goal: before a phase starts, a senior model splits each such task along its numbered steps into tasks of size `S` or `M`, each keeping a subset of the owned paths. The recipe is the same for every economy and is written down once by EXP-001:

1. **Source verification and permission**: read the current terms, confirm every "Verify" cell of `docs/08-data-sources-and-compliance.md` section 4, and wait for the owner's "ask first" message where that table says so.
2. **Connector** (and catalogue source), built from recorded fixtures.
3. **Catalogue, game row, slugs, category and hub configuration, index definition**.
4. **Content batch** under `content/<game>/`.
5. **Cohort release**.

## Rules for every task in this file

- **E1. Sources.** A build task never starts before its verification task is done. A "no" or "no reply" on an "ask first" source blocks the chain; nothing is built around it. Decision DATA-4 applies: documented endpoints only, no scraping.
- **E2. Connectors.** Follow the checklist of `docs/06-architecture.md` section 5.3 and the "Connector procedure" in `docs/tasks/ING-ingestion-and-calculation.md`. Every connector ships with `Enabled: false`, its own kill switch, fixtures without keys or personal data, and tests that never use the network.
- **E3. Paid tier.** Pages built on section 4 sources stay free. Paid features on them are limited to our own alerts and our own computed history until the terms record of the verification task says otherwise (decision DATA-5).
- **E4. Game rows.** A `games` row arrives only by migration (`docs/07-data-model.md` section 5), so tasks that add or release a game hold the `schema` lock. Migrations are named `<TaskIdentifierWithoutHyphen><Description>`. A game is inserted with `is_released = 0`.
- **E5. Slugs are permanent** (decision URL-5). The game slugs fixed here are `rust`, `dota2`, `tf2`, `osrs`, `rs3`, `eve`, `gw2`, `ffxiv`, `poe`, `poe2`, `hypixel-skyblock`, `warframe`, `mtg` and `pokemon`. The owner confirms them in the pull request of EXP-001; after a game's release task they never change.
- **E6. Release.** A game is released only when its hub and item pages pass their data-quality rules (at least 30 days of archived history; for a game with one price source the rule of `docs/02-product-specification.md` section 2.7, built by EXP-045), its content batch is merged, and the weekly indexation check allows it. New games enter the open cohort in the order hubs, containers, items by demand score (`docs/03-search-engine-optimisation-playbook.md` section 2.4).
- **E7. No path twice.** Each connector folder, content folder, configuration fragment and migration is owned by exactly one task in this file.
- **E9. Translation waits for its test** (decision EVD-3). The language waves EXP-022 to EXP-025 and EXP-040 depend on `feature:validation-german-passed` (VAL-E14, the German test of 50 pages). The localisation mechanism EXP-021 does not, because that test needs it.
- **E8. Commands.** Every code task ends with `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` passing.

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| EXP-001 | Guide: how to add a game | 1 | `operations:expansion-guide` |
| EXP-002 | Steam Community Market games: source verification and permission check | 1 | `operations:source-verified-steam-community-market-games` |
| EXP-003 | Steam game catalogue source and per-game connector settings | 1 | `connector:SteamGameCatalogue` |
| EXP-004 | Rust, Dota 2 and Team Fortress 2: game rows, catalogue and hub configuration | 1 | `page:rust-game-hub`, `page:dota2-game-hub`, `page:tf2-game-hub` |
| EXP-005 | Rust, Dota 2 and Team Fortress 2: index definitions | 1 | `feature:index-rust-100`, `feature:index-dota2-100`, `feature:index-tf2-100` |
| EXP-006 | Rust, Dota 2 and Team Fortress 2: content batches | 1 | `content:rust-batch-1`, `content:dota2-batch-1`, `content:tf2-batch-1` |
| EXP-007 | Rust, Dota 2 and Team Fortress 2: staged release | 1 | `operations:release-steam-community-market-games` |
| EXP-008 | RuneScape wiki prices: source verification and permission | 1 | `operations:source-verified-runescape-wiki` |
| EXP-009 | RuneScape wiki connector and catalogue source | 1 | `connector:RuneScapeWiki` |
| EXP-010 | Old School RuneScape and RuneScape 3: game rows, catalogue, hub configuration and index definitions | 1 | `page:osrs-game-hub`, `page:rs3-game-hub`, `feature:index-osrs-100`, `feature:index-rs3-100` |
| EXP-011 | Old School RuneScape and RuneScape 3: content batches | 1 | `content:osrs-batch-1`, `content:rs3-batch-1` |
| EXP-012 | Old School RuneScape and RuneScape 3: release | 1 | `operations:release-runescape` |
| EXP-013 | Game-currency board: source verification | 1 | `operations:source-verified-game-currencies` |
| EXP-014 | Blizzard Game Data connector | 2 | `connector:BlizzardGameData` |
| EXP-015 | EVE Swagger Interface connector | 1 | `connector:EveSwaggerInterface` |
| EXP-016 | Game currencies: reference rows and real-money price configuration | 2 | `feature:game-currency-rates` |
| EXP-017 | Currency board pages and game currency converter | 2 | `page:currencies`, `page:currency` |
| EXP-018 | Cross-game composite index definition | 2 | `feature:index-composite` |
| EXP-019 | Currency board and composite index: content batch | 2 | `content:currencies-batch-1` |
| EXP-020 | Currency board and composite index: release | 2 | `operations:release-currency-board` |
| EXP-021 | Localisation foundation: language prefixes, hreflang and language cohorts | 4 | `feature:localisation` |
| EXP-022 | Language wave: Brazilian Portuguese | 4 | `content:language-pt-br` |
| EXP-023 | Language wave: German | 4 | `content:language-de` |
| EXP-024 | Language wave: Polish | 4 | `content:language-pl` |
| EXP-025 | Language wave: Turkish | 4 | `content:language-tr` |
| EXP-026 | EVE Online: source verification, game row, catalogue, hub configuration and index definition | 1 | `page:eve-game-hub`, `feature:index-eve-100` |
| EXP-027 | EVE Online: content batch and release | 1 | `content:eve-batch-1`, `operations:release-eve` |
| EXP-028 | Guild Wars 2: connector | 1 | `connector:GuildWars2` |
| EXP-029 | Guild Wars 2: game row, catalogue, hub, index, content and release | 1 | `page:gw2-game-hub`, `content:gw2-batch-1`, `operations:release-gw2` |
| EXP-030 | Final Fantasy XIV: Universalis connector | 1 | `connector:Universalis` |
| EXP-031 | Final Fantasy XIV: game row, catalogue, hub, index, content and release | 1 | `page:ffxiv-game-hub`, `content:ffxiv-batch-1`, `operations:release-ffxiv` |
| EXP-032 | Path of Exile: source verification, permission and connector | 1 | `connector:PathOfExile` |
| EXP-033 | Path of Exile: game row, catalogue, hub, index, content and release | 1 | `page:poe-game-hub`, `content:poe-batch-1`, `operations:release-poe` |
| EXP-034 | Warframe: connector | 1 | `connector:WarframeMarket` |
| EXP-035 | Warframe: game row, catalogue, hub, index, content and release | 1 | `page:warframe-game-hub`, `content:warframe-batch-1`, `operations:release-warframe` |
| EXP-036 | Magic: The Gathering: source verification and Scryfall connector | 1 | `connector:ScryfallFullCatalogue` |
| EXP-037 | Magic: The Gathering: game row, catalogue, hub, index, content and release | 1 | `page:mtg-game-hub`, `content:mtg-batch-1`, `operations:release-mtg` |
| EXP-038 | Pokémon cards: source verification, permission and connector | 1 | `connector:PokemonTcg` |
| EXP-039 | Pokémon cards: game row, catalogue, hub, index, content and release | 1 | `page:pokemon-game-hub`, `content:pokemon-batch-1`, `operations:release-pokemon` |
| EXP-040 | Language wave: Russian | 5 | `content:language-ru` |
| EXP-041 | Pilot: Scryfall terms record and permission question | 1 | `operations:source-verified-scryfall` |
| EXP-042 | Pilot: Scryfall bulk-data connector | 1 | `connector:Scryfall` |
| EXP-043 | Pilot: Magic card selection and catalogue import | 1 | `job:MagicTheGatheringCatalogueImportJob` |
| EXP-044 | Pilot: game row, pilot cohort and game configuration under `/mtg/` | 1 | `operations:pilot-game-configured` |
| EXP-045 | Pilot: eligibility rule for games with one price source | 1 | `seo:single-source-game-eligibility` |
| EXP-046 | Pilot: release in its own cohort and sitemap file | 1 | `feature:second-vertical-pilot` |
| EXP-047 | Multi-game readiness review | 1 | `operations:multi-game-readiness-review` |
| EXP-048 | Guild Wars 2: source verification record | 1 | `operations:source-verified-guild-wars-2` |
| EXP-049 | Universalis: source verification record | 1 | `operations:source-verified-universalis` |
| EXP-050 | warframe.market: source verification record | 1 | `operations:source-verified-warframe-market` |
| EXP-054 | Path of Exile 2 | 1 | `page:poe2-game-hub`, `operations:release-poe2` |
| EXP-055 | Shared parts for games with their own money or exchange | 1 | `contract:ExchangeCatalogueWriter`, `contract:DailySeriesImporter`, `contract:GameText` |
| EXP-051 | Hypixel SkyBlock | 1 | `page:hypixel-skyblock-game-hub`, `operations:release-hypixel-skyblock` |
| EXP-052 | Yu-Gi-Oh! cards | 1 | `page:yu-gi-oh-game-hub`, `operations:release-yu-gi-oh` |
| EXP-053 | Albion Online | 1 | `page:albion-game-hub`, `operations:release-albion` |
| EXP-056 | Index pages and drafts of the newer games go public | 2 | none |
| EXP-057 | First articles and terms for Rust, Dota 2, Team Fortress 2 and Guild Wars 2 | 2 | `content:steam-games-batch-1` |
| EXP-058 | Path of Exile: a new league starts with clean prices | 1 | none |

## Phase 1: second-vertical pilot (POS-6)

Decision POS-6 requires 300 to 500 pages of a second vertical before the end of phase 1: Magic: The Gathering through Scryfall, subject to its terms. The six tasks below are that pilot. They carry the next free numbers of this file (EXP-041 to EXP-046) although they run long before EXP-001; the pilot does not use the guide of EXP-001, which is written from the pilot's code afterwards. The pilot builds only what 300 to 500 card pages need: no card images until the image rules are verified, no euro prices, no index, no affiliate links, no paid feature (rule E3), and only the hub, methodology and data-source text (`docs/03-search-engine-optimisation-playbook.md` section 7, the note on months 7 to 9).

**Time.** A pilot page needs 30 days of archived history (`docs/02-product-specification.md` section 2.7), and history cannot be backfilled (DATA-1). EXP-041 and EXP-042 are therefore the first phase 1 tasks to start, and the connector is switched on for archiving as soon as EXP-041 records that archiving is allowed; archiving is not display (`docs/08-data-sources-and-compliance.md` section 4.1).

**Fallback (POS-6): Old School RuneScape.** If EXP-041 or the owner task OWN-035 records a "no" from Scryfall, or no answer has arrived when EXP-046 is due, the pilot switches to Old School RuneScape: the completion note of EXP-041 or OWN-035 says so, EXP-042 to EXP-044 are closed as not done, and a senior model writes their replacements from EXP-008, EXP-009 and EXP-010 restricted to the game `osrs` (the wiki question is sent by OWN-035 at the same time as the Scryfall question, so the fallback does not wait for it). EXP-045 and EXP-046 are written for "the pilot game" and run unchanged with the slug `osrs`. Trading cards then keep their place in the default order after gate B.

### EXP-041 Pilot: Scryfall terms record and permission question

- Phase: 1
- Size: S
- Model: senior
- Provides: operations:source-verified-scryfall
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `docs/expansion/sources/scryfall.md`, `docs/expansion/sources/scryfall-permission-question.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 4 (row Magic: The Gathering), 4.1 and 7 (template 7.2); `docs/02-product-specification.md` section 2.7 (paragraph "Single-exchange games"); `docs/01-decisions.md` decisions POS-6, DATA-4, DATA-5 and SEO-1

**Goal.** A dated record states what Scryfall's published rules allow, and the question the owner must send for every point they leave open is ready to send.

**Steps.**
1. Read Scryfall's current API documentation, data guidelines and image guidelines, and the publisher's fan content policy. Write `docs/expansion/sources/scryfall.md`: one section per "verify" point 1 to 9 of `docs/08` section 4.1, each with the quoted rule, its URL, the date read, and one of "allowed", "not allowed" or "not answered". Record `TermsUrl` and `TermsReviewedOnDate` for the connector.
2. State in the record whether archiving the daily bulk file may start before the answers arrive (point 7). If the guidelines forbid storing the prices, write "archiving not allowed" as the first line; EXP-042 is then built but stays switched off.
3. Write `docs/expansion/sources/scryfall-permission-question.md`: template 7.2 adapted as `docs/08` section 4.1 says (daily bulk file only, attribution and a link on every page, pages free, "if the answer is no, we will not use it"), asking exactly the points among 1, 2, 6 and 7 that step 1 marked "not answered". If none is open, the file says "No question needed" with the reason.
4. Add a section "Points for the owner" with the two points that `docs/02-product-specification.md` section 2.7 leaves unsettled, each with the proposal this plan builds unless the owner decides otherwise in the pull request: (a) card pages built on Scryfall fall under the single-source rule, not under PROD-5, and only the United States dollar price is used, because the euro price comes from a marketplace that needs written permission (`docs/08` section 4.1 point 6); (b) "current" keeps the 6-hour meaning of section 2.3 and is met by polling the bulk-data listing every 3 hours (EXP-042), while the page shows the date of the price file (DATA-3). Add a third point: card images are not used in the pilot, so the "image" part of the item gate is switched off for the pilot game (EXP-045).
5. State the fallback trigger of the section introduction in the record.

**Acceptance.**
- [ ] The record has nine dated sections, each ending in one of the three words.
- [ ] The question file names every "not answered" point among 1, 2, 6 and 7, or says that no question is needed.
- [ ] No code changed.

**Out of scope.** Sending the question and filing the reply (OWN-035). Any code (EXP-042). The wiki question for the fallback (OWN-035 sends template 7.2 as written).

### EXP-042 Pilot: Scryfall bulk-data connector

- Phase: 1
- Size: L
- Model: senior
- Provides: connector:Scryfall
- Depends on: EXP-041, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler, job:ConnectorPollingJob, contract:ISnapshotPreparingConnector
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/Scryfall/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Scryfall.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Scryfall/`
- Read first: `docs/expansion/sources/scryfall.md`; `docs/01-decisions.md` DATA-9; `docs/06-architecture.md` sections 5 (including 5.1 "Snapshots prepared in steps" and 5.2 step 7), 8 and 9.2 ("Folders the application writes"); `docs/08-data-sources-and-compliance.md` sections 1.2 and 4.1; `docs/tasks/ING-ingestion-and-calculation.md` section "Connector procedure" and task ING-060 with its code in `site/src/VirtualEconomyIndex.Ingestion/Shared/Snapshots/`; `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Polling/ConnectorPollingFragmentTests.cs` (read only); rule E2 of this file

**Goal.** The United States dollar prices of the daily Scryfall bulk file are archived as observations of one source, so pilot pages can reach 30 days of history before the end of phase 1.

**Source format (revised 2026-12-20; every point is a Verify item).** Since 2026-07-20 Scryfall publishes its bulk files only as gzip-compressed JSON Lines (`.jsonl.gz`). The entry of `default_cards` in the listing `https://api.scryfall.com/bulk-data` carries `updated_at`, `jsonl_download_uri` and `compressed_size`; the former fields `download_uri`, `size`, `content_type` and `content_encoding` are gone, and the old `.json` addresses answer 404. The download host `data.scryfall.io` sends the file itself as `application/gzip`, not as a response with `Content-Encoding: gzip`, and accepts `Range` requests (`Accept-Ranges: bytes`). Decompressed, the file has one card object per line and no enclosing array. Measured on 2026-08-04: about 77 MB compressed, about 594 MB decompressed, 116,568 cards. Sources: the primary source is Scryfall's blog post "Two New Ways to Sync Scryfall Data" (`https://scryfall.com/blog/two-new-ways-to-sync-scryfall-data-236`) and the live listing; this text was written from secondary sources because Scryfall was unreachable from the planning environment: the post as quoted in magefree/mage issue #15550 and in MarioMH8/scryfall-api issue #684, the Scrython changelog, and a research note measured on 2026-08-04. The figure of about 462 MB in DATA-9 and architecture section 5.1 describes the former uncompressed `.json` file.

**Steps.**
1. Verify first, against the live listing and download host and the blog post, and record each result with its date in the folder's `README.md` and in the completion note: (V1) the `default_cards` entry has `updated_at`, `jsonl_download_uri` and `compressed_size`; (V2) the download answers `Content-Type: application/gzip` and sends no `Content-Encoding` header; (V3) a `Range: bytes=0-1023` request answers 206 with a `Content-Range` whose total equals `compressed_size`; (V4) the decompressed file is UTF-8 with one complete card object per line, lines separated by `\n`, and its first non-blank byte is `{`, not `[`; (V5) the current compressed size, decompressed size and card count. If V3 or V4 does not hold, stop and report. If the primary source cannot be reached from the build environment, write "Not verified: primary source unreachable on <date>" for each point, build from the format stated above, mark the fixtures of step 2 as constructed in the README, and name "re-verify V1 to V5 and re-record the fixtures before `Enabled` is set to true" as follow-up in the completion note; the connector ships switched off either way.
2. Fixtures under `Fixtures/`: `bulk-data.json`, one response of the listing in the new format; `default-cards-extract.jsonl`, 200 lines of `default_cards` in the decompressed format, committed uncompressed so the diff is reviewable. The extract contains a card with a null `prices.usd`, a foil-only card (`finishes` without `nonfoil`), a card with two printings, a non-English printing, a token and an art-series card. The tests compress the extract with `GZipStream` in memory and serve those bytes as the download. No key is needed; the fixtures hold no personal data.
3. `ScryfallConnector : IMarketplaceConnector, ISnapshotPreparingConnector, INamedConnector` (connector name `Scryfall`; `ReturnsCompleteSnapshot` true, `RequiresItemList` false). The `default_cards` file cannot be downloaded, decompressed and read inside one `/jobs/run` step (`Jobs:StepBudgetSeconds`, 45) on the 2-core host with 1 GB of memory, so the connector prepares its snapshot over several steps by the contract of ING-060 (decision DATA-9; architecture section 5.1, "Snapshots prepared in steps").
   - **Registration without `IHostEnvironment`.** The constructor takes `Lazy<IConnectorDataDirectory>`, never `IConnectorDataDirectory` itself, and reads `.Value` only inside `PrepareSnapshotAsync` and `FetchAsync`. `AddScryfallConnector` first registers `services.TryAddSingleton(serviceProvider => ActivatorUtilities.CreateInstance<ScryfallConnector>(serviceProvider, new Lazy<IConnectorDataDirectory>(() => serviceProvider.GetRequiredService<IConnectorDataDirectory>())))` and then calls `services.AddMarketplaceConnector<ScryfallConnector>(configuration)`, whose own `TryAddSingleton<ScryfallConnector>()` then adds nothing. This keeps `ConnectorPollingFragmentTests`, which builds every connector module without `IHostEnvironment` and without `ConnectorSnapshotsModule`, passing without editing it. If that test still fails, stop and report; do not edit it.
   - **Files**, all in `IConnectorDataDirectory.GetDirectory("Scryfall")`. `<stamp>` is the entry's `updated_at` converted to Coordinated Universal Time and written `yyyyMMddHHmmss` (an ISO 8601 time contains `:`, which Windows does not allow in a file name). Download: `default-cards-<stamp>.jsonl.gz.partial`, renamed to `default-cards-<stamp>.jsonl.gz` when complete. Decompressed: `default-cards-<stamp>.jsonl.partial`, renamed to `default-cards-<stamp>.jsonl`. Staged: `staged-<stamp>.jsonl.partial`, renamed to `staged-<stamp>.jsonl`. A name without `.partial` is always a complete file.
   - **Cursor** (JSON, at most 500 characters; a longer one makes `SnapshotPreparation` throw, which is a failed poll): `UpdatedAt` (as listed), `DownloadUri` (the `jsonl_download_uri`), `CompressedSize`, `Phase` (`Downloading`, `Decompressing`, `Reading` or `Ready`), `DownloadedBytes`, `DecompressedBytes`, `ReadBytes` (byte position in the decompressed file of the next line to read), `StagedBytes` and `StagedLines`.
   - **Disk space.** At the peak (the previous complete download kept, the new download, the decompressed file and two staged files) about 77 + 77 + 594 + 2 × 15 MB, so about 0.8 GB; between preparations about 0.1 GB (one `.jsonl.gz` and one staged file). This fits the about 1 GB that architecture section 9.2 reserves for the Scryfall files in the 20 GB web space.
4. `PrepareSnapshotAsync`. Each call works until `deadlineUtc` minus `Connectors:Scryfall:StepSafetySeconds` (5), read from `TimeProvider` (rule C6), checking the time after every block written or line read. At the start of every call, each partial file the cursor names is truncated to the length the cursor records (`DownloadedBytes`, `DecompressedBytes`, `StagedBytes`), so a recycle in the middle of a step leaves the same files as the cursor (architecture section 4.1). When a file the current phase needs is missing or shorter than the cursor records, the connector deletes the files of that `<stamp>` from that phase on and continues from the start of the earliest phase whose input file is complete (from `Downloading` at byte 0 when the `.jsonl.gz` is gone).
   - (a) **Listing.** With no cursor or a cursor in phase `Ready`, read the listing (one request). When the `updated_at` of the `default_cards` entry equals the cursor's and `staged-<stamp>.jsonl` exists, return `Ready` at once with the same cursor: each price is then confirmed as still published. Otherwise start a new cursor in phase `Downloading` for the listed entry. A cursor in another phase continues its own file and does not read the listing, so a preparation in progress always finishes the file it started.
   - (b) **Downloading.** Append to `default-cards-<stamp>.jsonl.gz.partial` with requests `Range: bytes=<DownloadedBytes>-<DownloadedBytes + DownloadChunkKilobytes × 1024 − 1>` (the last block shorter) to the absolute `DownloadUri`, read with `HttpCompletionOption.ResponseHeadersRead` and streamed to disk, never held in memory. One block of `DownloadChunkKilobytes` (32768, so 32 MB) ends well inside the 30-second attempt timeout of the connector's HTTP client (architecture section 5.1); the rate limit of step 6 must allow these requests. A response must be 206 with a `Content-Range` whose start equals `DownloadedBytes` and whose total equals `CompressedSize`, and must carry no `Content-Encoding` header, because the shared client decompresses such responses automatically and the byte positions would then no longer be positions in the file; anything else throws. When the deadline arrives inside a block, the bytes received so far are flushed to disk and kept, the response is disposed and `DownloadedBytes` is the file's length. A 404 (a superseded file) deletes the partial download and the same call continues as in (a) with a fresh listing, ignoring the old cursor; when the listing still names the same `jsonl_download_uri`, it throws. (A thrown exception never advances the stored cursor: ING-060 repeats the step with the old cursor, which the rule on missing files above then repairs.) When the length equals `CompressedSize`, rename to `default-cards-<stamp>.jsonl.gz` and go on with `Decompressing` at 0.
   - (c) **Decompressing, resumable across steps.** A position inside a gzip stream cannot be resumed without the decompressor's state, so each call restarts the decompression from the start of the file and skips what earlier calls already wrote: open `default-cards-<stamp>.jsonl.gz` from byte 0 through `GZipStream` (which reads concatenated gzip members to the end), read and discard exactly `DecompressedBytes` bytes of output, then append the following output to `default-cards-<stamp>.jsonl.partial` in blocks until the deadline, and return with `DecompressedBytes` the new length of the partial file after `Flush(flushToDisk: true)`. Skipping costs one extra decompression of what is already on disk per call, a few seconds at most for about 594 MB. A call that reaches the deadline before writing a single new byte throws (the skip alone no longer fits in a step), which is a failed poll that the health page shows. `InvalidDataException` from `GZipStream` or an early end of the compressed data deletes the `.jsonl.gz`, the `.jsonl.partial` and the cursor's staged partial and throws. When the stream ends normally, check that the first non-blank byte of the output is `{` (verification point V4; `[` means the format changed: delete as above and throw), rename to `default-cards-<stamp>.jsonl` and go on with `Reading` at 0.
   - (d) **Reading.** Read `default-cards-<stamp>.jsonl` from `ReadBytes` in byte blocks and split lines at `\n` yourself (a `StreamReader` buffers ahead, so its position is not the byte position of a line); a trailing `\r` is dropped and blank lines are skipped. A line longer than `MaximumLineKilobytes` (1024) is an invalid file. Parse each line on its own with `System.Text.Json` into a small record of the fields used below; a line that is not one JSON object is an invalid file. An invalid file deletes the `.jsonl`, the `.jsonl.partial` files of the `<stamp>` and the staged partial, keeps the `.jsonl.gz`, sets the files back to the start of `Decompressing` and throws. For each usable printing (below) append one compact line `{"ExternalItemIdentifier":"<id>","MarketHashName":"<name>","LowestPrice":"<prices.usd>"}` to `staged-<stamp>.jsonl.partial`. After each complete line set `ReadBytes` to the byte after its `\n`, and before returning flush the staged file to disk and set `StagedBytes` and `StagedLines`; a line cut by the deadline is read again by the next call. At the end of the file rename the staged file to `staged-<stamp>.jsonl`, set `Phase` `Ready` and return `Ready`.
   - (e) **Clean-up**, right after a new staged file is complete: delete `default-cards-<stamp>.jsonl`, every other `staged-*.jsonl`, every `.partial` file and every `default-cards-*.jsonl.gz` except the newest complete one. The newest complete `.jsonl.gz` is kept because EXP-043's command reads it.
   - (f) **Progress.** Otherwise return `InProgress` with the new cursor. `CompletedUnits` and `TotalUnits` count bytes of the current phase: `DownloadedBytes` of `CompressedSize`; `DecompressedBytes` with `TotalUnits` null; `ReadBytes` of the length of the decompressed file. `Summary` names the phase and megabytes, for example `downloading 40 of 77 MB`, `decompressing 310 MB`, `reading 120 of 594 MB`.
   - **Usable printing**, one staged line each: `lang` is `en`, `games` contains `paper`, `finishes` contains `nonfoil`, `layout` is not `token`, `double_faced_token`, `emblem` or `art_series`, and `prices.usd` is not null. The minimum price and `edhrec_rank` conditions of EXP-043's selection are not applied here, because they change from day to day and a selected card must keep its price history. `ExternalItemIdentifier` is the Scryfall card identifier `id`. `MarketHashName` is `<name> (<set> <collector_number>)`, for example `Lightning Bolt (m10 146)`, cut to 255 characters (the limit of `MarketplaceObservationValidator`): the validator requires a non-empty name, the card name alone repeats across printings and would make the log of unmatched names useless, and the set and collector number keep it from ever equalling a Counter-Strike 2 market hash name while the polling job matches names in `ConnectorPolling:DefaultGameSlug` (gap G1 of `docs/expansion/multi-game-readiness.md`). Matching works through `marketplace_variant_mappings`, which EXP-043 writes with the Scryfall card identifier, because the pilot's variants have a null `market_hash_name`. Foil and etched prices and `prices.eur` are not read.
5. `FetchAsync` (called by the polling job only after `Ready`): stream the newest `staged-*.jsonl` and yield one observation per line: `MarketHashName` and `ExternalItemIdentifier` from the line, `LowestPrice` the line's price parsed with the invariant culture, `CurrencyCode` `USD`, every other price and the quantity null, `ObservedAtUtc` the time of the call from `TimeProvider`, no `ListingUrl` and no `NextResumeCursor`. It makes no network request. When no complete staged file exists it throws `InvalidOperationException`. Memory: no step holds more than one card line, one staged line and the read buffers; the polling job applies the whole snapshot in one step from the compact staged file.
6. Fragment `Ingestion.Scryfall.json`: `Connectors:Scryfall` with `Enabled` false, `BaseAddress` `https://api.scryfall.com/`, `PollingIntervalSeconds` 10800, `StepSafetySeconds` 5, `DownloadChunkKilobytes` 32768, `MaximumLineKilobytes` 1024 (the last three read through the connector's own options class `ScryfallConnectorOptions`, bound from `Connectors:Scryfall` beside `ConnectorOptions`), the rate limit and request headers that the record of EXP-041 states for point 8, `TermsUrl` and `TermsReviewedOnDate` from the record, `AttributionText` as the record states; `Connectors:Scryfall:DisplayEnabled` false and `IncludeInReferencePrice` true; `Marketplaces:Scryfall` with `Name` `Scryfall`, `Slug` `scryfall`, `WebsiteUrl` `https://scryfall.com/`, `MarketplaceType` `PriceAggregator`, `QuoteCurrencyCode` `USD`, `AffiliateEnabled` false and no `Fees` section; `Jobs:ConnectorPollingJob:Scryfall` with `Enabled` true and `IntervalSeconds` 10800 (connector procedure C4).
7. Tests through the recorded-response handler, with a temporary folder behind `IConnectorDataDirectory` and a `FakeTimeProvider` whose `AutoAdvanceAmount` makes each deadline check advance the time, so a step covers only a few blocks or lines: the gzip of the extract, served in parts to `Range` requests with `DownloadChunkKilobytes` set below its size, is downloaded, decompressed and read over several `PrepareSnapshotAsync` calls, each returning `InProgress` with a growing cursor in phases `Downloading`, `Decompressing` and `Reading`, then `Ready`; `FetchAsync` then yields the expected observations, with the expected `MarketHashName` values; a null price, a foil-only card, a non-English printing, a token and an art-series card yield none; a call repeated with an older cursor of each phase (a recycle) leaves byte-identical files and the same final staged file; decompression resumed after a step that ended inside the stream gives the same `.jsonl` as one uninterrupted decompression; an unchanged `updated_at` downloads nothing, returns `Ready` and yields the same snapshot; a new `updated_at` starts a new download and keeps the previous complete download until the new staged file is ready, after which only the newest `.jsonl.gz` and staged file remain; a 200 answer to a `Range` request, a response with `Content-Encoding`, a wrong `Content-Range` total, a truncated gzip file, a decompressed file that begins with `[` and HTTP 429 each follow step 4 and the connector procedure; a missing partial file restarts its phase; no request is sent while `Enabled` is false; the connector resolves from a service collection built like `ConnectorPollingFragmentTests` (connector module only, no `IHostEnvironment`) without throwing. One integration test in this folder is not needed: ING-060 tests the job's side with a test connector.

**Acceptance.**
- [ ] The README and the completion note record V1 to V5 with dates, or "Not verified" with the follow-up of step 1.
- [ ] No test uses the network; the files are read as streams (a test reads the gzip and the decompressed file through streams that forbid `Length` and seeking where the connector reads them), and no step loads a whole file into memory.
- [ ] The connector never touches the database (rule C6), writes only inside its own connector data folder, and leaves only the newest `.jsonl.gz` and the newest staged file there after a complete preparation.
- [ ] `ConnectorPollingFragmentTests` passes unchanged.
- [ ] With the fragment defaults the connector sends no request and no page shows a Scryfall price.
- [ ] Rule E8 commands pass.

**Out of scope.** Choosing the pilot cards and writing catalogue rows (EXP-043). The game row (EXP-044). Switching display on (EXP-046). Euro prices, Cardmarket, TCGplayer and images. The full catalogue (EXP-036). Polling per game (gap G1). Correcting the 462 MB figure in DATA-9 and architecture section 5.1 (a planning change, not code).

### EXP-043 Pilot: Magic card selection and catalogue import

- Phase: 1
- Size: M
- Model: standard
- Provides: job:MagicTheGatheringCatalogueImportJob
- Depends on: EXP-042, contract:ISlugAllocator, contract:SlugGenerator, contract:DatabaseFixture, table:catalogue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/MagicTheGatheringCatalogueImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.MagicTheGatheringCatalogueImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/MagicTheGatheringCatalogueImportJob/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/MagicTheGathering/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Catalogue/MagicTheGathering/`
- Read first: `docs/07-data-model.md` sections 0, 2.1 and 4; `docs/06-architecture.md` sections 2.3 and 4.1; `docs/expansion/sources/scryfall.md`; `docs/tasks/ING-ingestion-and-calculation.md` task ING-020 (the pattern this job follows) and section "Rules for every task in this file"; decisions POS-6, URL-2 and URL-5

**Goal.** Between 300 and 500 Magic cards, chosen once by a written rule and then frozen, exist as catalogue items with permanent slugs.

**Steps.**
1. Selection rule, implemented as the pure class `PilotCardSelector` in `Domain/Catalogue/MagicTheGathering/` and applied to the bulk file. Candidates: printings with `lang` `en`, `games` containing `paper`, `finishes` containing `nonfoil`, a non-null `prices.usd` of at least `MinimumPriceUnitedStatesDollars` (1.00), a non-null `edhrec_rank`, and a `layout` that is not `token`, `double_faced_token`, `emblem` or `art_series` (the same printing conditions as EXP-042's usable printings, plus the price and rank). The selector takes card objects one at a time, so the command of step 2 can feed it from a stream. One printing per card (`oracle_id`): the candidate printing with the newest `released_at`, ties by the lower collector number. Order: `edhrec_rank` ascending (the popularity rank in the file; lower is more played). Take the first `MaximumCards` (400). Fewer than `MinimumCards` (300) is an error and writes nothing.
2. The rule runs once, inside the import job (revised 2026-12-22: there is no committed list and no host command, because the source cannot be reached from the build machines). When the frozen list `pilot-cards.json` does not exist in the Scryfall connector folder (`<Storage:ConnectorDataDirectory>/Scryfall/`, EXP-042) and the game has fewer than `MinimumCards` items, the job applies the rule to the newest prepared download there: the `default-cards-<stamp>.jsonl.gz` whose staged file also exists, read line by line through `GZipStream`. It writes the list (Scryfall card identifier, oracle identifier, name, set code, collector number, rarity, type line, rank) under a temporary name and moves it into place. Without a prepared download the job completes with "no prepared Scryfall file yet". The list never changes afterwards (URL-5); if the file is lost after the import, the cards in the database stay and nothing is chosen again.
3. `MagicTheGatheringCard.cs` and `MagicTheGatheringPrinting.cs` in `Domain/Catalogue/MagicTheGathering/`: the attribute records for `items.attributes` (oracle identifier, type line, mana cost, colours) and `item_variants.attributes` (Scryfall card identifier, set code, set name, collector number, finish `NonFoil`).
4. `MagicTheGatheringCatalogueImportJob` (`IBackgroundJob`; fragment: `Jobs:MagicTheGatheringCatalogueImportJob` with `IntervalSeconds` 3600 and `Enabled` false; `CatalogueImport:MagicTheGathering` with `GameSlug` `mtg`, `MaximumCards`, `MinimumCards`, `MinimumPriceUnitedStatesDollars`). It returns `JobStepResult.Completed(0, 0, "game missing")` while no `games` row has the slug. Otherwise, in one transaction per step and never deleting a row or changing a slug: upsert `rarities` (`common`, `uncommon`, `rare`, `mythic`); upsert one top-level `item_categories` row per first card type of the type line (`creatures`, `instants`, `sorceries`, `artifacts`, `enchantments`, `planeswalkers`, `lands`; slugs through `SlugGenerator`); upsert `items` by `(game_identifier, source_key)` with `source_key` = oracle identifier, class `Card`, slug from `ISlugAllocator` on the card name, no image (`image_source_url` null); upsert one `item_variants` row per item with slug `standard`, a null `market_hash_name` and the printing attributes; set `items.default_variant_identifier`; upsert `marketplace_variant_mappings` for the marketplace `Scryfall` with the Scryfall card identifier as `external_item_identifier`; refresh `item_categories.item_count`.
5. Tests (database fixture, a `games` row and `item_classes` row inserted by the test with a `test-` prefix): the selector on the 200-card extract `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Scryfall/Fixtures/default-cards-extract.jsonl` (one card per line; copied into this task's test folder when the test project cannot read it in place) with `MaximumCards` 5 returns the five expected cards in order; a foil-only card, a non-English printing and a card under the minimum price are excluded; two printings of one card give one item; the first import creates everything and a second changes nothing; two cards with the same name get `-2` on the second slug; fewer than `MinimumCards` aborts.

**Acceptance.**
- [ ] The list the job writes holds between 300 and 500 entries, one per oracle identifier, and a second run does not change it (test).
- [ ] No `DELETE` statement and no slug update exists in the job folder.
- [ ] Rule E8 commands pass.

**Out of scope.** The `games` and `item_classes` rows (EXP-044). Sets as collections, foil variants and the remaining printings (EXP-037). Images.

### EXP-044 Pilot: game row, pilot cohort and game configuration under `/mtg/`

- Phase: 1
- Size: M
- Model: senior
- Provides: operations:pilot-game-configured
- Depends on: EXP-043, milestone:launch-schema, seo:game-route-constraint, page:cs2-game-hub, page:cs2-item, page:cs2-item-list
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp044AddMagicTheGatheringPilot*`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Exp044AddMagicTheGatheringPilot/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.MagicTheGathering.json`, `site/tests/VirtualEconomyIndex.EndToEnd/MagicTheGatheringPilot/`, `content/mtg/`, `docs/expansion/pilot-template-gaps.md`
- Read first: `docs/07-data-model.md` sections 2.1 (`games`, `item_classes`), 2.4 (`release_cohorts`), 5 and 6; `docs/06-architecture.md` section 3.1; `docs/03-search-engine-optimisation-playbook.md` section 2.2 (paragraph on the pilot); `content/README.md`; decisions URL-1, URL-5 and SEO-2; rules E4 and E5 of this file

**Goal.** Magic: The Gathering exists as its own game under the slug `mtg`, unreleased, with its own release cohort, and the shared templates are proven to render its pages.

**Steps.**
1. Migration `Exp044AddMagicTheGatheringPilot` (rebase on `main` first; data model section 6): one `games` row (slug `mtg`, name `Magic: The Gathering`, `economy_type` `TradingCards`, `source_game_key` null, `is_released` 0, `sort_order` 2); one `item_classes` row (`class_key` `Card`, `template_name` `Item`); one `release_cohorts` row with `cohort_number` 90, `size_limit` 500, `status` `Planned`, counts 0. Cohort 90 is the pilot cohort: it is outside the sequence 1 to 5, so its pages get their own sitemap files (`items-cohort-90-1`, task ING-042) and never count toward the sizes of SEO-2.
2. Add the three rows to the expected seed data of the migration test; the test also proves that cohorts 1 to 5 are unchanged.
3. Fragment `Ingestion.Game.MagicTheGathering.json`: the hub and category settings the game hub and list pages read for a game (names, order of the seven categories, the text keys), following the keys the Counter-Strike 2 fragment uses.
4. Content, by `content/README.md`: `content/mtg/hub.md` (hub introduction, 150 to 250 words, no price figures except data short codes) and `content/mtg/data-source.md` (what Scryfall is, that prices are United States dollar prices published once a day, the attribution wording of the record). Ask workstream CNT in the pull request for the Scryfall line on `/methodology/data-sources/`; do not edit that file.
5. One smoke test (TECH-8) with the game temporarily released in the test database and the 200-card extract imported: `/mtg/`, `/mtg/creatures/` and one card page under `/mtg/items/{card}/` return status 200 and are `noindex`; the card page shows the price with its source and time (DATA-3), the history chart and no comparison table with fewer than two rows; no Counter-Strike 2 term (exterior, StatTrak, float) appears on any of the three pages.
6. Every template part that cannot render a card correctly without a code change is listed in `docs/expansion/pilot-template-gaps.md` as a proposed task for the owning workstream (WEB, DES or SEO). If the card page cannot return status 200 at all, stop and report.

**Acceptance.**
- [ ] `/mtg/` answers 404 on a database with only the migration applied (the game is not released).
- [ ] The migration adds exactly three rows and no table.
- [ ] Rule E8 commands pass.

**Out of scope.** Releasing the game and opening cohort 90 (EXP-046). An index, articles and glossary terms (EXP-037). Changing a shared template (the gap list).

### EXP-045 Pilot: eligibility rule for games with one price source

- Phase: 1
- Size: M
- Model: senior
- Provides: seo:single-source-game-eligibility
- Depends on: job:IndexStateEvaluationJob, seo:cohort-release, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/SingleSourceGameEligibility/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SingleSourceGameEligibility.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/SingleSourceGameEligibility/`
- Read first: `docs/02-product-specification.md` sections 2.3 and 2.7 (paragraph "Single-exchange games") and the "Gate" line of section 3.3; `docs/14-assumptions-evidence-and-validation.md` section 5 (VAL-E03); `docs/08-data-sources-and-compliance.md` section 4.1 (paragraph "Page eligibility for the pilot"); `docs/tasks/ING-ingestion-and-calculation.md` tasks ING-040 and ING-050; decisions PROD-5, SEO-1 and SEO-2

**Goal.** Item pages of a game with one price source are judged by the rule of product specification section 2.7 instead of the three-marketplace rule of PROD-5, without changing the rule for any other game.

**Steps.**
1. The rule, as the specification states it (`docs/02-product-specification.md` section 2.7, repeated in `docs/08` section 4.1 and used by VAL-E03 in `docs/14`): an item page of such a game passes when it has at least 30 days of history and a current price from the one source; every other part of the item gate still applies; SEO-1 is met by history. The 30 days are not shortened for the pilot. No other rule is invented here: if the record of EXP-041 or the owner's answer in OWN-035 states a different rule, stop and report.
2. Fragment `Worker.SingleSourceGameEligibility.json`: `IndexationGate:SingleSourceGames` as a dictionary by game slug, empty by default, each entry with `MinimumHistoryDays` (30), `RequiresImage` (true) and `CohortNumber` (null). The pilot's own values are set by EXP-046, not here.
3. `SingleSourceGameEligibilityStep : IIndexStateEvaluationStep` with Order 250 (after the data-quality step 200 of ING-040, before the cohort step 300 of ING-050). For every `page_index_states` row of page type `Item` whose game is listed: recompute `passes_data_quality`, `data_quality_reason` and `data_quality_failed_since_date` with the shared definitions of ING-040 step 4 (current marketplace, days of history with `IndexationGate:MaximumHistoryGapDays`), requiring exactly: one current marketplace or more, `MinimumHistoryDays` of history, a known category, and an image only when `RequiresImage` is true. Rows of other page types and other games are not touched.
4. In the same step, for a listed game with a `CohortNumber`: give every passing `Item` row that has no cohort the `cohort_identifier` of that cohort and `released_at_utc` = now, highest `release_priority` first, until the cohort's `page_count` reaches its `size_limit`; increase `page_count`. The `WHERE` clause requires a null `cohort_identifier`, so membership never changes, and the fill of ING-050 never sees these pages. The step never changes a cohort's `status`.
5. Registration by the job's module pattern (ING rule 3 files). `IndexationGate:Paused` true makes the step a no-operation.
6. Tests (database fixture; a second game with one marketplace inserted by the test): a page with one current marketplace and 30 days passes; 29 days fails with a reason; no current price fails; a missing image fails only when `RequiresImage` is true; a Counter-Strike 2 page with one marketplace still fails after the step; with `CohortNumber` set, passing pages enter that cohort up to its size and a second run changes nothing; with an empty dictionary the step writes nothing.

**Acceptance.**
- [ ] With the fragment defaults no row of the sample data changes (test).
- [ ] No statement in the folder can change a non-null `cohort_identifier` or any `release_cohorts.status`.
- [ ] Rule E8 commands pass.

**Out of scope.** Variant, container and list pages of such games (not part of the pilot). The reference price calculation, which already works with one source (`ReferencePrice:MinimumMarketplaces` 1). A freshness limit per source (not needed while the proposal of EXP-041 step 4 stands). Editing the folders of ING-040 or ING-050.

### EXP-046 Pilot: release in its own cohort and sitemap file

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:second-vertical-pilot
- Depends on: EXP-044, EXP-045, owner:pilot-source-permission, milestone:phase-1-live, job:SitemapAssignmentJob, job:LinkGraphJob, job:ReferencePriceJob, seo:sitemaps, seo:cohort-administration
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp046ReleaseSecondVerticalPilot*`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Exp046ReleaseSecondVerticalPilot/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SecondVerticalPilot.json`, `docs/expansion/releases/second-vertical-pilot.md`
- Read first: `docs/tasks/done/OWN-035.md`; `docs/expansion/sources/scryfall.md`; `docs/expansion/pilot-template-gaps.md`; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5; `docs/14-assumptions-evidence-and-validation.md` section 5 (VAL-E03); `docs/08-data-sources-and-compliance.md` section 4.1 and the pilot line of the checklist in section 12; decisions POS-6, SEO-1, SEO-2 and SEO-5

**Goal.** Between 300 and 500 pilot pages are public and indexable in cohort 90 with their own sitemap file, so VAL-E03 can compare them with cohort 1 at the same age.

**Steps.**
1. Preconditions, each written into the release record with its evidence; stop and report if one fails: the completion note of OWN-035 records a written "yes" (or "No question needed" in the question file) and the owner's decision on the three points of EXP-041 step 4; every "verify" point of the source record has an answer; no gap in `docs/expansion/pilot-template-gaps.md` is marked blocking; at least 300 of the pilot items have 30 days of `reference_price_daily` rows (if fewer, the record states the first date on which 300 will, and the task waits for that date).
2. Fragment `Worker.SecondVerticalPilot.json`: `IndexationGate:SingleSourceGames:mtg` with `MinimumHistoryDays` 30, `RequiresImage` false (pilot pages use no card images, `docs/08` section 4.1 point 9) and `CohortNumber` 90; `Connectors:Scryfall:DisplayEnabled` true. The production environment sets `Connectors__Scryfall__Enabled` and `Jobs__MagicTheGatheringCatalogueImportJob__Enabled` (they are already true if archiving started after EXP-041).
3. Migration `Exp046ReleaseSecondVerticalPilot`: `games.is_released` = 1 for `mtg`; `release_cohorts` row 90 to `status` `Closed` with `opened_at_utc` set. `Closed` makes its member pages `Indexable` when they pass (ING-040 step 5) while the fill of ING-050 keeps to the one `Open` cohort. Before writing the migration, read the opening rule of ING-050 as built: if a `Closed` cohort without an `indexation_checks` row would block the opening of cohort 2, the weekly check must cover cohort 90 first; state in the record which is the case.
4. After the next run of `IndexStateEvaluationJob`, `LinkGraphJob` and `SitemapAssignmentJob` in production (there is no staging, MIN-3), check and record: the number of `Indexable` pilot pages (300 to 500); all of them have `cohort_identifier` of cohort 90 and a `sitemap_file_name` starting `items-cohort-90-`; that file is listed in the sitemap index and holds no Counter-Strike 2 URL; no cohort 1 to 5 `page_count` changed; every pilot page shows the Scryfall attribution with a link and the date of the price; no pilot page shows an advertising slot, an affiliate link or a paid feature (rule E3).
5. Write `docs/expansion/releases/second-vertical-pilot.md`: the game, cohort number 90, the sitemap file name, the release date, the page count by page type, and the evidence of steps 1 and 4. These are the facts VAL-008 copies into its design file.
6. Fallback: when the pilot game is `osrs`, steps 2 and 3 use that slug and the names of the replacement tasks; nothing else changes.

**Acceptance.**
- [ ] The release record names the cohort, the sitemap file, the date and a page count between 300 and 500.
- [ ] Cohorts 1 to 5 are unchanged by the migration and by the first job run (the record shows their counts before and after).
- [ ] Rule E8 commands pass.

**Out of scope.** The comparison design and read-out (VAL-008, VAL-017). Scaling the vertical (EXP-036, EXP-037, after gate B). Opening or closing cohorts 1 to 5 (OWN-021).

## Phase 4: the recipe

### EXP-001 Guide: how to add a game

- Phase: 1
- Size: M
- Model: senior
- Provides: operations:expansion-guide
- Depends on: milestone:prices-flowing, EXP-043, EXP-047
- Locks: none
- Owned paths: `docs/expansion/how-to-add-a-game.md`
- Read first: `docs/06-architecture.md` sections 2.3, 3.1, 4.2, 5 and 8; `docs/07-data-model.md` sections 0, 2.1, 4 and 5; `docs/08-data-sources-and-compliance.md` sections 1 and 4; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 and 2.4; the completion notes of the ING catalogue and connector tasks in `docs/tasks/done/`

**Goal.** One document describes, from the code as built for Counter-Strike 2 and the pilot's catalogue import (EXP-043), and from the gap list of EXP-047, the exact repeatable procedure for adding an economy, so every later task in this file is mechanical.

**Steps.**
1. Write `docs/expansion/how-to-add-a-game.md` with one section per recipe step: source verification record (template for `docs/expansion/sources/<source>.md`); connector; catalogue import (which contract a new catalogue source implements and how `CatalogueImportJob` selects it per game); game row and `item_classes` migration; slug rules; category tree and hub configuration; page reuse under `/{game}/` (which templates work unchanged, which need a game-specific attribute record in `Domain/Catalogue/<GameName>/`); index definition under `Indexes:Definitions`; content batch layout under `content/<game>/`; cohort release and its record template.
2. Name every file, class and configuration key by reading the code; cite paths.
3. List under "Gaps" everything the built code cannot yet do for a second game (for example a per-game source list for one connector, or single-exchange economies under decision PROD-5), each as a proposed follow-up task for the owning workstream.
4. List under "Decisions needed" the game slugs of rule E5, the index names of this file and any amendment to `docs/01-decisions.md`.

**Acceptance.**
- [ ] The document has the ten sections of step 1, "Gaps" and "Decisions needed".
- [ ] Every path it cites exists in the repository.

**Out of scope.** Changing code or `docs/01-decisions.md`; each gap becomes its own task.

## Phase 4: other Steam Community Market games

### EXP-002 Steam Community Market games: source verification and permission check

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-steam-community-market-games
- Depends on: connector:SteamCommunityMarket, connector:Skinport
- Locks: none
- Owned paths: `docs/expansion/sources/steam-community-market-games.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.3, 2.10 and 4 (first row); `docs/tasks/done/OWN-012.md`; `docs/expansion/owner-permissions.md`

**Goal.** A dated record states which sources may be used for Rust (application 252490), Dota 2 (570) and Team Fortress 2 (440), and at which rate.

**Steps.**
1. Re-read the Steam Subscriber Agreement and the current Skinport documentation; record URL and date. DMarket is recorded for these games when `connector:DMarket` exists (ING-012, phase 2); until then it is listed as "not yet connected".
2. Confirm from `docs/tasks/done/OWN-012.md` and `docs/expansion/owner-permissions.md` that no marketplace limited its permission to Counter-Strike 2. A limited permission excludes that marketplace for these games.
3. Record per game and per source: endpoint, game key, whether the source supports the game ("Verify" for the Skinport `app_id` parameter), the risk class, and the pass interval (Steam: one pass every 12 hours, own kill switch per game).
4. State that backpack.tf and prices.tf are not used (section 4).

**Acceptance.**
- [ ] The record lists three games times two sources (Steam Community Market and Skinport) with a yes or no and a date.
- [ ] Every "Verify" cell of the section 4 row has a result.

**Out of scope.** Writing to Valve (never). Any code (EXP-003).

### EXP-003 Steam game catalogue source and per-game connector settings

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:SteamGameCatalogue
- Depends on: EXP-001, EXP-002, contract:IMarketplaceConnector, contract:RecordedResponseHandler, connector:SteamCommunityMarket
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/SteamGameCatalogue/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamGameCatalogue.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/SteamGameCatalogue/`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/steam-community-market-games.md`; `docs/06-architecture.md` sections 5 and 8; `docs/08-data-sources-and-compliance.md` sections 1.2 and 2.10

**Goal.** These games have no community catalogue file, so a catalogue source builds items from the public `search/render` listing of each application. To be split before execution (source client; mapping; tests).

**Steps.**
1. Record one `search/render` response per application as fixtures under `Fixtures/Rust/`, `Fixtures/Dota2/` and `Fixtures/TeamFortress2/`.
2. Implement the catalogue source contract named by the guide: market hash name, item type and class tags, image address, mapped to items with one variant (`standard`) unless the guide's attribute record says otherwise.
3. Configuration: one pass per application every 43200 seconds, a kill switch per application, 1 request per 15 seconds shared with the price crawler's limiter. A pass is longer than one `/jobs/run` step (about 3 requests per 45-second step), so it resumes from the offset saved in `job_state` at each call.
4. Tests: normal page, last page, malformed row, HTTP 429.

**Acceptance.**
- [ ] Each fixture yields the expected item count with stable source keys.
- [ ] No request is sent when the application's switch is off.
- [ ] Rule E8 commands pass.

**Out of scope.** Game rows and categories (EXP-004). Editing the existing connectors; a gap there is a follow-up for workstream ING.

### EXP-004 Rust, Dota 2 and Team Fortress 2: game rows, catalogue and hub configuration

- Phase: 1
- Size: L
- Model: standard
- Provides: page:rust-game-hub, page:dota2-game-hub, page:tf2-game-hub
- Depends on: EXP-003, operations:pilot-game-configured, milestone:launch-schema, seo:game-route-constraint
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp004AddSteamCommunityMarketGames*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/Rust/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/Dota2/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/TeamFortress2/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.Rust.json`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.Dota2.json`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.TeamFortress2.json`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/07-data-model.md` sections 2.1, 4, 5 and 6; `docs/06-architecture.md` section 3.1

**Goal.** The three games exist in the database, their catalogues import, prices archive, and their pages render under `/rust/`, `/dota2/` and `/tf2/` while unreleased. To be split before execution (one part per game after the shared migration).

**Steps.**
1. One migration `Exp004AddSteamCommunityMarketGames`: three `games` rows (`economy_type` `SteamCommunityMarket`, source keys 252490, 570, 440, `is_released = 0`) and their `item_classes`.
2. One attribute record per game in `Domain/Catalogue/<GameName>/`.
3. One fragment per game: category tree with slugs (none equal to a reserved word of data model section 4), the game's source key for each permitted connector, intervals from EXP-002, every switch off.
4. Enable archiving in production once merged (owner action): set the connector's `Enabled` switch in the settings that the publish workflow writes into `web.config`, then re-run the publish workflow (HOST-5).

**Acceptance.**
- [ ] The migration test applies all migrations to an empty database.
- [ ] With sample data, `/rust/` returns the hub with `noindex`.
- [ ] Rule E8 commands pass.

**Out of scope.** Indexes (EXP-005). Release (EXP-007).

### EXP-005 Rust, Dota 2 and Team Fortress 2: index definitions

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:index-rust-100, feature:index-dota2-100, feature:index-tf2-100
- Depends on: EXP-004, content:methodology-index-rules
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.Rust.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.Dota2.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.TeamFortress2.json`
- Read first: `docs/02-product-specification.md` sections 4.2 and 3.14; `docs/06-architecture.md` section 8 (`Indexes:Definitions`); `docs/01-decisions.md` decisions POS-3, PROD-3 and PROD-5

**Goal.** Each game has one named index, defined only in configuration, calculated by the existing index jobs.

**Steps.**
1. Add one fragment per game under `Indexes:Definitions` with slugs `rust-100`, `dota2-100` and `tf2-100` and names "VEI Rust 100", "VEI Dota 2 100" and "VEI TF2 100".
2. Use the shared rules of section 4.2 and the selection and weighting of VEI CS2 100: top 100 by 30 day median listed market capitalisation, weights capped at 5 percent, monthly rebalance, base 1,000.
3. Leave `BaseDateUtc` empty; it is set in a later one-line pull request on the first day the full constituent set has 14 days of history.
4. If a game has fewer than 100 eligible items after 30 days, lower `ConstituentCount` to 50 and rename the index before its first published value.

**Acceptance.**
- [ ] The application starts and `MarketplaceConfigurationSyncJob` creates three `indexes` rows.
- [ ] No value is published before the base date is set.

**Out of scope.** Methodology text (EXP-006). Changes to index mathematics.

### EXP-006 Rust, Dota 2 and Team Fortress 2: content batches

- Phase: 1
- Size: L
- Model: fast
- Provides: content:rust-batch-1, content:dota2-batch-1, content:tf2-batch-1
- Depends on: EXP-004, EXP-005, content:style-guide, content:quality-review
- Locks: none
- Owned paths: `content/rust/`, `content/dota2/`, `content/tf2/`
- Read first: `docs/02-product-specification.md` section 9; `docs/expansion/how-to-add-a-game.md` (content batch section); `docs/08-data-sources-and-compliance.md` section 5

**Goal.** Each game has the hand-written pages its hub links to. To be split before execution (one task per game, then one review task).

**Steps.**
1. Per game, write with the front matter of section 9.1 and `game: <slug>`: one hub introduction; one methodology page for its index; 5 articles (how the game's market works, fees, trade holds, the most valuable items, how prices are measured here); 10 glossary terms.
2. Follow the brand rules of section 5: nominative use of game names, no publisher logos, the footer disclaimer covers the publisher.
3. A senior model reviews each batch against the content checklist in a separate pull request (decision PROD-7); the owner approves by merging.

**Acceptance.**
- [ ] `ContentMetadataImportJob` reads every file with no invalid entry.
- [ ] Each batch has 17 files and a recorded review.

**Out of scope.** Translations (EXP-022 to EXP-025).

### EXP-007 Rust, Dota 2 and Team Fortress 2: staged release

- Phase: 1
- Size: M
- Model: standard
- Provides: operations:release-steam-community-market-games
- Depends on: EXP-004, EXP-005, EXP-006, seo:sitemaps, seo:index-state-filter
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp007ReleaseSteamCommunityMarketGames*`, `docs/expansion/releases/steam-community-market-games.md`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5; `docs/expansion/how-to-add-a-game.md` (release section); `docs/tasks/done/indexation-log.md`

**State on 2026-12-22.** The three games are released by `GameReleaseJob` (`Worker.GameReleaseSteamGames.json`, ING-072) instead of by migrations. Missing: the indexes (EXP-005), the release record and the check of the live pages.

**Goal.** Rust goes public first as the test of the recipe; Dota 2 and Team Fortress 2 follow when Rust's pages index.

**Steps.**
1. Check rule E6 for Rust and write the measurements into the release record.
2. Migration `Exp007ReleaseSteamCommunityMarketGamesRust` sets `is_released = 1` for `rust`. Confirm in production after the publish that the hub is `Indexable`, items are `NoIndex` until `IndexStateEvaluationJob` assigns them to the open cohort, and the sitemap files list only `Indexable` pages.
3. When the weekly check shows Rust's first pages at least 70 percent indexed, a second migration, `Exp007ReleaseSteamCommunityMarketGamesDota2AndTeamFortress2`, releases `dota2` and `tf2`.
4. Record dates, page counts per state and the cohort used.

**Acceptance.**
- [ ] `/rust/`, `/dota2/` and `/tf2/` return status 200 and appear in the game menu.
- [ ] The release record holds both dates and the indexed share that opened step 3.

**Out of scope.** Opening cohorts (owner routine OWN-021).

## Phase 4: Old School RuneScape and RuneScape 3

### EXP-008 RuneScape wiki prices: source verification and permission

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-runescape-wiki
- Depends on: none
- Locks: none
- Owned paths: `docs/expansion/sources/runescape-wiki.md`
- Read first: `docs/08-data-sources-and-compliance.md` section 4 (rows Old School RuneScape and RuneScape 3) and template 7.2; `docs/expansion/owner-permissions.md`

**Goal.** "Ask first" source: a dated record shows the maintainers' answer and the conditions under which the real-time prices API may be used beside advertising.

**Steps.**
1. Read `docs/expansion/owner-permissions.md` (the owner recorded on 2026-12-18 that the maintainers approved use on the site). If it records no approval, write "blocked" in the record and stop; EXP-009 to EXP-012 do not start.
2. Read the API documentation page; record URL, date, the User-Agent rule, and the endpoints `/api/v2/osrs/latest`, `/mapping`, `/5m`, `/1h`, `/timeseries` and the `/api/v2/rs` equivalents ("Verify" each path).
3. Record the conditions: attribution wording, request rate, whether advertising and derived paid features are accepted (rule E3), and the wiki content licence (non-commercial share-alike: no wiki text or images are copied).
4. Record whether the time series may be imported once for history.

**Acceptance.**
- [ ] The record states "permitted", "permitted with conditions" or "blocked", with the reply date.
- [ ] Every "Verify" cell of the two section 4 rows has a result.

**Out of scope.** Sending the message (covered by the owner's approval of all sources, `done/OWN-012.md`).

### EXP-009 RuneScape wiki connector and catalogue source

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:RuneScapeWiki
- Depends on: EXP-001, EXP-008, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/RuneScapeWiki/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.RuneScapeWiki.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/RuneScapeWiki/`
- Read first: `docs/expansion/sources/runescape-wiki.md`; `docs/expansion/how-to-add-a-game.md`; `docs/06-architecture.md` sections 5 and 8; `docs/08-data-sources-and-compliance.md` section 1.2

**Goal.** One connector serves both games (`SourceGameKey` `osrs` or `rs`): all prices in one call, plus the item list from `/mapping`. To be split before execution (price connector; catalogue source; history import).

**Steps.**
1. Fixtures for `latest`, `mapping` and `1h` for each game, trimmed to 200 items.
2. Price connector: `ReturnsCompleteSnapshot: true`; `ExternalItemIdentifier` is the item identifier; the instant-buy price maps to `LowestPrice` and the instant-sell price to `HighestBuyOrderPrice`; `CurrencyCode` is the game currency code defined in EXP-010; never one request per item.
3. Catalogue source from `/mapping`: name, identifier, members flag, trade limit, alchemy values into the attribute record.
4. One-time history import from `/timeseries` only if the record of EXP-008 permits it, behind its own switch.
5. Polling interval 300 seconds, attribution text from the record.

**Acceptance.**
- [ ] Each fixture yields one observation per item with both prices.
- [ ] Tests cover an item with no price and HTTP 429.
- [ ] Rule E8 commands pass.

**Out of scope.** Jagex catalogue endpoints (not used). Game rows (EXP-010).

### EXP-010 Old School RuneScape and RuneScape 3: game rows, catalogue, hub configuration and index definitions

- Phase: 1
- Size: L
- Model: senior
- Provides: page:osrs-game-hub, page:rs3-game-hub, feature:index-osrs-100, feature:index-rs3-100
- Depends on: EXP-009, operations:pilot-game-configured, milestone:launch-schema, seo:game-route-constraint
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp010AddRuneScapeGames*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/OldSchoolRuneScape/`, `site/src/VirtualEconomyIndex.Domain/Catalogue/RuneScape3/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.OldSchoolRuneScape.json`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.RuneScape3.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.RuneScape.json`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/07-data-model.md` sections 2.1 (`games`, `currencies`) and 4; `docs/02-product-specification.md` section 4.2; `docs/01-decisions.md` decisions PROD-5 and SEO-1

**Goal.** The first single-exchange economies exist under `/osrs/` and `/rs3/`, priced in game gold, with one index each. To be split before execution (migration; one part per game; indexes).

**Steps.**
1. Migration `Exp010AddRuneScapeGames`: two `games` rows (`economy_type` `InGameExchange`, `is_released = 0`), their `item_classes`, and two `currencies` rows of type `GameCurrency` linked as native currency.
2. Attribute records, category trees and connector settings per game.
3. Index definitions `osrs-100` and `rs3-100` ("VEI OSRS 100", "VEI RS3 100") on the shared rules, calculated in game gold, selected by 30 day traded value.
4. Stop and report if `docs/01-decisions.md` does not yet state the eligibility rule for economies with one exchange (decision PROD-5 requires 3 marketplaces; see EXP-001 "Decisions needed").

**Acceptance.**
- [ ] The migration test passes; `/osrs/` renders with sample data.
- [ ] Item pages show a value no single source page shows (history, volume, index membership), per SEO-1.
- [ ] Rule E8 commands pass.

**Out of scope.** Gold in real money (EXP-016). Release (EXP-012).

### EXP-011 Old School RuneScape and RuneScape 3: content batches

- Phase: 1
- Size: L
- Model: fast
- Provides: content:osrs-batch-1, content:rs3-batch-1
- Depends on: EXP-010, content:style-guide, content:quality-review
- Locks: none
- Owned paths: `content/osrs/`, `content/rs3/`
- Read first: `docs/02-product-specification.md` section 9; `docs/expansion/how-to-add-a-game.md` (content batch section); `docs/expansion/sources/runescape-wiki.md`

**Goal.** Both games have their hub text, index methodology, articles and glossary. To be split before execution (one task per game, then one review task).

**Steps.**
1. Per game: one hub introduction; one methodology page for its index and one for "prices in game gold"; 5 articles (how the Grand Exchange works, buy limits, bonds, the most traded items, how prices are measured here); 10 glossary terms.
2. Use the attribution wording of the source record on the methodology page. Copy no text from the wiki (its licence is non-commercial share-alike).
3. Senior review in a separate pull request (decision PROD-7); the owner approves by merging.

**Acceptance.**
- [ ] `ContentMetadataImportJob` reads every file with no invalid entry.
- [ ] Each batch has 18 files and a recorded review.

**Out of scope.** Real-money trading guides (never: publisher rules forbid it).

### EXP-012 Old School RuneScape and RuneScape 3: release

- Phase: 1
- Size: M
- Model: standard
- Provides: operations:release-runescape
- Depends on: EXP-010, EXP-011, seo:sitemaps
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp012ReleaseRuneScapeGames*`, `docs/expansion/releases/runescape.md`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5; `docs/expansion/how-to-add-a-game.md` (release section); `docs/expansion/sources/runescape-wiki.md`

**Goal.** Both games are public and their pages enter the open cohort.

**Steps.**
1. Check rule E6 for each game. Imported time series counts as history only if the source record permits the import.
2. Confirm that the attribution and the link to the wiki appear on every page that shows its data, and that `/methodology/data-sources/` lists the source (ask workstream CNT for the line).
3. Migration `Exp012ReleaseRuneScapeGames` sets `is_released = 1` for `osrs`, then for `rs3` in the same migration unless the Old School RuneScape check failed.
4. Write the release record: dates, page counts per index state, cohort used.

**Acceptance.**
- [ ] `/osrs/` and `/rs3/` return status 200 with the attribution visible.
- [ ] The release record is complete.

**Out of scope.** Advertising settings for these pages beyond the conditions already recorded (workstream MON).

## Phase 4: game-currency board and composite index

### EXP-013 Game-currency board: source verification

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-game-currencies
- Depends on: none
- Locks: none
- Owned paths: `docs/expansion/sources/game-currencies.md`
- Read first: `docs/08-data-sources-and-compliance.md` section 4 (rows WoW Token, EVE Online, RuneScape) and section 3; `docs/expansion/owner-permissions.md`

**Goal.** A dated record fixes where each board value comes from: WoW Token, EVE PLEX, RuneScape bonds and gold.

**Steps.**
1. Blizzard Game Data API: read the developer terms; record what they say on advertising-supported display and on selling access; "Verify" `/data/wow/token/index` per region.
2. EVE Swagger Interface: read the developer licence; record the error limit and the market-orders rate limit that started on 24 February 2026; identify the PLEX type and the region to quote.
3. RuneScape bonds: the in-game bond price comes from EXP-009.
4. Real-money side: the only permitted input is each publisher's own published store price for a token, PLEX pack or bond, entered in configuration with its source URL and date. Gold-selling sites are never a source (decision DATA-4). "Gold in real money" is therefore the implied rate: store price divided by in-game price.

**Acceptance.**
- [ ] The record has one row per currency with in-game source, real-money source, terms URL and date.
- [ ] It states "permitted" or "blocked" per source.

**Out of scope.** Creating the Blizzard client (OWN-037).

### EXP-014 Blizzard Game Data connector

- Phase: 2
- Size: M
- Model: standard
- Provides: connector:BlizzardGameData
- Depends on: EXP-013, OWN-037, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/BlizzardGameData/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.BlizzardGameData.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/BlizzardGameData/`
- Read first: `docs/expansion/sources/game-currencies.md`; `docs/06-architecture.md` sections 5 and 8; `docs/08-data-sources-and-compliance.md` section 1.2

**Goal.** The WoW Token gold price per region is archived from the first day, because the source gives no history.

**Steps.**
1. Fixtures: the token response per region and the OAuth token response, with credentials removed.
2. Client-credentials flow with `Connectors:BlizzardGameData:ApiKey` and `ApiSecret` (stored by OWN-037); the access token is cached until expiry and never logged.
3. One observation per region: `ExternalItemIdentifier` `wow-token-<region>`, price in gold (the response is in copper: divide by 10,000 and pin this in a test), `ReturnsCompleteSnapshot: true`.
4. Polling interval 1200 seconds. The commodities endpoint is not called in this task.

**Acceptance.**
- [ ] A fixture test pins one region's price in gold.
- [ ] Tests cover an expired token and HTTP 429.
- [ ] Rule E8 commands pass.

**Out of scope.** World of Warcraft commodity pages (a later economy, not planned in this file).

### EXP-015 EVE Swagger Interface connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:EveSwaggerInterface
- Depends on: EXP-001, EXP-013, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/EveSwaggerInterface/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.EveSwaggerInterface.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/EveSwaggerInterface/`
- Read first: `docs/expansion/sources/game-currencies.md`; `docs/06-architecture.md` sections 5 and 8; `docs/08-data-sources-and-compliance.md` sections 1.2 and 4 (row EVE Online)

**Goal.** One connector reads public market orders per region, used at once for PLEX and in phase 5 for the whole EVE Online market. To be split before execution (orders client and paging; history endpoint; catalogue source for item types).

**Steps.**
1. Fixtures for `/markets/{region_id}/orders/` (two pages), `/markets/{region_id}/history/` and `/markets/prices/`.
2. Orders client: regions and an optional type filter from configuration; lowest sell order to `LowestPrice`, highest buy order to `HighestBuyOrderPrice`, summed sell volume to `Quantity`; honour the error-limit headers and the market-orders limit recorded in EXP-013; conditional requests with `ETag`.
3. Catalogue source for item types and market groups, used by EXP-026.
4. Phase 4 configuration: one region, PLEX only, interval 1800 seconds.

**Acceptance.**
- [ ] The two-page fixture yields one observation per type with the correct lowest sell price.
- [ ] A test proves polling stops when the error-limit header reaches the configured floor.
- [ ] Rule E8 commands pass.

**Out of scope.** Authenticated endpoints (never). The EVE Online game row (EXP-026).

### EXP-016 Game currencies: reference rows and real-money price configuration

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:game-currency-rates
- Depends on: EXP-009, EXP-014, EXP-015, milestone:launch-schema, connector:EuropeanCentralBank
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp016AddGameCurrencies*`, `site/src/VirtualEconomyIndex.Domain/Currencies/GameCurrencies/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.GameCurrencies.json`, `site/tests/VirtualEconomyIndex.Domain.Tests/Currencies/GameCurrencies/`
- Read first: `docs/expansion/sources/game-currencies.md`; `docs/07-data-model.md` sections 2.1 and 2.2 (`currencies`, `exchange_rates`); `docs/06-architecture.md` section 8

**Goal.** Each board currency has a row, an in-game price series and a documented real-money rate. To be split before execution if a new table is needed (ask workstream DAT for the schema task).

**Steps.**
1. Migration `Exp016AddGameCurrencies`: `currencies` rows of type `GameCurrency` for WoW gold per region and EVE ISK (RuneScape gold rows exist from EXP-010), and catalogue entries for WoW Token, PLEX and both bonds as defined by the guide.
2. Configuration `GameCurrencies:<CurrencyKey>`: official store price, currency, pack size, source URL, verified-on date.
3. A pure calculator `ImpliedRealMoneyRate`: store price divided by in-game price, in United States dollars through the European Central Bank rates, with tests.
4. The board shows a rate only when the store price was verified within 90 days.

**Acceptance.**
- [ ] Unit tests pin one implied rate from fixed inputs.
- [ ] The migration test passes and rule E8 commands pass.

**Out of scope.** Pages (EXP-017).

### EXP-017 Currency board pages and game currency converter

- Phase: 2
- Size: L
- Model: standard
- Provides: page:currencies, page:currency
- Depends on: EXP-016, milestone:design-foundation, seo:head-meta, seo:canonical, seo:structured-data-breadcrumb, seo:sitemaps
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Currencies/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Currencies/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Currencies.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Currencies/`
- Read first: `docs/01-decisions.md` section 5 (`/currencies/`), decisions URL-3, SEO-1 and HOST-2; `docs/02-product-specification.md` sections 2 and 5.7 (game currency converter); `docs/06-architecture.md` sections 3.1 to 3.3 and 3.7; `docs/09-interface-design-system.md` section 4

**Goal.** `/currencies/` lists every game currency with its real-money rate and change; `/currencies/{currency}/` shows history, sources and the converter. To be split before execution (query; list page; detail page; converter script; sitemap section and navigation entry).

**Steps.**
1. Read model and page for the board: one row per currency with rate in dollars, 24 hour and 30 day change, sparkline, source and age (decision DATA-3).
2. Detail page: chart, the in-game and store prices behind the rate, methodology link, converter that works without JavaScript by form submission.
3. Sitemap section provider and navigation entry inside the feature folder; index state `NoIndex` until EXP-020.
4. All text through resource files; one smoke test covering both pages (TECH-8).

**Acceptance.**
- [ ] Both pages render from sample data with status 200 and `noindex`.
- [ ] The converter returns the pinned test value.
- [ ] Rule E8 commands pass.

**Out of scope.** Alerts on currencies (workstream ACC follow-up).

### EXP-018 Cross-game composite index definition

- Phase: 2
- Size: M
- Model: senior
- Provides: feature:index-composite
- Depends on: EXP-005, EXP-010, EXP-016
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.Composite.json`, `docs/expansion/composite-index-definition.md`
- Read first: `docs/02-product-specification.md` section 4.2; `docs/07-data-model.md` section 2.3 (`indexes`, null game for a composite index); `docs/06-architecture.md` sections 4.2 (`IndexCalculationJob`) and 8; `docs/01-decisions.md` decisions POS-3 and PROD-3

**Goal.** One named figure, "VEI Composite" (slug `composite`), tracks all covered economies, for the press.

**Steps.**
1. Write the definition document: constituents are the published game indexes (VEI CS2 100, the three Steam game indexes, VEI OSRS 100, VEI RS3 100); each enters as its daily percentage change; economies priced in game currency are converted with the implied real-money rate of EXP-016; weights proportional to each economy's listed market capitalisation in dollars, capped at 50 percent; monthly rebalance; base 1,000 on the first day all constituents have 30 daily closes.
2. Add the configuration fragment with `GameSlug` empty.
3. If `IndexCalculationJob` cannot calculate an index of indexes from configuration, stop and report the gap as a follow-up for workstream ING; do not edit the job.

**Acceptance.**
- [ ] The application starts and one `indexes` row with a null game exists.
- [ ] The definition document states every rule of step 1 with a worked example.

**Out of scope.** The methodology page text (EXP-019). Adding phase 5 economies to the composite (their own tasks note it at the next rebalance).

### EXP-019 Currency board and composite index: content batch

- Phase: 2
- Size: M
- Model: fast
- Provides: content:currencies-batch-1
- Depends on: EXP-017, EXP-018, content:style-guide, content:quality-review
- Locks: none
- Owned paths: `content/currencies/`
- Read first: `docs/02-product-specification.md` section 9; `docs/expansion/sources/game-currencies.md`; `docs/expansion/composite-index-definition.md`; `docs/08-data-sources-and-compliance.md` sections 5 and 9.7

**Goal.** The board and the composite index have their explanations before release.

**Steps.**
1. Write: the board introduction; one page per currency (WoW Token, EVE PLEX, Old School RuneScape bond, RuneScape 3 bond, and gold for each game) explaining what it is and how the rate is derived; the methodology page "implied real-money rate"; the methodology page of VEI Composite; 6 glossary terms.
2. Every page states that the rate is derived from official store prices, that the site sells no currency, and that buying game currency from third parties breaks publisher rules. Add the financial-content disclaimer of section 9.7.
3. Senior review in a separate pull request (decision PROD-7); the owner approves by merging.

**Acceptance.**
- [ ] `ContentMetadataImportJob` reads every file with no invalid entry.
- [ ] No page links to a currency seller.

**Out of scope.** Press material for the composite index (workstream GRO).

### EXP-020 Currency board and composite index: release

- Phase: 2
- Size: S
- Model: standard
- Provides: operations:release-currency-board
- Depends on: EXP-017, EXP-018, EXP-019, EXP-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Configuration/Web.Currencies.Release.json`, `docs/expansion/releases/currency-board.md`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1 and 2.2 (rows Index and Statistics); `docs/expansion/how-to-add-a-game.md` (release section)

**Goal.** The board pages and the composite index page become indexable.

**Steps.**
1. Check: each currency has at least 30 days of archived rates; the composite index has a published methodology page and at least 30 daily closes (the Index floor of section 2.2); every store price was verified within 90 days.
2. Add the release fragment that switches the board's index state to `Indexable` and adds `/currencies/` to the header navigation.
3. Confirm in production after the publish: both page types carry `index, follow`, appear in their sitemap file, and IndexNow is sent.
4. Write the release record with the dates and the checks.

**Acceptance.**
- [ ] `/currencies/` and `/indexes/composite/` return status 200 and are indexable in production.
- [ ] The release record is complete.

**Out of scope.** The press announcement (workstream GRO, owner).

## Phase 4: language waves

### EXP-021 Localisation foundation: language prefixes, hreflang and language cohorts

- Phase: 4
- Size: L
- Model: senior
- Provides: feature:localisation
- Depends on: milestone:phase-1-live, seo:sitemaps, seo:canonical, seo:url-normalisation, seo:output-cache-policies
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Localisation/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Localisation/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1 to 2.5 and 4.12; `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/01-decisions.md` decisions URL-6, TECH-12, HOST-2 and URL-3; `docs/06-architecture.md` sections 2.3, 3.3 and 3.7

**Goal.** A language can be switched on by configuration: pages are served under `/de/`, `/pl/`, `/pt-br/`, `/tr/` and `/ru/` with English at the root. To be split before execution (routing and culture; sitemap annotations; banner; language cohorts).

**Steps.**
1. Path-prefix culture provider and link generation; no redirect by location or browser language; a dismissible banner suggests the language by script.
2. `Localisation:Languages:<Code>`: `Enabled`, `DefaultCurrencyCode`, `PageSets`. A disabled language returns status 404.
3. `hreflang` in XML sitemaps only: reciprocal, self-referencing, with `x-default` to English. If this needs a change inside `Seo/Sitemaps/`, stop and request a task from workstream SEO.
4. Language pages pass through their own cohorts starting at 300, and a page set launches only when its English set is at least 70 percent indexed.
5. Structured data stays in United States dollars; visible prices use the language's default currency.

**Acceptance.**
- [ ] With a test language enabled, `/de/cs2/` renders and `/cs2/` is byte-identical to before.
- [ ] Sitemap tests prove reciprocal annotations.
- [ ] Rule E8 commands pass.

**Out of scope.** Any translation (EXP-022 onward).

### EXP-022 Language wave: Brazilian Portuguese

- Phase: 4
- Size: L
- Model: fast
- Provides: content:language-pt-br
- Depends on: EXP-021, OWN-032, content:quality-review
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Resources/**/*.pt-BR.resx`, `site/src/VirtualEconomyIndex.Notifications/Resources/**/*.pt-BR.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.PortugueseBrazil.json`, `content/pt-br/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/03-search-engine-optimisation-playbook.md` section 4.12; `docs/expansion/how-to-add-a-game.md`

**Goal.** The first language of the playbook order is live under `/pt-br/`, with prices shown in Brazilian real. To be split before execution along the five translation steps.

**Steps.**
1. Translate in the playbook's order: (1) interface strings and the item, index and movers templates; (2) automated post templates for the language's Telegram channel; (3) bot replies; (4) methodology pages and the top 20 glossary terms into `content/pt-br/`; (5) the weekly email. Articles are not translated. Item names stay in English.
2. A model translates; the native-speaking reviewer found in OWN-032 reviews the top templates and post templates once. Record the review in the pull request.
3. Add the language fragment: `Enabled: false`, `DefaultCurrencyCode: "BRL"`, page sets limited to sets whose English version is at least 70 percent indexed.
4. Enabling is a one-line pull request after the review; the language starts its own cohort of 300.

**Acceptance.**
- [ ] A test finds no English resource key without a `pt-BR` value in the translated page sets.
- [ ] The data summary on `/pt-br/cs2/items/<item>/` is translated and shows Brazilian real.
- [ ] The review is recorded.

**Out of scope.** Channel work by the owner. Stop rule: under 2 percent of visits after 6 months means no further work.

### EXP-023 Language wave: German

- Phase: 4
- Size: L
- Model: fast
- Provides: content:language-de
- Depends on: EXP-022, OWN-032
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Resources/**/*.de.resx`, `site/src/VirtualEconomyIndex.Notifications/Resources/**/*.de.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.German.json`, `content/de/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/03-search-engine-optimisation-playbook.md` section 4.12; the completion note of EXP-022

**Goal.** German is live under `/de/`, prices in euro. To be split before execution along the five translation steps.

**Steps.**
1. Repeat steps 1 to 4 of EXP-022 for German with `DefaultCurrencyCode: "EUR"` and `content/de/`, applying every deviation recorded in the completion note of EXP-022.
2. A Telegram channel and automated post templates are produced only if `docs/growth-log.md` says so (OWN-032 step 4); the playbook's German channels are Reddit, YouTube and the gaming press.
3. Translate the press kit summary of the indexes for the German gaming press as part of step (4).

**Acceptance.**
- [ ] No English resource key lacks a `de` value in the translated page sets.
- [ ] `/de/cs2/` renders with German interface text and euro prices.
- [ ] The native review is recorded.

**Out of scope.** Articles. Outreach to the press (owner).

### EXP-024 Language wave: Polish

- Phase: 4
- Size: L
- Model: fast
- Provides: content:language-pl
- Depends on: EXP-023, OWN-032
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Resources/**/*.pl.resx`, `site/src/VirtualEconomyIndex.Notifications/Resources/**/*.pl.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.Polish.json`, `content/pl/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/03-search-engine-optimisation-playbook.md` section 4.12; the completion note of EXP-022

**Goal.** Polish is live under `/pl/`, prices in Polish zloty. To be split before execution along the five translation steps.

**Steps.**
1. Repeat steps 1 to 4 of EXP-022 for Polish with `DefaultCurrencyCode: "PLN"` and `content/pl/`.
2. Polish plural forms have three categories: check every resource string that contains a count against the plural rules and record the check.
3. A Telegram channel and post templates only if `docs/growth-log.md` says so; the playbook's Polish channels are Discord and YouTube, so bot replies (step 3 of the order) are reviewed first.

**Acceptance.**
- [ ] No English resource key lacks a `pl` value in the translated page sets.
- [ ] `/pl/cs2/` renders with Polish interface text and zloty prices.
- [ ] The native review and the plural check are recorded.

**Out of scope.** Articles.

### EXP-025 Language wave: Turkish

- Phase: 4
- Size: L
- Model: fast
- Provides: content:language-tr
- Depends on: EXP-024, OWN-032
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Resources/**/*.tr.resx`, `site/src/VirtualEconomyIndex.Notifications/Resources/**/*.tr.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.Turkish.json`, `content/tr/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/03-search-engine-optimisation-playbook.md` section 4.12; the completion note of EXP-022

**Goal.** Turkish is live under `/tr/`, prices in Turkish lira. To be split before execution along the five translation steps.

**Steps.**
1. Repeat steps 1 to 4 of EXP-022 for Turkish with `DefaultCurrencyCode: "TRY"` and `content/tr/`, including the Telegram channel post templates (the playbook's Turkish channels are Telegram and Discord).
2. Add a test that slugs, market hash names and resource keys are compared and lower-cased with the invariant culture under the Turkish culture (the dotted and dotless letter i), and that `/tr/cs2/items/<item>/` resolves the same slugs as English.

**Acceptance.**
- [ ] No English resource key lacks a `tr` value in the translated page sets.
- [ ] The invariant-culture test passes with the request culture set to Turkish.
- [ ] The native review is recorded.

**Out of scope.** Articles. Russian (EXP-040).

## Phase 5: EVE Online, Guild Wars 2, Final Fantasy XIV

### EXP-026 EVE Online: source verification, game row, catalogue, hub configuration and index definition

- Phase: 1
- Size: L
- Model: standard
- Provides: page:eve-game-hub, feature:index-eve-100
- Depends on: EXP-001, EXP-015, operations:pilot-game-configured, milestone:launch-schema
- Locks: schema
- Owned paths: `docs/expansion/sources/eve-online.md`, `site/src/VirtualEconomyIndex.Data/Migrations/*Exp026AddEveOnline*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/EveOnline/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.EveOnline.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.EveOnline.json`
- Read first: `docs/08-data-sources-and-compliance.md` section 4 (row EVE Online); `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/game-currencies.md`; `docs/07-data-model.md` sections 2.1 and 4

**Goal.** The whole EVE Online market (about 15,000 types) is archived and renders under `/eve/`. To be split before execution (verification record; migration; catalogue and regions; index).

**Steps.**
1. Verification record: re-read the developer licence (advertising-funded use believed allowed, charging for access believed restricted: "Verify"); confirm the rate limits; no message is needed.
2. Migration: `games` row `eve` (`InGameExchange`, native currency ISK from EXP-016, `is_released = 0`) and `item_classes`.
3. Configuration: the five main trade regions, each modelled as one marketplace so the comparison table compares hubs; market groups as the category tree; full type list; intervals within the recorded limits.
4. Index `eve-100` ("VEI EVE 100") on the shared rules, in ISK, by 30 day traded value.

**Acceptance.**
- [ ] The migration test passes; `/eve/` renders with sample data.
- [ ] The record has a result for every "Verify" cell.
- [ ] Rule E8 commands pass.

**Out of scope.** Character or corporation data (never).

### EXP-027 EVE Online: content batch and release

- Phase: 1
- Size: L
- Model: standard
- Provides: content:eve-batch-1, operations:release-eve
- Depends on: EXP-026, content:style-guide, content:quality-review, seo:sitemaps
- Locks: schema
- Owned paths: `content/eve/`, `site/src/VirtualEconomyIndex.Data/Migrations/*Exp027ReleaseEveOnline*`, `docs/expansion/releases/eve-online.md`
- Read first: `docs/02-product-specification.md` section 9; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5; `docs/expansion/how-to-add-a-game.md` (content batch and release sections); `docs/expansion/sources/eve-online.md`

**Goal.** EVE Online is public with its hand-written pages. To be split before execution (content; review; release).

**Steps.**
1. Content: hub introduction; index methodology; 5 articles (how the market works, trade hubs compared, PLEX, the most traded items, how prices are measured here); 10 glossary terms. Include the publisher's required notice from the developer licence.
2. Senior review in a separate pull request (decision PROD-7).
3. Check rule E6, then migration `Exp027ReleaseEveOnline` sets `is_released = 1`.
4. Note in the release record that VEI EVE 100 joins the composite index at the next monthly rebalance, and write dates and page counts.

**Acceptance.**
- [ ] `/eve/` returns status 200 and is indexable.
- [ ] 17 content files import with no invalid entry.
- [ ] The release record is complete.

**Out of scope.** Paid features on this data beyond rule E3.

### EXP-028 Guild Wars 2: connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:GuildWars2
- Depends on: EXP-001, EXP-048, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/GuildWars2/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.GuildWars2.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/GuildWars2/`
- Read first: `docs/expansion/sources/guild-wars-2.md`; `docs/08-data-sources-and-compliance.md` sections 1.2 and 4 (row Guild Wars 2); `docs/06-architecture.md` sections 5 and 8; `docs/expansion/how-to-add-a-game.md`

**Goal.** The lowest-risk source of the register (about 25,000 pages) is verified and archiving. No "ask first" message is needed. To be split before execution (price connector; catalogue source).

**Steps.**
1. Read the verification record of EXP-048. A "blocked" record stops this task.
2. Price connector: `RequiresItemList: true`, batches of 200 identifiers, lowest sell offer to `LowestPrice`, highest buy order to `HighestBuyOrderPrice`, prices in copper converted to gold (pin in a test), resume cursor between batches.
3. Catalogue source from the documented items endpoint: name, type, rarity, icon address.
4. The source gives no history: enable archiving on the day of merge.

**Acceptance.**
- [ ] A fixture of 200 identifiers yields 200 observations.
- [ ] Tests cover an identifier with no listing and HTTP 429.
- [ ] Rule E8 commands pass.

**Out of scope.** Account endpoints that need a player key (never).

### EXP-029 Guild Wars 2: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: standard
- Provides: page:gw2-game-hub, content:gw2-batch-1, operations:release-gw2
- Depends on: EXP-028, operations:pilot-game-configured, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp029*GuildWars2*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/GuildWars2/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.GuildWars2.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.GuildWars2.json`, `content/gw2/`, `docs/expansion/releases/guild-wars-2.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/guild-wars-2.md`; `docs/02-product-specification.md` sections 4.2 and 9; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5

**Goal.** Guild Wars 2 is public under `/gw2/`. To be split before execution into the four recipe steps: game row and configuration; index; content; release.

**Steps.**
1. Migration `Exp029AddGuildWars2`: `games` row (`InGameExchange`), `item_classes`, gold as `GameCurrency`; attribute record; category tree by item type.
2. Index `gw2-100` ("VEI GW2 100"), in gold, by 30 day traded value where volume is available, otherwise by listed value ("Verify" in the source record).
3. Content: hub introduction, index methodology, 5 articles, 10 glossary terms; senior review (decision PROD-7).
4. After rule E6 passes: migration `Exp029ReleaseGuildWars2`, release record, note for the composite index rebalance.

**Acceptance.**
- [ ] Both migrations pass the migration test.
- [ ] `/gw2/` is indexable after release; the record is complete.
- [ ] Rule E8 commands pass.

**Out of scope.** Gems in real money (add to the currency board in a follow-up task).

### EXP-030 Final Fantasy XIV: Universalis connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:Universalis
- Depends on: EXP-001, EXP-049, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/Universalis/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Universalis.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Universalis/`
- Read first: `docs/expansion/sources/universalis.md`; `docs/08-data-sources-and-compliance.md` sections 1.2 and 4 (row Final Fantasy XIV); `docs/06-architecture.md` sections 5 and 8

**Goal.** "Ask first" source: after the maintainers' reply to the owner's courtesy message, Universalis prices are archived per data centre. To be split before execution (connector; catalogue source).

**Steps.**
1. Read the verification record of EXP-049. A "blocked" record stops this task.
2. Connector for `/api/v2/{world}/{itemIds}`: query by data centre, not by world, with the documented maximum of identifiers per call ("Verify"); lowest listing to `LowestPrice`; recent sale velocity to `SalesCountLast24Hours`; seller and retainer names discarded before storage and removed from fixtures (rule 5 of section 1.2).
3. Catalogue source: marketable item identifiers from the documented endpoint, names from a source the record permits.

**Acceptance.**
- [ ] No fixture contains a character or retainer name.
- [ ] Tests cover an item with no listings and HTTP 429.
- [ ] Rule E8 commands pass.

**Out of scope.** Per-world pages (data centres only).

### EXP-031 Final Fantasy XIV: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: standard
- Provides: page:ffxiv-game-hub, content:ffxiv-batch-1, operations:release-ffxiv
- Depends on: EXP-030, operations:pilot-game-configured, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp031*FinalFantasy14*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/FinalFantasy14/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.FinalFantasy14.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.FinalFantasy14.json`, `content/ffxiv/`, `docs/expansion/releases/final-fantasy-14.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/universalis.md`; `docs/02-product-specification.md` sections 4.2 and 9; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5

**Goal.** Final Fantasy XIV is public under `/ffxiv/` (about 15,000 items). To be split before execution into the four recipe steps.

**Steps.**
1. Migration `Exp031AddFinalFantasy14`: `games` row (`InGameExchange`), `item_classes`, gil as `GameCurrency`; each data centre is one marketplace, so the comparison table compares data centres; the item template renders without an image.
2. Index `ffxiv-100` ("VEI FFXIV 100"), in gil, by 30 day traded value.
3. Content: hub introduction, index methodology, 5 articles, 10 glossary terms, with the attribution to Universalis and the publisher's copyright notice; senior review (decision PROD-7).
4. After rule E6 passes: migration `Exp031ReleaseFinalFantasy14`, release record, composite index note.

**Acceptance.**
- [ ] Both migrations pass the migration test.
- [ ] No page shows a game icon.
- [ ] `/ffxiv/` is indexable after release; rule E8 commands pass.

**Out of scope.** Gil in real money (never: no official source exists).

## Phase 5: Path of Exile and Warframe

### EXP-032 Path of Exile: source verification, permission and connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:PathOfExile
- Depends on: EXP-001, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `docs/expansion/sources/path-of-exile.md`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/PathOfExile/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.PathOfExile.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/PathOfExile/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.3 and 4 (row Path of Exile); `docs/expansion/owner-permissions.md`; `docs/06-architecture.md` sections 5 and 8

**Goal.** "Ask first" source, twice: the official developer API is used only after the publisher grants access; poe.ninja is used only with its owner's written consent. To be split before execution (record; connector).

**Steps.**
1. Verification record: the publisher's answer to the access application and the poe.ninja owner's answer, both as recorded in `docs/expansion/owner-permissions.md`. Without official access the chain is blocked; the trade-search API is never used (the publisher states it is not for third-party sites).
2. Connector for the official currency exchange data only, with the credentials and scopes granted; one observation per currency pair and league, expressed against the league's reference currency.
3. `SourceGameKey` carries the league; leagues come from configuration so a league reset is a configuration change.
4. Fixtures with account names removed.

**Acceptance.**
- [ ] The record states "permitted" for the official API with the grant date, or "blocked".
- [ ] A fixture test pins one currency pair.
- [ ] Rule E8 commands pass.

**Out of scope.** Item (non-currency) prices; a poe.ninja connector (a separate task, only with consent).

### EXP-033 Path of Exile: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: standard
- Provides: page:poe-game-hub, content:poe-batch-1, operations:release-poe
- Depends on: EXP-032, operations:pilot-game-configured, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp033*PathOfExile*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/PathOfExile/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.PathOfExile.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.PathOfExile.json`, `content/poe/`, `docs/expansion/releases/path-of-exile.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/path-of-exile.md`; `docs/01-decisions.md` decision URL-5; `docs/02-product-specification.md` sections 4.2 and 9

**Goal.** Path of Exile currencies are public under `/poe/` (a few thousand pages per league). To be split before execution into the four recipe steps.

**Steps.**
1. Migration `Exp033AddPathOfExile`: `games` row (`InGameExchange`) and `item_classes`. URLs carry no league: an item page shows the current league, and ended leagues stay as history on the same page (decision URL-5).
2. League reset rule: prices restart with the league; the page keeps earlier leagues as separate series; the 30-day history rule of E6 applies per league, so pages are `NoIndex` for the first 30 days of a league unless already released.
3. Index `poe-currency` ("VEI PoE Currency Index"): equal-weighted basket of the configured currencies against the reference currency, rebased at each league start.
4. Content (hub introduction, index methodology, 5 articles, 10 glossary terms), senior review, then migration `Exp033ReleasePathOfExile` and the release record.

**Acceptance.**
- [ ] A test proves a league change keeps every URL.
- [ ] Both migrations pass; `/poe/` is indexable after release.
- [ ] Rule E8 commands pass.

**Out of scope.** Real-money values (never).

### EXP-034 Warframe: connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:WarframeMarket
- Depends on: EXP-001, EXP-050, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/WarframeMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.WarframeMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/WarframeMarket/`
- Read first: `docs/expansion/sources/warframe-market.md`; `docs/08-data-sources-and-compliance.md` sections 1.2, 1.3 and 4 (row Warframe); `docs/06-architecture.md` sections 5 and 8

**Goal.** "Ask first" source: after warframe.market answers the owner, its version 2 API is archived at a low rate. To be split before execution (connector; catalogue source).

**Steps.**
1. Read the verification record of EXP-050. A "blocked" record stops this task.
2. Connector with `RequiresItemList: true` (one call per item): at most 1 request per second, `MaximumItemsPerCycle` 2000, resume cursor, the most traded items first.
3. Lowest sell order among online sellers to `LowestPrice`, in platinum; player names discarded before storage and removed from fixtures.
4. Catalogue source from the documented items list.

**Acceptance.**
- [ ] No fixture contains a player name.
- [ ] A test proves the cycle stops at `MaximumItemsPerCycle` and resumes from the cursor.
- [ ] Rule E8 commands pass.

**Out of scope.** Riven modifications and auctions (follow-up task).

### EXP-035 Warframe: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: standard
- Provides: page:warframe-game-hub, content:warframe-batch-1, operations:release-warframe
- Depends on: EXP-034, operations:pilot-game-configured, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp035*Warframe*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/Warframe/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.Warframe.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.Warframe.json`, `content/warframe/`, `docs/expansion/releases/warframe.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/warframe-market.md`; `docs/02-product-specification.md` sections 4.2 and 9; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5

**Goal.** Warframe is public under `/warframe/` (a few thousand pages). To be split before execution into the four recipe steps.

**Steps.**
1. Migration `Exp035AddWarframe`: `games` row (`InGameExchange`), `item_classes`, platinum as `GameCurrency`; category tree (prime parts, sets, modifications, arcanes); a set page uses the container template with "set price against the sum of its parts" as the computed value.
2. Index `warframe-100` ("VEI Warframe 100"), in platinum, by 30 day traded value.
3. Content: hub introduction, index methodology, 5 articles, 10 glossary terms, attribution to warframe.market as agreed in the source record; senior review.
4. After rule E6 passes: migration `Exp035ReleaseWarframe`, release record, composite index note.

**Acceptance.**
- [ ] Both migrations pass the migration test.
- [ ] A set page shows the difference between set price and parts.
- [ ] `/warframe/` is indexable after release; rule E8 commands pass.

**Out of scope.** Platinum in real money on the currency board (follow-up, official store price only).

## Phase 5: trading cards

### EXP-036 Magic: The Gathering: source verification and Scryfall connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:ScryfallFullCatalogue
- Depends on: EXP-001, EXP-042, feature:second-vertical-pilot, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `docs/expansion/sources/scryfall.md`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/Scryfall/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Scryfall.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Scryfall/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2 and 4 (rows Magic: The Gathering, Cardmarket, PriceCharting); `docs/06-architecture.md` sections 5 and 8; `docs/01-decisions.md` decisions SEO-1 and DATA-5

**Goal.** The daily Scryfall bulk file (about 100,000 printings) is verified and archived in full. The source record, the connector and the dollar price already exist from the pilot (EXP-041, EXP-042); this task re-reads the terms, extends the record and the connector to every printing and finish, and adds the catalogue source for the full file. To be split before execution (record; bulk reader; catalogue source).

**Steps.**
1. Verification record: read the Scryfall guidelines; record what they say on paywalls, repackaging and price age (believed: no paywall, no plain repackaging, prices stale after 24 hours: "Verify"), and the image rules.
2. Connector: read `https://api.scryfall.com/bulk-data`, download the daily default-cards file once per day as a stream (never loaded whole into memory), one observation per printing and finish with the dollar and the euro price as two price sources named in the record. The download and the reading run in steps and resume from the connector's resume cursor across `/jobs/run` calls (a snapshot prepared in steps, decision DATA-9, contract of ING-060), as EXP-042 describes.
3. Catalogue source from the same file: card, set, collector number, finish, rarity.
4. Fixture: the bulk index plus a 200-card extract.

**Acceptance.**
- [ ] The extract yields observations for normal and foil finishes.
- [ ] A test proves a card with null prices gives no observation.
- [ ] Rule E8 commands pass.

**Out of scope.** Cardmarket price guides (written permission first), TCGplayer and PriceCharting (contract only).

### EXP-037 Magic: The Gathering: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: senior
- Provides: page:mtg-game-hub, content:mtg-batch-1, operations:release-mtg
- Depends on: EXP-036, EXP-046, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp037*MagicTheGathering*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/MagicTheGathering/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.MagicTheGathering.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.MagicTheGathering.json`, `content/mtg/`, `docs/expansion/releases/magic-the-gathering.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/scryfall.md`; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.6; `docs/01-decisions.md` decisions SEO-1, SEO-2 and URL-2

**State on 2026-12-22.** 400 cards are collected as a trial (EXP-044) and not shown. Missing: the full catalogue (EXP-046), the pages for visitors, the index, the content and the release.

**Goal.** The first trading-card economy is public under `/mtg/` with its full catalogue: the largest search opportunity and the strongest incumbents. The game row, the item class `Card`, the attribute records, the game fragment and `content/mtg/` already exist from the pilot (EXP-043, EXP-044) and are extended, never replaced; pilot slugs and pilot cohort membership do not change (URL-5). To be split before execution into the four recipe steps.

**Steps.**
1. Migration `Exp037AddMagicTheGathering`: only what the pilot migration did not add (further `item_classes` if needed; the `games` row exists). A card is an item; each printing and finish is a variant (`noindex` until released, decision URL-2); a set is a collection.
2. Every page shows value beyond the source (decision SEO-1): price history from our archive, dollar against euro spread, set value, index membership. Pages stay free (rule E3).
3. Index `mtg-100` ("VEI MTG 100"): 100 cards by price with at least 30 days of history, equal-weighted, because the source gives no supply or volume.
4. Content (hub introduction, index methodology, 5 articles, 10 glossary terms), senior review; then migration `Exp037ReleaseMagicTheGathering`. Release only sets and the top cards by keyword volume into the open cohort; halve the batch after any stall (section 2.6).

**Acceptance.**
- [ ] Both migrations pass; a printing page is `noindex, follow`.
- [ ] `/mtg/` is indexable after release; the release record lists the first batch.
- [ ] Rule E8 commands pass.

**Out of scope.** Affiliate links to card shops (owner joins programmes in OWN-034 step 4; workstream MON wires them).

### EXP-038 Pokémon cards: source verification, permission and connector

- Phase: 1
- Size: L
- Model: standard
- Provides: connector:PokemonTcg
- Depends on: EXP-001, contract:IMarketplaceConnector, contract:AddMarketplaceConnector, contract:RecordedResponseHandler
- Locks: none
- Owned paths: `docs/expansion/sources/pokemon-cards.md`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/PokemonTcg/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.PokemonTcg.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/PokemonTcg/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.3 and 4 (rows Pokémon cards, Cardmarket price guides, PriceCharting); `docs/expansion/owner-permissions.md`; `docs/06-architecture.md` sections 5 and 8

**Goal.** "Ask first" and "check status first": the Pokémon TCG API is used only if it still exists on free terms, and Cardmarket data only with written permission. To be split before execution (record; connector; catalogue source).

**Steps.**
1. Verification record (owner answers in `docs/expansion/owner-permissions.md`): does the API still exist or has it moved to a paid successor; its terms on display beside advertising; whether the Cardmarket prices inside its responses may be shown without Cardmarket's own written permission. If the API is gone or paid, the chain is blocked.
2. Connector with `Connectors:PokemonTcg:ApiKey`: paged card list, the TCGplayer market price as one price source; the Cardmarket fields are parsed only when the record says "permitted", behind their own `DisplayEnabled` switch.
3. Catalogue source: card, set, number, rarity, variant (normal, holofoil, reverse holofoil).
4. Fixtures of two pages with the key removed.

**Acceptance.**
- [ ] The record states the API status with a date and the Cardmarket decision.
- [ ] A test proves Cardmarket fields are dropped when not permitted.
- [ ] Rule E8 commands pass.

**Out of scope.** Cardmarket price-guide downloads (their own task after written permission). Graded card prices (contract only).

### EXP-039 Pokémon cards: game row, catalogue, hub, index, content and release

- Phase: 1
- Size: L
- Model: standard
- Provides: page:pokemon-game-hub, content:pokemon-batch-1, operations:release-pokemon
- Depends on: EXP-038, operations:pilot-game-configured, milestone:launch-schema, content:quality-review
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp039*PokemonCards*`, `site/src/VirtualEconomyIndex.Domain/Catalogue/PokemonCards/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.PokemonCards.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.PokemonCards.json`, `content/pokemon/`, `docs/expansion/releases/pokemon-cards.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/expansion/sources/pokemon-cards.md`; the completion note of EXP-037; `docs/08-data-sources-and-compliance.md` section 5

**Goal.** Pokémon cards are public under `/pokemon/` on the pattern proven by Magic. To be split before execution into the four recipe steps.

**Steps.**
1. Migration `Exp039AddPokemonCards`: `games` row (`TradingCards`) and `item_classes`; card as item, variant per finish, set as collection, exactly as in EXP-037 with its recorded deviations.
2. Images: use only what the source record permits; otherwise render without card art. Brand rules of section 5: no publisher logos, no implied endorsement.
3. Index `pokemon-100` ("VEI Pokémon 100") on the rule of `mtg-100`.
4. Content (hub introduction, index methodology, 5 articles, 10 glossary terms), senior review; then migration `Exp039ReleasePokemonCards`, releasing sets and top cards first, and the release record.

**Acceptance.**
- [ ] Both migrations pass the migration test.
- [ ] No page shows a source the record marks "not permitted".
- [ ] `/pokemon/` is indexable after release; rule E8 commands pass.

**Out of scope.** Sealed products and graded cards (follow-up tasks, contract sources only).

## Phase 1: early breadth (owner decision of 2026-12-18)

### EXP-047 Multi-game readiness review

- Phase: 1
- Size: M
- Model: senior
- Provides: operations:multi-game-readiness-review
- Depends on: milestone:launch-schema, contract:IMarketplaceConnector, contract:AddMarketplaceConnector
- Locks: none
- Owned paths: `docs/expansion/multi-game-readiness.md`
- Read first: `docs/06-architecture.md` sections 2.3, 3.1, 4.2, 5 and 8; `docs/07-data-model.md` sections 0, 2.1, 4 and 5; `docs/08-data-sources-and-compliance.md` section 4; this file (rules and tasks EXP-041 to EXP-046)

**Goal.** Before the phase 1 pages fix Counter-Strike 2 assumptions in place, one document lists every place in the specification and the code on `main` that would stop a second or third game from being added, so the owning workstreams can fix them while the code is still small.

**Steps.**
1. Read the code on `main` under `site/src/` and the specification sections above. For each of these areas, record whether it already works per game: `games` row and `SourceGameKey`; catalogue import (`CatalogueImportJob` and its source contract); variant matching by `market_hash_name`; connector polling per game (kill switch, interval, game key); reference price and the eligibility rule for single-source games (EXP-045); routes under `/{game}/` and the game slug constraint; hub, item list and item page templates; sitemap sections and cohorts; index definitions; content folders.
2. Quote every hardcoded Counter-Strike 2 value with its path and line (for example the application identifier `730`, the slug `cs2`, item class names).
3. Under "Gaps", list each place that does not yet work for another game as a proposed follow-up task: owning workstream, owned path, one-sentence goal, and whether it must land before EXP-001.
4. Under "Already generic", list what needs no change.

**Acceptance.**
- [ ] The document has the sections "Areas", "Hardcoded values", "Gaps" and "Already generic".
- [ ] Every path it cites exists on `main`.

**Out of scope.** Changing code or other documents; each gap becomes its own task in its workstream's file.

### EXP-048 Guild Wars 2: source verification record

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-guild-wars-2
- Depends on: none
- Locks: none
- Owned paths: `docs/expansion/sources/guild-wars-2.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1 and 4 (row Guild Wars 2); `docs/expansion/owner-permissions.md`

**Goal.** A dated record states whether and how the Guild Wars 2 trading post API may be used, so EXP-028 can start without research.

**Steps.**
1. Read the ArenaNet content terms and the official API documentation; record URLs and the date read.
2. "Verify" `/v2/commerce/prices?ids=`, `/v2/commerce/listings` and the items endpoint: no key, 200 identifiers per call, the published rate limit, and the unit of prices (copper).
3. State "permitted", "permitted with conditions" (list them, including attribution) or "blocked".

**Acceptance.**
- [ ] The record has the terms URL, the date, every "Verify" result and the verdict.

**Out of scope.** Any code (EXP-028).

### EXP-049 Universalis: source verification record

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-universalis
- Depends on: none
- Locks: none
- Owned paths: `docs/expansion/sources/universalis.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1 and 4 (row Final Fantasy XIV); `docs/expansion/owner-permissions.md`

**Goal.** A dated record states how Universalis prices for Final Fantasy XIV may be used, so EXP-030 can start without research.

**Steps.**
1. Record the owner's permission entry for Universalis from `docs/expansion/owner-permissions.md`; without one the verdict is "blocked".
2. Read the Universalis API documentation and terms; record URLs, date, the documented rate limit and the maximum identifiers per call ("Verify").
3. Record the Square Enix materials rule: no game icons are used, so item images are omitted.
4. State the verdict: "permitted", "permitted with conditions" or "blocked".

**Acceptance.**
- [ ] The record has the terms URL, the date, every "Verify" result and the verdict.

**Out of scope.** Any code (EXP-030).

### EXP-050 warframe.market: source verification record

- Phase: 1
- Size: S
- Model: standard
- Provides: operations:source-verified-warframe-market
- Depends on: none
- Locks: none
- Owned paths: `docs/expansion/sources/warframe-market.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1, 1.3 and 4 (row Warframe); `docs/expansion/owner-permissions.md`

**Goal.** A dated record states how the warframe.market version 2 API may be used, so EXP-034 can start without research.

**Steps.**
1. Record the owner's permission entry for warframe.market from `docs/expansion/owner-permissions.md`; without one the verdict is "blocked".
2. Read the terms (unread at planning time) and the version 2 API documentation; record URLs, date and the rate limit (believed about 3 requests per second: "Verify").
3. State the verdict: "permitted", "permitted with conditions" or "blocked".

**Acceptance.**
- [ ] The record has the terms URL, the date, every "Verify" result and the verdict.

**Out of scope.** Any code (EXP-034).

## Phase 5: Russian

### EXP-040 Language wave: Russian

- Phase: 5
- Size: L
- Model: fast
- Provides: content:language-ru
- Depends on: EXP-025, OWN-034, owner:legal-review
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Resources/**/*.ru.resx`, `site/src/VirtualEconomyIndex.Notifications/Resources/**/*.ru.resx`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Localisation.Russian.json`, `content/ru/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/03-search-engine-optimisation-playbook.md` section 4.12; `docs/tasks/done/OWN-034.md`; the completion note of EXP-022

**Goal.** Russian is live under `/ru/`, the language the research rates as the best return, after the sanctions question is answered. To be split before execution along the five translation steps.

**Steps.**
1. Stop unless the completion note of OWN-034 records the lawyer's answer on Russian-language pages and a Russian channel. No monetisation change is part of this task.
2. Repeat steps 1 to 4 of EXP-022 for Russian with `content/ru/` and the Telegram post templates. Default currency: United States dollars unless the lawyer's answer allows showing roubles.
3. Russian plural forms have three categories: check every resource string that contains a count.
4. Confirm that the site is verified at Yandex Webmaster (OWN-034 step 3) and that the Russian sitemap files are submitted there.
5. Affiliate links and advertising follow the legal answer; the fragment sets the language's advertising switch off until then.

**Acceptance.**
- [ ] No English resource key lacks a `ru` value in the translated page sets.
- [ ] `/ru/cs2/` renders in Russian; the native review and the plural check are recorded.
- [ ] The legal answer is cited in the pull request.

**Out of scope.** VK and press outreach (owner). Chinese, Spanish and Danish (not planned).

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### EXP-054 Path of Exile 2

- Phase: 1
- Size: M
- Model: standard
- Provides: page:poe2-game-hub, operations:release-poe2
- Depends on: EXP-033, ING-072
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp033AddPathOfExile2*`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Game.PathOfExile2.json`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.PathOfExile2.json`, `site/src/VirtualEconomyIndex.Ingestion/Connectors/PathOfExile/PathOfExile2Connector.cs`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Game.PathOfExile2.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.PathOfExile2CatalogueImportJob.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.PathOfExile2HistoryImportJob.json`, `site/tests/VirtualEconomyIndex.Data.Tests/Migrations/Exp033AddPathOfExile2/`
- Read first: `docs/tasks/done/EXP-033.md`; `docs/expansion/how-to-add-a-game.md`

**Goal.** Added 2026-12-22 (project manager), after it was built. The currency market of Path of Exile 2 is public under `/poe2/`, beside the first game.

**Steps.**
1. Migration with the game row, item classes and release cohort.
2. Catalogue, prices and history come from the parts of the first game, with their own settings.
3. The release job shows the game.

**Acceptance.**
- [ ] The migration test passes; no other game changes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** An index for this game; earlier leagues.

### EXP-055 Shared parts for games with their own money or exchange

- Phase: 1
- Size: M
- Model: standard
- Provides: contract:ExchangeCatalogueWriter, contract:DailySeriesImporter, contract:GameText
- Depends on: EXP-033, ING-062
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Shared/ExchangeCatalogue/`, `site/src/VirtualEconomyIndex.Worker/Shared/DailySeriesImport/`, `site/src/VirtualEconomyIndex.Web/Pages/Support/GameText.cs`, `site/src/VirtualEconomyIndex.Web/Components/Formatting/PageCurrency.cs`, `site/tests/VirtualEconomyIndex.Worker.Tests/Shared/ExchangeGamePartsTests.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Formatting/PageCurrencyTests.cs`
- Read first: `docs/expansion/how-to-add-a-game.md`

**Goal.** Added 2026-12-22 (project manager), after it was built. The next game costs settings and a reader for its source, not another copy of the same jobs.

**Steps.**
1. One writer for catalogues and one importer for daily series.
2. Texts and money per game: a page reads both from settings.
3. A poll can hand the source the list of items to ask for.

**Acceptance.**
- [ ] A second run changes no row.
- [ ] A game without its own text uses the general one.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Moving the older games to these parts.

### EXP-051 Hypixel SkyBlock

- Phase: 1
- Size: L
- Model: standard
- Provides: page:hypixel-skyblock-game-hub, operations:release-hypixel-skyblock
- Depends on: EXP-055, ING-072
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp051AddHypixelSkyBlock*`, `docs/expansion/sources/hypixel-skyblock.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/tasks/done/EXP-033.md` and `docs/tasks/done/EXP-054.md`

**Goal.** Added 2026-12-22 (project manager). The bazaar of Hypixel SkyBlock is public under its own address. The migration name is reserved; no code was in any branch on 2026-12-22.

**Steps.**
1. Read the terms of the source first and record them in the source file; stop when they forbid the use.
2. Migration, connector, catalogue, prices and history with the shared parts of EXP-055.
3. Pages in the money of the game, with the source named; no picture without permission.
4. The release job shows the game.

**Acceptance.**
- [ ] The migration test passes and no test sends a request.
- [ ] `/hypixel-skyblock/` shows current prices after the release and every address answers 404 before it.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** An index; prices in real money where the publisher forbids trade.

### EXP-052 Yu-Gi-Oh! cards

- Phase: 1
- Size: L
- Model: standard
- Provides: page:yu-gi-oh-game-hub, operations:release-yu-gi-oh
- Depends on: EXP-055, ING-072
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp052AddYuGiOhCards*`, `docs/expansion/sources/yu-gi-oh-cards.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/tasks/done/EXP-033.md` and `docs/tasks/done/EXP-054.md`

**Goal.** Added 2026-12-22 (project manager). The prices of Yu-Gi-Oh! cards are public under `/yu-gi-oh/`. Built in another thread on 2026-12-22, with TCGCSV as the source the owner chose; its note comes with that branch.

**Steps.**
1. Read the terms of the source first and record them in the source file; stop when they forbid the use.
2. Migration, connector, catalogue, prices and history with the shared parts of EXP-055.
3. Pages in the money of the game, with the source named; no picture without permission.
4. The release job shows the game.

**Acceptance.**
- [ ] The migration test passes and no test sends a request.
- [ ] `/yu-gi-oh/` shows current prices after the release and every address answers 404 before it.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** An index; prices in real money where the publisher forbids trade.

### EXP-053 Albion Online

- Phase: 1
- Size: L
- Model: standard
- Provides: page:albion-game-hub, operations:release-albion
- Depends on: EXP-055, ING-072
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp053AddAlbionOnline*`, `docs/expansion/sources/albion-online.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; `docs/tasks/done/EXP-033.md` and `docs/tasks/done/EXP-054.md`

**Goal.** Added 2026-12-22 (project manager). The markets of Albion Online are public under their own address. In work in another thread on 2026-12-22.

**Steps.**
1. Read the terms of the source first and record them in the source file; stop when they forbid the use.
2. Migration, connector, catalogue, prices and history with the shared parts of EXP-055.
3. Pages in the money of the game, with the source named; no picture without permission.
4. The release job shows the game.

**Acceptance.**
- [ ] The migration test passes and no test sends a request.
- [ ] `/albion/` shows current prices after the release and every address answers 404 before it.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** An index; prices in real money where the publisher forbids trade.

### EXP-056 Index pages and drafts of the newer games go public

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: EXP-012, EXP-027, EXP-029, EXP-031, EXP-033
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.EveOnline.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.FinalFantasy14.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexGw2100.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexOsrs100.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexRs3100.json`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Indexes.PathOfExile.json`, `content/methodology/osrs-100.md`, `content/methodology/rs3-100.md`, `content/methodology/gw2-100.md`, `content/methodology/eve-100.md`, `content/methodology/ffxiv-100.md`, `content/methodology/poe-currency.md`
- Read first: `docs/expansion/how-to-add-a-game.md`; the notes of the tasks this one depends on

**Goal.** Added 2026-12-22 (project manager). The indexes of Old School RuneScape, RuneScape 3, Guild Wars 2, EVE Online, Final Fantasy XIV and Path of Exile have no base date, so their pages answer 404 and their method pages and articles are drafts.

**Steps.**
1. Per index: when the live prices have enough days, set `BaseDateUtc` to the day of the first full set of items.
2. Read the drafts against the live numbers and publish them.

**Acceptance.**
- [ ] Each index page answers 200 with a value and a method page.
- [ ] No published text names a number the site does not show.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** New indexes; Rust, Dota 2 and Team Fortress 2 (EXP-005).

### EXP-057 First articles and terms for Rust, Dota 2, Team Fortress 2 and Guild Wars 2

- Phase: 2
- Size: M
- Model: standard
- Provides: content:steam-games-batch-1
- Depends on: EXP-006, EXP-029, content:quality-review
- Locks: none
- Owned paths: `docs/expansion/content-plan-steam-games.md`
- Read first: notes of EXP-006 and EXP-029; `docs/08-content-and-growth-plan.md`

**Goal.** Added 2026-12-22 (project manager). EXP-006 and EXP-029 are marked done, but their notes say that most articles and glossary terms are not written. This task holds the rest.

**Steps.**
1. List what the two tasks asked for and what exists.
2. Write the articles people search for first, in plain language, with live items in them, and the missing terms.

**Acceptance.**
- [ ] Every text passes the content checks and links to live pages only.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Index method pages (EXP-005, EXP-056).

### EXP-058 Path of Exile: a new league starts with clean prices

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: EXP-033, EXP-054
- Locks: schema
- Owned paths: `site/src/VirtualEconomyIndex.Data/Migrations/*Exp058*`
- Read first: `docs/tasks/done/EXP-033.md`; the README of the Path of Exile connector

**Goal.** Added 2026-12-22 (project manager). A new league is a new economy. Without this task one line runs through two leagues. It must be ready before the next league of either game starts.

**Steps.**
1. Migration that removes the prices of the old league, as the README of the connector describes.
2. Set the name of the new league in the settings of the game.

**Acceptance.**
- [ ] After the change no price or graph shows a day of the old league, and no other game changes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Earlier leagues as separate series.
