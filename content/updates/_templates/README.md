# Release-page templates

Working material: this folder starts with an underscore and is never imported or published. Specification: `docs/02-product-specification.md` sections 3.10 and 9.2, `docs/03-search-engine-optimisation-playbook.md` section 7.2, `docs/04-traffic-growth-and-retention-playbook.md` sections 3.5 and 11, `content/README.md`.

## Templates

| File | Use for |
|---|---|
| `new-case.md.template` | A new case. |
| `new-collection-or-armory-rotation.md.template` | A new collection or an Armory rotation. |
| `rule-change.md.template` | A rule change (trade-up, drop pool, policy): the update-impact page. |
| `sticker-capsule-event.md.template` | A sticker capsule event. |
| `steam-sale.md.template` | A Steam sale, described with charts only. |

Every template has the complete `update` front matter, `status: draft`, and five H2 modules in order: Summary, What was added, Market effect, What changed, Related (the page prints the sources itself). Capitals such as `UPDATE-NAME`, `UPDATE-SLUG` and `RELEASE-DATE` are placeholders to replace; delete every instruction comment `<!-- ... -->` before review.

## Release-day procedure

1. Copy the template to `content/updates/<slug>.md` (remove the `.template` ending). The slug equals the file name and `slug` in the front matter, and must equal the slug of the recorded update, or the page shows no market figures: a post of the official feed has its title and date (`counter-strike-2-update-2026-12-16`), a new case or collection its name (`fever-case`).
2. Fill names, counts and the release date from the catalogue and the official Counter-Strike 2 update post only. The official post is the first entry of `sources`.
3. Publish the short version (summary plus tables) within 6 hours of the release.
4. Expand the page within 48 hours: the "What changed" module reaches 300 to 800 words.
5. Update the summary at 24 hours and again at 7 days with first price data, written through short codes.
6. Never state a price by hand. Never type a price, percentage change, index value, fee, count or other figure the site holds: write the data short code from `content/README.md` section 4. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
7. A reviewer and `reviewed` are mandatory before `status: published`. The author is `editorial-team` with `machine-assisted: true` for machine-drafted text, and the reviewer is a different author slug.
