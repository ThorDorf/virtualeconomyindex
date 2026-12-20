# Scryfall connector (Magic: The Gathering pilot)

- Task: EXP-042. Decisions: DATA-4, DATA-9, POS-6.
- Documentation URL: https://scryfall.com/docs/api/bulk-data (listing `GET https://api.scryfall.com/bulk-data`)
- Format change: https://scryfall.com/blog/two-new-ways-to-sync-scryfall-data-236
- Terms URL: https://scryfall.com/docs/api (data and image guidelines), recorded in `docs/expansion/sources/scryfall.md` (EXP-041, read 2026-12-18)
- Date read for this connector: 2026-12-20
- Authentication: none
- Price read: `prices.usd`, the TCGplayer market price in United States dollars of the non-foil finish. `prices.usd_foil`, `prices.usd_etched` and `prices.eur` (Cardmarket, needs written permission) are never read.
- Price basis: `BuyerPays` (configured default; a market price, not a lowest ask, see the terms record point 6)
- Ships with `Enabled: false` and `DisplayEnabled: false`.

## Verification (task EXP-042 step 1)

Not verified: primary source unreachable on 2026-12-20. From the build environment `api.scryfall.com` and `data.scryfall.io` are refused by the network proxy, and the web-fetch tool could not read the blog post or the live listing (`client_error`). Its stored copy of `https://www.scryfall.com/docs/api/bulk-data` is from 2024-05-01 and still describes the former uncompressed `.json` files (`download_uri`, `size`, `content_type`, `content_encoding`; Default Cards 420 MB), so it says nothing about the current format. The connector is built from the format stated in the task, which was itself written from secondary sources.

| Point | Result |
|---|---|
| V1: the `default_cards` entry has `updated_at`, `jsonl_download_uri` and `compressed_size` | Not verified: primary source unreachable on 2026-12-20 |
| V2: the download answers `Content-Type: application/gzip` with no `Content-Encoding` | Not verified: primary source unreachable on 2026-12-20 |
| V3: `Range: bytes=0-1023` answers 206 with a `Content-Range` total equal to `compressed_size` | Not verified: primary source unreachable on 2026-12-20 |
| V4: UTF-8, one card object per line, `\n` separators, first non-blank byte `{` | Not verified: primary source unreachable on 2026-12-20 (the connector checks the first byte of every file and fails on `[`) |
| V5: compressed size, decompressed size and card count | Not verified: primary source unreachable on 2026-12-20 (task figures of 2026-08-04: about 77 MB, about 594 MB, 116,568 cards) |

Before `Enabled` is set to true: re-verify V1 to V5 against the live listing and download host, and re-record both fixtures from live data.

## Fixtures (constructed, not live responses)

- `Fixtures/bulk-data.json`: one listing in the new format, written by hand from the format stated in the task. The tests replace the `default_cards` entry's `updated_at`, `jsonl_download_uri` and `compressed_size` with the file they serve.
- `Fixtures/default-cards-extract.jsonl`: 200 card lines in the decompressed format, generated with real card names and made-up identifiers and prices (no personal data). Lines 1 to 8: Lightning Bolt in two printings (`m10 146` at 1.07 and `lea 161` at 452.99), a null `prices.usd`, a foil-only card, a Japanese printing, a token, an art-series card and a digital-only card. The tests compress it with `GZipStream` in memory and serve the bytes with `Range` support.

## How a snapshot is prepared

`ScryfallConnector` implements `ISnapshotPreparingConnector` (architecture section 5.1). All files are in `<Storage:ConnectorDataDirectory>/Scryfall/`; `<stamp>` is `updated_at` in Coordinated Universal Time as `yyyyMMddHHmmss`.

1. **Listing** (one request) when there is no cursor or the cursor is `Ready`. An unchanged `updated_at` with its staged file present answers `Ready` at once.
2. **Downloading** `default-cards-<stamp>.jsonl.gz.partial` in `Range` blocks of `DownloadChunkKilobytes`, streamed to disk. Every answer must be 206, carry no `Content-Encoding`, and have a `Content-Range` that starts at the cursor and totals `compressed_size`; the body must have exactly the announced length. A 404 reads the listing again.
3. **Decompressing** into `default-cards-<stamp>.jsonl.partial`, restarting the gzip stream from byte 0 at each step and skipping what is already written. `GZipStream` ends silently on a truncated file, so at the end the decompressed length (modulo 2^32) is compared with the size in the gzip trailer; a mismatch, `InvalidDataException` or a first byte that is not `{` deletes the gzip file and fails the step.
4. **Reading** lines from `ReadBytes` (split at `\n` by the connector) into `staged-<stamp>.jsonl.partial`, one compact line per usable printing (`lang` `en`, `games` has `paper`, `finishes` has `nonfoil`, layout not `token`, `double_faced_token`, `emblem` or `art_series`, `prices.usd` not null). `MarketHashName` is `<name> (<set> <collector_number>)`, at most 255 characters; `ExternalItemIdentifier` is the Scryfall card `id`.
5. **Clean-up** after a complete staged file: only the newest `.jsonl.gz` (EXP-043 reads it) and the newest staged file remain.

At the start of every call the partial files are cut to the lengths in the cursor; a missing or short input file sends the cursor back to the earliest phase whose input is complete. `FetchAsync` emits the newest staged file without any request.

## Configuration keys of this connector (`Connectors:Scryfall`, class `ScryfallConnectorOptions`)

| Key | Value | Meaning |
|---|---|---|
| `StepSafetySeconds` | 5 | A preparation call stops this many seconds before the step deadline |
| `DownloadChunkKilobytes` | 32768 | Size of one `Range` request |
| `MaximumLineKilobytes` | 1024 | Longest line of a valid file |
| `BulkDataPath` | `bulk-data` | Listing path under `BaseAddress` |
| `BulkDataType` | `default_cards` | Listing entry read |
| `ListingAcceptHeader` | `application/json` | `Accept` of the listing request (terms record, point 8) |
| `DownloadAcceptHeader` | `application/gzip` | `Accept` of the download requests (the media type of V2) |

## Known limit

The trailer check assumes the file is one gzip member. A file of several concatenated members would fail as "ends early"; if Scryfall ever publishes one, the check needs a per-member reader.
