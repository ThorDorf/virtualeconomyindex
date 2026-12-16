# CNT: Content

**Purpose.** Every hand-written text of the site as Markdown with YAML front matter: the style guide and templates, company and legal pages, methodology pages, the first 60 glossary terms, the first 40 articles, marketplace profile texts, tool texts, statistics texts, release-page templates and the review procedure. These tasks contain no code. They are `fast` or `standard` model tasks, except the review task, which is `senior`.

**Owned paths.** `content/` except `content/press/`, which workstream GRO owns (decisions file section 12). No task here edits anything outside `content/`.

**Rules that apply to every task in this file.**

1. Facts about prices come from the site's own data at build time. A price, change, index value, fee or count is written as a data short code (defined by CNT-001 in `content/README.md` section 4) that the page fills. It is never typed and never invented.
2. Every writing task produces `status: draft`. Publication happens only in CNT-066 (review by a senior model or the owner, playbook 03 section 7.6) or, for legal and company pages, in CNT-009 after `owner:legal-review`.
3. No gambling, case-opening or skin-betting site is mentioned as a destination or linked (POS-5). No investment advice. No recommendation language on marketplace profiles.
4. A file or folder whose name starts with an underscore, and any `README.md`, is working material and is never published.

**Glossary slug list** (used by `related-terms` in every task; a slug outside this list fails the build): `float-value`, `wear`, `factory-new`, `minimal-wear`, `field-tested`, `well-worn`, `battle-scarred`, `stattrak`, `souvenir`, `case`, `case-key`, `collection`, `trade-up-contract`, `rarity-grade`, `covert`, `classified`, `restricted`, `mil-spec`, `industrial-grade`, `consumer-grade`, `rare-special-item`, `contraband`, `steam-community-market`, `steam-wallet`, `steam-market-fee`, `trade-hold`, `trade-protection`, `lowest-ask`, `buy-order`, `spread`, `liquidity`, `reference-price`, `market-capitalisation`, `index`, `daily-close`, `all-time-high`, `expected-value`, `return-on-investment`, `drop-rate`, `drop-pool`, `pattern-index`, `finish`, `doppler-phase`, `fade-percentage`, `case-hardened-blue-gem`, `sticker`, `sticker-capsule`, `charm`, `agent`, `patch`, `music-kit`, `graffiti`, `storage-unit`, `inspect-link`, `peer-to-peer-marketplace`, `cash-out`, `arbitrage`, `overpay`, `armory-pass`, `virtual-economy`.

**Choices made where the specification documents disagree** (also listed in the planning hand-back):

- Index slugs follow `docs/02-product-specification.md` section 3.14 (`cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`); every document now uses these slugs. "VEI CS2 100" is the display name only.
- Lengths and link counts: article 800 to 1,500 words (`docs/02` section 9.2; `docs/03` section 7.1 says up to 1,800), glossary 150 to 350 words, 5 to 8 data-page links per article (satisfies both documents).
- Front matter `title` is at most 60 characters, so the titles in `docs/02` section 9.3 that are longer are shortened in the tasks; the full title is kept in `working-title`.
- `reviewed` (review date) is added to the front matter because `docs/03` section 7.6 requires it and `docs/02` section 9.1 does not list it. Types `legal`, `page` and `author` and the folders `content/legal/` and `content/pages/` are added for the same reason (`docs/05` section 4.6 names `content/legal/`).
- The press page text is not in this file: `content/press/` belongs to GRO (task GRO-028).

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| CNT-001 | Content style guide and front matter templates | 1 | content:style-guide |
| CNT-002 | Company pages: authors, about and contact | 1 | content:company-pages |
| CNT-003 | Legal page: privacy policy | 1 | content:legal-privacy |
| CNT-004 | Legal page: terms of use | 1 | content:legal-terms |
| CNT-005 | Legal page: cookies, with the cookie register | 1 | content:legal-cookies |
| CNT-006 | Legal page: affiliate disclosure ("How we make money") | 1 | content:legal-affiliate-disclosure |
| CNT-007 | Legal page: accessibility statement | 1 | content:legal-accessibility |
| CNT-008 | Data sources and attribution page, with the removal requests section | 1 | content:legal-data-sources |
| CNT-009 | Publish the legal and company pages after legal review | 3 | content:legal-pages-published |
| CNT-010 | Methodology hub text | 1 | content:methodology-hub |
| CNT-011 | Tool page texts for the Phase 0 tools | 1 | content:tool-texts-phase-0 |
| CNT-012 | Methodology page: reference price | 1 | content:methodology-reference-price |
| CNT-013 | Methodology page: lowest ask, highest bid and spread | 1 | content:methodology-lowest-ask-highest-bid-spread |
| CNT-014 | Methodology page: price change | 1 | content:methodology-price-change |
| CNT-015 | Methodology page: volume and listings | 1 | content:methodology-volume-and-listings |
| CNT-016 | Methodology page: liquidity score | 1 | content:methodology-liquidity-score |
| CNT-017 | Methodology page: market capitalisation | 1 | content:methodology-market-capitalisation |
| CNT-018 | Methodology page: all-time high and low | 1 | content:methodology-all-time-high-and-low |
| CNT-019 | Methodology page: case expected value and return on investment | 1 | content:methodology-case-expected-value |
| CNT-020 | Methodology page: index rules shared by all indexes | 1 | content:methodology-index-rules |
| CNT-021 | Methodology page: the VEI CS2 100 index | 1 | content:methodology-cs2-100 |
| CNT-022 | Methodology page: the VEI CS2 Case Index | 1 | content:methodology-cs2-case-index |
| CNT-023 | Methodology page: the CS2 market capitalisation index | 1 | content:methodology-cs2-market-capitalisation |
| CNT-024 | Methodology pages: marketplace fees, movers filter and data freshness | 1 | content:methodology-supporting-pages |
| CNT-025 | Glossary batch 1: terms 1 to 10 | 1 | content:glossary-batch-1 |
| CNT-026 | Glossary batch 2: terms 11 to 20 | 1 | content:glossary-batch-2 |
| CNT-027 | Glossary batch 3: terms 21 to 30 | 1 | content:glossary-batch-3 |
| CNT-028 | Glossary batch 4: terms 31 to 40 | 1 | content:glossary-batch-4 |
| CNT-029 | Glossary batch 5: terms 41 to 50 | 1 | content:glossary-batch-5 |
| CNT-030 | Glossary batch 6: terms 51 to 60 | 1 | content:glossary-batch-6 |
| CNT-031 | Article 1: How Counter-Strike 2 skin prices work | 1 | content:article-01 |
| CNT-032 | Article 2: Steam Market fees explained: what sellers really receive | 1 | content:article-02 |
| CNT-033 | Article 3: CS2 case odds: the official drop rates explained | 1 | content:article-03 |
| CNT-034 | Article 4: Is opening CS2 cases worth it? Expected value of every case | 1 | content:article-04 |
| CNT-035 | Article 5: How trade-up contracts work in Counter-Strike 2 | 1 | content:article-05 |
| CNT-036 | Article 6: Float values and wear explained | 1 | content:article-06 |
| CNT-037 | Article 7: Where to sell CS2 skins for real money: fees compared | 1 | content:article-07 |
| CNT-038 | Article 8: Steam Market or third-party marketplaces: the real price gap | 1 | content:article-08 |
| CNT-039 | Article 9: How big is the Counter-Strike 2 skin market? | 1 | content:article-09 |
| CNT-040 | Article 10: How the VEI CS2 100 index is built | 1 | content:article-10 |
| CNT-041 | Article 11: How to check what your CS2 inventory is worth | 2 | content:article-11 |
| CNT-042 | Article 12: What is the trade hold and how does it affect prices? | 2 | content:article-12 |
| CNT-043 | Article 13: Why skin prices fall after a major update | 2 | content:article-13 |
| CNT-044 | Article 14: The October 2025 trade-up change and knife crash, in numbers | 2 | content:article-14 |
| CNT-045 | Article 15: Cheapest knives in Counter-Strike 2 right now | 2 | content:article-15 |
| CNT-046 | Article 16: Cheapest gloves in Counter-Strike 2 right now | 2 | content:article-16 |
| CNT-047 | Article 17: StatTrak or normal: how large is the price premium? | 2 | content:article-17 |
| CNT-048 | Article 18: Souvenir skins explained | 2 | content:article-18 |
| CNT-049 | Article 19: Cases that stopped dropping and what happened to prices | 2 | content:article-19 |
| CNT-050 | Article 20: The weekly drop system and the Armory pass explained | 2 | content:article-20 |
| CNT-051 | Articles 21 to 25 | 2 | content:articles-batch-21-25 |
| CNT-052 | Articles 26 to 30 | 3 | content:articles-batch-26-30 |
| CNT-053 | Articles 31 to 35 | 3 | content:articles-batch-31-35 |
| CNT-054 | Articles 36 to 40 | 4 | content:articles-batch-36-40 |
| CNT-055 | Marketplace profile text: Steam Community Market | 1 | content:marketplace-profile-steam-community-market |
| CNT-056 | Marketplace profile text: Skinport | 1 | content:marketplace-profile-skinport |
| CNT-057 | Marketplace profile text: CSFloat | 1 | content:marketplace-profile-csfloat |
| CNT-058 | Marketplace profile text: DMarket | 1 | content:marketplace-profile-dmarket |
| CNT-059 | Marketplace profile text: Waxpeer | 1 | content:marketplace-profile-waxpeer |
| CNT-060 | Marketplace profile text: BitSkins | 1 | content:marketplace-profile-bitskins |
| CNT-061 | Marketplace profile text: Market.CSGO | 1 | content:marketplace-profile-market-csgo |
| CNT-062 | Marketplace profile text: White.market | 1 | content:marketplace-profile-white-market |
| CNT-063 | Tool page texts for the Phase 1 and Phase 2 tools | 1 | content:tool-texts-phase-1-and-2 |
| CNT-064 | Release-page templates prepared in advance | 1 | content:release-templates |
| CNT-065 | Statistics page texts for the five launch topics | 2 | content:statistics-texts |
| CNT-066 | Content quality review (recurring task definition) | 1 | content:quality-review |

## Tasks

### CNT-001 Content style guide and front matter templates

- Phase: 1
- Size: M
- Model: standard
- Provides: content:style-guide
- Depends on: none
- Locks: none
- Owned paths: `content/README.md`, `content/_templates/`
- Read first: `docs/02-product-specification.md` sections 2.1, 2.2, 9.1 and 9.2; `docs/03-search-engine-optimisation-playbook.md` sections 3.1, 7.1, 7.5 and 7.6; `docs/08-data-sources-and-compliance.md` sections 5.1, 5.5, 9.1 and 9.7; `docs/05-monetisation-plan.md` section 5.3

**Goal.** The style guide and one copy-ready template per content type exist, so every later content task copies a template and follows one set of rules. No article text is written here.

**Steps.**
1. Create `content/README.md` with exactly these numbered sections: 1 Folders, 2 Front matter, 3 Writing rules, 4 Data short codes, 5 Links, 6 Review and publication, 7 Checklist before opening a pull request.
2. Section 1 lists the folders and the file naming rule `content/<folder>/<slug>.md`: `articles/` (types `article` and `guide`, URL `/learn/{slug}/`), `glossary/` (`/glossary/{slug}/`), `methodology/` (`/methodology/{slug}/`), `marketplaces/` (`/marketplaces/{slug}/`), `updates/` (`/cs2/updates/{slug}/`), `statistics/` (`/statistics/{slug}/`), `tools/` (text for `/cs2/tools/{slug}/`), `authors/` (`/authors/{slug}/`), `legal/` (`/legal/{slug}/`), `pages/` (`about.md`, `contact.md`), `press/` (owned by workstream GRO, not CNT). State the rule: any file or folder whose name starts with an underscore, any `README.md`, and any file not ending in `.md` is never imported or published.
3. Section 2 reproduces the front matter table of specification section 9.1 field by field with its rule, and adds: `type` values `legal`, `page` and `author` (needed for `content/legal/`, `content/pages/` and `content/authors/`; they match the `content_pages.content_type` values `Legal` and `Author`); `reviewed` (date of the review pass, required before `status: published`, from playbook 03 section 7.6 item 1); `working-title` (optional, the full title from specification section 9.3 when the 60-character `title` is a shortened form). State: `title` 30 to 60 characters and is the H1; `description` 120 to 155 characters, one or two full sentences, no figure that changes daily; `slug` never changes after publication (URL-5); dates are `YYYY-MM-DD`; `takeaways` exactly 3 strings; `sources` at least 2 entries of `title` and `url` where the type requires them; `author: editorial-team` and `machine-assisted: true` for machine-drafted text, with a human `reviewer` that differs from the author.
4. Section 3 states the length and structure table of specification section 9.2 (article 800 to 1,500 words, guide 1,500 to 3,000, glossary 150 to 350, methodology 300 to 800, marketplace profile 400 to 800, update 300 to 800) and these rules: answer in the first paragraph; H2 headings as questions where natural; headings never skip a level and the body never contains an H1; plain English, short sentences, second person allowed; number and time formats of specification section 2.2; item names as "AK-47 | Redline"; the vocabulary of section 2.1 (item, variant, default variant); no star ratings; investing articles end with the exact sentence "This is information, not financial advice."; corrections are dated at the foot of the page; the wording bans of compliance sections 5.1, 5.5 and 9.7 and of POS-5, listed word by word; affiliate links are never written by hand (links to marketplaces are the short code `{{marketplace-link:<marketplace-slug>}}`, which the site renders through `/go/` with the label), and a page that contains one sets `disclosure: affiliate` and places the one-sentence disclosure of monetisation plan section 5.3 above the first such link.
5. Section 4 defines the data short codes. State first: "A short code is replaced at build time with the site's own data, its source and its observation time. The only short code fixed by the specification is `{{price:<item-slug>}}`; the rest of this table is defined here and the renderer implements exactly this table." Inline value codes: `{{price:<item-slug>}}`, `{{price:<item-slug>/<variant-slug>}}`, `{{lowest-ask:<item-slug>}}`, `{{change:<item-slug>:<24h|7d|30d>}}`, `{{case-price:<case-slug>}}`, `{{case-expected-value:<case-slug>}}`, `{{case-return:<case-slug>}}`, `{{key-price}}`, `{{index-value:<index-slug>}}`, `{{index-change:<index-slug>:<24h|7d|30d|1y>}}`, `{{index-base-date:<index-slug>}}`, `{{market-capitalisation:cs2}}`, `{{fee:<marketplace-slug>:<seller|buyer|deposit|withdrawal>}}`, `{{fee-checked:<marketplace-slug>}}`, `{{count:<marketplaces|items|variants|cases|collections>}}`, `{{statistic:<figure-key>}}`, `{{first-observation-date}}`, `{{as-of}}`, `{{marketplace-link:<marketplace-slug>}}`. Block codes, each alone on a line: `{{chart:item:<item-slug>:<range>}}`, `{{chart:case:<case-slug>:<range>}}`, `{{chart:index:<index-slug>:<range>}}`, `{{chart:market-capitalisation:cs2:<range>}}` with range `30-days`, `90-days`, `1-year` or `all`; and `{{table:<key>}}` with these keys only: `marketplace-fees`, `marketplace-price-levels`, `case-returns`, `case-prices:<active|discontinued|all>`, `cheapest:<category-slug>:<count>`, `cheapest-under:<weapon-slug>:<maximum-dollars>:<count>`, `most-expensive:<category-slug>:<count>`, `index-constituents:<index-slug>:<count>`, `movers:<gainers|losers>:<24h|7d|30d>:<count>`, `variant-prices:<item-slug>`, `marketplace-comparison:<item-slug>`, `premium:<stattrak|souvenir>:<count>`, `spread-and-liquidity:<count>`, `capitalisation-by-category`, `rarity-prices`, `since-update:<update-slug>:<count>`. For each code give one line saying what it renders. State that index slugs are those of specification section 3.14 (`cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`) and that an unknown slug fails the build.
6. Section 5 states the link rules: internal links are root-relative paths with a trailing slash; an article has 5 to 8 contextual links to data pages (item, list, case, index, marketplace, statistics) and at least 1 link to a tool; anchor text describes the target and is never "click here"; external links only in `sources` or to primary sources; never link to a gambling, case-opening or skin-betting site.
7. Section 6 states the review rule of playbook 03 section 7.6: drafts are written with `status: draft`; a separate senior review pass (task CNT-066) checks every figure against the site's data, fills `reviewer` and `reviewed` and sets `status: published`; a page without `reviewer` and `reviewed` does not build; at most 6 articles are published per month.
8. Section 7 is a checklist of 12 lines an author ticks: front matter complete; lengths; first-paragraph answer; short codes instead of figures; link counts; banned words absent; sources present; disclosure; no H1 in body; slugs exist; takeaways count; status draft.
9. Create one template per type in `content/_templates/`, named `article.md.template`, `guide.md.template`, `glossary.md.template`, `methodology.md.template`, `marketplace.md.template`, `update.md.template`, `statistics.md.template`, `tool.md.template`, `legal.md.template`, `page.md.template`, `author.md.template`. Each holds the complete front matter for its type with a placeholder value and a one-line YAML comment per field, followed by the body skeleton: the fixed H2 headings for that type (glossary: definition paragraph, `## Explanation`, `## Example`, `## Related terms`; methodology: one-sentence definition, `## Formula`, `## Inputs and sources`, `## Edge cases`, `## Worked example`, `## Change log`, `## Related metrics`; marketplace: `## What it is`, `## Fees`, `## Payment and cash-out`, `## How its prices compare`, `## Things to know`, `## Questions and answers`; update: `## Summary`, `## What was added`, `## Market effect`, `## What changed`, `## Sources`; statistics: `## Key figures`, `## Chart`, `## Ranking`, `## Method and limits`; tool: `## How it works`, `## Worked example`, `## Questions and answers`; article and guide: lead paragraph, question-style H2 placeholders, `## Sources`).

**Acceptance.**
- [ ] `content/README.md` exists with the seven sections named in step 1, in that order.
- [ ] `ls content/_templates/` shows exactly the 11 `.md.template` files named in the last step, and no file under `content/_templates/` ends in `.md`.
- [ ] Every front matter field of specification section 9.1 appears in section 2 of the guide and in each template it applies to.
- [ ] Section 4 lists every short code named in step 5 and no other.
- [ ] The guide contains no price, percentage or index value outside format examples copied from specification section 2.2.

**Out of scope.** No page text for any real page (later CNT tasks). No renderer or build validation code: the short-code renderer and front matter validation belong to workstream WEB and the importer to `job:ContentMetadataImportJob` (ING); record in the completion note under "Follow-up needed" that both must implement section 4 and the underscore rule of section 1.

### CNT-002 Company pages: authors, about and contact

- Phase: 1
- Size: S
- Model: fast
- Provides: content:company-pages
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/authors/`, `content/pages/about.md`, `content/pages/contact.md`
- Read first: `docs/02-product-specification.md` section 3.21; `docs/03-search-engine-optimisation-playbook.md` section 7.6 item 4; `docs/08-data-sources-and-compliance.md` sections 5.4, 9.3 item 1 and 10.7; `docs/01-decisions.md` sections 1 and 6; `content/README.md`

**Goal.** The about page, the contact page and the two author pages exist as drafts, so every other page can name an author and the footer links resolve.

**Steps.**
1. Copy `content/_templates/author.md.template` to `content/authors/editorial-team.md` (slug `editorial-team`, title `Virtual Economy Index editorial team`). Body, 120 to 200 words: the texts under this name are drafted with a language model from the site's own data and reviewed by a named person before publication; how the site's data is produced (prices collected from marketplaces through their public interfaces, reference price as the cross-market median, link to `/methodology/`); how to report an error (link to `/contact/`).
2. Create `content/authors/founder.md` from the same template (slug `founder`). Write the role ("Founder and editor") and the same data paragraph. Write the name as `[[OWNER: full name]]` and the two-sentence biography as `[[OWNER: biography, two sentences]]`; do not invent either.
3. Create `content/pages/about.md` from `page.md.template` (`title: About Virtual Economy Index`, `slug: about`). H2 sections in this order: `## What this site is` (POS-1, in plain words), `## Why it is neutral` (POS-2: sells nothing, owns no marketplace; ordering by price, MON-5), `## What we refuse` (POS-5: no money from gambling, case-opening or skin-betting sites; DATA-4: no scraping of sites without a public interface, no logged-in Steam endpoints), `## Where the data comes from` (two sentences and a link to `/methodology/data-sources/`), `## Who runs it` (operator details as `[[OWNER: legal name]]`, `[[OWNER: address]]`, `[[OWNER: registration number]]`), `## Authors` (links to both author pages), `## Contact` (link to `/contact/`). 300 to 500 words.
4. Create `content/pages/contact.md` (`title: Contact`, `slug: contact`). Sections: `## General questions` (`[[OWNER: contact email]]`), `## Press` (link to `/press/`), `## Privacy requests` (`privacy@virtualeconomyindex.com`, reply within one month), `## Data removal requests` (`data@virtualeconomyindex.com`; acknowledgement within one working day; link to `/methodology/data-sources/`), `## Authorities` (this page is the single contact point under the Digital Services Act; languages: English and Danish). 150 to 300 words.
5. Write the names of the marketplaces a visitor will see as the short code `{{count:marketplaces}}` when a number is needed. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Front matter in all four files: `status: draft`, `game: all`, `machine-assisted: true`.

**Acceptance.**
- [ ] The four files exist with complete front matter and `status: draft`.
- [ ] `grep -c 'OWNER:' content/pages/about.md` is at least 3 and no real person's name or address appears in any file.
- [ ] The about page contains the seven H2 headings in the stated order.
- [ ] No file contains the footer disclaimer text (the layout renders it) or any Valve or Steam logo reference.

**Out of scope.** The press page (`content/press/`, workstream GRO, task GRO-028). Replacing the `[[OWNER: ...]]` markers and publishing (CNT-009).

### CNT-003 Legal page: privacy policy

- Phase: 1
- Size: M
- Model: standard
- Provides: content:legal-privacy
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/legal/privacy.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 8.1 to 8.7 and 10 (row 10.1); `docs/05-monetisation-plan.md` section 4.6; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/legal/privacy.md` from `content/_templates/legal.md.template` (`title: Privacy Policy`, `slug: privacy`, `type: legal`, `game: all`).
2. Write the sections in exactly the order of compliance section 8.7: controller identity and contact; purposes and lawful bases; legitimate interests; recipients and transfers; retention including backups; your rights and how to use them; complaint to Datatilsynet; whether providing data is required; and every further item that section lists, in its order.
3. Render the table of section 8.1 as a reader-friendly Markdown table with columns `What we store`, `Why`, `Legal basis`, `How long`, one row per row of 8.1, with no row added or removed. Render the table of section 8.5 as `Who receives data`, `Role`, `What`. Where 8.5 says a provider is "named in the accounts plan" or is the owner's choice, write `[[OWNER: provider name]]`.
4. State these facts from section 8: accounts are for people aged 16 or over (8.2); profiles are private by default and public only by opt-in (8.3); self-service download and deletion, `privacy@virtualeconomyindex.com`, reply within one month, identity confirmed by sign-in or registered email and never by identity documents (8.4); backups keep deleted data for up to 12 months (8.1 rules); no advertising or analytics cookie is set before consent, and the site's own page-view counter sets no cookie and stores no address (8.6; decision HOST-7).
5. Write the controller as `[[OWNER: legal name]]`, `[[OWNER: address]]`, `[[OWNER: registration number]]`. Mark every statement that the specification marks "Verify" with the inline marker `[[VERIFY: <what>]]` so the lawyer sees it.
6. Length 1,200 to 2,200 words. Plain English, short sentences, a last-changed date line `Last changed: {{as-of}}` replaced by a typed date at publication.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-004 Legal page: terms of use

- Phase: 1
- Size: M
- Model: standard
- Provides: content:legal-terms
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/legal/terms.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 5.4, 9.3, 9.5, 9.7 and 10 (row 10.2); `docs/01-decisions.md` section 8; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/legal/terms.md` (`title: Terms of Use`, `slug: terms`, `type: legal`).
2. Write one H2 per item of row 10.2, in its order: `## Who we are`; `## Information only` (quote the exact disclaimer text of section 9.7); `## No warranty of accuracy`; `## Accounts` (age 16, one person, security); `## Acceptable use` (no automated extraction outside the public API); `## Data licence` (free API and embeds need attribution; personal use of pages; no resale); `## Subscriptions` (merchant of record is the seller, renewal, cancelling by one link in the account area, 14-day withdrawal and 14-day refund, per section 9.5 and MON-2); `## User content and moderation` (what is not allowed, reports, statement of reasons, section 9.3); `## Third-party links and trademarks` (the trademark sentences of section 5.4); `## Liability`; `## Governing law` (Danish law and courts, without removing a consumer's home-country protections); `## Changes and contact`.
3. Do not state a price in the text; refer to `/pricing/`. Mark every "Verify" item with `[[VERIFY: <what>]]` and operator details with `[[OWNER: ...]]`.
4. Length 1,200 to 2,000 words.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-005 Legal page: cookies, with the cookie register

- Phase: 1
- Size: S
- Model: fast
- Provides: content:legal-cookies
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/legal/cookies.md`, `content/legal/cookie-register.json`
- Read first: `docs/08-data-sources-and-compliance.md` sections 8.6 and 10 (row 10.3); `docs/05-monetisation-plan.md` sections 4.5 and 4.6; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/legal/cookie-register.json`: a JSON array with one object per strictly necessary item of compliance section 8.6 (session cookie, anti-forgery cookie, currency cookie, theme preference, consent record), each with the properties `name`, `purpose`, `duration`, `provider`, `category` (`necessary` or `consent`). Take names and durations from monetisation plan section 4.5; where that section gives none, set the value to `"VERIFY"`. Add no advertising or analytics cookie: before advertising starts the register truthfully lists only necessary items.
2. Create `content/legal/cookies.md` (`title: Cookie Policy`, `slug: cookies`, `type: legal`). Sections: `## What we store and why` (one paragraph, then the line `{{cookie-register}}` alone, which the page replaces with the table rendered from the register file); `## Analytics without cookies` (the statement that analytics before consent uses no cookies); `## Advertising and consent` (nothing is stored for advertising until a visitor consents; refusing is as easy as accepting); `## How to change your choice` (the footer link reopens the consent dialog; before advertising starts there is no dialog because nothing needs consent).
3. Length 250 to 500 words. Do not type the cookie table into the Markdown.
4. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-006 Legal page: affiliate disclosure ("How we make money")

- Phase: 1
- Size: S
- Model: fast
- Provides: content:legal-affiliate-disclosure
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/legal/affiliate-disclosure.md`
- Read first: `docs/05-monetisation-plan.md` section 5.3; `docs/08-data-sources-and-compliance.md` sections 9.1 and 10 (row 10.4); `docs/01-decisions.md` decisions POS-5, MON-4 and MON-5; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/legal/affiliate-disclosure.md` (`title: How We Make Money`, `slug: affiliate-disclosure`, `type: legal`, `disclosure: none`).
2. Copy the six paragraphs of monetisation plan section 5.3 that begin "virtualeconomyindex.com is free to use" and end "Subscribers see none." word for word, each bold lead-in as an H2 (`## Marketplace links`, `## Ranking`, `## Featured marketplaces`, `## What we refuse`, `## Advertising`).
3. After `## Marketplace links` add the line `{{table:paying-marketplaces}}` alone on a line with the sentence "This list is produced from our records and is never edited by hand." above it. Do not type a marketplace name as a paying partner.
4. Add `## How sponsored content is labelled` ("Sponsored" above the headline; affiliate links labelled "Affiliate link" at the link, before the click, section 9.1) and `## Editorial independence` (payment never changes position, price or review; an author who holds an item they write about says so; nobody is paid to talk up an item).
5. Length 300 to 500 words.
6. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-007 Legal page: accessibility statement

- Phase: 1
- Size: S
- Model: fast
- Provides: content:legal-accessibility
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/legal/accessibility.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 9.4 and 10 (row 10.5); `docs/01-decisions.md` decisions TECH-2 and TECH-7; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/legal/accessibility.md` (`title: Accessibility Statement`, `slug: accessibility`, `type: legal`).
2. Sections in the order of row 10.5: `## Our target` (Web Content Accessibility Guidelines 2.2 level AA; every page works without JavaScript); `## What was tested and when` (write `[[OWNER: test date and method]]`; do not claim a test that has not happened); `## Known gaps` (the interactive chart; the server-drawn chart and the data table under it are the alternative); `## Report a problem` (link to `/contact/`, response time `[[OWNER: response time in working days]]`); `## Legal position` (the position of section 9.4 in two sentences, with `[[VERIFY: microenterprise exemption in the Danish implementing act]]`).
3. Length 200 to 400 words.
4. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-008 Data sources and attribution page, with the removal requests section

- Phase: 1
- Size: M
- Model: standard
- Provides: content:legal-data-sources
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/methodology/data-sources.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.1, 5.4, 6.2, 7.3 and 10 (rows 10.6 and 10.7); `docs/01-decisions.md` decisions DATA-3 to DATA-7 and TECH-7; `content/README.md`

**Goal.** The text of this page exists as a draft that follows the outline in the compliance document, ready for the owner's legal review. It is not published by this task.

**Steps.**
1. Create `content/methodology/data-sources.md` (`title: Data Sources and Attribution`, `slug: data-sources`, `type: methodology`, `metric: data-sources`). It is served at `/methodology/data-sources/`.
2. Sections in the order of row 10.6: `## Where prices come from` (one paragraph, then `{{table:data-sources}}` alone on a line; the page renders source, what we take, how often, attribution text, link and the date the terms were read from configuration; type no marketplace row by hand); `## How we collect` (the source policy of DATA-4 in plain words; what our crawler does and does not do; the User-Agent string as the short code `{{user-agent}}`); `## Credits` (ByMykel CSGO-API under its MIT licence, European Central Bank reference rates, TradingView Lightweight Charts under Apache 2.0); `## Trademarks` (the trademark sentences of section 5.4); `## Removal requests`.
3. `## Removal requests` follows row 10.7: who can ask (a source, a rights holder, a person whose data appears); the address `data@virtualeconomyindex.com`; what to include (who you are, what to remove, the URL, the reason); the commitment (acknowledgement within one working day; display switched off within 24 hours for a credible request from the source); personal-data requests go to `privacy@virtualeconomyindex.com`; link to the form on `/contact/`.
4. Length 500 to 900 words. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` empty. Add the YAML comment line `# Publication requires owner:legal-review (task CNT-009).` directly under `status`.

**Acceptance.**
- [ ] The file exists at the stated path with `status: draft` and the comment line naming `owner:legal-review`.
- [ ] Every H2 named in the steps is present, in the stated order.
- [ ] No operator name, address, provider name, test date or price is invented: such values appear only as `[[OWNER: ...]]`, `[[VERIFY: ...]]` or short codes.
- [ ] The text makes no promise the specification does not make (compare each commitment with the cited section).

**Out of scope.** Publishing the page (CNT-009, after `owner:legal-review`). The Razor page, the footer link and the consent dialog (workstreams WEB and MON). The short codes `{{cookie-register}}`, `{{table:paying-marketplaces}}`, `{{table:data-sources}}` and `{{user-agent}}` are additions to `content/README.md` section 4 for these pages only; list them in the completion note under "Follow-up needed" for the renderer.

### CNT-009 Publish the legal and company pages after legal review

- Phase: 3
- Size: S
- Model: standard
- Provides: content:legal-pages-published
- Depends on: CNT-002, CNT-003, CNT-004, CNT-005, CNT-006, CNT-007, CNT-008, owner:legal-review, owner:business-registration
- Locks: none
- Owned paths: `content/legal/`, `content/pages/`, `content/authors/`, `content/methodology/data-sources.md`
- Read first: `docs/08-data-sources-and-compliance.md` sections 10 and 12; `content/README.md` section 6; the completion note of the owner task that provides `owner:legal-review` (it holds the reviewer's corrections and the operator details)

**Goal.** The legal pages, the about page, the contact page and the author pages are corrected as the legal review requires, hold real operator details, and are published.

**Steps.**
1. Read the owner's completion note for `owner:legal-review`. Apply every correction it lists to the named file, word for word.
2. Replace every `[[OWNER: ...]]` marker with the value the owner's notes give (`owner:business-registration` for name, address and registration number; the existing simply.com mailboxes for addresses). If a value is missing, stop and report; never invent it.
3. Resolve every `[[VERIFY: ...]]` marker with the answer in the owner's note; if the note has no answer for a marker, keep the page as `status: draft` and list it in the completion note.
4. In each resolved file set `reviewer` to the slug the owner's note names, `reviewed` and `published` to today's date, `updated` to the same date, replace the `Last changed` line with the typed date, remove the comment line that names `owner:legal-review`, and set `status: published`.

**Acceptance.**
- [ ] `grep -rn 'OWNER:\|VERIFY:' content/legal content/pages content/authors content/methodology/data-sources.md` returns nothing for every file with `status: published`.
- [ ] Every published file has `reviewer` and `reviewed` filled.
- [ ] The completion note lists each file as published or as kept in draft with the reason.

**Out of scope.** Writing new legal text (stop and report instead). Changing any wording the legal review did not ask to change.

### CNT-010 Methodology hub text

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-hub
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/methodology/index.md`
- Read first: `docs/02-product-specification.md` sections 2.3, 3.19 and 4 (the introduction and the metric table only); `docs/01-decisions.md` decisions POS-3, DATA-3 and DATA-4; `content/README.md`

**Goal.** The text of `/methodology/` exists: a short statement of principles and one line per metric page, so every "How we calculate this" link has a parent page from the first release.

**Steps.**
1. Create `content/methodology/index.md` from `methodology.md.template` (`title: Methodology`, `slug: index`, `metric: hub`, `game: all`).
2. Write `## Principles`, 150 to 250 words: every number carries its source marketplace and observation time (DATA-3); the reference price is the median of the lowest asks across marketplaces with a current price (POS-3); stale prices are excluded from every metric (section 2.3: current within 6 hours, stale 6 to 72 hours, expired after 72 hours, written as rules without calling them configurable values); a daily close at 00:00 Coordinated Universal Time is never changed silently; all formulas are published.
3. Write `## Metrics` as a list with one line and one link per page, in this order and with these paths: `/methodology/reference-price/`, `/methodology/lowest-ask/`, `/methodology/highest-bid/`, `/methodology/spread/`, `/methodology/price-change/`, `/methodology/volume-and-listings/`, `/methodology/liquidity-score/`, `/methodology/market-capitalisation/`, `/methodology/all-time-high-and-low/`, `/methodology/case-expected-value/`, `/methodology/index-rules/`, `/methodology/cs2-100/`, `/methodology/cs2-case-index/`, `/methodology/cs2-market-capitalisation/`, `/methodology/marketplace-fees/`, `/methodology/movers/`, `/methodology/data-freshness/`, `/methodology/data-sources/`. Each line is one sentence taken from the definition column of specification section 4.
4. Write `## Corrections` (2 sentences: corrections are dated and listed on the page of the metric concerned).
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] The file lists all 18 links in the stated order.
- [ ] Body length is 250 to 450 words.
- [ ] `status: draft` is set.

**Out of scope.** The metric pages themselves (CNT-012 to CNT-024). The Razor page (WEB).

### CNT-011 Tool page texts for the Phase 0 tools

- Phase: 1
- Size: S
- Model: fast
- Provides: content:tool-texts-phase-0
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/tools/steam-fee-calculator.md`, `content/tools/float-ranges.md`
- Read first: `docs/02-product-specification.md` sections 3.16, 5.1 and 5.2; `docs/03-search-engine-optimisation-playbook.md` section 3.3 (row Tool); `content/README.md`

**Goal.** The explanation text under the Steam Market fee calculator and the float range lookup exists, with the exact formulas and the worked examples of the specification.

**Steps.**
1. Create `content/tools/steam-fee-calculator.md` from `tool.md.template` (`title: Steam Market Fee Calculator (Exact to the Cent)`, `slug: steam-fee-calculator`, `type: tool`, `game: cs2`, `description` stating what it computes and that no sign-in is needed). `## How it works`: the formula of section 5.1 in words and as written there, including the two minimums of one cent and why a flat percentage is wrong. `## Worked example`: the three worked examples of section 5.1, word for word in their numbers (they are fixed constants of the specification, not market prices). `## Questions and answers`: 4 questions as H3 headings (Why does the buyer pay more than I receive? Why is my price not reachable? Is the fee the same for every game? Can I withdraw Steam Wallet money?), each answered in 2 to 4 sentences. No `FAQPage` wording or markup.
2. Create `content/tools/float-ranges.md` (`title: CS2 Float Ranges and Wear Values Lookup`, `slug: float-ranges`). `## How it works`: the five exterior intervals of section 5.2 exactly; how an item's own minimum and maximum limit which exteriors exist. `## Worked example`: the example of section 5.2 (range 0.10 to 0.70). `## Questions and answers`: 3 questions as H3 (What is a float value? Does float change over time? Why does my skin have no Factory New version?).
3. Each file: 250 to 450 words; `related-tools` lists the other Phase 0 tool; `related-terms` lists 3 slugs from the glossary slug list in the introduction of this file (for example `float-value`, `wear`, `steam-market-fee`).
4. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. The fee rates 5 percent and 10 percent and the float intervals may be typed because the specification fixes them.

**Acceptance.**
- [ ] Both files exist with `status: draft` and the three H2 headings of the tool template.
- [ ] The numbers in each worked example equal those in specification sections 5.1 and 5.2.
- [ ] No price other than those worked examples appears.

**Out of scope.** The calculators themselves (workstream TLS). Text for the other four tools (CNT-063).

### CNT-012 Methodology page: reference price

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-reference-price
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/reference-price.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4 (the paragraphs "Eligible marketplace" and "Outlier and manipulation filter" and the table row "Reference price") and section 2.3; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for reference price exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/reference-price.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Reference price: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Formula: median of the lowest asks across eligible marketplaces; with an even count the mean of the two middle values; rounded to cents; Steam counts as one marketplace. Inputs: the definition of an eligible marketplace. Edge cases: the outlier filter (below 0.5 times or above 2.0 times the preliminary median with 3 or more marketplaces; against the previous daily close with fewer than 3); the hold when the value moves more than 50 percent in one hour until two consecutive hourly calculations confirm it; the low-confidence badge with 1 or 2 marketplaces; no reference price with none; recalculated every 5 minutes (PROD-3); the daily close is the last value before 00:00 Coordinated Universal Time. Worked example (marked illustrative): five lowest asks 30.10, 31.00, 31.20, 31.90 and 70.00 dollars; the last is rejected as above 2.0 times the median; the median of the remaining four is 31.10.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-013 Methodology page: lowest ask, highest bid and spread

- Phase: 1
- Size: M
- Model: standard
- Provides: content:methodology-lowest-ask-highest-bid-spread
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/lowest-ask.md`, `content/methodology/highest-bid.md`, `content/methodology/spread.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table rows "Lowest ask", "Highest bid" and "Spread"; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for lowest ask, highest bid and spread exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/lowest-ask.md`, `content/methodology/highest-bid.md`, `content/methodology/spread.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Lowest ask / Highest bid / Spread: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Three files, each 300 to 450 words. Lowest ask: minimum current lowest listing price across eligible marketplaces, without buyer fees, shown with its marketplace name; edge case: a marketplace that adds a buyer fee is labelled so. Highest bid: maximum current buy order across marketplaces that publish buy orders; `—` when none. Spread: lowest ask minus highest bid in dollars, and spread percent = spread ÷ lowest ask × 100; a negative spread is shown as it is with the label "crossed market". Worked example (illustrative) for spread: lowest ask 31.20, highest bid 29.80, spread 1.40, spread percent 4.5.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-014 Methodology page: price change

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-price-change
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/price-change.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table rows "24 hour change" and "7 day and 30 day change"; section 2.2 (row Percent change); `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for price change exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/price-change.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Price change (24 hours, 7 days, 30 days): methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Formula: 24 hour change = reference price now ÷ hourly reference price 24 hours ago − 1; 7 day and 30 day change = reference price now ÷ daily close 7 (or 30) days ago − 1. Edge cases: `—` when the earlier value is missing, no interpolation; a variant under the 50 percent hold is excluded from movers; display format one decimal with sign and arrow, `>999%` above 999.9. Worked example (illustrative): 31.20 now against a daily close of 30.00 seven days ago gives +4.0 percent.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-015 Methodology page: volume and listings

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-volume-and-listings
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/volume-and-listings.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table rows "Volume" and "Listings"; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for volume and listings exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/volume-and-listings.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Volume and listings: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Volume: units sold in the last 24 hours summed over marketplaces that report sales; the page states the number of reporting marketplaces with the short code `{{count:marketplaces}}` only where it means all marketplaces, and otherwise says "the number of reporting marketplaces is shown beside every volume figure"; when no marketplace reports sales the value is `—` and is never estimated. Listings: sum of listed quantity across eligible marketplaces. Edge case and known limit: an item listed on two marketplaces at once is counted twice.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-016 Methodology page: liquidity score

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-liquidity-score
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/liquidity-score.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table row "Liquidity score"; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for liquidity score exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/liquidity-score.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Liquidity score: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Formula exactly as written: `round(100 × (0.40·V + 0.30·L + 0.20·M + 0.10·S))` with the four component formulas for V, L, M and S. Edge cases: when volume is unavailable its weight moves to L (0.70); when no bid exists S = 0. The four labels and their ranges (0 to 24 Very low, 25 to 49 Low, 50 to 74 Medium, 75 to 100 High). Worked example (illustrative): average daily volume 9, listings 49, 4 eligible marketplaces, spread percent 6: V = 0.499, L = 0.629, M = 0.5, S = 0.8, score = round(100 × (0.1996 + 0.1887 + 0.1 + 0.08)) = 57, label Medium. Recompute these numbers before writing and correct them if the arithmetic differs.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-017 Methodology page: market capitalisation

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-market-capitalisation
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/market-capitalisation.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table rows "Market capitalisation of a variant" and "Market capitalisation of a game"; `docs/01-decisions.md` decision POS-3; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for market capitalisation exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/market-capitalisation.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Listed market capitalisation: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Formula: reference price × listed supply, where listed supply is the median of the daily listings total over the last 7 days; an item's value is the sum over its variants; the game's value is the sum over all variants with a reference price from at least 2 eligible marketplaces. The page must say in its first paragraph that this measures listed supply, not all items in existence, because total supply is not available from permitted sources, and that the interface label is "Listed market capitalisation". Known limit: an item listed on two marketplaces at once is counted twice. Worked example (illustrative): reference price 31.20 and listed supply 1,250 give 39,000 dollars.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-018 Methodology page: all-time high and low

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-all-time-high-and-low
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/all-time-high-and-low.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4, table row "All-time high and low"; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for all-time high and low exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/all-time-high-and-low.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "All-time high and low: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Definition: maximum and minimum daily close since our first observation, with dates, labelled "since {FirstObservationDate}" (write the short code `{{first-observation-date}}`). Edge cases: a new extreme is recorded only when the low-confidence badge is absent; prices before our first observation are not included and the page says so plainly; intraday values do not count, only daily closes.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-019 Methodology page: case expected value and return on investment

- Phase: 1
- Size: M
- Model: standard
- Provides: content:methodology-case-expected-value
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/case-expected-value.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4.1 in full; `docs/08-data-sources-and-compliance.md` section 9.2 (last paragraph, rules); `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for case expected value and return on investment exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/case-expected-value.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Case expected value and return: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Both formulas of section 4.1 exactly as written. Inputs: the five tier probabilities and the 10 percent StatTrak probability (typed, because the specification fixes them, each followed by "published odds"); the exterior model with its five bands, stated as our model; prices are reference prices; a variant without one uses the last daily close up to 7 days old, otherwise it is excluded and its probability is spread over the other variants of the same item; no expected value is shown when under 90 percent of variants are priced. Cost = case reference price + key price, with the key price as the short code `{{key-price}}`. Return on investment and chance of profit formulas. Edge cases: containers with different mechanics show contents without expected value. Worked example: the illustrative example of specification section 5.4, with its numbers unchanged. The page ends with the fixed sentence that expected value is a long-run average and most openings return less than the cost. The text is factual and contains no encouragement to open cases.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-020 Methodology page: index rules shared by all indexes

- Phase: 1
- Size: M
- Model: standard
- Provides: content:methodology-index-rules
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/index-rules.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4.2 (the paragraph "Shared rules"); `docs/04-traffic-growth-and-retention-playbook.md` section 3.1; `docs/01-decisions.md` decision POS-3; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for index rules shared by all indexes exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/index-rules.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "Index rules: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Formula: the chain-linking formula `Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )` with every symbol explained. Rules: the first value is exactly 1,000.00 on the base date, which is the first day the index has its full constituent set with 14 days of history (write the date as `{{index-base-date:<index-slug>}}` on the index pages, not here); hourly recalculation; the daily close is the 00:00 Coordinated Universal Time value and is never revised except through a dated correction on this page; rebalancing on the first day of each month at 00:00 using data up to the previous close; a constituent without a reference price keeps its last price for up to 7 days and is then removed with its weight spread pro rata. From playbook section 3.1: the quality gate before a close is final (at least 90 percent of constituents priced, at least 3 source marketplaces live, absolute daily change below 8 percent) and that a close failing it is provisional until approved; the hourly value is labelled "indicative". `## Change log` starts with one line `{{as-of}}: first publication` replaced by a typed date at publication.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-021 Methodology page: the VEI CS2 100 index

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-cs2-100
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/cs2-100.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4.2 (table row "VEI CS2 100") and section 3.14; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for the VEI CS2 100 index exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/cs2-100.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "VEI CS2 100: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Constituents: 100 variants of weapon skins, knives and gloves; excluded classes listed. Eligibility: at least 3 eligible marketplaces on at least 25 of the last 30 days (14 of 16 for the first rebalance), reference price at least 5.00 dollars, liquidity score at least 50; at most one variant per item, the one with the highest listed market capitalisation. Selection: top 100 by 30 day median listed market capitalisation. Weights: proportional to that capitalisation, capped at 5 percent each with the excess redistributed pro rata until no weight exceeds the cap. Worked example of the cap (illustrative, 4 constituents with raw weights 40, 30, 20 and 10 percent and a cap of 30 percent for the example only). Current value and base date only as `{{index-value:cs2-100}}` and `{{index-base-date:cs2-100}}`; block `{{table:index-constituents:cs2-100:10}}`. Link to `/methodology/index-rules/` and `/indexes/cs2-100/`.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-022 Methodology page: the VEI CS2 Case Index

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-cs2-case-index
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/cs2-case-index.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4.2 (table row "VEI CS2 Case Index") and section 3.14; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for the VEI CS2 Case Index exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/cs2-case-index.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "VEI CS2 Case Index: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Constituents: every weapon case (not sticker capsules, Souvenir packages, graffiti or music kit boxes) with at least 3 eligible marketplaces and 14 days of history. Equal weights, reset at each monthly rebalance; a new case enters at the first rebalance after it qualifies. Edge case: a case that loses its reference price follows the 7-day rule of the index rules page. Current value only as `{{index-value:cs2-case-index}}`; block `{{table:index-constituents:cs2-case-index:10}}`. Link to `/methodology/index-rules/`, `/indexes/cs2-case-index/` and `/cs2/cases/`.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-023 Methodology page: the CS2 market capitalisation index

- Phase: 1
- Size: S
- Model: fast
- Provides: content:methodology-cs2-market-capitalisation
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/cs2-market-capitalisation.md`
- Read first: `docs/02-product-specification.md` section 3.19 and section 4.2 (table row "CS2 market capitalisation"), section 4 (rows on market capitalisation) and section 3.14; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Methodology); `content/README.md`

**Goal.** The methodology text for the CS2 market capitalisation index exists and states the formula exactly as the specification does, so journalists and assistants can cite it (DATA-3).

**Steps.**
1. Create `content/methodology/cs2-market-capitalisation.md` from `content/_templates/methodology.md.template`. Front matter: `type: methodology`, `game: cs2`, `slug` equal to the file name, `metric` equal to the slug, `title: "CS2 listed market capitalisation: methodology"` (for a task with several files use each metric's own name), `changelog` with one entry dated at publication reading "First publication".
2. Body sections in this order (specification section 3.19): a one-sentence definition as the first paragraph; `## Formula`; `## Inputs and sources`; `## Edge cases`; `## Worked example`; `## Change log`; `## Related metrics` (3 links to other methodology pages from the list in CNT-010).
3. Content that must appear, taken from the cited formula section and not changed: Definition: the market capitalisation of the game from the market capitalisation page, in dollars, not rebased; hourly value and daily close. The first paragraph states that it measures listed supply and is not an estimate of every item in existence. Known limits: double counting across marketplaces; only variants with a reference price from at least 2 eligible marketplaces. Current value only as `{{market-capitalisation:cs2}}`; block `{{table:capitalisation-by-category}}`. Link to `/methodology/market-capitalisation/` and `/indexes/cs2-market-capitalisation/`.
4. Length 300 to 800 words per file. Thresholds that the specification states as numbers may be typed as numbers; add the sentence "Thresholds can change; every change is listed in the change log." once per page.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. A worked example uses round illustrative numbers and is introduced with the words "Illustrative example".
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] Each file exists with `status: draft`, `metric` set and the six H2 headings in order.
- [ ] Every formula and threshold in the file equals the cited specification section when compared line by line.
- [ ] The only typed money amounts are inside the paragraph that starts "Illustrative example" or are thresholds quoted from the specification.
- [ ] Each file is 300 to 800 words (`wc -w`).

**Out of scope.** Changing any formula (stop and report a suspected error instead). The calculation code (workstreams DAT and ING). The index pages themselves (WEB).

### CNT-024 Methodology pages: marketplace fees, movers filter and data freshness

- Phase: 1
- Size: M
- Model: fast
- Provides: content:methodology-supporting-pages
- Depends on: CNT-001, CNT-010
- Locks: none
- Owned paths: `content/methodology/marketplace-fees.md`, `content/methodology/movers.md`, `content/methodology/data-freshness.md`
- Read first: `docs/02-product-specification.md` sections 2.3, 3.9, 3.19, 4 (paragraph "Outlier and manipulation filter") and 5.3; `docs/08-data-sources-and-compliance.md` sections 2.12 and 9.1; `content/README.md`

**Goal.** Three supporting methodology pages exist: how fee figures are obtained and dated, how the movers lists are filtered, and when a price counts as current, stale or expired.

**Steps.**
1. Create the three files from `methodology.md.template` with `metric` equal to the slug and titles `Marketplace fees: methodology`, `Movers: methodology` and `Data freshness: methodology`. Use the six H2 headings of specification section 3.19.
2. `marketplace-fees.md`: each fee is read from the marketplace's own fee page and stored with its source address and the date it was checked; the date is shown beside the fee; a fee not yet confirmed is shown as "fee not confirmed"; the profit calculator formulas of section 5.3 (cost, proceeds, profit, return, break-even) as written; a comparison row says so when a price excludes a known buyer fee (section 9.1). Block `{{table:marketplace-fees}}`. Type no fee value.
3. `movers.md`: the filters of specification section 3.9 exactly as written there (read that section and copy its thresholds), the exclusion of variants under the 50 percent hold, hourly recalculation and the fixed "Market today" snapshot at the daily close.
4. `data-freshness.md`: the three states of section 2.3 with their rules and behaviour as a table; "last confirmed" means the last successful poll that saw the price, not the last change; what a page shows when it has no current price; the page is never removed (URL-5).
5. Each file 300 to 600 words. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] Three files exist with `status: draft` and six H2 headings each.
- [ ] `grep -n '[0-9] percent' content/methodology/marketplace-fees.md` shows no marketplace fee value.
- [ ] Thresholds in `movers.md` and `data-freshness.md` equal specification sections 3.9 and 2.3.

**Out of scope.** Fee values and their verification (configuration, workstream ING and the owner). Marketplace profile texts (CNT-055 to CNT-062).

### CNT-025 Glossary batch 1: terms 1 to 10

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-1
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/float-value.md`, `content/glossary/wear.md`, `content/glossary/factory-new.md`, `content/glossary/minimal-wear.md`, `content/glossary/field-tested.md`, `content/glossary/well-worn.md`, `content/glossary/battle-scarred.md`, `content/glossary/stattrak.md`, `content/glossary/souvenir.md`, `content/glossary/case.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Float value, Wear (exterior), Factory New, Minimal Wear, Field-Tested, Well-Worn, Battle-Scarred, StatTrak, Souvenir, Case.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 1 Float value (`float-value.md`); 2 Wear (exterior) (`wear.md`); 3 Factory New (`factory-new.md`); 4 Minimal Wear (`minimal-wear.md`); 5 Field-Tested (`field-tested.md`); 6 Well-Worn (`well-worn.md`); 7 Battle-Scarred (`battle-scarred.md`); 8 StatTrak (`stattrak.md`); 9 Souvenir (`souvenir.md`); 10 Case (`case.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: Exterior terms: quote the float intervals of specification section 5.2 exactly. Link each exterior term to `/cs2/tools/float-ranges/`. "Case": factual description of contents and odds, no encouragement to open (compliance section 9.2); link to `/cs2/cases/`.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-026 Glossary batch 2: terms 11 to 20

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-2
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/case-key.md`, `content/glossary/collection.md`, `content/glossary/trade-up-contract.md`, `content/glossary/rarity-grade.md`, `content/glossary/covert.md`, `content/glossary/classified.md`, `content/glossary/restricted.md`, `content/glossary/mil-spec.md`, `content/glossary/industrial-grade.md`, `content/glossary/consumer-grade.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Case key, Collection, Trade-up contract, Rarity grade, Covert, Classified, Restricted, Mil-Spec, Industrial Grade, Consumer Grade.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 11 Case key (`case-key.md`); 12 Collection (`collection.md`); 13 Trade-up contract (`trade-up-contract.md`); 14 Rarity grade (`rarity-grade.md`); 15 Covert (`covert.md`); 16 Classified (`classified.md`); 17 Restricted (`restricted.md`); 18 Mil-Spec (`mil-spec.md`); 19 Industrial Grade (`industrial-grade.md`); 20 Consumer Grade (`consumer-grade.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: Rarity terms: state the drop probabilities of specification section 4.1 for Mil-Spec, Restricted, Classified, Covert and rare special item as "published odds"; Industrial Grade and Consumer Grade do not come from weapon cases, say so without a probability. "Trade-up contract" links to `/cs2/tools/trade-up-calculator/`; "Case key" uses `{{key-price}}`. "Contraband": state only that the grade exists and why an item received it, with a source.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-027 Glossary batch 3: terms 21 to 30

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-3
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/rare-special-item.md`, `content/glossary/contraband.md`, `content/glossary/steam-community-market.md`, `content/glossary/steam-wallet.md`, `content/glossary/steam-market-fee.md`, `content/glossary/trade-hold.md`, `content/glossary/trade-protection.md`, `content/glossary/lowest-ask.md`, `content/glossary/buy-order.md`, `content/glossary/spread.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Rare special item, Contraband, Steam Community Market, Steam Wallet, Steam Market fee, Trade hold, Trade protection, Lowest ask, Buy order (bid), Spread.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 21 Rare special item (`rare-special-item.md`); 22 Contraband (`contraband.md`); 23 Steam Community Market (`steam-community-market.md`); 24 Steam Wallet (`steam-wallet.md`); 25 Steam Market fee (`steam-market-fee.md`); 26 Trade hold (`trade-hold.md`); 27 Trade protection (`trade-protection.md`); 28 Lowest ask (`lowest-ask.md`); 29 Buy order (bid) (`buy-order.md`); 30 Spread (`spread.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: "Steam Market fee": the exact formula of specification section 5.1 and a link to `/cs2/tools/steam-fee-calculator/`. "Lowest ask", "Buy order (bid)" and "Spread": definitions from specification section 4, each linking to its methodology page. "Trade hold" and "Trade protection": durations only with a primary source (a Valve or Steam support page) in a `Sources` line; if no primary source is found write the rule without a number.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-028 Glossary batch 4: terms 31 to 40

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-4
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/liquidity.md`, `content/glossary/reference-price.md`, `content/glossary/market-capitalisation.md`, `content/glossary/index.md`, `content/glossary/daily-close.md`, `content/glossary/all-time-high.md`, `content/glossary/expected-value.md`, `content/glossary/return-on-investment.md`, `content/glossary/drop-rate.md`, `content/glossary/drop-pool.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Liquidity, Reference price, Market capitalisation, Index, Daily close, All-time high, Expected value, Return on investment, Drop rate, Drop pool.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 31 Liquidity (`liquidity.md`); 32 Reference price (`reference-price.md`); 33 Market capitalisation (`market-capitalisation.md`); 34 Index (`index.md`); 35 Daily close (`daily-close.md`); 36 All-time high (`all-time-high.md`); 37 Expected value (`expected-value.md`); 38 Return on investment (`return-on-investment.md`); 39 Drop rate (`drop-rate.md`); 40 Drop pool (`drop-pool.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: "Liquidity", "Reference price", "Market capitalisation", "Index", "Daily close", "All-time high", "Expected value", "Return on investment": definitions must equal specification sections 4, 4.1 and 4.2 and link to the matching methodology page from CNT-010; examples use `{{index-value:cs2-100}}`, `{{market-capitalisation:cs2}}` or `{{price:ak-47-redline}}`. "Drop rate" and "Drop pool": factual, with the published odds.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-029 Glossary batch 5: terms 41 to 50

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-5
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/pattern-index.md`, `content/glossary/finish.md`, `content/glossary/doppler-phase.md`, `content/glossary/fade-percentage.md`, `content/glossary/case-hardened-blue-gem.md`, `content/glossary/sticker.md`, `content/glossary/sticker-capsule.md`, `content/glossary/charm.md`, `content/glossary/agent.md`, `content/glossary/patch.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Pattern index (paint seed), Finish, Doppler phase, Fade percentage, Case Hardened blue gem, Sticker, Sticker capsule, Charm, Agent, Patch.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 41 Pattern index (paint seed) (`pattern-index.md`); 42 Finish (`finish.md`); 43 Doppler phase (`doppler-phase.md`); 44 Fade percentage (`fade-percentage.md`); 45 Case Hardened blue gem (`case-hardened-blue-gem.md`); 46 Sticker (`sticker.md`); 47 Sticker capsule (`sticker-capsule.md`); 48 Charm (`charm.md`); 49 Agent (`agent.md`); 50 Patch (`patch.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: Pattern terms ("Pattern index", "Finish", "Doppler phase", "Fade percentage", "Case Hardened blue gem"): explain that prices for such items vary inside one variant and that this site shows the price of the variant, not of an individual pattern; state no price premium as a number. Item-class terms link to their list page (`/cs2/stickers/`, `/cs2/charms/`, `/cs2/agents/`).
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-030 Glossary batch 6: terms 51 to 60

- Phase: 1
- Size: M
- Model: fast
- Provides: content:glossary-batch-6
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/glossary/music-kit.md`, `content/glossary/graffiti.md`, `content/glossary/storage-unit.md`, `content/glossary/inspect-link.md`, `content/glossary/peer-to-peer-marketplace.md`, `content/glossary/cash-out.md`, `content/glossary/arbitrage.md`, `content/glossary/overpay.md`, `content/glossary/armory-pass.md`, `content/glossary/virtual-economy.md`
- Read first: `docs/02-product-specification.md` sections 3.18, 4, 4.1, 5.1, 5.2 and 9.4; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Glossary); `docs/08-data-sources-and-compliance.md` section 9.2 (rules paragraph); `content/README.md`

**Goal.** Ten glossary term files exist as drafts: Music kit, Graffiti, Storage unit, Inspect link, Peer-to-peer marketplace, Cash-out, Arbitrage, Overpay, Armory pass, Virtual economy.

**Steps.**
1. Create one file per term from `content/_templates/glossary.md.template`, with exactly these file names: 51 Music kit (`music-kit.md`); 52 Graffiti (`graffiti.md`); 53 Storage unit (`storage-unit.md`); 54 Inspect link (`inspect-link.md`); 55 Peer-to-peer marketplace (`peer-to-peer-marketplace.md`); 56 Cash-out (`cash-out.md`); 57 Arbitrage (`arbitrage.md`); 58 Overpay (`overpay.md`); 59 Armory pass (`armory-pass.md`); 60 Virtual economy (`virtual-economy.md`).
2. Front matter per file: `type: glossary`, `game: cs2` (`all` for "Virtual economy"), `term` (the term as written above), `title` equal to the term, `slug` equal to the file name, `short-definition` (one sentence, at most 50 words, also the first sentence of the body), `description` (the first 150 characters of the definition, extended to at least 120 characters with the next clause), `related-terms` (3 to 6 slugs taken only from the slug list in the introduction of this file), `related-tools` where a tool applies.
3. Body per file, 150 to 350 words: the definition sentence; `## Explanation` (100 to 250 words); `## Example` (one example with a live number through a short code where the site holds one; otherwise an example without a number); `## Related terms` (the same 3 to 6 terms as links `/glossary/<slug>/`); a closing line `See it on the site:` with 1 or 2 links to a page that shows the concept.
4. Notes for this batch: "Peer-to-peer marketplace" links to `/marketplaces/`; "Cash-out" states that Steam Wallet balance cannot be withdrawn and links to `/marketplaces/`; "Arbitrage" links to `/cs2/tools/profit-calculator/` and carries no profit promise; "Overpay" describes the trading practice neutrally; "Armory pass" needs a primary source; "Virtual economy" is written for `game: all` and links to `/` and `/indexes/`.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. (`author` is optional for glossary and is left out.) Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
6. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time.

**Acceptance.**
- [ ] `ls content/glossary/` contains the ten file names of step 1.
- [ ] In every file the first body sentence equals `short-definition` and has at most 50 words.
- [ ] Every file is 150 to 350 words and has the three H2 headings.
- [ ] Every slug in `related-terms` is in the 60-slug list of this file's introduction.
- [ ] No typed price or percentage appears except constants quoted from specification sections 4.1, 5.1 and 5.2.

**Out of scope.** Terms outside this batch. Glossary terms beyond the first 60 (a later task once the keyword research is delivered). The glossary hub page (WEB).

### CNT-031 Article 1: How Counter-Strike 2 skin prices work

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-01
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-counter-strike-2-skin-prices-work.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 1 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/how-counter-strike-2-skin-prices-work.md` from `content/_templates/article.md.template`. Front matter: `title: "How Counter-Strike 2 skin prices work"`, `slug: how-counter-strike-2-skin-prices-work`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 1 in specification section 9.3 when it differs from `title`.
2. Target query: how cs2 skin prices work; cs2 skin prices explained. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What decides the price of a skin?; Why is there more than one price for the same skin?; What is the reference price?; How do rarity, wear and StatTrak change the price?; Where can you see the price history?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:variant-prices:ak-47-redline}}`, `{{chart:item:ak-47-redline:90-days}}`, `{{count:marketplaces}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/items/ak-47-redline/`, `/marketplaces/`, `/indexes/cs2-100/`, `/methodology/reference-price/`, `/cs2/movers/gainers/`, `/glossary/float-value/`; tool `/cs2/tools/float-ranges/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/how-counter-strike-2-skin-prices-work.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-032 Article 2: Steam Market fees explained: what sellers really receive

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-02
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/steam-market-fees-explained-what-sellers-really-receive.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 2 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/steam-market-fees-explained-what-sellers-really-receive.md` from `content/_templates/article.md.template`. Front matter: `title: "Steam Market fees explained: what sellers really receive"`, `slug: steam-market-fees-explained-what-sellers-really-receive`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 2 in specification section 9.3 when it differs from `title`.
2. Target query: steam market fee; steam market fees explained; how much does steam take. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: How much does Steam take from a sale?; Why is the fee not exactly 15 percent?; What does the buyer pay for a given seller amount? (the three worked examples of specification section 5.1); Can you withdraw the money?; How do other marketplaces compare?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:marketplace-fees}}`, `{{fee-checked:steam-community-market}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/marketplaces/steam-community-market/`, `/marketplaces/`, `/methodology/marketplace-fees/`, `/glossary/steam-market-fee/`, `/glossary/steam-wallet/`; tools `/cs2/tools/steam-fee-calculator/`, `/cs2/tools/profit-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/steam-market-fees-explained-what-sellers-really-receive.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-033 Article 3: CS2 case odds: the official drop rates explained

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-03
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/cs2-case-odds-the-official-drop-rates-explained.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 3 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/cs2-case-odds-the-official-drop-rates-explained.md` from `content/_templates/article.md.template`. Front matter: `title: "CS2 case odds: the official drop rates explained"`, `slug: cs2-case-odds-the-official-drop-rates-explained`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 3 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 case odds; cs2 drop rates; case opening odds cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What are the official odds? (the five tier probabilities of specification section 4.1, as published odds with a primary source); How often is a drop StatTrak?; How is the wear of a drop decided? (our model, stated as a model); What do the odds mean for the value of a case?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:case-returns}}`, `{{case-expected-value:<newest case slug known in the catalogue>}}` only if a case slug is confirmed, otherwise the table alone.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/cases/`, `/methodology/case-expected-value/`, `/glossary/drop-rate/`, `/glossary/rare-special-item/`, `/glossary/rarity-grade/`; tool `/cs2/tools/case-expected-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/cs2-case-odds-the-official-drop-rates-explained.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-034 Article 4: Is opening CS2 cases worth it? Expected value of every case

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-04
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/is-opening-cs2-cases-worth-it-expected-value-of-every-case.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 4 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/is-opening-cs2-cases-worth-it-expected-value-of-every-case.md` from `content/_templates/article.md.template`. Front matter: `title: "Is opening CS2 cases worth it? Expected value of every case"`, `slug: is-opening-cs2-cases-worth-it-expected-value-of-every-case`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 4 in specification section 9.3 when it differs from `title`.
2. Target query: is opening cs2 cases worth it; cs2 case expected value; best case to open cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is the expected value of a case?; Which cases return the most and the least today? (the table, sorted by return, dated with `{{as-of}}`); Why do most openings return less than the cost?; What is the chance of profit?; What does this page not tell you?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:case-returns}}`, `{{key-price}}`, `{{chart:index:cs2-case-index:90-days}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/cases/`, `/indexes/cs2-case-index/`, `/methodology/case-expected-value/`, `/glossary/expected-value/`, `/glossary/return-on-investment/`; tool `/cs2/tools/case-expected-value/`. Factual tone, no encouragement to open cases; include the fixed sentence that expected value is a long-run average and most openings return less than the cost.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/is-opening-cs2-cases-worth-it-expected-value-of-every-case.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-035 Article 5: How trade-up contracts work in Counter-Strike 2

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-05
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-trade-up-contracts-work-in-counter-strike-2.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 5 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/how-trade-up-contracts-work-in-counter-strike-2.md` from `content/_templates/guide.md.template`. Front matter: `title: "How trade-up contracts work in Counter-Strike 2"`, `slug: how-trade-up-contracts-work-in-counter-strike-2`, `type: guide`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 5 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 trade up contract; how do trade ups work cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is a trade-up contract?; Which items can you use? (validation rules of specification section 5.6); How are the outcomes chosen? (the probability formula); How is the float of the result calculated?; Step by step: checking a trade-up before you make it (numbered steps); What changed in October 2025? (only with a primary source); What can go wrong?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:rarity-prices}}`; the worked example of specification section 5.6 as an illustrative example.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/collections/`, `/glossary/trade-up-contract/`, `/glossary/float-value/`, `/glossary/rarity-grade/`, `/methodology/reference-price/`; tools `/cs2/tools/trade-up-calculator/`, `/cs2/tools/float-ranges/`.
6. Length: 1,500 to 3,000 words with a table of contents and at least one numbered step list.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/how-trade-up-contracts-work-in-counter-strike-2.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-036 Article 6: Float values and wear explained

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-06
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/float-values-and-wear-explained.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 6 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/float-values-and-wear-explained.md` from `content/_templates/article.md.template`. Front matter: `title: "Float values and wear explained"`, `slug: float-values-and-wear-explained`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 6 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 float values; float value explained; cs2 wear ranges. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is a float value?; Which float gives which wear? (the five intervals of specification section 5.2); Why do some skins not exist in every wear?; How much does wear change the price?; Does float change when you use a skin?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:variant-prices:ak-47-redline}}`, `{{chart:item:ak-47-redline:90-days}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/items/ak-47-redline/`, `/glossary/float-value/`, `/glossary/wear/`, `/glossary/factory-new/`, `/glossary/battle-scarred/`; tool `/cs2/tools/float-ranges/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/float-values-and-wear-explained.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-037 Article 7: Where to sell CS2 skins for real money: fees compared

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-07
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/where-to-sell-cs2-skins-for-real-money-fees-compared.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 7 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/where-to-sell-cs2-skins-for-real-money-fees-compared.md` from `content/_templates/guide.md.template`. Front matter: `title: "Where to sell CS2 skins for real money: fees compared"`, `slug: where-to-sell-cs2-skins-for-real-money-fees-compared`, `type: guide`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 7 in specification section 9.3 when it differs from `title`.
2. Target query: where to sell cs2 skins; sell cs2 skins for real money; best site to sell cs2 skins. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: Can you turn skins into real money?; What does each marketplace charge? (the fee table, sorted by seller fee, with the ranking parameter stated); How do marketplace types differ?; Step by step: working out what you will receive (numbered steps using the profit calculator); What are the risks?; What we do not list and why (POS-5, DATA-4); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:marketplace-fees}}`, `{{table:marketplace-price-levels}}`, `{{count:marketplaces}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/marketplaces/`, the profile pages `/marketplaces/skinport/`, `/marketplaces/csfloat/` and `/marketplaces/steam-community-market/`, `/methodology/marketplace-fees/`, `/glossary/cash-out/`; tool `/cs2/tools/profit-calculator/`. No marketplace is called best or recommended; set `disclosure: none` and use no affiliate link.
6. Length: 1,500 to 3,000 words with a table of contents and at least one numbered step list.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/where-to-sell-cs2-skins-for-real-money-fees-compared.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-038 Article 8: Steam Market or third-party marketplaces: the real price gap

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-08
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/steam-market-or-third-party-marketplaces-the-real-price-gap.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 8 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/steam-market-or-third-party-marketplaces-the-real-price-gap.md` from `content/_templates/article.md.template`. Front matter: `title: "Steam Market or third-party marketplaces: the real price gap"`, `slug: steam-market-or-third-party-marketplaces-the-real-price-gap`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 8 in specification section 9.3 when it differs from `title`.
2. Target query: steam market vs third party cs2; why are skins cheaper on third party sites. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: How large is the price difference today?; Why are prices lower outside Steam?; What do fees do to the comparison?; When does the Steam Market make sense?; How is the comparison calculated?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:marketplace-price-levels}}`, `{{table:marketplace-comparison:ak-47-redline}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/marketplaces/`, `/marketplaces/steam-community-market/`, `/methodology/reference-price/`, `/glossary/steam-wallet/`, `/cs2/items/ak-47-redline/`; tool `/cs2/tools/profit-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/steam-market-or-third-party-marketplaces-the-real-price-gap.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-039 Article 9: How big is the Counter-Strike 2 skin market?

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-09
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-big-is-the-counter-strike-2-skin-market.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 9 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/how-big-is-the-counter-strike-2-skin-market.md` from `content/_templates/article.md.template`. Front matter: `title: "How big is the Counter-Strike 2 skin market?"`, `slug: how-big-is-the-counter-strike-2-skin-market`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 9 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 skin market size; cs2 market cap; how much is the cs2 skin market worth. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: How large is the market today? (`{{market-capitalisation:cs2}}` with `{{as-of}}`); What exactly does this number measure? (listed supply, not all items); Which categories hold the most value?; How has it changed?; Why do other sites publish different numbers?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{market-capitalisation:cs2}}`, `{{chart:market-capitalisation:cs2:90-days}}`, `{{table:capitalisation-by-category}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/indexes/cs2-market-capitalisation/`, `/statistics/cs2-market-size/`, `/methodology/market-capitalisation/`, `/indexes/cs2-100/`, `/glossary/market-capitalisation/`; tool `/cs2/tools/inventory-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/how-big-is-the-counter-strike-2-skin-market.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-040 Article 10: How the VEI CS2 100 index is built

- Phase: 1
- Size: M
- Model: standard
- Provides: content:article-10
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-the-vei-cs2-100-index-is-built.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 10 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/how-the-vei-cs2-100-index-is-built.md` from `content/_templates/article.md.template`. Front matter: `title: "How the VEI CS2 100 index is built"`, `slug: how-the-vei-cs2-100-index-is-built`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 10 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 skin index; vei cs2 100. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is the VEI CS2 100?; Which items are in it and why?; How are the weights set?; When is the daily close and when is the index rebalanced?; How can you cite it? (the "Cite this" format of growth playbook section 3.2); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{index-value:cs2-100}}`, `{{chart:index:cs2-100:90-days}}`, `{{table:index-constituents:cs2-100:10}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/indexes/cs2-100/`, `/methodology/cs2-100/`, `/methodology/index-rules/`, `/indexes/`, `/glossary/index/`, `/glossary/daily-close/`; tool `/cs2/tools/inventory-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/how-the-vei-cs2-100-index-is-built.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-041 Article 11: How to check what your CS2 inventory is worth

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-11
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-to-check-what-your-cs2-inventory-is-worth.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 11 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/how-to-check-what-your-cs2-inventory-is-worth.md` from `content/_templates/guide.md.template`. Front matter: `title: "How to check what your CS2 inventory is worth"`, `slug: how-to-check-what-your-cs2-inventory-is-worth`, `type: guide`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 11 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 inventory value; how much is my cs2 inventory worth. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What do you need? (a public inventory); Step by step: valuing an inventory (numbered steps of specification section 5.5); Which price is used for each item?; Why are some items unpriced?; How do you track the value every day?; What happens to your data? (stored 24 hours for visitors who are not signed in; link to `/legal/privacy/`); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{count:items}}`, `{{count:marketplaces}}`; the worked example of specification section 5.5 as an illustrative example.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/methodology/reference-price/`, `/indexes/cs2-100/`, `/cs2/movers/gainers/`, `/legal/privacy/`, `/glossary/reference-price/`; tool `/cs2/tools/inventory-value/`.
6. Length: 1,500 to 3,000 words with a table of contents and at least one numbered step list.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/how-to-check-what-your-cs2-inventory-is-worth.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-042 Article 12: What is the trade hold and how does it affect prices?

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-12
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/what-is-the-trade-hold-and-how-does-it-affect-prices.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 12 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/what-is-the-trade-hold-and-how-does-it-affect-prices.md` from `content/_templates/article.md.template`. Front matter: `title: "What is the trade hold and how does it affect prices?"`, `slug: what-is-the-trade-hold-and-how-does-it-affect-prices`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 12 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 trade hold; steam trade hold 7 days. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is the trade hold?; How long does it last? (only with a primary source); How does it differ from trade protection?; Does the hold affect prices? (describe what our data shows for new releases with the table; no causal claim beyond the data); What does it mean when you buy on a marketplace?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:movers:gainers:7d:10}}`, `{{table:spread-and-liquidity:10}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/glossary/trade-hold/`, `/glossary/trade-protection/`, `/marketplaces/`, `/cs2/movers/gainers/`, `/methodology/liquidity-score/`; tool `/cs2/tools/profit-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/what-is-the-trade-hold-and-how-does-it-affect-prices.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-043 Article 13: Why skin prices fall after a major update

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-13
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/why-skin-prices-fall-after-a-major-update.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 13 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/why-skin-prices-fall-after-a-major-update.md` from `content/_templates/article.md.template`. Front matter: `title: "Why skin prices fall after a major update"`, `slug: why-skin-prices-fall-after-a-major-update`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 13 in specification section 9.3 when it differs from `title`.
2. Target query: why are cs2 skin prices dropping; cs2 update skin prices. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What happens to prices on update day?; Which kinds of update move the market? (new case, drop pool change, rule change); What did the last update do? (table, dated); How fast do prices settle?; How can you follow an update as it happens?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{chart:index:cs2-100:90-days}}`, `{{table:movers:losers:7d:10}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/updates/`, `/indexes/cs2-100/`, `/cs2/movers/losers/`, `/indexes/cs2-case-index/`, `/glossary/drop-pool/`; tool `/cs2/tools/case-expected-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/why-skin-prices-fall-after-a-major-update.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-044 Article 14: The October 2025 trade-up change and knife crash, in numbers

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-14
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/the-october-2025-trade-up-change-and-knife-crash-in-numbers.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 14 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/the-october-2025-trade-up-change-and-knife-crash-in-numbers.md` from `content/_templates/article.md.template`. Front matter: `title: "The October 2025 trade-up change and knife crash, in numbers"`, `slug: the-october-2025-trade-up-change-and-knife-crash-in-numbers`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 14 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 knife price crash; october 2025 cs2 update; cs2 trade up update knives. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What changed in October 2025?; What happened to knife and glove prices? (external figures only, each with source and date in `sources`; the site's own archive starts on `{{first-observation-date}}` and the article says so); Where do knife prices stand now? (own data); What did the event show about this market?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:cheapest:knives:10}}`, `{{chart:index:cs2-100:all}}`. The site holds no prices from October 2025: every figure about that month must come from a cited external source (at least 3 sources), and if none can be verified the section is written without numbers.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/knives/`, `/cs2/gloves/`, `/indexes/cs2-100/`, `/cs2/updates/`, `/glossary/trade-up-contract/`; tool `/cs2/tools/trade-up-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/the-october-2025-trade-up-change-and-knife-crash-in-numbers.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-045 Article 15: Cheapest knives in Counter-Strike 2 right now

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-15
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/cheapest-knives-in-counter-strike-2-right-now.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 15 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/cheapest-knives-in-counter-strike-2-right-now.md` from `content/_templates/article.md.template`. Front matter: `title: "Cheapest knives in Counter-Strike 2 right now"`, `slug: cheapest-knives-in-counter-strike-2-right-now`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 15 in specification section 9.3 when it differs from `title`.
2. Target query: cheapest cs2 knife; cheapest knife cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is the cheapest knife today? (answered by the table, dated with `{{as-of}}`, ranked by reference price); Which marketplace has the lowest price for each?; Why are these knives cheap?; How have the cheapest knives moved in 30 days?; How is the list made? (ranked by reference price, liquidity score at least 25, stated); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:cheapest:knives:20}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/knives/`, `/marketplaces/`, `/methodology/reference-price/`, `/methodology/liquidity-score/`, `/cs2/movers/losers/`; tool `/cs2/tools/profit-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/cheapest-knives-in-counter-strike-2-right-now.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-046 Article 16: Cheapest gloves in Counter-Strike 2 right now

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-16
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/cheapest-gloves-in-counter-strike-2-right-now.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 16 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/cheapest-gloves-in-counter-strike-2-right-now.md` from `content/_templates/article.md.template`. Front matter: `title: "Cheapest gloves in Counter-Strike 2 right now"`, `slug: cheapest-gloves-in-counter-strike-2-right-now`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 16 in specification section 9.3 when it differs from `title`.
2. Target query: cheapest cs2 gloves; cheapest gloves cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What are the cheapest gloves today? (the table, dated, ranked by reference price); Which marketplace has the lowest price for each?; Why does wear matter so much for gloves?; How have the cheapest gloves moved in 30 days?; How is the list made?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:cheapest:gloves:20}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/gloves/`, `/marketplaces/`, `/methodology/reference-price/`, `/glossary/wear/`, `/cs2/knives/`; tool `/cs2/tools/float-ranges/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/cheapest-gloves-in-counter-strike-2-right-now.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-047 Article 17: StatTrak or normal: how large is the price premium?

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-17
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/stattrak-or-normal-how-large-is-the-price-premium.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 17 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/stattrak-or-normal-how-large-is-the-price-premium.md` from `content/_templates/article.md.template`. Front matter: `title: "StatTrak or normal: how large is the price premium?"`, `slug: stattrak-or-normal-how-large-is-the-price-premium`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 17 in specification section 9.3 when it differs from `title`.
2. Target query: stattrak price difference; is stattrak worth it cs2. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is StatTrak?; How large is the premium today? (the table, dated; the premium is StatTrak reference price ÷ normal reference price of the same exterior); Where is the premium largest and smallest?; Why is StatTrak sometimes cheaper?; How does StatTrak enter case expected value? (10 percent, published odds); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:premium:stattrak:20}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/glossary/stattrak/`, `/cs2/items/ak-47-redline/`, `/methodology/case-expected-value/`, `/methodology/reference-price/`, `/cs2/cases/`; tool `/cs2/tools/case-expected-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/stattrak-or-normal-how-large-is-the-price-premium.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-048 Article 18: Souvenir skins explained

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-18
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/souvenir-skins-explained.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 18 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/souvenir-skins-explained.md` from `content/_templates/article.md.template`. Front matter: `title: "Souvenir skins explained"`, `slug: souvenir-skins-explained`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 18 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 souvenir skins; what is a souvenir skin. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: What is a Souvenir skin?; Where do Souvenir skins come from?; How do Souvenir prices compare with normal versions? (the table, dated); Why are Souvenir skins left out of the VEI CS2 100?; Can Souvenir skins be used in trade-ups? (no, specification section 5.6); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:premium:souvenir:20}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/glossary/souvenir/`, `/cs2/collections/`, `/methodology/cs2-100/`, `/indexes/cs2-100/`, `/glossary/sticker/`; tool `/cs2/tools/trade-up-calculator/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/souvenir-skins-explained.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-049 Article 19: Cases that stopped dropping and what happened to prices

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-19
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/cases-that-stopped-dropping-and-what-happened-to-prices.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 19 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/cases-that-stopped-dropping-and-what-happened-to-prices.md` from `content/_templates/article.md.template`. Front matter: `title: "Cases that stopped dropping and what happened to prices"`, `slug: cases-that-stopped-dropping-and-what-happened-to-prices`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 19 in specification section 9.3 when it differs from `title`.
2. Target query: discontinued cs2 cases; rare drop pool cases; cs2 cases no longer dropping. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: Which cases no longer drop? (the table, from the catalogue's drop status, dated); What happened to their prices since we began tracking?; How does the Case Index treat them?; Why does supply matter for a case price?; What does this not tell you? (closing sentence "This is information, not financial advice."); then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:case-prices:discontinued}}`, `{{chart:index:cs2-case-index:all}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/cases/`, `/indexes/cs2-case-index/`, `/methodology/cs2-case-index/`, `/glossary/drop-pool/`, `/statistics/cs2-case-prices/`; tool `/cs2/tools/case-expected-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/cases-that-stopped-dropping-and-what-happened-to-prices.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-050 Article 20: The weekly drop system and the Armory pass explained

- Phase: 2
- Size: M
- Model: standard
- Provides: content:article-20
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/the-weekly-drop-system-and-the-armory-pass-explained.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3 (plus sections 4.1, 5.1, 5.2, 5.5 or 5.6 where the required sections below cite them); `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `content/README.md`

**Goal.** The draft of article 20 of the specification's list exists with its first-hand data embeds, ready for the review pass.

**Steps.**
1. Create `content/articles/the-weekly-drop-system-and-the-armory-pass-explained.md` from `content/_templates/article.md.template`. Front matter: `title: "The weekly drop system and the Armory pass explained"`, `slug: the-weekly-drop-system-and-the-armory-pass-explained`, `type: article`, `game: cs2`, `description` (120 to 155 characters, answers the target query, no figure), `takeaways` (exactly 3), `sources` (at least 2, primary sources first), `related-tools` (the tool named below), `related-terms` (3 glossary slugs from the links below), `disclosure: none`, and `working-title` with the full title of entry 20 in specification section 9.3 when it differs from `title`.
2. Target query: cs2 weekly drop; armory pass cs2 explained. The first paragraph answers it directly in at most 60 words.
3. Required H2 sections, in this order, phrased as written: How does the weekly drop work? (primary sources only); What is the Armory pass?; Which items come from the Armory?; How do Armory items trade on the market? (table, dated); How do new sources of supply affect case prices?; then `## Sources`.
4. First-hand data that must be embedded (each block short code alone on a line, each followed by one sentence that says what the reader sees and carries `{{as-of}}`): `{{table:case-prices:active}}`, `{{table:movers:gainers:30d:10}}`.
5. Internal links required (5 to 8 contextual links to data pages and at least 1 tool link, each inside a sentence): `/cs2/cases/`, `/cs2/collections/`, `/glossary/armory-pass/`, `/glossary/drop-pool/`, `/cs2/updates/`; tool `/cs2/tools/case-expected-value/`.
6. Length: 800 to 1,500 words.
7. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
8. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: the reviewer in CNT-066 checks every rendered figure against the site's data and every external fact against its source before publication.

**Acceptance.**
- [ ] `content/articles/the-weekly-drop-system-and-the-armory-pass-explained.md` exists with `status: draft`, exactly 3 takeaways and at least 2 sources.
- [ ] Every required H2 is present in the stated order and the body has no H1.
- [ ] Every short code named in step 4 is present and is one defined in `content/README.md` section 4.
- [ ] The body has 5 to 8 internal links to data pages and at least 1 link to `/cs2/tools/`.
- [ ] `wc -w` on the body is inside the stated length; the title is at most 60 characters.
- [ ] No typed price, percentage or index value appears outside quoted specification constants, illustrative examples and sourced external facts.

**Out of scope.** Publishing (CNT-066). Any other article. Charts or tables as images (they are short codes). Item slugs other than `ak-47-redline` unless the slug is present in the repository's catalogue seed data.

### CNT-051 Articles 21 to 25

- Phase: 2
- Size: L
- Model: standard
- Provides: content:articles-batch-21-25
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/how-to-read-spread-and-liquidity-before-you-buy-a-skin.md`, `content/articles/buy-orders-explained-pay-less-than-the-lowest-listing.md`, `content/articles/how-to-cash-out-skins-methods-fees-and-risks.md`, `content/articles/common-cs2-trading-scams-and-how-to-avoid-them.md`, `content/articles/rarity-grades-explained-from-consumer-to-covert.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3; `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `docs/08-data-sources-and-compliance.md` sections 9.2 (rules paragraph) and 9.7; `content/README.md`

**Goal.** Drafts of articles 21 to 25 of the specification's list exist. This task is coarser than the single-article tasks: one pull request with five files, each following the same pattern as CNT-031.

**Steps.**
1. Article 21: file `content/articles/how-to-read-spread-and-liquidity-before-you-buy-a-skin.md`; `title: "How to read spread and liquidity before you buy a skin"`; `type: article`; target query: cs2 skin liquidity; bid ask spread skins; first-hand data: `{{table:spread-and-liquidity:20}}`; internal links: `/methodology/spread/`, `/methodology/liquidity-score/`, `/glossary/spread/`, `/glossary/liquidity/`, `/cs2/movers/gainers/`; tool `/cs2/tools/profit-calculator/`.
2. Article 22: file `content/articles/buy-orders-explained-pay-less-than-the-lowest-listing.md`; `title: "Buy orders explained: pay less than the lowest listing"`; `type: article`; target query: cs2 buy orders; steam buy order explained; first-hand data: `{{table:spread-and-liquidity:20}}`; internal links: `/methodology/highest-bid/`, `/glossary/buy-order/`, `/glossary/lowest-ask/`, `/marketplaces/`, `/cs2/items/ak-47-redline/`; tool `/cs2/tools/steam-fee-calculator/`.
3. Article 23: file `content/articles/how-to-cash-out-skins-methods-fees-and-risks.md`; `title: "How to cash out skins: methods, fees and risks"`; `type: guide`; target query: cash out cs2 skins; how to cash out skins; first-hand data: `{{table:marketplace-fees}}`; internal links: `/marketplaces/`, `/methodology/marketplace-fees/`, `/glossary/cash-out/`, `/glossary/steam-wallet/`, `/learn/where-to-sell-cs2-skins-for-real-money-fees-compared/`; tool `/cs2/tools/profit-calculator/`.
4. Article 24: file `content/articles/common-cs2-trading-scams-and-how-to-avoid-them.md`; `title: "Common CS2 trading scams and how to avoid them"`; `type: guide`; target query: cs2 trading scams; steam api scam; first-hand data: `{{count:marketplaces}}` and `{{table:marketplace-fees}}` (to show that listed marketplaces are named with their operators); no price data is needed beyond these; internal links: `/marketplaces/`, `/glossary/trade-hold/`, `/glossary/trade-protection/`, `/glossary/inspect-link/`, `/legal/privacy/`; tool `/cs2/tools/inventory-value/`. Name no scam site and link to none; cite Valve or Steam support pages as sources.
5. Article 25: file `content/articles/rarity-grades-explained-from-consumer-to-covert.md`; `title: "Rarity grades explained: from Consumer to Covert"`; `type: article`; target query: cs2 rarity grades; cs2 skin rarity colors; first-hand data: `{{table:rarity-prices}}`; internal links: `/glossary/rarity-grade/`, `/glossary/covert/`, `/glossary/mil-spec/`, `/cs2/collections/`, `/methodology/case-expected-value/`; tool `/cs2/tools/trade-up-calculator/`.
6. For every article: set `working-title` to the full title of its entry in specification section 9.3 when it differs from `title`; copy the matching template (`article.md.template` or `guide.md.template`); `game: cs2` unless the row says `game: all`; `description` 120 to 155 characters without figures; exactly 3 `takeaways`; at least 2 `sources`; first paragraph answers the target query in at most 60 words; 4 to 6 H2 sections phrased as questions, the last content section explaining how the data in the article is produced with a link to the matching methodology page; then `## Sources`.
7. Length: articles 800 to 1,500 words; guides 1,500 to 3,000 words with a table of contents and one numbered step list. Each article has 5 to 8 contextual internal links to data pages and at least 1 tool link, using the links in its row. "Best skins" articles state the ranking metric (reference price within the budget, liquidity score at least 25) and carry `{{as-of}}` beside every table (playbook section 7.5).
8. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
9. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: CNT-066 checks every rendered figure and source before publication; at most 6 articles are published in one month.

**Acceptance.**
- [ ] The five files exist with `status: draft`, 3 takeaways and at least 2 sources each.
- [ ] Each file contains every short code its row names and no short code that `content/README.md` section 4 (or the additions of CNT-008) does not define.
- [ ] Each body is inside its length range and has 5 to 8 data-page links and at least 1 tool link.
- [ ] No typed price, percentage or index value appears outside sourced external facts.
- [ ] Every title is at most 60 characters.

**Out of scope.** Publishing (CNT-066). Articles outside this batch. Study articles of the quarterly study pipeline (their data comes from GRO-045 to GRO-052 and their text is a later CNT task).

### CNT-052 Articles 26 to 30

- Phase: 3
- Size: L
- Model: standard
- Provides: content:articles-batch-26-30
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/sticker-prices-why-katowice-2014-stickers-cost-so-much.md`, `content/articles/do-applied-stickers-add-value-to-a-skin.md`, `content/articles/pattern-skins-case-hardened-fade-and-doppler-phases.md`, `content/articles/charms-explained-prices-and-patterns.md`, `content/articles/agents-prices-and-how-they-are-obtained.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3; `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `docs/08-data-sources-and-compliance.md` sections 9.2 (rules paragraph) and 9.7; `content/README.md`

**Goal.** Drafts of articles 26 to 30 of the specification's list exist. This task is coarser than the single-article tasks: one pull request with five files, each following the same pattern as CNT-031.

**Steps.**
1. Article 26: file `content/articles/sticker-prices-why-katowice-2014-stickers-cost-so-much.md`; `title: "Sticker prices: why Katowice 2014 stickers cost so much"`; `type: article`; target query: katowice 2014 sticker price; most expensive cs2 stickers; first-hand data: `{{table:most-expensive:stickers:20}}`; internal links: `/cs2/stickers/`, `/glossary/sticker/`, `/glossary/sticker-capsule/`, `/statistics/most-expensive-cs2-skins/`, `/methodology/reference-price/`; tool `/cs2/tools/inventory-value/`.
2. Article 27: file `content/articles/do-applied-stickers-add-value-to-a-skin.md`; `title: "Do applied stickers add value to a skin?"`; `type: article`; target query: do stickers add value cs2; sticker overpay; first-hand data: `{{table:most-expensive:stickers:10}}`; state plainly that the site prices variants and holds no data on applied stickers, so no percentage is given; internal links: `/cs2/stickers/`, `/glossary/overpay/`, `/glossary/sticker/`, `/methodology/reference-price/`, `/cs2/items/ak-47-redline/`; tool `/cs2/tools/inventory-value/`.
3. Article 28: file `content/articles/pattern-skins-case-hardened-fade-and-doppler-phases.md`; `title: "Pattern skins: Case Hardened, Fade and Doppler phases"`; `type: article`; target query: case hardened blue gem; doppler phases; fade percentage; first-hand data: `{{table:cheapest:knives:10}}`; state that the site shows variant prices, not prices of individual patterns; internal links: `/glossary/pattern-index/`, `/glossary/doppler-phase/`, `/glossary/fade-percentage/`, `/glossary/case-hardened-blue-gem/`, `/cs2/knives/`; tool `/cs2/tools/float-ranges/`.
4. Article 29: file `content/articles/charms-explained-prices-and-patterns.md`; `title: "Charms explained: prices and patterns"`; `type: article`; target query: cs2 charms prices; cs2 charms explained; first-hand data: `{{table:most-expensive:charms:20}}`; internal links: `/cs2/charms/`, `/glossary/charm/`, `/glossary/pattern-index/`, `/cs2/updates/`, `/methodology/reference-price/`; tool `/cs2/tools/inventory-value/`.
5. Article 30: file `content/articles/agents-prices-and-how-they-are-obtained.md`; `title: "Agents: prices and how they are obtained"`; `type: article`; target query: cs2 agents prices; how to get agents cs2; first-hand data: `{{table:most-expensive:agents:20}}`; internal links: `/cs2/agents/`, `/glossary/agent/`, `/glossary/patch/`, `/cs2/collections/`, `/methodology/reference-price/`; tool `/cs2/tools/inventory-value/`.
6. For every article: set `working-title` to the full title of its entry in specification section 9.3 when it differs from `title`; copy the matching template (`article.md.template` or `guide.md.template`); `game: cs2` unless the row says `game: all`; `description` 120 to 155 characters without figures; exactly 3 `takeaways`; at least 2 `sources`; first paragraph answers the target query in at most 60 words; 4 to 6 H2 sections phrased as questions, the last content section explaining how the data in the article is produced with a link to the matching methodology page; then `## Sources`.
7. Length: articles 800 to 1,500 words; guides 1,500 to 3,000 words with a table of contents and one numbered step list. Each article has 5 to 8 contextual internal links to data pages and at least 1 tool link, using the links in its row. "Best skins" articles state the ranking metric (reference price within the budget, liquidity score at least 25) and carry `{{as-of}}` beside every table (playbook section 7.5).
8. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
9. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: CNT-066 checks every rendered figure and source before publication; at most 6 articles are published in one month.

**Acceptance.**
- [ ] The five files exist with `status: draft`, 3 takeaways and at least 2 sources each.
- [ ] Each file contains every short code its row names and no short code that `content/README.md` section 4 (or the additions of CNT-008) does not define.
- [ ] Each body is inside its length range and has 5 to 8 data-page links and at least 1 tool link.
- [ ] No typed price, percentage or index value appears outside sourced external facts.
- [ ] Every title is at most 60 characters.

**Out of scope.** Publishing (CNT-066). Articles outside this batch. Study articles of the quarterly study pipeline (their data comes from GRO-045 to GRO-052 and their text is a later CNT task).

### CNT-053 Articles 31 to 35

- Phase: 3
- Size: L
- Model: standard
- Provides: content:articles-batch-31-35
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/best-ak-47-skins-under-10-50-and-100-dollars.md`, `content/articles/best-awp-skins-under-10-50-and-100-dollars.md`, `content/articles/best-m4a4-and-m4a1-s-skins-at-every-budget.md`, `content/articles/do-tournaments-move-sticker-and-capsule-prices.md`, `content/articles/cs2-skins-as-an-investment-what-the-data-shows.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3; `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `docs/08-data-sources-and-compliance.md` sections 9.2 (rules paragraph) and 9.7; `content/README.md`

**Goal.** Drafts of articles 31 to 35 of the specification's list exist. This task is coarser than the single-article tasks: one pull request with five files, each following the same pattern as CNT-031.

**Steps.**
1. Article 31: file `content/articles/best-ak-47-skins-under-10-50-and-100-dollars.md`; `title: "Best AK-47 skins under 10, 50 and 100 dollars"`; `type: article`; target query: best ak-47 skins under 10 dollars; cheap ak-47 skins; first-hand data: `{{table:cheapest-under:ak-47:10:10}}`, `{{table:cheapest-under:ak-47:50:10}}`, `{{table:cheapest-under:ak-47:100:10}}`; internal links: `/cs2/rifles/ak-47/`, `/cs2/items/ak-47-redline/`, `/methodology/liquidity-score/`, `/glossary/wear/`, `/marketplaces/`; tool `/cs2/tools/float-ranges/`.
2. Article 32: file `content/articles/best-awp-skins-under-10-50-and-100-dollars.md`; `title: "Best AWP skins under 10, 50 and 100 dollars"`; `type: article`; target query: best awp skins under 10 dollars; cheap awp skins; first-hand data: `{{table:cheapest-under:awp:10:10}}`, `{{table:cheapest-under:awp:50:10}}`, `{{table:cheapest-under:awp:100:10}}`; internal links: the AWP list page under `/cs2/{category}/awp/` (take the category slug from the specification's URL scheme; if it is not stated, link to `/cs2/` and report), `/methodology/liquidity-score/`, `/glossary/wear/`, `/marketplaces/`, `/cs2/movers/gainers/`; tool `/cs2/tools/float-ranges/`.
3. Article 33: file `content/articles/best-m4a4-and-m4a1-s-skins-at-every-budget.md`; `title: "Best M4A4 and M4A1-S skins at every budget"`; `type: article`; target query: best m4a4 skins; best m4a1-s skins cheap; first-hand data: `{{table:cheapest-under:m4a4:50:10}}`, `{{table:cheapest-under:m4a1-s:50:10}}`; internal links: `/cs2/rifles/`, `/methodology/liquidity-score/`, `/glossary/stattrak/`, `/marketplaces/`, `/cs2/movers/gainers/`; tool `/cs2/tools/float-ranges/`.
4. Article 34: file `content/articles/do-tournaments-move-sticker-and-capsule-prices.md`; `title: "Do tournaments move sticker and capsule prices?"`; `type: article`; target query: major sticker capsule prices; do major stickers go up; first-hand data: `{{table:most-expensive:stickers:10}}`, `{{table:movers:gainers:30d:10}}`; describe only what the site's archive shows since `{{first-observation-date}}`; internal links: `/cs2/stickers/`, `/glossary/sticker-capsule/`, `/cs2/updates/`, `/indexes/cs2-100/`, `/methodology/price-change/`; tool `/cs2/tools/inventory-value/`.
5. Article 35: file `content/articles/cs2-skins-as-an-investment-what-the-data-shows.md`; `title: "CS2 skins as an investment: what the data shows"`; `type: article`; target query: cs2 skins investment; are cs2 skins a good investment; first-hand data: `{{chart:index:cs2-100:all}}`, `{{chart:index:cs2-case-index:all}}`, `{{index-change:cs2-100:1y}}`; internal links: `/indexes/cs2-100/`, `/indexes/cs2-case-index/`, `/indexes/cs2-market-capitalisation/`, `/methodology/index-rules/`, `/statistics/cs2-skin-price-trends/`; tool `/cs2/tools/inventory-value/`. Must contain the risks paragraph of compliance section 9.7 in its own words and end with "This is information, not financial advice.".
6. For every article: set `working-title` to the full title of its entry in specification section 9.3 when it differs from `title`; copy the matching template (`article.md.template` or `guide.md.template`); `game: cs2` unless the row says `game: all`; `description` 120 to 155 characters without figures; exactly 3 `takeaways`; at least 2 `sources`; first paragraph answers the target query in at most 60 words; 4 to 6 H2 sections phrased as questions, the last content section explaining how the data in the article is produced with a link to the matching methodology page; then `## Sources`.
7. Length: articles 800 to 1,500 words; guides 1,500 to 3,000 words with a table of contents and one numbered step list. Each article has 5 to 8 contextual internal links to data pages and at least 1 tool link, using the links in its row. "Best skins" articles state the ranking metric (reference price within the budget, liquidity score at least 25) and carry `{{as-of}}` beside every table (playbook section 7.5).
8. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
9. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: CNT-066 checks every rendered figure and source before publication; at most 6 articles are published in one month.

**Acceptance.**
- [ ] The five files exist with `status: draft`, 3 takeaways and at least 2 sources each.
- [ ] Each file contains every short code its row names and no short code that `content/README.md` section 4 (or the additions of CNT-008) does not define.
- [ ] Each body is inside its length range and has 5 to 8 data-page links and at least 1 tool link.
- [ ] No typed price, percentage or index value appears outside sourced external facts.
- [ ] Every title is at most 60 characters.

**Out of scope.** Publishing (CNT-066). Articles outside this batch. Study articles of the quarterly study pipeline (their data comes from GRO-045 to GRO-052 and their text is a later CNT task).

### CNT-054 Articles 36 to 40

- Phase: 4
- Size: L
- Model: standard
- Provides: content:articles-batch-36-40
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/articles/case-prices-over-time-the-vei-cs2-case-index-explained.md`, `content/articles/how-marketplaces-differ-peer-to-peer-bot-and-order-book.md`, `content/articles/what-is-a-virtual-economy-a-plain-introduction.md`, `content/articles/why-prices-differ-between-marketplaces.md`, `content/articles/how-we-collect-prices-and-what-we-refuse-to-do.md`
- Read first: `docs/02-product-specification.md` sections 3.17, 4, 9.1, 9.2 and 9.3; `docs/03-search-engine-optimisation-playbook.md` sections 7.1, 7.5 and 7.6; `docs/08-data-sources-and-compliance.md` sections 9.2 (rules paragraph) and 9.7; `content/README.md`

**Goal.** Drafts of articles 36 to 40 of the specification's list exist. This task is coarser than the single-article tasks: one pull request with five files, each following the same pattern as CNT-031.

**Steps.**
1. Article 36: file `content/articles/case-prices-over-time-the-vei-cs2-case-index-explained.md`; `title: "Case prices over time: the VEI CS2 Case Index explained"`; `type: article`; target query: cs2 case index; cs2 case prices over time; first-hand data: `{{index-value:cs2-case-index}}`, `{{chart:index:cs2-case-index:all}}`, `{{table:index-constituents:cs2-case-index:10}}`; internal links: `/indexes/cs2-case-index/`, `/methodology/cs2-case-index/`, `/cs2/cases/`, `/statistics/cs2-case-prices/`, `/glossary/case/`; tool `/cs2/tools/case-expected-value/`.
2. Article 37: file `content/articles/how-marketplaces-differ-peer-to-peer-bot-and-order-book.md`; `title: "How marketplaces differ: peer to peer, bot and order book"`; `type: article`; target query: p2p vs bot skin marketplace; types of cs2 marketplaces; first-hand data: `{{table:marketplace-fees}}`; internal links: `/marketplaces/`, `/glossary/peer-to-peer-marketplace/`, `/glossary/buy-order/`, `/methodology/marketplace-fees/`, `/glossary/trade-hold/`; tool `/cs2/tools/profit-calculator/`.
3. Article 38: file `content/articles/what-is-a-virtual-economy-a-plain-introduction.md`; `title: "What is a virtual economy? A plain introduction"`; `type: article`; target query: what is a virtual economy; virtual economy definition; first-hand data: `{{market-capitalisation:cs2}}`, `{{chart:market-capitalisation:cs2:1-year}}`; `game: all`; internal links: `/`, `/indexes/`, `/glossary/virtual-economy/`, `/statistics/cs2-market-size/`, `/about/`; tool `/cs2/tools/inventory-value/`.
4. Article 39: file `content/articles/why-prices-differ-between-marketplaces.md`; `title: "Why prices differ between marketplaces"`; `type: article`; target query: why are skin prices different on different sites; first-hand data: `{{table:marketplace-price-levels}}`, `{{table:marketplace-comparison:ak-47-redline}}`; internal links: `/marketplaces/`, `/methodology/reference-price/`, `/methodology/spread/`, `/glossary/arbitrage/`, `/cs2/items/ak-47-redline/`; tool `/cs2/tools/profit-calculator/`.
5. Article 40: file `content/articles/how-we-collect-prices-and-what-we-refuse-to-do.md`; `title: "How we collect prices, and what we refuse to do"`; `type: article`; target query: virtual economy index data sources; how skin price sites get data; first-hand data: `{{table:data-sources}}` (the short code added by CNT-008), `{{count:marketplaces}}`; `game: all`; internal links: `/methodology/data-sources/`, `/methodology/`, `/about/`, `/legal/affiliate-disclosure/`, `/marketplaces/`; tool `/cs2/tools/steam-fee-calculator/`. Content follows decisions DATA-3, DATA-4, DATA-5 and POS-5 exactly.
6. For every article: set `working-title` to the full title of its entry in specification section 9.3 when it differs from `title`; copy the matching template (`article.md.template` or `guide.md.template`); `game: cs2` unless the row says `game: all`; `description` 120 to 155 characters without figures; exactly 3 `takeaways`; at least 2 `sources`; first paragraph answers the target query in at most 60 words; 4 to 6 H2 sections phrased as questions, the last content section explaining how the data in the article is produced with a link to the matching methodology page; then `## Sources`.
7. Length: articles 800 to 1,500 words; guides 1,500 to 3,000 words with a table of contents and one numbered step list. Each article has 5 to 8 contextual internal links to data pages and at least 1 tool link, using the links in its row. "Best skins" articles state the ranking metric (reference price within the budget, liquidity score at least 25) and carry `{{as-of}}` beside every table (playbook section 7.5).
8. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.
9. Wording rules (binding): no investment advice and never "will rise", "guaranteed", "risk-free", "safe investment" or "returns" as a promise; no pressure wording ("buy now"); no mention of, or link to, gambling, case-opening or skin-betting sites (POS-5); never describe this site, an index or a marketplace as "official", "partner of Valve" or "approved by" (Valve's own published odds may be called official); no abbreviations other than CS2, URL, API and CSV, and write "Counter-Strike 2" in full the first time. Review rule: CNT-066 checks every rendered figure and source before publication; at most 6 articles are published in one month.

**Acceptance.**
- [ ] The five files exist with `status: draft`, 3 takeaways and at least 2 sources each.
- [ ] Each file contains every short code its row names and no short code that `content/README.md` section 4 (or the additions of CNT-008) does not define.
- [ ] Each body is inside its length range and has 5 to 8 data-page links and at least 1 tool link.
- [ ] No typed price, percentage or index value appears outside sourced external facts.
- [ ] Every title is at most 60 characters.

**Out of scope.** Publishing (CNT-066). Articles outside this batch. Study articles of the quarterly study pipeline (their data comes from GRO-045 to GRO-052 and their text is a later CNT task).

### CNT-055 Marketplace profile text: Steam Community Market

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-steam-community-market
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/steam-community-market.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/steam-community-market/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/steam-community-market.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "Steam Community Market: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: steam-community-market`, `marketplace: steam-community-market` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:steam-community-market:seller}}`, `{{fee:steam-community-market:buyer}}`, `{{fee:steam-community-market:deposit}}`, `{{fee:steam-community-market:withdrawal}}` with `{{fee-checked:steam-community-market}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on Steam Community Market? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Valve's own market inside Steam. Type: Steam. Fee facts to state: the exact fee formula of specification section 5.1; proceeds stay in the Steam Wallet and cannot be withdrawn. Note that its prices are shown on the site but excluded from the reference price while its connector setting says so (write this as a rule, not as a current fact).
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/steam-community-market.md` exists with `status: draft`, `marketplace: steam-community-market` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/steam-community-market.md` returns nothing except the two Steam fee rates quoted from specification section 5.1.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/steam-community-market.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-056 Marketplace profile text: Skinport

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-skinport
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/skinport.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/skinport/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/skinport.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "Skinport: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: skinport`, `marketplace: skinport` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:skinport:seller}}`, `{{fee:skinport:buyer}}`, `{{fee:skinport:deposit}}`, `{{fee:skinport:withdrawal}}` with `{{fee-checked:skinport}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on Skinport? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Fee facts from compliance section 2.12 are starting values marked Verify: write none of them as numbers.
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/skinport.md` exists with `status: draft`, `marketplace: skinport` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/skinport.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/skinport.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-057 Marketplace profile text: CSFloat

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-csfloat
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/csfloat.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/csfloat/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/csfloat.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "CSFloat: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: csfloat`, `marketplace: csfloat` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:csfloat:seller}}`, `{{fee:csfloat:buyer}}`, `{{fee:csfloat:deposit}}`, `{{fee:csfloat:withdrawal}}` with `{{fee-checked:csfloat}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on CSFloat? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Fee facts from compliance section 2.12 are starting values marked Verify: write none of them as numbers. Mention the card deposit charge only through `{{fee:csfloat:deposit}}`.
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/csfloat.md` exists with `status: draft`, `marketplace: csfloat` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/csfloat.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/csfloat.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-058 Marketplace profile text: DMarket

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-dmarket
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/dmarket.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/dmarket/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/dmarket.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "DMarket: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: dmarket`, `marketplace: dmarket` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:dmarket:seller}}`, `{{fee:dmarket:buyer}}`, `{{fee:dmarket:deposit}}`, `{{fee:dmarket:withdrawal}}` with `{{fee-checked:dmarket}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on DMarket? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Seller fee varies by item liquidity (compliance section 2.12, Verify): describe the fee as variable and show it only through short codes.
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/dmarket.md` exists with `status: draft`, `marketplace: dmarket` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/dmarket.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/dmarket.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-059 Marketplace profile text: Waxpeer

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-waxpeer
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/waxpeer.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/waxpeer/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/waxpeer.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "Waxpeer: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: waxpeer`, `marketplace: waxpeer` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:waxpeer:seller}}`, `{{fee:waxpeer:buyer}}`, `{{fee:waxpeer:deposit}}`, `{{fee:waxpeer:withdrawal}}` with `{{fee-checked:waxpeer}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on Waxpeer? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: All fees are unknown in compliance section 2.12 (Verify): the fee section consists of short codes and the sentence that unconfirmed fees are shown as "fee not confirmed".
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/waxpeer.md` exists with `status: draft`, `marketplace: waxpeer` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/waxpeer.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/waxpeer.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-060 Marketplace profile text: BitSkins

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-bitskins
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/bitskins.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/bitskins/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/bitskins.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "BitSkins: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: bitskins`, `marketplace: bitskins` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:bitskins:seller}}`, `{{fee:bitskins:buyer}}`, `{{fee:bitskins:deposit}}`, `{{fee:bitskins:withdrawal}}` with `{{fee-checked:bitskins}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on BitSkins? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Fee tiers exist (compliance section 2.12, Verify): describe tiers without numbers.
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/bitskins.md` exists with `status: draft`, `marketplace: bitskins` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/bitskins.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/bitskins.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-061 Marketplace profile text: Market.CSGO

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-market-csgo
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/market-csgo.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/market-csgo/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/market-csgo.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "Market.CSGO: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: market-csgo`, `marketplace: market-csgo` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:market-csgo:seller}}`, `{{fee:market-csgo:buyer}}`, `{{fee:market-csgo:deposit}}`, `{{fee:market-csgo:withdrawal}}` with `{{fee-checked:market-csgo}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on Market.CSGO? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: Architecture section 5.4 marks this source "check sanctions exposure before display": add the front matter comment `# Publication also requires the owner's sanctions check (architecture section 5.4).` under `status`.
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/market-csgo.md` exists with `status: draft`, `marketplace: market-csgo` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/market-csgo.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/market-csgo.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-062 Marketplace profile text: White.market

- Phase: 1
- Size: S
- Model: fast
- Provides: content:marketplace-profile-white-market
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/marketplaces/white-market.md`
- Read first: `docs/02-product-specification.md` sections 3.12 and 9.2 (row Marketplace profile text); `docs/08-data-sources-and-compliance.md` sections 2.12, 5.1, 5.5 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Marketplace profiles); `docs/01-decisions.md` decisions POS-2, POS-5 and MON-5; `content/README.md`

**Goal.** The neutral editorial text for `/marketplaces/white-market/` exists as a draft: facts only, every fee filled by the site and marked for verification, and no recommendation.

**Steps.**
1. Create `content/marketplaces/white-market.md` from `content/_templates/marketplace.md.template`. Front matter: `title: "White.market: fees, prices and review"` (shorten to 60 characters by dropping "and review" if needed), `slug: white-market`, `marketplace: white-market` (must equal the `Marketplaces:<Name>:Slug` configuration value; if the repository's configuration shows another slug, use that one for both fields and the file name and report it), `type: marketplace`, `game: cs2`, `disclosure: none`.
2. Body, 400 to 800 words, with these H2 sections in order: `## What it is` (type of marketplace in the vocabulary of specification section 3.11: Steam, peer to peer, bot or order book; operator company, country and founding year only with a primary source in a `Sources` line, otherwise `[[VERIFY: operator, country, founded]]`); `## Fees` (every fee through `{{fee:white-market:seller}}`, `{{fee:white-market:buyer}}`, `{{fee:white-market:deposit}}`, `{{fee:white-market:withdrawal}}` with `{{fee-checked:white-market}}`, and the sentence "A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'."); `## Payment and cash-out` (methods only with a primary source, otherwise one `[[VERIFY: payment and cash-out methods]]` marker); `## How its prices compare` (one paragraph introducing `{{table:marketplace-price-levels}}` and the price level chart the page draws); `## Things to know` (3 to 5 observable facts, for example whether buy orders exist, whether a trade hold applies to purchases, whether an account is needed to see prices; each either sourced or left out); `## Questions and answers` (3 questions as H3: What does it cost to sell on White.market? How do its prices compare with other marketplaces? Where do the numbers on this page come from?).
3. Notes for this marketplace: All fees are unknown in compliance section 2.12 (Verify).
4. Neutrality rules: no recommendation language ("best", "recommended", "we suggest", "you should", "trusted", "safe", "legit" as our own judgement), no star rating, no comparison verdict, no affiliate link and no `{{marketplace-link}}` in the text (the page template renders the labelled outbound link). Never copy the marketplace's own descriptions or reviews (compliance section 5.5). Never call the marketplace a partner.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `content/marketplaces/white-market.md` exists with `status: draft`, `marketplace: white-market` and the six H2 headings in order.
- [ ] `grep -nE '[0-9]+(\.[0-9]+)? ?(percent|%)' content/marketplaces/white-market.md` returns nothing.
- [ ] `grep -niE 'best|recommend|we suggest|you should|trusted|legit' content/marketplaces/white-market.md` returns nothing.
- [ ] The body is 400 to 800 words.

**Out of scope.** Verifying fees and filling `SourceUrl` and `CheckedOn` (configuration, compliance section 2.12). Marketplace comparison paragraphs for `/marketplaces/{a}-vs-{b}/` (a later CNT task once the 10 launch pairs are chosen from the keyword research). Profiles for marketplaces beyond the eight launch sources.

### CNT-063 Tool page texts for the Phase 1 and Phase 2 tools

- Phase: 1
- Size: M
- Model: fast
- Provides: content:tool-texts-phase-1-and-2
- Depends on: CNT-001, CNT-011
- Locks: none
- Owned paths: `content/tools/profit-calculator.md`, `content/tools/case-expected-value.md`, `content/tools/inventory-value.md`, `content/tools/trade-up-calculator.md`
- Read first: `docs/02-product-specification.md` sections 3.16, 4.1, 5.3, 5.4, 5.5 and 5.6; `docs/08-data-sources-and-compliance.md` sections 9.2 (rules paragraph) and 9.7; `content/README.md`

**Goal.** The explanation text under the profit calculator, the case expected value calculator, the inventory value tool and the trade-up calculator exists as drafts.

**Steps.**
1. Create the four files from `tool.md.template`, following the pattern of `content/tools/steam-fee-calculator.md` (CNT-011). Titles: `CS2 Marketplace Profit Calculator (All Fees Included)`, `CS2 Case Expected Value and Return Calculator`, `CS2 Inventory Value Calculator (Steam)`, `CS2 Trade-Up Calculator: Odds, Float and Profit`. Slugs equal the file names.
2. Each file has `## How it works` (the formulas of the tool's specification section, as written there), `## Worked example` (the worked example of that section with its numbers unchanged and the words "Illustrative example"), `## Questions and answers` (3 or 4 H3 questions answered in 2 to 4 sentences).
3. `profit-calculator.md`: say that fees come from each marketplace's own fee page with the date checked, and that Steam proceeds are wallet balance that cannot be cashed out. `case-expected-value.md`: include the fixed sentence that expected value is a long-run average and most openings return less than the cost; no encouragement to open cases. `inventory-value.md`: the privacy paragraph of section 5.5 (public inventories only; results of visitors who are not signed in are stored 24 hours behind an unguessable link). `trade-up-calculator.md`: the validation rules and both formulas; the two "Verify" items of section 5.6 are written as `[[VERIFY: ...]]` markers.
4. Each file 250 to 500 words, with `related-tools` (2 other tools) and `related-terms` (3 glossary slugs). The exact financial-content disclaimer of compliance section 9.7 is rendered by the page and is not typed here.
5. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] Four files exist with `status: draft` and the three H2 headings.
- [ ] The numbers of each worked example equal the specification section.
- [ ] No fee value of any marketplace is typed.

**Out of scope.** The calculators (workstream TLS). Text for deferred tools (specification section 5.7).

### CNT-064 Release-page templates prepared in advance

- Phase: 1
- Size: M
- Model: standard
- Provides: content:release-templates
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/updates/_templates/`
- Read first: `docs/02-product-specification.md` sections 3.10 and 9.2 (row Update page); `docs/03-search-engine-optimisation-playbook.md` section 7.2; `docs/04-traffic-growth-and-retention-playbook.md` sections 3.5 and 11; `content/README.md`

**Goal.** Five fill-in templates and one procedure sheet exist, so a release page for a new case, collection or game update can be published as a short version within hours and expanded within 48 hours.

**Steps.**
1. Create these files in `content/updates/_templates/` (the underscore folder is never published): `new-case.md.template`, `new-collection-or-armory-rotation.md.template`, `rule-change.md.template`, `sticker-capsule-event.md.template`, `steam-sale.md.template`.
2. Every template has the complete `update` front matter of `content/_templates/update.md.template` with placeholders in capitals (`UPDATE-NAME`, `UPDATE-SLUG`, `RELEASE-DATE`), `status: draft`, `takeaways` with three placeholder strings, `sources` with two placeholder entries (the first is always the official Counter-Strike 2 update post).
3. Body modules in the order of specification section 3.10, each as an H2 with an instruction comment `<!-- ... -->` saying what to write and how long: `## Summary` (3 bullets; 100 to 200 words, written by the reviewer on the day); `## What was added` (the line `{{table:since-update:UPDATE-SLUG:60}}` alone; it shows "Price pending" until 2 marketplaces list an item); `## Market effect` (`{{index-change:cs2-100:24h}}`, `{{chart:index:cs2-100:30-days}}` and one sentence per index); `## What changed` (plain explanation, 300 to 800 words in the expanded version); `## Related` (links to the case or collection page and `/cs2/cases/`); `## Sources`.
4. Template differences: `new-case` adds `{{case-price:CASE-SLUG}}` and, in a comment, the rule that `{{case-expected-value:CASE-SLUG}}` is added only once 48 hours of data exist; `rule-change` is the update-impact template of growth playbook section 11 (index before and after, most affected items via `{{table:movers:losers:24h:10}}`, timeline, plain explanation); `sticker-capsule-event` adds `{{table:most-expensive:stickers:20}}` and a sale-end date placeholder; `steam-sale` describes index and volume during the sale using charts only.
5. Create `content/updates/_templates/README.md`: the release-day procedure for the text, as a numbered list: copy the template to `content/updates/<slug>.md`; fill names, counts and the release date from the catalogue and the official post only; publish the short version (summary plus tables) within 6 hours of the release; expand within 48 hours; update the summary at 24 hours and at 7 days with first price data through short codes; never state a price by hand; reviewer and `reviewed` are mandatory before `status: published`.
6. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out.

**Acceptance.**
- [ ] `ls content/updates/_templates/` shows the five `.md.template` files and `README.md`.
- [ ] Every template contains the six H2 modules in order and no typed price or percentage.
- [ ] No file in the folder ends in `.md` except `README.md`.

**Out of scope.** Writing a real release page (done on the day by a reviewer, or by a later CNT task per release). The detection job and the draft generator (workstreams ING and SEO). Distribution posts (GRO-012).

### CNT-065 Statistics page texts for the five launch topics

- Phase: 2
- Size: M
- Model: standard
- Provides: content:statistics-texts
- Depends on: CNT-001
- Locks: none
- Owned paths: `content/statistics/cs2-market-size.md`, `content/statistics/cs2-case-prices.md`, `content/statistics/most-expensive-cs2-skins.md`, `content/statistics/cs2-marketplace-fees.md`, `content/statistics/cs2-skin-price-trends.md`
- Read first: `docs/02-product-specification.md` sections 3.15, 4 and 9.1; `docs/03-search-engine-optimisation-playbook.md` section 7.1 (row Statistics); `docs/08-data-sources-and-compliance.md` section 9.7; `content/README.md`

**Goal.** The hand-written text of the five citation-ready statistics pages exists as drafts; every figure is a short code so the pages refresh daily without edits.

**Steps.**
1. Create the five files from `content/_templates/statistics.md.template` with `type: statistics`, `game: cs2`, `slug` equal to the file name, and titles `CS2 Market Size`, `CS2 Case Prices`, `Most Expensive CS2 Skins`, `CS2 Marketplace Fees`, `CS2 Skin Price Trends` (the page template adds "Statistics" and the date). `description` is hand-written, 120 to 155 characters, and names the two kinds of figure the page gives without typing their values. `sources` has at least 2 entries: `/methodology/` pages count as the first, the second is the data sources page.
2. `## Key figures`: 5 to 8 sentences per page, each quotable alone, each built as "As of `{{as-of}}`, <statement with one `{{statistic:<figure-key>}}`>." Figure keys follow the pattern `<topic-slug>.<name>` in lower case with hyphens, for example `cs2-market-size.listed-capitalisation`, `cs2-market-size.change-30-days`, `cs2-case-prices.median-case-price`, `cs2-case-prices.cases-tracked`, `most-expensive-cs2-skins.top-price`, `cs2-marketplace-fees.lowest-seller-fee`, `cs2-skin-price-trends.cs2-100-change-1-year`. List every key used, with its exact definition in one line, in a YAML front matter list `figures` (key and definition), so the statistics read model can be built from it.
3. `## Chart`: one block short code per page: market size `{{chart:market-capitalisation:cs2:1-year}}`; case prices `{{chart:index:cs2-case-index:1-year}}`; most expensive: none, write the sentence introducing the ranking instead; fees: none; price trends `{{chart:index:cs2-100:1-year}}`.
4. `## Ranking`: one table short code per page: `{{table:capitalisation-by-category}}`; `{{table:case-prices:all}}`; `{{table:most-expensive:all:25}}`; `{{table:marketplace-fees}}`; `{{table:movers:gainers:30d:25}}`.
5. `## Method and limits`: 100 to 200 words per page: what is measured, since `{{first-observation-date}}`, known limits (listed supply, double counting, low-confidence prices excluded), and links to the methodology pages concerned.
6. Front matter: `status: draft`, `machine-assisted: true`, `author: editorial-team`, `reviewer:` and `reviewed:` left empty. Only CNT-066 (content quality review) sets `status: published`. Price rule: never type a price, percentage change, index value, fee, count or other figure the site holds. Write the data short code from `content/README.md` section 4 instead; the page fills it from the site's own data at build time. A figure the site cannot hold (an external statistic, a date of a game update) is written with its date and listed in `sources`. Never invent a figure; when no source exists, leave the sentence out. The page renders the "Cite this page" box and the disclaimer of compliance section 9.7; do not type them.

**Acceptance.**
- [ ] Five files exist with `status: draft`, a `figures` list of 5 to 8 entries and the four H2 headings.
- [ ] Every `{{statistic:...}}` key in a body appears in that file's `figures` list and the reverse.
- [ ] `grep -nE '\$[0-9]' content/statistics/*.md` returns nothing.

**Out of scope.** The statistics read model and page (workstreams DAT and WEB); record in the completion note that `read-model:StatisticsQuery` must supply the listed figure keys. Study articles.

### CNT-066 Content quality review (recurring task definition)

- Phase: 1
- Size: M
- Model: senior
- Provides: content:quality-review
- Depends on: CNT-001, milestone:prices-flowing, milestone:production-live
- Locks: none
- Owned paths: `content/_reviews/`, `content/` (only the front matter fields `status`, `reviewer`, `reviewed`, `published`, `updated` and corrections inside files whose writing task has a completion note in `docs/tasks/done/`)
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 7.5 and 7.6; `docs/02-product-specification.md` sections 9.1 and 9.2; `docs/08-data-sources-and-compliance.md` sections 5.1, 5.5, 9.1, 9.2 and 9.7; `content/README.md`

**Goal.** A senior model reviews every draft content file against the site's own data and the rules, corrects it, and publishes it or sends it back. This task is run again whenever drafts are waiting (at least weekly); each run is one pull request.

**Steps.**
1. List the files to review: `grep -rl '^status: draft' content --include='*.md'`, excluding paths with a segment that starts with an underscore, excluding `content/press/` (workstream GRO), excluding `content/legal/`, `content/pages/`, `content/authors/` and `content/methodology/data-sources.md` (published by CNT-009), and excluding files whose writing task has no completion note yet.
2. For each file check, in this order: (a) front matter complete and valid against `content/README.md` section 2; (b) length and structure against specification section 9.2; (c) every short code is defined in `content/README.md` section 4 and renders a value on a local run of the site against a copy of the production database or, failing that, the sample data (`dotnet run --project site/src/VirtualEconomyIndex.Web`; there is no staging site, MIN-3; a short code that renders "No data" blocks publication); (d) every rendered figure is plausible against the page it links to, and every external fact matches its source; (e) no typed price, percentage or index value outside sourced facts and illustrative examples; (f) the wording bans (investment promises, pressure wording, gambling links, "official", recommendation language on marketplace profiles); (g) link counts and that every internal link resolves on staging; (h) an article passes the topic rule of playbook section 7.5; (i) every `[[VERIFY: ...]]` marker is resolved with a primary source, or the sentence is removed.
3. Correct what can be corrected inside the file. If a file needs rewriting, leave it as `status: draft` and describe the fault in the review log.
4. For each passing file set `reviewer` (the slug of the human or senior-model reviewer page under `content/authors/`; it must differ from `author`), `reviewed` and `published` to today's date and `status: published`. Publish at most 6 files of type `article` or `guide` per calendar month (count the `published` dates already in `content/articles/`); keep the rest as drafts for the next run, in the priority order of specification section 9.3.
5. Write the review log `content/_reviews/<YYYY-MM-DD>.md`: one table row per file reviewed with result (published, corrected and published, returned), the checks that failed and the numbers that were compared.
6. First run only: add `docs/tasks/done/CNT-066.md`. Later runs add only the review log.

**Acceptance.**
- [ ] A review log for the run date exists and lists every draft file found in step 1.
- [ ] Every file set to `status: published` in the run has `reviewer` and `reviewed` filled and `reviewer` differs from `author`.
- [ ] No more than 6 files under `content/articles/` carry a `published` date in the same calendar month.
- [ ] No published file contains `[[VERIFY:` or `[[OWNER:`.

**Out of scope.** Writing new pages. Reviewing legal pages (CNT-009 with `owner:legal-review`) or press files (GRO). Changing formulas or thresholds in methodology pages (report a suspected error instead). Translations.
