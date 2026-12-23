# WEB: Pages

## Purpose

This file holds every task of workstream WEB: the public Razor Pages of `docs/02-product-specification.md` section 3 (except tool pages, which are in `docs/tasks/TLS-tools.md`, and account pages, which belong to workstream ACC), the Markdown content pipeline that renders the files of `/content/` (front matter, Markdown, data short codes, content documents), `contract:IItemImageUrlProvider`, and the small JSON endpoints that pages need and no other workstream builds (`/data/exchange-rates.json`, the chart series endpoint, `/search/suggestions.json`, the visit beacon).

A page task wires existing parts together: a read model from workstream DAT, components from workstream DES and search plumbing from workstream SEO. A page task writes no SQL, no CSS, no client script and no pattern string for a title.

Order of work: `WEB-001` to `WEB-007` are the content pipeline and shared page support (mostly serial). `WEB-008` to `WEB-012` are the first static pages (phase 1); the phase 0 pages are `WEB-020` (item page) and `WEB-058` (owner status). Everything from `WEB-013` on runs in parallel once its dependencies are done; a large page is cut into a shell task and section tasks with disjoint folders (convention W11).

## Owned paths

All paths are under `site/src/VirtualEconomyIndex.Web/` unless they start with `site/tests/`. Every task owns exactly the folders its "Owned paths" field lists.

| Path | Use |
|---|---|
| `Pages/<Area>/<Folder>/` | Razor pages, page models, section classes and partials. `<Area>` is a folder of `docs/06-architecture.md` section 3.1 (`Home`, `Games`, `ItemLists`, `Items`, `Containers`, `Collections`, `Movers`, `Updates`, `Marketplaces`, `Indexes`, `Statistics`, `Learn`, `Glossary`, `Methodology`, `Company`, `Legal`, `AllItems`, `Search`, and `Owner` for `Owner/Status/` only, `WEB-058`); `<Folder>` is one task's part of the area |
| `Pages/Support/`, `Pages/EditorialSupport/`, `Pages/EditorialBlocks/<Folder>/`, `Pages/PageActions/<Folder>/` | Shared page support (`WEB-007`), shared editorial partials (`WEB-004`), the partials of block short codes (`WEB-047`, `WEB-048`) and hosted sections that serve several page types (`WEB-055`, `WEB-056`) |
| `Features/Content/<Folder>/` | Content pipeline (`WEB-001` to `WEB-004`) and short code resolvers (`WEB-046` to `WEB-049`) |
| `Features/Images/`, `Features/PublicData/<Folder>/`, `Features/VisitMeasurement/`, `Features/Analytics/` | Image address contract, JSON endpoints, visit beacon, first-party page-view counter (`WEB-057`) |
| `Resources/Pages/<Area>/<Folder>/`, `Resources/Features/<Folder>/` | Interface text, one `.resx` per page, section or resolver at the mirrored path |
| `Configuration/Web.<Name>.json` | One configuration fragment per task that needs one, named in the task |
| `site/tests/VirtualEconomyIndex.Web.Tests/Pages/<Area>/<Folder>/`, `.../Features/<Folder>/` | Unit and integration tests |
| `site/tests/VirtualEconomyIndex.EndToEnd/<Area>/<Folder>/` | Playwright tests |

Never edited by a WEB task: `Program.cs`, `appsettings.json`, the existing files of `Pages/Shared/` (the layout and every partial in it), `Styles/`, `Components/`, `wwwroot/` (the two named files of `WEB-052`, one script and one `Pages/Shared/BodyEnd/` partial, are the only exceptions), `Seo/`, `Resources/Shared.resx`, anything under `VirtualEconomyIndex.Data` or `VirtualEconomyIndex.Domain`.

## Choices made where the documents disagree or are silent

These are binding for WEB tasks and are repeated in the planning hand-back.

| Topic | Documents | Choice used in this file |
|---|---|---|
| Title, meta description and H1 patterns | Product specification section 3 and playbook 3.2 differ on almost every page type | Playbook 3.2, as the specification itself says. The specification's pattern is used only for page types the playbook has no row for (case list, marketplace list, index list, pricing, company pages) |
| `Product` structured data on item pages | SEO-4 says variant pages only; specification 3.4 and playbook 5.1 say item pages too | SEO-4. A multi-variant item page emits `WebPage` only. An item with exactly one variant is one product on one page, so its item page emits `Product` |
| Order of the comparison table | PROD-1: total buyer price. The specification and design system 4.3 say the same | The read model already returns that order and pages never re-sort it |
| Section order on item and case pages | Specification 3.4 and 3.6, playbook 3.3 and wireframe 11.1 give three different orders | The specification's order, with the playbook's H2 texts |
| Generated prose | Specification asks for 80 to 200 words of description and list prose; playbook 3.4 allows only the "Data summary" sentences | Playbook 3.4: only sentences from the `seo:descriptive-text-...` capabilities |
| Advertising slots per page type | Specification per-page lines, monetisation plan 3.3 | Monetisation plan 3.3 (the specification says so in section 2.5). Where that table has no row for a page, the specification's line applies. Methodology pages therefore carry slots although specification 3.19 says none |
| Index slugs | Specification 3.14 (`cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`); the data model and the sample data use the same slugs | Pages take slugs from the read models and never hard-code one; a slug a page must name comes from its configuration fragment |
| Read-model capability names | README example and DAT task list write `read-model:<Name>Query`; some files write `read-model:<Name>` | `read-model:<Name>Query`, with `<Name>` from `docs/07-data-model.md` section 7 |
| Updates list | The URL scheme lists only `/cs2/updates/{slug}/`; breadcrumbs mirror the URL hierarchy and `updates` is a reserved segment | `WEB-033` adds the hub `/cs2/updates/` (cohort 0) |
| Markdown and YAML libraries | No document names one | Markdig and YamlDotNet, added once by `WEB-001` under the `packages` lock |
| Content root | The architecture names the key `Content:Directory` (default `content`, relative to the content root) for the job, and no key for pages | `Content:RootDirectory` (`WEB-004`), with the same default |
| Outbound marketplace links | Monetisation plan 5.2 rule 1; `MON-006` | Convention W17: every marketplace link comes from `IOutboundMarketplaceLinkBuilder`; no page writes `/go/`, a `rel` value or an affiliate label itself |
| Pricing page phase | Specification 3.21 places `/pricing/` in Phase 3; `VAL-012` (Phase 1) depends on `page:pricing`; `MON-031` (Phase 3) asks the page to depend on `feature:pricing-plans` | Two tasks: the shell `WEB-053` in Phase 1 provides `page:pricing`; the plans section `WEB-054` in Phase 3 depends on `feature:pricing-plans` |
| Capability name of the movers page | `SEO-035` writes `page:cs2-movers`; the VAL task file writes `page:movers` | `page:cs2-movers`; the VAL file needs the correction |
| Watch button on index pages | Specification 3.14 lists it; `component:WatchButton` takes an item identifier only | `WEB-055` renders a plain link to `/account/watchlist/add/?index=` on index pages |
| Fields a read model lacks | For example `ItemList` has no 24 hour change, volume or exterior filter that specification 3.3 lists | Convention W10 |
| Footer column heading | Design system 3.3 names the column "Counter-Strike 2"; the footer component takes the heading from the entry whose path is the column's parent path | The header entry "Items" (`/cs2/`) is that entry; changing the label is a DES follow-up |

## Conventions for every WEB task

Every task lists this section under "Read first" and states only what is specific to it.

**W1. Files.** A page is `Pages/<Area>/<Folder>/<PageName>.cshtml` plus `<PageName>.cshtml.cs` (class `<PageName>Model`), namespace `VirtualEconomyIndex.Web.Pages.<Area>.<Folder>`, one public type per file. The route is always written in the `@page` directive, exactly as the task gives it. Services of the folder are registered in `<Folder>ServiceCollectionExtensions.cs` (`Add<Area><Folder>`) and `<Folder>Module.cs` (an `IFeatureModule`, `docs/06-architecture.md` section 2.3). Options are bound from the task's configuration fragment with `ValidateDataAnnotations().ValidateOnStart()`; no number or slug is a constant in code (TECH-13). Text is in `Resources/Pages/<Area>/<Folder>/<PageName>.resx` and read through `IStringLocalizer<T>`; no literal interface text in `.cshtml` (TECH-12). No abbreviated identifiers (TECH-14).

**W2. Page model.** It inherits `PublicPageModel` (or `EditorialPageModel` from `WEB-004`), receives only query interfaces `I<Name>Query` (`docs/07-data-model.md` section 7), services of workstreams SEO and DES and `IStringLocalizer<T>`, and never the database context. `OnGetAsync` returns `NotFound()` when the read model is `null`. It fills `Metadata`: `Title`, `Description`, `CanonicalPath`, `IndexState`, `Breadcrumb` (Home first, last entry with a `null` path; an item's trail goes through its category and weapon lists, playbook 6.3), `CacheTags`, `ContentModifiedAtUtc`, `StructuredData` and `OpenGraph`. It calls `this.SetPageType(WebPageTypes.<Name>)` and, on a game page, `this.SetGame(gameSlug, gameIdentifier)` (both from `WEB-007`). The view's data is the immutable read model; views contain no `@inject` of data services.

**W3. Index state (SEO-2).** A programmatic page sets `Metadata.IndexState` from its read model, or from `IPageIndexStateResolver.ResolveAsync(path)` when the read model carries none. `Hidden` becomes status 404 and `NoIndex` becomes `noindex, follow` through `seo:index-state-filter`; the page writes no robots text itself. Hubs and hand-written pages (cohort 0) set `IndexState.Indexable`; a content file with `status: draft` is a 404 (`WEB-004`). A link to a `Hidden` page is never rendered: read models return only linkable rows, and a page never builds a path the read model did not supply, except the fixed hub paths of decisions section 5.

**W4. Title, description, H1, alternative text.** They come from the helper of `seo:title-patterns` for the page type the task names (playbook 3.2 and 3.5; the task `SEO-025` in `docs/tasks/SEO-search-plumbing.md` states the type names). No pattern string lives in a page folder. Page 2 and later get the ` - Page {n}` suffix from the same helper. The H1 is the only `h1`; H2 texts are those of playbook 3.3, held in the page's `.resx`.

**W5. Caching.** The page model carries `[OutputCache(PolicyName = OutputCachePolicyNames.<Policy>)]` with the policy and cache tags of the table below (`docs/06-architecture.md` section 3.3). `Cache-Control`, `ETag` and `Last-Modified` come from `seo:cache-headers`. A public page never sets a cookie, never contains a POST form and never varies by visitor (HOST-2): watch state, sign-in state, theme and currency are applied by scripts of other workstreams.

**W6. Query parameters (URL-4, playbook 4.4).** Allowed parameters are `page`, `sort`, `direction`, `columns`, `window`, `range`, `utm_*` and the filters the task names. The page number comes from `PageNumberParser.TryParse` (failure is a 404), the canonical from `ICanonicalPathBuilder.Build`, the pagination from `PaginationWindow.Create` (`null` is a 404), links from `QueryStringWriter.Write`. A known parameter with a value outside its allowed set, and a filter combination with no rows, is a 404. Unknown parameters are ignored. Internal links carry no parameter except `page`; sort, filter, window and range controls are GET forms or links with `rel="nofollow"`.

**W7. Markup.** Components are used only through `<vc:...>` and the tag helpers of `docs/09-interface-design-system.md` section 4, with the exact names in the task's dependencies. Page views use the skeleton classes of design system section 3.4 (`page-header`, `page-section`, `statistic-grid`) and Tailwind utilities for layout only; a task creates no CSS and no script and copies no component markup. Every price is a `component:PriceDisplay` (or a cell the component renders) with source and observation time (DATA-3). Every derived number has its "How we calculate this" link (`MethodologyUrl` of the component, target `/methodology/{metric}/`). Formats are those of product specification section 2.2, produced by the components and `IDisplayFormatter`. Every image comes from `<item-image>`; alternative text follows playbook 3.5. Anchor text follows playbook 6.4.

**W8. Advertising slots (MON-4, MON-7).** The layout places `Leaderboard` and `Anchor`. A page places only the slots the table below gives its page type, with `<partial name="_AdvertisingSlot" model="AdvertisingSlotName.<Name>" />`: `Rail` first inside `@section Rail { }`, `InContent` between the two sections the task names, `AfterContent` after the last section. Never inside a table, a chart, or between the H1 and its headline value. A page type marked "none" calls `this.HideAdvertising()`. The partial renders nothing while the slot is disabled, so no page tests for an enabled slot.

**W9. Freshness, stale and empty states.** Product specification sections 2.3 and 2.4 apply to every page. Programmatic pages show the partial `~/Pages/Support/_DataUpdatedLine.cshtml` under the H1, given the same instant as `Metadata.ContentModifiedAtUtc` (playbook 3.1). When there is no current price: headline "Last known price, {date}", change badges show the missing value, the call to action becomes "View price history" (a link to `#chart`), and `Product` data is omitted. A section whose data is entirely missing is omitted; a table with no rows is a `component:EmptyState` with one sentence and a link to the parent list.

**W10. The read model is the limit.** Render every field the cited catalogue entry lists when the read model has it. When the read model lacks a field, filter or sort key, omit that column, tile or control; never compute it in the page, never add a query, and list each omission in the completion note under "Follow-up needed". At most 8 SQL statements run for an uncached page (`docs/06-architecture.md` section 3.2), so a page calls at most the queries its task names.

**W11. Split pages.** A shell task defines a context record and renders further sections through the section host of `WEB-007`: each section task adds one class implementing `IPageSection<TContext>` (`Order` is the specification's section number times 100), one partial and one `.resx` in its own folder, and registers the class in its own module. A section task never edits the shell. `BuildModelAsync` returns `null` to omit the section.

**W12. Tests.** Every page task writes: (a) unit tests of the page model and of each section class with fake queries and `FakeTimeProvider` in `site/tests/VirtualEconomyIndex.Web.Tests/Pages/<Area>/<Folder>/`: found, not found, each index state, each query parameter rule, the stale and empty states; (b) one integration test class there with `[Trait("Category", "Integration")]`, `WebApplicationFactory` and the `DatabaseFixture` sample data, calling `PublicPageAssertions.AssertPublicPage` (`WEB-007`) for the path the task names; (c) one Playwright class in `site/tests/VirtualEconomyIndex.EndToEnd/<Area>/<Folder>/` with `[Trait("Category", "EndToEnd")]` that calls `PageSmoke.RunAsync` (`WEB-007`, JavaScript on and off) and asserts what the task's "end-to-end" step lists. A section task adds its assertions in its own test class against the shell's path.

**W13. Navigation and sitemap.** Navigation entries of the table below are registered by an `INavigationEntryProvider` in the task's folder. Hubs and hand-written pages are added to the sitemap by a `StaticSitemapPathSource` (`WEB-007`, feeding `seo:sitemap-static`) in the task's folder; programmatic and content pages reach the sitemap through `page_index_states` and need nothing.

**W14. Stop rule.** If a type a step names is missing or has another shape, if a step seems to need a file outside the owned paths, or if a read model cannot supply what a step requires, stop, change nothing outside the owned paths, and report under "Follow-up needed".

**W15. Text written in a task.** Interface text and fixed introductions written into a `.resx` contain no figure the site holds (use placeholders filled from the read model), give no advice to buy or sell, and name no gambling, case-opening or skin-betting site (POS-5). The pull request lists every sentence longer than 15 words for the owner's approval (PROD-7).

**W16. Validation slots.** Where a task names a validation slot it writes `<vc:validation-slot name="{slot name}" />` (`component:ValidationSlot`, task `VAL-005`) at that position and nothing else: an empty slot renders nothing, and the page never reads experiment configuration. Slot names used by WEB: `hero-headline` (`WEB-015`, `WEB-017`), `hub-footer` (`WEB-017`), `item-page-after-comparison` and `item-page-sidebar` (`WEB-020`), `movers-page-footer` (`WEB-032`), `index-page-footer` (`WEB-040`), `pricing-plans` (`WEB-053`).

**W17. Marketplace links.** Every link that leaves the site for a marketplace is built by `IOutboundMarketplaceLinkBuilder.Build(marketplaceSlug, itemSlug, variantSlug, placement)` (`contract:IOutboundMarketplaceLinkBuilder`, task `MON-006`): the page uses the returned `Url` and `Rel` unchanged and shows `LabelText` next to the link when it is not `null`. The `AffiliatePlacement` value is the one the task names (`ComparisonTable`, `ItemSummary`, `MarketplaceProfile`). `<affiliate-disclosure />` (`feature:affiliate-disclosure`) is placed directly above every marketplace comparison table. Affiliate status never changes order, wording or emphasis (MON-5).

### Page types, cache policies and slots

`WebPageTypes` (created by `WEB-007`) has one constant per row; the value equals the name.

| Page type | Output cache policy | Cache tags | Slots placed by the page |
|---|---|---|---|
| `Home` | `Home` | `home`, `prices:all` | `InContent`, `AfterContent` |
| `GameHub` | `GameHub` | `game:{gameIdentifier}`, `prices:{gameIdentifier}` | `InContent`, `AfterContent` |
| `ItemList`, `ContainerList`, `CollectionList`, `Movers`, `AllItems` | `ItemList` | `prices:{gameIdentifier}`, `catalogue:{gameIdentifier}` | `Rail`, `AfterContent` (`AllItems`: none placed) |
| `Item`, `Variant`, `Case` | `ItemPage` | `item:{itemIdentifier}`, `prices:{gameIdentifier}` | `InContent` twice, `Rail`, `AfterContent` |
| `Collection` | `ItemPage` | `prices:{gameIdentifier}`, `catalogue:{gameIdentifier}` | `InContent` twice, `Rail`, `AfterContent` |
| `MarketplaceList` | `Marketplace` | `prices:all` | `InContent` |
| `MarketplaceProfile`, `MarketplaceComparison` | `Marketplace` | `marketplace:{marketplaceIdentifier}` (both identifiers on a comparison) | `InContent`, `Rail`, `AfterContent` |
| `IndexList` | `Index` | one `index:{indexIdentifier}` per row | none placed |
| `Index` | `Index` | `index:{indexIdentifier}` | `InContent`, `Rail`, `AfterContent` |
| `Statistics` | `Editorial` | `content`, `prices:all` | `InContent`, `Rail`, `AfterContent` |
| `Release` | `Update` | `content`, `prices:{gameIdentifier}` | `InContent` twice, `Rail`, `AfterContent` |
| `Article`, `Glossary`, `Methodology` | `Editorial` | `content` | `InContent` twice (inside the body, `WEB-004`), `AfterContent`; `Rail` only where the task says |
| `EditorialHub` (learn, glossary, methodology and updates hubs), `Author` | `Editorial` | `content` | none placed |
| `Company`, `Legal`, `Pricing` | `Editorial` | `content` | none: `HideAdvertising()` |
| `SearchResults` | no attribute (`private, no-store`) | none | `Rail`, `AfterContent` |

### Plumbing used by pages

| Need | Type and capability |
|---|---|
| Metadata and base class | `PublicPageModel`, `PageMetadata`, `BreadcrumbEntry` (`contract:PublicPageModel`, `contract:PageMetadata`) |
| Head, canonical, robots | rendered by the layout from `Metadata` (`seo:head-meta`, `seo:canonical`) |
| Index state | `IPageIndexStateResolver` (`seo:index-state-filter`) |
| Query parameters | `PageNumberParser`, `ICanonicalPathBuilder`, `PaginationWindow`, `QueryStringWriter` (`seo:query-parameters`) |
| Cache | `OutputCachePolicyNames` (`seo:output-cache-policies`), `ICacheControlHeaderBuilder` (`seo:cache-headers`) |
| Structured data | `IWebPageNodeBuilder` (`seo:structured-data-core`), `IOrganizationNodeBuilder`, `IProductNodeBuilder` with `ProductFacts` (`seo:structured-data-item`), `ICaseNodeBuilder`, `IItemListNodeBuilder`, `IDatasetNodeBuilder`, `IArticleNodeBuilder`, `IDefinedTermNodeBuilder`, `IProfilePageNodeBuilder`; a page adds the returned nodes to `Metadata.StructuredData` and never writes JSON-LD or a breadcrumb node itself |
| Patterns, sentences, link modules | the helpers of `seo:title-patterns`, `seo:descriptive-text-item`, `seo:descriptive-text-case`, `seo:descriptive-text-group`, `seo:link-modules` (tasks `SEO-025` to `SEO-029`) |
| Layout hooks | `LayoutViewDataKeys`, `<require-script>`, `@section Rail`, `_AdvertisingSlot` (`milestone:design-foundation`, `component:AdvertisingSlot`) |
| Formatting | `IDisplayFormatter` (`milestone:design-foundation`) |
| Marketplace links and experiments | `IOutboundMarketplaceLinkBuilder`, `<affiliate-disclosure />`, `<paying-marketplace-list />`, `<featured-marketplace>` (workstream MON); `<vc:validation-slot>` (workstream VAL) |
| Discovery | `IFeatureModule`, `IEndpointModule`, `INavigationEntryProvider`, `IStaticSitemapPathSource` (`milestone:skeleton`, `seo:sitemap-static`) |

### Navigation entries

| Task | Entries (`NavigationArea`, label, path, order, parent path) |
|---|---|
| `WEB-017` | `Header` "Items" `/cs2/` 10; one `HeaderGameMenu` entry per game of `IGameListQuery`; `Footer` one entry per category of the hub, parent `/cs2/` |
| `WEB-026` | `Header` "Cases" `/cs2/cases/` 20; `Footer` "Cases", parent `/cs2/` |
| `WEB-030`, `WEB-032` | `Footer` "Collections", "Price gainers", "Price losers", parent `/cs2/` |
| `WEB-035` | `Header` "Marketplaces" `/marketplaces/` 30; `Footer` "Marketplaces", parent `/indexes/` |
| `WEB-039` | `Header` "Indexes" `/indexes/` 40; `Footer` "Indexes", parent `/indexes/` |
| `WEB-012`, `WEB-050` | `Footer` "Methodology", "Statistics", parent `/indexes/` |
| `WEB-041` | `Header` "Learn" `/learn/` 60; `Footer` "Articles", parent `/learn/` |
| `WEB-042` | `Footer` "Glossary", parent `/learn/` |
| `WEB-010` | `Footer` "Company" `/about/` 70 (the column heading, no parent); `Footer` "About", "Contact", parent `/about/` |
| `WEB-051`, `WEB-053` | `Footer` "Press", "Pricing", parent `/about/` |

The header entry "Tools" (order 50) belongs to `TLS-006`.

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| WEB-001 | Content front matter model, parser and validator | 1 | `feature:content-front-matter` |
| WEB-002 | Markdown renderer | 1 | `feature:content-markdown` |
| WEB-003 | Short code engine | 1 | `feature:content-short-codes` |
| WEB-004 | Content documents and the editorial page base | 1 | `feature:content-documents` |
| WEB-005 | Content validation tests | 1 | `feature:content-validation` |
| WEB-006 | Item image address provider | 0 | `contract:IItemImageUrlProvider` |
| WEB-007 | Shared page support: page types, section host, test helpers | 0 | `contract:IPageSection`, `contract:WebPageTypes` |
| WEB-008 | Home page shell (static version) | 1 | `page:home` |
| WEB-009 | Legal pages | 1 | `page:legal` |
| WEB-010 | About and contact pages | 1 | `page:about`, `page:contact` |
| WEB-011 | Author pages | 1 | `page:author` |
| WEB-012 | Methodology hub and metric pages | 1 | `page:methodology-hub`, `page:methodology` |
| WEB-013 | Exchange rates endpoint for the currency selector | 1 | `feature:exchange-rates-endpoint` |
| WEB-014 | Chart series endpoint for the interactive chart | 1 | `feature:chart-series-endpoint` |
| WEB-015 | Home page: statistics bar, index chart, movers and index cards | 1 | `feature:home-market-overview` |
| WEB-016 | Home page: top items table | 1 | `feature:home-top-items` |
| WEB-017 | Game hub shell: tiles, index chart, category cards, introduction | 1 | `page:cs2-game-hub` |
| WEB-018 | Game hub sections: movers, top items, cases, releases, tools, guides | 1 | `feature:game-hub-sections` |
| WEB-019 | Item list pages by category and by weapon | 1 | `page:cs2-item-list` |
| WEB-020 | Item page shell: header, headline, variant selector, marketplace comparison | 0 | `page:cs2-item` |
| WEB-021 | Item page: price history and statistic tiles | 1 | `feature:item-page-price-history` |
| WEB-022 | Item page: wear range, contained in, index membership, tools | 1 | `feature:item-page-provenance` |
| WEB-023 | Item page: related items, data summary, methodology links | 1 | `feature:item-page-related` |
| WEB-024 | Variant page | 1 | `page:cs2-variant` |
| WEB-025 | Sticker, agent and charm class pages | 1 | `page:cs2-stickers`, `page:cs2-agents`, `page:cs2-charms` |
| WEB-026 | Case list page | 1 | `page:cs2-case-list` |
| WEB-027 | Case page shell: header, headline, marketplace comparison | 1 | `page:cs2-case` |
| WEB-028 | Case page: expected value panel and contents table | 1 | `feature:case-page-contents` |
| WEB-029 | Case page: price chart, tiles, value chart, facts, related cases | 1 | `feature:case-page-history` |
| WEB-030 | Collection list page | 1 | `page:cs2-collection-list` |
| WEB-031 | Collection page | 1 | `page:cs2-collection` |
| WEB-032 | Movers pages: gainers and losers | 1 | `page:cs2-movers` |
| WEB-033 | Updates list page | 1 | `page:cs2-update-list` |
| WEB-034 | Update and release page | 1 | `page:cs2-update` |
| WEB-035 | Marketplace list page | 1 | `page:marketplace-list` |
| WEB-036 | Marketplace profile shell: tiles, fee table, price level | 1 | `page:marketplace-profile` |
| WEB-037 | Marketplace profile sections: cheapest items, review, comparisons | 1 | `feature:marketplace-profile-sections` |
| WEB-038 | Marketplace comparison page | 1 | `page:marketplace-comparison` |
| WEB-039 | Index list page | 1 | `page:index-list` |
| WEB-040 | Index page | 1 | `page:index` |
| WEB-041 | Learn hub and article pages | 1 | `page:learn-hub`, `page:learn-article` |
| WEB-042 | Glossary hub and term pages | 1 | `page:glossary-hub`, `page:glossary-term` |
| WEB-043 | Search results page | 1 | `page:search` |
| WEB-044 | Search suggestions endpoint | 1 | `feature:search-suggestions-endpoint` |
| WEB-045 | HTML sitemap page of all items | 1 | `page:cs2-all-items` |
| WEB-046 | Short codes: inline values | 1 | `feature:short-codes-inline` |
| WEB-047 | Short codes: chart blocks | 1 | `feature:short-codes-charts` |
| WEB-048 | Short codes: table blocks from list read models | 1 | `feature:short-codes-tables` |
| WEB-049 | Short codes: ranking table blocks | 2 | `feature:short-codes-ranking-tables` |
| WEB-050 | Statistics page | 2 | `page:statistics` |
| WEB-051 | Press page and press files | 2 | `page:press` |
| WEB-052 | Visit measurement beacon | 2 | `feature:visit-measurement-beacon` |
| WEB-053 | Pricing page shell | 1 | `page:pricing` |
| WEB-054 | Pricing page: plans section | 3 | `feature:pricing-page-plans` |
| WEB-055 | Watch and alert links and the featured marketplace on item, case and index pages | 2 | `feature:page-account-actions` |
| WEB-056 | "Get this chart" embed snippet on item and index pages | 3 | `feature:embed-snippet` |
| WEB-057 | First-party page-view counter | 1 | `feature:page-view-counter` |
| WEB-058 | Owner status page | 0 | `page:owner-status` |
| WEB-060 | "Higher or lower" price game | 1 | `page:higher-or-lower` |
| WEB-061 | Visit estimate without storage on the device | 1 | `feature:visit-estimate` |
| WEB-062 | Price lists of items for the RuneScape games | 1 | `page:item-price-lists` |
| WEB-063 | Market map, item panel and budget slider on the game page | 1 | `feature:market-map` |
| WEB-064 | "Surprise me" page | 1 | `page:surprise-me` |
| WEB-065 | Home page with an item of the day and live market cards | 1 | `feature:item-of-the-day` |
| WEB-066 | Many ways on from every page | 1 | `feature:where-next` |
| WEB-067 | Links only to pages that exist | 1 | `feature:served-links` |
| WEB-068 | Owner status: clicks to marketplaces and state of the releases | 1 | `feature:owner-status-clicks` |
| WEB-069 | Share cards for single variants | 2 | none |

## Tasks

### WEB-001 Content front matter model, parser and validator

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:content-front-matter
- Depends on: milestone:skeleton, content:style-guide, DES-001
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/src/VirtualEconomyIndex.Web/Features/Content/FrontMatter/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/FrontMatter/`
- Read first: `docs/02-product-specification.md` sections 9.1 and 9.2; `docs/07-data-model.md` section 2.4 (`content_pages`); `content/README.md` sections 1 and 2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** A content file is split into typed front matter and a Markdown body, and every rule of the front matter table is checked in one place. This is the first step of the content pipeline; the two packages the pipeline needs are added here so that no later WEB task holds the `packages` lock.

**Steps.**
1. Add `YamlDotNet` and `Markdig` to `site/Directory.Packages.props` and as `PackageReference` to the Web project. Verify for each the newest stable version that supports `net10.0` and that its licence is MIT or BSD; record both in the completion note.
2. `ContentFrontMatter.cs`: a sealed record with one property per row of specification section 9.1 plus `Reviewed` (`DateOnly?`) and `WorkingTitle` (`string?`) from `content/README.md` section 2. Enumerations `ContentFileType` (`Article`, `Guide`, `Glossary`, `Methodology`, `Marketplace`, `Update`, `Statistics`, `Tool`, `Legal`, `Page`, `Author`) and `ContentStatus` (`Draft`, `Published`); records `ContentSource(string Title, string Url)` and `ContentChangelogEntry(DateOnly Date, string Change)`. YAML names are the hyphenated names of the table (`related-tools`, `short-definition`, `machine-assisted`).
3. `ContentFile.cs`: `sealed record ContentFile(ContentFrontMatter FrontMatter, string BodyMarkdown)`. `IContentFileParser.cs` and `ContentFileParser.cs`: `ContentFile Parse(string fileText)`; the front matter is the block between the first two lines that are exactly `---`; a missing block, an unknown key or an unknown enumeration value throws `ContentFormatException` naming the key.
4. `ContentFrontMatterValidator.cs`: `IReadOnlyList<ContentValidationError> Validate(ContentFile file)` with one error per broken rule: `title` empty or over 60 characters; `description` outside 120 to 155 characters; `slug` not matching `^[a-z0-9]+(-[a-z0-9]+)*$`; `takeaways` not exactly 3 for article, guide and update; fewer than 2 `sources` for article, guide, update and statistics; `author` missing (optional for glossary); `reviewer` equal to `author` when `machine-assisted` is true; `Published` without `reviewer`, `reviewed` or `published`; glossary without `term` or with a `short-definition` over 50 words; marketplace without `marketplace`; methodology without `metric`; a body line starting with `# `; the text `[[OWNER:` in a `Published` file.
5. `ContentFrontMatterServiceCollectionExtensions.cs` (`AddContentFrontMatter`) and `ContentFrontMatterModule.cs`. Tests: one valid fixture per type and one test per rule of step 4.

**Acceptance.**
- [ ] Parsing each template of `content/_templates/` (with its placeholders filled by the test) succeeds, and each rule of step 4 has a failing fixture.
- [ ] The two packages appear once in `Directory.Packages.props`; no other package changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering Markdown (`WEB-002`). Short codes (`WEB-003`). Checking the real files of `content/` (`WEB-005`). Importing metadata into `content_pages` (`job:ContentMetadataImportJob`, workstream ING).

### WEB-002 Markdown renderer

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:content-markdown
- Depends on: WEB-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/Markdown/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/Markdown/`
- Read first: `docs/02-product-specification.md` section 9.2; `docs/06-architecture.md` section 11 (row "Cross-site scripting"); `docs/09-interface-design-system.md` section 4.8 (ArticleLayout, prose rules); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** Markdown bodies become safe HTML, one top-level block at a time, with the heading list the article layout needs.

**Steps.**
1. `MarkdownBlock.cs`: `sealed record MarkdownBlock(string Html, MarkdownBlockKind Kind)`; `MarkdownBlockKind` is `Paragraph`, `Heading` or `Other`. `ContentHeading.cs`: `sealed record ContentHeading(string Text, string Identifier, int Level)`. `MarkdownRendering.cs`: `sealed record MarkdownRendering(IReadOnlyList<MarkdownBlock> Blocks, IReadOnlyList<ContentHeading> Headings, int WordCount)`.
2. `IMarkdownRenderer.cs` and `MarkdownRenderer.cs` (singleton): `MarkdownRendering Render(string markdown)`. Markdig pipeline with exactly: pipe tables, automatic heading identifiers, and raw HTML disabled (`DisableHtml`), so any `<` typed in a file is shown as text. Parse once, then render each top-level block separately into one `MarkdownBlock`. `Headings` holds every level 2 heading. A link whose address starts with `http` gets `rel="noopener"`; internal links are left as written.
3. `ReadingTime.cs`: `static int Minutes(int wordCount)` returning the word count divided by 200, rounded up, at least 1.
4. `ContentMarkdownServiceCollectionExtensions.cs` (`AddContentMarkdown`) and `ContentMarkdownModule.cs`.
5. Tests: a `<script>` element in the source is escaped; a pipe table renders as `<table>`; two equal headings get different identifiers; block kinds for a paragraph, a list and a heading; reading time for 1, 200 and 201 words.

**Acceptance.**
- [ ] No rendered block contains an element that was typed as raw HTML in the source.
- [ ] The heading identifiers in `Headings` equal the `id` attributes in the block HTML.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Short codes and their placeholders (`WEB-003`). The `prose` styles (workstream DES). Automatic glossary links (`seo:link-modules`).

### WEB-003 Short code engine

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:content-short-codes
- Depends on: WEB-002, content:style-guide
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/ShortCodes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/ShortCodes/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ContentShortCodes.json`
- Read first: `content/README.md` section 4; `docs/02-product-specification.md` sections 2.2 (row "Missing value") and 9.2; `docs/06-architecture.md` section 2.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** Data short codes such as `{{price:ak-47-redline}}` are found in a body, resolved by classes that other tasks register, and merged with the rendered Markdown, so numbers in prose always come from the site's data.

**Steps.**
1. `ShortCodeInvocation.cs`: `sealed record ShortCodeInvocation(string Name, IReadOnlyList<string> Arguments, bool IsBlock)`. The text between `{{` and `}}` is split on `:`; the first part is the name. `IsBlock` is true when the code is the only text on its line. `ShortCodeScanner.cs`: `static IReadOnlyList<ShortCodeInvocation> Scan(string markdown)` and a method that replaces each code with a private-use token (`\uE000{index}\uE001`).
2. `ShortCodeContext.cs`: `sealed record ShortCodeContext(string UrlPath, string? GameSlug)`. `ShortCodeResult.cs`: abstract record with `InlineShortCodeResult(IHtmlContent Html)` and `BlockShortCodeResult(string PartialPath, object Model)`. `IShortCodeResolver.cs`: `bool CanResolve(ShortCodeInvocation invocation)` and `ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)`. Resolvers are registered as scoped services by the tasks that own them.
3. `ContentSegment.cs`: `HtmlContentSegment(IHtmlContent Html, bool IsParagraph)` and `PartialContentSegment(string PartialPath, object Model)`. `ContentBody.cs`: `sealed record ContentBody(IReadOnlyList<ContentSegment> Segments, IReadOnlyList<ContentHeading> Headings, int WordCount, IReadOnlyList<string> UnresolvedCodes)`.
4. `IContentBodyBuilder.cs` and `ContentBodyBuilder.cs`: `Task<ContentBody> BuildAsync(string bodyMarkdown, ShortCodeContext context, CancellationToken cancellationToken)`: replace codes with tokens, call `IMarkdownRenderer.Render`, resolve each invocation with the first resolver whose `CanResolve` is true, replace inline tokens in the block HTML, and turn a block that holds only a block token into a `PartialContentSegment`. No resolver, a `null` result or an exception gives the missing value `<span title="No data">—</span>` for an inline code and no segment for a block code; the code text is added to `UnresolvedCodes` and logged as a warning with the URL path.
5. `ShortCodeOptions.cs` bound from `Content:ShortCodes`: `KnownNames`, the list of every code name of `content/README.md` section 4 plus `cookie-register` and `user-agent`, in `Configuration/Web.ContentShortCodes.json`. Module and extension method (`AddContentShortCodes`).
6. Tests with fake resolvers: inline and block codes, a code inside a table cell, an unknown code, a throwing resolver, two codes in one paragraph, a body without codes.

**Acceptance.**
- [ ] No token character (`\uE000`, `\uE001`) is left in any segment.
- [ ] A failing resolver never fails the page: the test asserts the dash and the warning.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Every concrete resolver (`WEB-009`, `WEB-046` to `WEB-050`). Rendering segments in a view (`WEB-004`).

### WEB-004 Content documents and the editorial page base

- Phase: 1
- Size: M
- Model: senior
- Provides: feature:content-documents
- Depends on: WEB-003, milestone:design-foundation, contract:PublicPageModel, contract:PageMetadata, read-model:ContentPageQuery, read-model:ContentListQuery, seo:title-patterns, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/Documents/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/Documents/`, `site/src/VirtualEconomyIndex.Web/Pages/EditorialSupport/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Content.json`
- Read first: `docs/02-product-specification.md` sections 2.7, 9.1 and 9.2; `docs/07-data-model.md` sections 2.4 (`content_pages`) and 7 (rows `ContentPage`, `ContentList`); `docs/06-architecture.md` sections 3.1, 3.2 and 3.3; `content/README.md` section 1; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** One service returns a published content file as front matter plus rendered body for a URL path, and one base class turns it into page metadata, so every editorial page task is a few lines.

**Steps.**
1. `ContentOptions.cs` bound from `Content` in `Configuration/Web.Content.json`: `RootDirectory` (default `content`, relative to the content root, where the publish workflow copies the repository's `content/` folder; when that folder does not exist and the environment is Development, the nearest ancestor of the application folder that contains `content/README.md`), `ShowDrafts` (default false).
2. `ContentDocument.cs`: `sealed record ContentDocument(ContentFrontMatter FrontMatter, ContentBody Body, string UrlPath, DateTime ModifiedAtUtc)`. `IContentDocumentService.cs` and `ContentDocumentService.cs`: `Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken)` calls `IContentPageQuery.GetAsync(urlPath)`, returns `null` when there is no row, when the row is a draft and `ShowDrafts` is false, or when the source path does not resolve to a file inside `RootDirectory` (reject `..`); otherwise reads the file, parses it (`WEB-001`), builds the body (`WEB-003`) and caches the result in `HybridCache` under the source path plus content hash with the tag `content`. `Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken)` wraps `IContentListQuery` and drops drafts the same way.
3. `EditorialPageModel.cs` (`abstract class EditorialPageModel : PublicPageModel`): `ContentDocument Document` and `protected Task<IActionResult?> LoadDocumentAsync(string urlPath, CancellationToken cancellationToken)`, which returns `NotFound()` for `null` and otherwise sets `Metadata.Title` (front matter `title` with the brand suffix rule of playbook 3.1 from the helper of `seo:title-patterns`), `Description`, `CanonicalPath`, `IndexState.Indexable` (`NoIndex` for a draft shown in Development), the cache tag `content`, `ContentModifiedAtUtc` (`updated`, else `published`, at 00:00 Coordinated Universal Time) and the Open Graph dates and author path.
4. `Pages/EditorialSupport/_ContentBody.cshtml` with model `ContentBodyViewModel(ContentBody Body, int InContentSlotCount)`: writes each HTML segment, renders each partial segment with `<partial>`, and places the `InContent` slot partial after the fifth and the tenth paragraph segment, at most `InContentSlotCount` times (0 to 2).
5. Module and extension method (`AddContentDocuments`). Tests with a temporary content folder and a fake query: published, draft, draft with `ShowDrafts`, missing row, path outside the root, cache hit on the second call, slot positions for 4, 6 and 12 paragraphs.

**Acceptance.**
- [ ] A draft is never returned while `ShowDrafts` is false.
- [ ] `_ContentBody` writes no `Html.Raw` of text that did not come from `ContentBody`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any concrete page. Writing `content_pages` rows (workstream ING). Purging the edge after a content import (architecture section 3.4).

### WEB-005 Content validation tests

- Phase: 1
- Size: S
- Model: fast
- Provides: feature:content-validation
- Depends on: WEB-001, WEB-003
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/Validation/`
- Read first: `content/README.md` sections 1, 2, 4 and 5; `docs/02-product-specification.md` section 9.1 (row `related-tools`, `related-items`, `related-terms`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W14)

**Goal.** The build fails when a file under `/content/` breaks a front matter rule, names an unknown slug or uses an unknown short code, which is the "build fails on an unknown slug" rule of the specification.

**Steps.**
1. `ContentFolderLocator.cs`: finds the repository's `content/` folder by walking up from the test assembly to the folder that holds `site/VirtualEconomyIndex.slnx`.
2. `ContentFilesTests.cs`, one `[Theory]` over every `content/**/*.md` except files or folders whose name starts with an underscore and any `README.md`. The test passes when no such file exists. For each file assert: it parses and `ContentFrontMatterValidator` returns no error; the path is `content/<folder>/<slug>.md` and the folder matches the type as `content/README.md` section 1 lists them; `author` and `reviewer` name files in `content/authors/`.
3. `ContentReferencesTests.cs`, for files with `status: published` only: every `related-terms` slug has a file in `content/glossary/`; every `related-tools` slug has a file in `content/tools/`; every short code name found by `ShortCodeScanner` is in `Content:ShortCodes:KnownNames` (read the configuration fragment of `WEB-003`); every internal link in the body starts with `/` and ends with `/`; slugs are unique inside a folder.
4. `related-items` slugs live in the database and are not checked here; state that in a comment in the test class.

**Acceptance.**
- [ ] Adding a published fixture with an unknown `related-terms` slug to a copy of the folder makes `ContentReferencesTests` fail (shown by a test that runs the checks against a temporary folder).
- [ ] The tests pass on an empty `content/` folder.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fixing content files (workstream CNT). Checking figures against data (`content:quality-review`).

### WEB-006 Item image address provider

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IItemImageUrlProvider
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Images/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Images/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Images.json`
- Read first: `docs/08-data-sources-and-compliance.md` section 2.2; `docs/06-architecture.md` sections 2.3 and 8 (keys `Images:*`, `Security:ImageSources`); `docs/09-interface-design-system.md` section 4.4 (ItemImage); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** One service builds every item image address, so the image source can be switched to a placeholder with one configuration change. `component:ItemImage` waits for this contract.

**Steps.**
1. `ItemImageMode.cs` (`SteamHotLink`, `SelfHosted`, `Placeholder`) and `ItemImageFormat.cs` (`Default`, `WebP`, `Avif`).
2. `IItemImageUrlProvider.cs`: `ItemImageMode Mode { get; }` and `string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default)`. The image key is the catalogue's `icon_url` value.
3. `ItemImageOptions.cs` bound from `Images`: `Mode` (default `SteamHotLink`), `SteamBaseUrl` (default `https://community.cloudflare.steamstatic.com/economy/image/`), `Sizes` (default 64, 128, 256, 512, 1024), `SelfHostedBasePath` (default `/images/items/`). Defaults in `Configuration/Web.Images.json`. Verify the host name and the size suffix against one catalogue record and record the result.
4. `ItemImageUrlProvider.cs` (singleton): returns `null` for an empty key, for `Placeholder` mode and for a width not in `Sizes`. `SteamHotLink`: `{SteamBaseUrl}{imageKey}/{width}fx{height}f` with the height at 4 to 3. `SelfHosted`: `{SelfHostedBasePath}{imageKey}-{width}.webp`, or `.avif` for `Avif`. The key is URL-path-encoded.
5. `ImagesServiceCollectionExtensions.cs` (`AddImages`) and `ImagesModule.cs`. Tests: each mode, each format, an empty key, an unknown width, a key with a character that needs encoding, options validation rejects an empty size list.

**Acceptance.**
- [ ] Setting `Images:Mode` to `Placeholder` makes every call return `null` without a code change.
- [ ] No other class in the solution contains the Steam image host name.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `<item-image>` tag helper and its markup (`component:ItemImage`). Copying or resizing images (not done at launch). Marketplace logos (static files of workstream DES).

### WEB-007 Shared page support: page types, section host, test helpers

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IPageSection, contract:WebPageTypes
- Depends on: milestone:design-foundation, contract:PublicPageModel, contract:PageMetadata, seo:head-meta, seo:canonical, seo:index-state-filter, seo:output-cache-policies, seo:cache-headers, seo:query-parameters, seo:sitemap-static, component:AdvertisingSlot, contract:SiteFixture, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Support/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Support/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Support/`, `site/tests/VirtualEconomyIndex.EndToEnd/PageSupport/`
- Read first: `docs/06-architecture.md` sections 2.3, 3.1, 3.3 and 12; `docs/03-search-engine-optimisation-playbook.md` sections 3.1 and 3.6; `docs/09-interface-design-system.md` sections 3.4 and 3.5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The small shared parts every page task uses: the page type names, the section host that lets a large page be built by several tasks without a shared file, and the test helpers of convention W12.

**Steps.**
1. `WebPageTypes.cs`: one string constant per row of the table "Page types, cache policies and slots". `PublicPageModelExtensions.cs`: `SetPageType(this PublicPageModel page, string pageType)` (sets `ViewData[LayoutViewDataKeys.PageType]`), `SetGame(this PublicPageModel page, string gameSlug, int gameIdentifier)` (sets `ViewData[LayoutViewDataKeys.CurrentGameSlug]` and adds the two game cache tags) and `HideAdvertising(this PublicPageModel page)`.
2. `IPageSection.cs`: `public interface IPageSection<TContext> { int Order { get; } string PartialPath { get; } ValueTask<object?> BuildModelAsync(TContext context, CancellationToken cancellationToken); }`. `RenderedPageSection.cs`: `sealed record RenderedPageSection(int Order, string PartialPath, object Model)`. `IPageSectionLoader.cs` and `PageSectionLoader.cs` (open generic, scoped): `Task<IReadOnlyList<RenderedPageSection>> LoadAsync(TContext context, CancellationToken cancellationToken)` resolves every `IPageSection<TContext>`, orders by `Order` then type name, awaits each in turn and drops `null` models; an exception in one section is logged and that section is dropped.
3. `_PageSections.cshtml` with model `PageSectionRange(IReadOnlyList<RenderedPageSection> Sections, int FromOrder, int ToOrder)`: renders the partial of each section whose order is at least `FromOrder` and below `ToOrder`.
4. `_DataUpdatedLine.cshtml` with model `DateTime`: one paragraph "Daily data updated {date and time} UTC" with the instant in `<time datetime>`, formatted by `IDisplayFormatter` (playbook 3.1).
5. `StaticSitemapPathSource.cs`: an abstract `IStaticSitemapPathSource` whose subclass supplies a list of paths with a last-modified instant. `PageSupportModule.cs` registers the loader.
6. Test helpers: `PublicPageAssertions.AssertPublicPage(HttpResponseMessage response, string html, string canonicalPath, string robotsContent, string cacheControlPrefix)` asserts status 200, exactly one `h1`, the absolute canonical, the robots meta, no `Set-Cookie`, the `Cache-Control` prefix, at most one JSON-LD script and no POST form. `PageSmoke.RunAsync(SiteFixture site, string path, Func<IPage, Task> assertions)` opens the path with JavaScript enabled and disabled, asserts status 200, a visible `h1` and no console error, then runs the assertions.
7. Tests: loader order, a `null` section, a throwing section, the range partial, both extension methods.

**Acceptance.**
- [ ] A test page with two fake sections renders them in `Order` without the page naming either class.
- [ ] `WebPageTypes` has exactly the names of the table.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any real page. Advertising rules per page type (workstream MON replaces the slot policy). The accessibility scan (workstream DES).

### WEB-008 Home page shell (static version)

- Phase: 1
- Size: M
- Model: standard
- Provides: page:home
- Depends on: milestone:design-foundation, WEB-007, WEB-004, read-model:GameListQuery, read-model:ContentListQuery, contract:IToolDescriptor, seo:title-patterns, seo:structured-data-organization, component:Breadcrumb, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Home/Shell/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Home/Shell/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Home/Shell/`, `site/tests/VirtualEconomyIndex.EndToEnd/Home/Shell/`
- Read first: `docs/02-product-specification.md` section 3.1; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Home), 5.7 and 6.2 (row Home); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/09-interface-design-system.md` section 11.2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The home page exists in its first form (specification 3.1: sections 2, 5, 7 and 8) and hosts the Phase 1 sections that later tasks add without editing it.

**Steps.**
1. `Home.cshtml` with `@page "/"` and `HomeModel`, page type `Home`, policy `Home`. Context record `HomePageContext(IReadOnlyList<GameSummary> Games)` built from `IGameListQuery`.
2. View, in order: hosted sections with order below 200; `page-header` with the H1 and the one-sentence description; hosted sections 200 to 499; section 5 "Games": one link card per released game (later games are not shown); hosted sections 500 to 699; the `InContent` slot; section 7 "Tools": the first 6 tools of `ToolCatalogue.GetTools("cs2")` as links; section 8 "Latest articles": the 3 newest of `IContentDocumentService.ListAsync(ContentType.Article, 1)`; the `AfterContent` slot. Sections 7 and 8 are omitted when they have no entry. No breadcrumb on the home page.
3. Metadata: title, fixed description and H1 of playbook 3.2 row Home through `seo:title-patterns`; canonical `/`; `IndexState.Indexable`; the nodes of `IOrganizationNodeBuilder.Build()`; tags `home`, `prices:all`. No rail.
4. A `StaticSitemapPathSource` for `/`.
5. End-to-end: `/` shows the H1, the Counter-Strike 2 game link and at least one tool link, with JavaScript on and off. Integration path `/`.

**Acceptance.**
- [ ] The JSON-LD graph of `/` holds one `Organization` and one `WebSite` node and no `BreadcrumbList`.
- [ ] With no published article and no registered tool the page still answers 200 and has no empty section.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Statistics bar, index chart, movers and index cards (`WEB-015`). Top items table (`WEB-016`). The search field in the header (workstream DES).

### WEB-009 Legal pages

- Phase: 1
- Size: S
- Model: fast
- Provides: page:legal
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:structured-data-core, component:Breadcrumb
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Legal/Document/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Legal/Document/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Legal/Document/`, `site/tests/VirtualEconomyIndex.EndToEnd/Legal/Document/`
- Read first: `docs/02-product-specification.md` section 3.21; `docs/05-monetisation-plan.md` section 3.3 (the forbidden list); `docs/06-architecture.md` sections 3.1 and 3.3; decisions section 5 (legal slugs), PROD-7; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The five legal documents render from `content/legal/` at `/legal/{privacy|terms|cookies|affiliate-disclosure|accessibility}/`.

**Steps.**
1. `LegalDocument.cshtml` with `@page "/legal/{documentSlug}/"` and `LegalDocumentModel : EditorialPageModel`, page type `Legal`, policy `Editorial`, `HideAdvertising()`. A slug outside the five of decisions section 5 is a 404 before any query; otherwise `LoadDocumentAsync("/legal/{documentSlug}/")`.
2. View: `component:Breadcrumb` (Home, document title); H1 (front matter `title`); "Last updated {date}" in `<time>`; the body through `_ContentBody` with `InContentSlotCount` 0, inside `<div class="prose">`. Structured data: `IWebPageNodeBuilder.Build(Metadata)`.
3. Two short code resolvers in this folder: `CookieRegisterShortCodeResolver` (block `{{cookie-register}}`: reads `legal/cookie-register.json` under `Content:RootDirectory` and returns a partial that shows name, purpose, duration, provider and category as a plain `<table>` with a caption and `<th scope="col">` headers, styled by the surrounding `prose` block like a Markdown table) and `UserAgentShortCodeResolver` (inline `{{user-agent}}`: the value of `Ingestion:UserAgent`, HTML-encoded).
4. A `StaticSitemapPathSource` for the five paths; a path whose file is missing or a draft is left out.
5. End-to-end: with a published fixture file, `/legal/privacy/` shows the H1 and the updated date; `/legal/unknown/` is a 404. Integration path `/legal/privacy/`.

**Acceptance.**
- [ ] A draft legal file answers 404 in the Production environment.
- [ ] No advertising slot markup is present even when every slot is enabled in configuration.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:legal-privacy` and the other CNT legal tasks). The footer links and the "Cookie settings" button (workstreams DES and MON). `{{table:paying-marketplaces}}` and `{{table:data-sources}}` (`WEB-048`).

### WEB-010 About and contact pages

- Phase: 1
- Size: S
- Model: fast
- Provides: page:about, page:contact
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:structured-data-core, component:Breadcrumb, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Company/About/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Company/About/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Company/About/`, `site/tests/VirtualEconomyIndex.EndToEnd/Company/About/`
- Read first: `docs/02-product-specification.md` section 3.21; `docs/05-monetisation-plan.md` section 3.3 (the forbidden list); `docs/06-architecture.md` sections 2.3, 3.1 and 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/about/` and `/contact/` render the files `content/pages/about.md` and `content/pages/contact.md`.

**Steps.**
1. `About.cshtml` (`@page "/about/"`) and `Contact.cshtml` (`@page "/contact/"`), each with a model that inherits `EditorialPageModel`, page type `Company`, policy `Editorial`, `HideAdvertising()`, and calls `LoadDocumentAsync` with its own path.
2. Shared partial `_CompanyPage.cshtml` in this folder: `component:Breadcrumb` (Home, title), H1 (front matter `title`), the body through `_ContentBody` with `InContentSlotCount` 0 inside `<div class="prose">`. Structured data: `IWebPageNodeBuilder.Build(Metadata)`.
3. `CompanyNavigationEntryProvider.cs` with the entries of the navigation table (heading "Company", "About", "Contact"); a `StaticSitemapPathSource` for both paths.
4. End-to-end: with published fixture files both pages show their H1 and the footer has a "Company" column. Integration path `/about/`.

**Acceptance.**
- [ ] Both pages answer 404 while their file is a draft and 200 once it is published.
- [ ] Titles are those of specification 3.21 (`About Virtual Economy Index`, `Contact`), taken from front matter.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts and the owner's details (`content:company-pages`, `content:legal-pages-published`). Press (`WEB-051`) and pricing (`WEB-053`). A contact form (not specified).

### WEB-011 Author pages

- Phase: 1
- Size: S
- Model: fast
- Provides: page:author
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:structured-data-profile-page, component:Breadcrumb
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Company/Authors/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Company/Authors/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Company/Authors/`, `site/tests/VirtualEconomyIndex.EndToEnd/Company/Authors/`
- Read first: `docs/02-product-specification.md` sections 3.21 and 9.2 (authorship rules); `docs/03-search-engine-optimisation-playbook.md` section 5.1 (row Author); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Every author named in front matter has a page at `/authors/{name}/`, which the article byline links to.

**Steps.**
1. `Author.cshtml` with `@page "/authors/{authorSlug}/"` and `AuthorModel : EditorialPageModel`, page type `Author`, policy `Editorial`. `LoadDocumentAsync("/authors/{authorSlug}/")`; a file whose type is not `Author` is a 404.
2. View: `component:Breadcrumb` (Home, About, author name); H1 (front matter `title`, the author's name); the body (role and biography) through `_ContentBody` with `InContentSlotCount` 0; a section "Articles by {name}" listing the published articles whose `author` is this slug, from `IContentDocumentService.ListAsync(ContentType.Article, 1)` filtered in memory, omitted when empty.
3. Structured data: `IProfilePageNodeBuilder.Build(Metadata, name, jobTitle, sameAsUrls)`; the job title is the first line of the body when it is a single short sentence, otherwise `null`; `sameAsUrls` is empty.
4. End-to-end: with fixture files `/authors/editorial-team/` shows the name and one article link. Integration path the same.

**Acceptance.**
- [ ] The JSON-LD graph holds a `ProfilePage` and a `Person` node.
- [ ] An unknown author slug is a 404.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The author files (`content:company-pages`). The author box under articles (`component:AuthorBox`, used by `WEB-041`). A list of all authors (not in the URL scheme).

### WEB-012 Methodology hub and metric pages

- Phase: 1
- Size: M
- Model: standard
- Provides: page:methodology-hub, page:methodology
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:structured-data-core, seo:title-patterns, component:Breadcrumb, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Methodology/Pages/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Methodology/Pages/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Methodology/Pages/`, `site/tests/VirtualEconomyIndex.EndToEnd/Methodology/Pages/`
- Read first: `docs/02-product-specification.md` sections 3.19 and 4 (the list of metrics); `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Methodology) and 5.5; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/05-monetisation-plan.md` section 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/methodology/` and one page per metric at `/methodology/{metric}/` (including `/methodology/data-sources/`) render from `content/methodology/`, so every "How we calculate this" link has a target (DATA-3).

**Steps.**
1. `MethodologyHub.cshtml` (`@page "/methodology/"`, page type `EditorialHub`) and `MethodologyPage.cshtml` (`@page "/methodology/{metricSlug}/"`, page type `Methodology`), both `EditorialPageModel`, policy `Editorial`. The hub loads `/methodology/`; the metric page loads its own path.
2. Hub view: `component:Breadcrumb`, H1, body through `_ContentBody` (no slots). Metric view, sections of specification 3.19 in order: `component:Breadcrumb` (Home, Methodology, metric); H1 from the Methodology pattern of playbook 3.2; "Last updated" date; the body (definition, formula, inputs, edge cases, worked example) through `_ContentBody` with `InContentSlotCount` 2; "Change log" as a plain `<table>` inside the `prose` block from front matter `changelog` (date, change), omitted when empty; "Related metrics" links from `related-terms` and `related-tools`; `Rail` and `AfterContent` slots.
3. Structured data: the hub adds `IWebPageNodeBuilder.Build(Metadata)`. A metric page resolves `IArticleNodeBuilder` (`seo:structured-data-article`, a Phase 1 capability) as an optional service: when it is registered, add its node built from the dates and the author with no image; when it is not, add the `WebPage` node. Open Graph type `article` on metric pages.
4. `MethodologyNavigationEntryProvider.cs` (footer "Methodology") and a `StaticSitemapPathSource` for `/methodology/`.
5. End-to-end: with fixture files the hub links to `/methodology/reference-price/`, and that page shows the formula heading and the change log table. Integration path `/methodology/reference-price/`.

**Acceptance.**
- [ ] The H1 of a metric page is `How {metric} is calculated` and its title follows playbook 3.2.
- [ ] A metric page without `changelog` has no empty table.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:methodology-hub`, `content:methodology-reference-price` and the other CNT methodology tasks). `{{table:data-sources}}` (`WEB-048`).

### WEB-013 Exchange rates endpoint for the currency selector

- Phase: 1
- Size: S
- Model: fast
- Provides: feature:exchange-rates-endpoint
- Depends on: milestone:skeleton, contract:IEndpointModule, read-model:ExchangeRatesQuery, seo:output-cache-policies
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/PublicData/ExchangeRates/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/PublicData/ExchangeRates/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ExchangeRatesEndpoint.json`
- Read first: `docs/06-architecture.md` sections 2.3, 3.5 and 3.7; `docs/09-interface-design-system.md` section 4.6 (CurrencySelector); `docs/tasks/DES-design-system.md` task DES-018 step 3 (expected JSON shape); decisions URL-3, DATA-7, HOST-2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** `GET /data/exchange-rates.json` gives `currency.js` the latest European Central Bank rate per selectable currency, so the currency selector can convert the dollar amounts in the cached HTML.

**Steps.**
1. `ExchangeRatesEndpointModule.cs` (`IEndpointModule`) maps `GET /data/exchange-rates.json`. It calls `IExchangeRatesQuery.GetAsync` and writes exactly `{ "base": "USD", "rates": { "EUR": 0.95 } }`: one property per currency the read model returns, except `USD`, in ordinal order of code, each rate as a JSON number with at most 6 decimals. No rates gives an empty `rates` object with status 200.
2. `ExchangeRatesEndpointOptions.cs` bound from `PublicData:ExchangeRates`: `MaximumAgeSeconds` (default 3600), in `Configuration/Web.ExchangeRatesEndpoint.json`. The response carries `Cache-Control: public, max-age={n}, s-maxage={n}` and is output-cached for the same time with the tag `exchange-rates` (`CacheOutput` with an expiry and that tag). It never sets a cookie and reads none.
3. `ExchangeRatesEndpointServiceCollectionExtensions.cs` (`AddExchangeRatesEndpoint`) and `ExchangeRatesEndpointModule` registration of the options.
4. Tests: unit test of the JSON writer (order, decimals, `USD` left out, empty); integration test against the sample data: status 200, content type `application/json`, the cache header, no `Set-Cookie`, and the body parses into the shape above.

**Acceptance.**
- [ ] The body has exactly the two top-level properties `base` and `rates`.
- [ ] The route is reachable while `Features:CurrencySelector` is false (the flag only hides the control).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `currency.js` and the selector (`component:CurrencySelector`). Importing rates (workstream ING). The API's rate resource (workstream API).

### WEB-014 Chart series endpoint for the interactive chart

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:chart-series-endpoint
- Depends on: milestone:skeleton, contract:IEndpointModule, seo:index-state-filter, seo:output-cache-policies, seo:cache-headers, read-model:VariantPageQuery, read-model:PriceHistoryQuery, read-model:ContainerPageQuery, read-model:IndexPageQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/PublicData/ChartSeries/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/PublicData/ChartSeries/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/PublicData/ChartSeries/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ChartSeriesEndpoint.json`
- Read first: `docs/09-interface-design-system.md` sections 4.2 (PriceChart) and 6.3; `docs/tasks/DES-design-system.md` task DES-051 step 3 (expected JSON shape); `docs/06-architecture.md` sections 2.3, 3.3, 3.5 and 3.6 (last paragraph); `docs/07-data-model.md` section 7 (rows `PriceHistory`, `IndexValues`); decisions MON-1, PROD-8; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W6, W14)

**Goal.** The JSON series that `price-chart.js` fetches when a server-drawn chart is upgraded. Only the free ranges are served here, because public responses are identical for every visitor.

**Steps.**
1. `ChartSeriesEndpointModule.cs` maps three routes: `GET /data/chart-series/{gameSlug:game}/items/{itemSlug}/{variantSlug}.json`, `GET /data/chart-series/{gameSlug:game}/cases/{containerSlug}.json` and `GET /data/chart-series/indexes/{indexSlug}.json`. Query parameter `range`: `7-days`, `30-days` or `90-days` (default); any other value, including `1-year` and `all`, is a 404, as is a missing entity or a page whose index state is `Hidden`.
2. `ChartSeriesOptions.cs` bound from `PublicData:ChartSeries`: `MaximumDays` (default 90, equal to `Plans:Free:HistoryDays`).
3. Body: `{ "series": [ { "name", "slot", "points": [ { "time": "2026-12-16", "value": 31.2 } ] } ] }`. Item route: one series (slot 0, name from the resource `ReferencePrice`) of daily closes from `IPriceHistoryQuery` for the variant found by `IVariantPageQuery`. Case route: slot 0 the case price and slot 1 the expected value, from the valuation history of `IContainerPageQuery`. Index route: one series of daily values from `IIndexValuesQuery` for the index found by `IIndexPageQuery`. Points are oldest first; `time` is the date.
4. Caching: item and case routes use the policy `ItemPage` with the tags `item:{itemIdentifier}` and `prices:{gameIdentifier}`; the index route uses `Index` with `index:{indexIdentifier}`. `Cache-Control` comes from `ICacheControlHeaderBuilder.Build(policyName)`. No cookie is read or set.
5. Module and extension method (`AddChartSeriesEndpoint`). Tests: the JSON writer; each route against the sample data (`ak-47-redline`/`field-tested`, `kilowatt-case`, the first index of `IIndexListQuery`); the 404 cases; the cache header.

**Acceptance.**
- [ ] No response holds a point older than `MaximumDays` days.
- [ ] The shape equals the one `DES-051` states, property for property.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `price-chart.js` and the vendored library (workstream DES). History beyond 90 days (`/account/data/…`, workstream ACC). The public API history resource (workstream API).

### WEB-015 Home page: statistics bar, index chart, movers and index cards

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:home-market-overview
- Depends on: milestone:design-foundation, WEB-007, WEB-008, WEB-014, read-model:HomePageQuery, read-model:IndexValuesQuery, component:StatisticTile, component:IndexChart, component:MoversList, component:IndexCard, component:ValidationSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Home/MarketOverview/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Home/MarketOverview/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Home/MarketOverview/`, `site/tests/VirtualEconomyIndex.EndToEnd/Home/MarketOverview/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.3 and 3.1; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Home) and 6.2 (row Home); `docs/09-interface-design-system.md` sections 4.1, 4.2, 4.4 and 11.2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The home page has the index stage and the cards of gainers and losers (WEB-065). Missing: the bar with five figures, one card per headline index and the place for the demand test.

**Goal.** The Phase 1 sections 1, 3 and 4 of the home page, added through the section host without editing the shell.

**Steps.**
1. `StatisticsBarSection` (order 100): five `component:StatisticTile` in `<dl class="statistic-grid">` from `IHomePageQuery`: Counter-Strike 2 market capitalisation, 24 hour volume, the first headline index with its value and 24 hour change, items tracked, marketplaces tracked. Values from one million are compact with the full value in `FullValue`; each tile has its methodology link.
2. `IndexChartSection` (order 300): `component:IndexChart` of the first headline index, 90 days, from `IIndexValuesQuery`; `SeriesUrl` is the index route of `WEB-014`; the range links are those of the component with 1 year and All locked.
3. `MoversSection` (order 400): two `component:MoversList` (gainers and losers, 24 hours, 5 rows each) from the top movers of `IHomePageQuery`; `FullListUrl` is `/cs2/movers/gainers/` or `/cs2/movers/losers/`.
4. `IndexCardsSection` (order 450, H2 "Indexes"): one `component:IndexCard` per headline index with its sparkline points.
5. `HeroHeadlineSection` (order 200, directly under the H1): only `<vc:validation-slot name="hero-headline" />` (W16); it always returns a model.
6. Each class implements `IPageSection<HomePageContext>`; the four data sections return `null` when their data is missing. `MarketOverviewModule.cs` registers the five.
7. End-to-end: `/` shows five tiles, the chart figure with its data table, and two movers lists; all present with JavaScript off. Integration path `/`.

**Acceptance.**
- [ ] With an empty `IHomePageQuery` result the home page still answers 200 and shows none of the four data sections.
- [ ] The tile values and the chart contain no number that is not in the read models.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The top items table (`WEB-016`). The meta description stays the fixed text of playbook 3.2.

### WEB-016 Home page: top items table

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:home-top-items
- Depends on: milestone:design-foundation, WEB-007, WEB-008, read-model:ItemListQuery, component:DataTable, component:ItemImage, component:PriceDisplay, component:Sparkline
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Home/TopItems/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Home/TopItems/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Home/TopItems/`, `site/tests/VirtualEconomyIndex.EndToEnd/Home/TopItems/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4 and 3.1 (section 6); `docs/03-search-engine-optimisation-playbook.md` section 6.2 (row Home); `docs/09-interface-design-system.md` sections 4.3 and 11.2; `docs/07-data-model.md` section 7 (row `ItemList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The home page has cards of the most valuable items (WEB-065). Missing: the table with 50 rows.

**Goal.** Section 6 of the home page: the 50 largest Counter-Strike 2 items, and the same table as a partial the game hub reuses.

**Steps.**
1. `_TopItemsTable.cshtml` with model `TopItemsTableViewModel` (a caption and the item rows of the `ItemList` read model): a `component:DataTable` without sorting, filter or pagination; columns of specification 3.1 section 6 that `IItemListQuery` supplies (rank, image through `<item-image size="64">`, name as the link, reference price through `component:PriceDisplay`, change columns, `component:Sparkline`); `Priority` 2 for the change columns beyond the first and 3 for volume and market capitalisation.
2. `TopItemsSection : IPageSection<HomePageContext>` (order 600, H2 "Top items"): calls `IItemListQuery.GetAsync` for the game `cs2` with an empty category path, no filter, the sort "market capitalisation descending" and page 1 (50 rows). If the query cannot take an empty category path, convention W14 applies.
3. `TopItemsModule.cs` registers the section. The `InContent` slot after this section is already in the shell.
4. End-to-end: `/` shows a table with a caption and at least one row whose name links to an item page under `/cs2/items/`. Integration path `/`.

**Acceptance.**
- [ ] The table has a `<caption>` and exactly one link per row.
- [ ] No advertising slot markup is inside the table wrapper.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Tabs "All, Gainers, Losers" and pagination shown in wireframe 11.2 (the specification asks for one table of 50 rows). The watchlist column (workstream ACC).

### WEB-017 Game hub shell: tiles, index chart, category cards, introduction

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-game-hub
- Depends on: milestone:design-foundation, WEB-007, WEB-014, read-model:GameHubQuery, read-model:GameListQuery, read-model:IndexValuesQuery, seo:title-patterns, seo:structured-data-core, component:Breadcrumb, component:StatisticTile, component:IndexChart, component:PriceDisplay, component:AdvertisingSlot, component:ValidationSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Games/Hub/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Games/Hub/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Games/Hub/`, `site/tests/VirtualEconomyIndex.EndToEnd/Games/Hub/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.3 and 3.2; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Game hub) and 6.2 (row Game hub); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/05-monetisation-plan.md` section 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/` exists with sections 1, 2, 3 and 10 of specification 3.2 and hosts the remaining sections.

**Steps.**
1. `GameHub.cshtml` with `@page "/{gameSlug:game}/"` and `GameHubModel`, page type `GameHub`, policy `GameHub`. Context `GameHubContext(GameHubReadModel Hub)` from `IGameHubQuery`; `null` is a 404.
2. View in order: `component:Breadcrumb` (Home, game); H1; `<vc:validation-slot name="hero-headline" />` (W16); data-updated line; section 1: `component:StatisticTile` for market capitalisation, 24 hour volume, each index of the hub and items tracked; section 2: `component:IndexChart` of the hub's first index, 90 days, from `IIndexValuesQuery`, `SeriesUrl` from `WEB-014`; section 3 "Categories": one link card per category with item count and lowest price (`component:PriceDisplay` size Small), plus fixed cards for `/{game}/cases/` and `/{game}/collections/`; hosted sections 400 to 599; the `InContent` slot; hosted sections 600 to 999; section 10: the introduction from the `.resx` key `Introduction`, 150 to 250 words, figures only as placeholders (W15); a link to `/{game}/all-items/`; `<vc:validation-slot name="hub-footer" />`; the `AfterContent` slot. No rail.
3. Metadata: playbook 3.2 row Game hub; `IndexState.Indexable`; `IWebPageNodeBuilder.Build(Metadata)`; canonical `/{gameSlug}/`.
4. `GameHubNavigationEntryProvider.cs` with the entries of the navigation table; a `StaticSitemapPathSource` yielding `/{slug}/` per game of `IGameListQuery`.
5. End-to-end: `/cs2/` shows the H1 "Counter-Strike 2 skin prices", a card linking to `/cs2/rifles/` and the chart. Integration path `/cs2/`; `/unknown-game/` is a 404.

**Acceptance.**
- [ ] Every category card links to a path the read model supplied.
- [ ] The header shows "Items" as current on `/cs2/`.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Movers, top items, newest cases, release pages, tools and guides (`WEB-018`). Hubs of other games (workstream EXP reuses this page).

### WEB-018 Game hub sections: movers, top items, cases, releases, tools, guides

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:game-hub-sections
- Depends on: milestone:design-foundation, WEB-007, WEB-004, WEB-016, WEB-017, read-model:ItemListQuery, read-model:GameUpdateListQuery, read-model:ContentListQuery, contract:IToolDescriptor, component:MoversList, component:ItemGrid, component:ItemCard
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Games/HubSections/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Games/HubSections/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Games/HubSections/`, `site/tests/VirtualEconomyIndex.EndToEnd/Games/HubSections/`
- Read first: `docs/02-product-specification.md` sections 2.4 and 3.2 (sections 4 to 9); `docs/03-search-engine-optimisation-playbook.md` section 6.2 (row Game hub) and 6.6; `docs/09-interface-design-system.md` section 4.4; `docs/07-data-model.md` section 7 (rows `GameHub`, `GameUpdateList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The page of a game has movers, rising items, newest cases, the market map and the categories. Missing: the table of top items, the latest releases, and the links to tools and guides.

**Goal.** Sections 4 to 9 of the game hub, each an `IPageSection<GameHubContext>` in this folder.

**Steps.**
1. `HubMoversSection` (order 400): two `component:MoversList` of 5 rows from the hub read model, with links to both movers pages.
2. `HubTopItemsSection` (order 500, H2 "Top items"): the partial `~/Pages/Home/TopItems/_TopItemsTable.cshtml` filled from `IItemListQuery` for this game as in `WEB-016`.
3. `NewestCasesSection` (order 600): `component:ItemGrid` with the 6 newest containers of the hub read model (price; return on investment in the card only when the read model has it).
4. `LatestReleasesSection` (order 700): links to the 3 newest published updates from `IGameUpdateListQuery.GetAsync(gameSlug, 3)`, each with its date in `<time>`, and a link to `/{game}/updates/`.
5. `HubToolsSection` (order 800): one link per tool of `ToolCatalogue.GetTools(gameSlug)`. `HubGuidesSection` (order 900): the 4 newest guides or articles of this game from `IContentDocumentService.ListAsync`.
6. `HubSectionsModule.cs` registers the six. A section with fewer than 2 entries returns `null` (playbook 6.2).
7. End-to-end: `/cs2/` shows the movers lists, the top items table and a link to `/cs2/cases/kilowatt-case/`. Integration path `/cs2/`.

**Acceptance.**
- [ ] `/cs2/` runs at most 8 SQL statements uncached with every section registered (asserted with the fixture's statement counter).
- [ ] No section links to a release page that is not published.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The shell (`WEB-017`). The movers pages (`WEB-032`). The updates list (`WEB-033`).

### WEB-019 Item list pages by category and by weapon

- Phase: 1
- Size: L
- Model: standard
- Provides: page:cs2-item-list
- Depends on: milestone:design-foundation, WEB-007, read-model:ItemListQuery, seo:title-patterns, seo:structured-data-item-list, seo:descriptive-text-group, seo:link-modules, component:Breadcrumb, component:DataTable, component:Pagination, component:FormField, component:Select, component:Checkbox, component:Button, component:ItemImage, component:RarityBadge, component:PriceDisplay, component:Sparkline, component:EmptyState, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/ItemLists/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/ItemLists/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/ItemLists/List/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4 and 3.3; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Collection, list), 3.2 (row List), 3.3, 3.4, 3.6, 4.4, 5.1 and 6.2 (row List); `docs/06-architecture.md` sections 3.1 (rule 1 and rule 6) and 3.3; `docs/09-interface-design-system.md` sections 4.3 and 11.3; `docs/07-data-model.md` section 7 (row `ItemList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/{category}/` and `/cs2/{category}/{weapon}/` list items with filters, sorting and paging as server-rendered GET pages.

**Steps.**
1. `CategoryList.cshtml` (`@page "/{gameSlug:game}/{categorySlug}/"`) and `WeaponList.cshtml` (`@page "/{gameSlug:game}/{categorySlug}/{subcategorySlug}/"`), both inheriting `ItemListPageModelBase`, page type `ItemList`, policy `ItemList`. The category path is `{categorySlug}` or `{categorySlug}/{subcategorySlug}`.
2. `IItemListFilterDefinition.cs`: `string ParameterName`, `bool AppliesTo(string categoryPath)`, the control to render (`Select`, `Checkbox` or price range) with its allowed values, and a method that writes the parsed value into the filter of `IItemListQuery`. Register in this folder the definitions the read model's filter supports among `rarity`, `exterior`, `price-from`, `price-to`, `stattrak` and `collection` (W10 for the rest).
3. Handler: parse `page`, `sort`, `direction`, `columns` and the filters (W6); call `IItemListQuery`; `null`, a page beyond the last and a filtered result with no rows are 404. 50 rows per page; default sort market capitalisation descending.
4. Shared partial `_ItemListBody.cshtml`, sections of specification 3.3 with the H2 texts of playbook 3.3: `component:Breadcrumb`; H1 and the above-the-fold line (item count, price range, data-updated line); the filter form (GET, in `<details>` below 768 px) with `component:FormField`, `component:Select`, `component:Checkbox`, a `component:Button` "Apply filters" and a "Clear" link; "Items": `component:DataTable` (image, name link, `component:RarityBadge`, `component:PriceDisplay`, change columns, `component:Sparkline`) with `component:Pagination`; "Group summary": 2 to 4 sentences from `seo:descriptive-text-group`; "Related groups": sibling and parent links from `seo:link-modules`; `Rail` and `AfterContent` slots.
5. Metadata: playbook 3.2 row List; index state per W3; `IItemListNodeBuilder.Build` with the rows shown and `firstPosition` for the page; cache tags of the table.
6. End-to-end: `/cs2/rifles/ak-47/` lists `AK-47 | Redline`; sorting by price changes the first row; `?page=99` is a 404; all with JavaScript off. Integration paths `/cs2/rifles/` and `/cs2/rifles/ak-47/`.

**Acceptance.**
- [ ] `?sort=price&direction=ascending` has the bare path as canonical; `?page=2` is self-canonical with the title suffix.
- [ ] `/cs2/cases/` is not answered by this page (literal routes win).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Class filters for stickers, agents and charms (`WEB-025`). The watchlist button column (workstream ACC). Computing index states (workstream ING).

### WEB-020 Item page shell: header, headline, variant selector, marketplace comparison

- Phase: 0
- Size: L
- Model: senior
- Provides: page:cs2-item
- Depends on: milestone:design-foundation, WEB-007, read-model:ItemPageQuery, read-model:MarketplaceComparisonQuery, seo:title-patterns, seo:image-alternative-text, seo:structured-data-item, component:Breadcrumb, component:ItemImage, component:RarityBadge, component:PriceDisplay, component:FreshnessBadge, component:Badge, component:Button, component:VariantSelector, component:MarketplaceComparisonTable, component:EmptyState, component:AdvertisingSlot, component:ValidationSlot, contract:IOutboundMarketplaceLinkBuilder, feature:affiliate-disclosure
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/Item/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/Item/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/Item/`, `site/tests/VirtualEconomyIndex.EndToEnd/Items/Item/`
- Read first: `docs/02-product-specification.md` sections 2.1, 2.3, 2.4 and 3.4 (sections 1 to 5); `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Item), 3.3 (row Item), 3.5, 5.1, 5.2 and 6.3; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/09-interface-design-system.md` sections 4.1, 4.3 and 11.1; `docs/07-data-model.md` section 7 (rows `ItemPage`, `MarketplaceComparison`); decisions SEO-4, PROD-1, MON-5, URL-2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The item page `/cs2/items/{item}/`, the main search entry page, with its first five sections and the host for the rest. The variant page reuses its body.

**Steps.**
1. `Item.cshtml` with `@page "/{gameSlug:game}/items/{itemSlug}/"` and `ItemModel`, page type `Item`, policy `ItemPage`. `ItemPageContext.cs`: a sealed record with the properties `Item` (`ItemPageReadModel`), `SelectedVariant` (the variant record of that read model), `IsVariantPage` (`bool`), `Comparison` (the read model of `IMarketplaceComparisonQuery`) and `Range` (`ChartRange`). `ItemPageContextFactory.cs` builds it from `IItemPageQuery` and `IMarketplaceComparisonQuery` for the default variant (specification 2.1); `range` accepts `7-days`, `30-days` and `90-days` (default), anything else is a 404.
2. Shared partial `_ItemPageBody.cshtml` (model: context plus hosted sections): `component:Breadcrumb`; section 1: H1, `component:RarityBadge`, `<item-image size="256" priority>`; section 2: `component:PriceDisplay` Large with the 24 hour change, a second change for 7 days, the cheapest marketplace with its price, `component:FreshnessBadge`, a `component:Badge` "Low confidence" when the reference price rests on 1 or 2 marketplaces, the data-updated line, and the primary `component:Button` "View on {CheapestMarketplace}" (placement `ItemSummary`, W17); hosted sections 300 to 399; section 4 "Variants": `component:VariantSelector` with `CurrentVariant` set on a variant page, omitted when the item has one variant; section 5 "Price by marketplace": `<affiliate-disclosure />`, then `component:MarketplaceComparisonTable` in the read model's order with every row link built with placement `ComparisonTable` (W17), then `<vc:validation-slot name="item-page-after-comparison" />`; hosted sections 550 to 699; `InContent` slot; hosted 700 to 1199; `InContent` slot; hosted 1200 and above; `AfterContent` slot; in the rail `<vc:validation-slot name="item-page-sidebar" />` above the `Rail` slot.
3. States of specification 2.3: no current price changes the headline and the button as W9 says; stale rows are passed to the table as stale.
4. Metadata: playbook 3.2 row Item; breadcrumb from the read model; index state from the read model; tags of the table. Structured data: `IProductNodeBuilder.Build` with full `ProductFacts` only when the item has exactly one variant; otherwise pass `LowestPrice: null` so only `WebPage` is emitted (SEO-4).
5. End-to-end: `/cs2/items/ak-47-redline/` shows the H1, a price of `$31.20`, a selector with 8 priced cells and four marketplace rows ordered by total buyer price. Integration paths: that page (200), `/cs2/items/sticker-crown-foil/` (`noindex, follow`), `/cs2/items/charm-lil-ava/` (404).

**Acceptance.**
- [ ] The multi-variant sample page has no `Product` node; the single-variant sample page has one with `priceCurrency` `USD`.
- [ ] Affiliate status changes no row order (unit test with a fake comparison).
- [ ] Every marketplace link on the page has the address and `rel` that `IOutboundMarketplaceLinkBuilder` returned.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sections 6 to 14 (`WEB-021` to `WEB-023`). Watch and alert buttons, the featured marketplace (`WEB-055`). The `/go/` endpoint and the disclosure text (workstream MON). The share card image (`component:ShareCard`).

### WEB-021 Item page: price history and statistic tiles

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-page-price-history
- Depends on: milestone:design-foundation, WEB-007, WEB-014, WEB-020, read-model:PriceHistoryQuery, read-model:VariantPageQuery, component:PriceChart, component:StatisticTile
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/PriceHistory/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/PriceHistory/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/PriceHistory/`, `site/tests/VirtualEconomyIndex.EndToEnd/Items/PriceHistory/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.3, 3.4 (sections 6 and 7) and 4 (metric definitions); `docs/03-search-engine-optimisation-playbook.md` sections 3.3 (row Item) and 3.5; `docs/09-interface-design-system.md` sections 4.1, 4.2, 6.1 and 6.5; `docs/07-data-model.md` section 7 (rows `PriceHistory`, `VariantPage`); decisions MON-1; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Sections 6 and 7 of the item page (and, through the shared context, of the variant page): the price chart and the statistic tiles.

**Steps.**
1. `PriceHistorySection : IPageSection<ItemPageContext>` (order 600, H2 "Price history", element identifier `chart`): `component:PriceChart` with the daily reference closes of the selected variant from `IPriceHistoryQuery` for `context.Range`; `LockedRanges` 1 year and All (they link to `/pricing/`; no locked point is in the HTML); `SeriesUrl` the item route of `WEB-014`; `Title` and `Summary` from the `.resx` with the alternative-text pattern of playbook 3.5. Fewer than two points: the component's empty state.
2. `StatisticsSection` (order 700, H2 "Liquidity and volume"): `component:StatisticTile` in `<dl class="statistic-grid">` for each value of specification 3.4 section 7 that `IVariantPageQuery` supplies for the selected variant (lowest ask, highest bid, spread in dollars and percent, 30 day high and low, all-time high and low with their dates in `Note`, 24 hour volume, listings, liquidity score with its label, market capitalisation, marketplaces tracked), each with `MethodologyUrl`. A missing value shows the missing-value dash; a tile is never left out, so the grid keeps its shape.
3. `PriceHistoryModule.cs` registers both sections.
4. End-to-end: on `/cs2/items/ak-47-redline/` the chart figure and its data table are present with JavaScript off; `?range=30-days` marks that range as current and keeps the bare canonical; with JavaScript on the chart still shows after scrolling to it.

**Acceptance.**
- [ ] `?range=1-year` answers 404 on the public page and the 1 year link points to `/pricing/`.
- [ ] Every tile label has a methodology link.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The series endpoint (`WEB-014`). The interactive upgrade script (workstream DES). Full history for subscribers (workstream ACC).

### WEB-022 Item page: wear range, contained in, index membership, tools

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-page-provenance
- Depends on: milestone:design-foundation, WEB-007, WEB-020, contract:IToolDescriptor, component:StatisticTile, component:DataTable, component:RarityBadge
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/Provenance/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/Provenance/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/Provenance/`, `site/tests/VirtualEconomyIndex.EndToEnd/Items/Provenance/`
- Read first: `docs/02-product-specification.md` sections 2.2 (row Float), 2.4, 3.4 (sections 8 to 11) and 3.8; `docs/03-search-engine-optimisation-playbook.md` sections 3.3 (row Item) and 6.2 (row Item); `docs/tasks/TLS-tools.md` tasks TLS-007, TLS-011 and TLS-018 (query parameter names); `docs/07-data-model.md` section 7 (row `ItemPage`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Sections 8 to 11 of the item page, from data the item read model already carries.

**Steps.**
1. `WearRangeSection : IPageSection<ItemPageContext>` (order 800, H2 "Wear range"): two `component:StatisticTile` (minimum and maximum float, two decimals) and the list of exteriors available. The design system has no float bar component, so none is drawn. `null` when the item has no float range (cases, stickers, agents, charms).
2. `ContainedInSection` (order 900, H2 "Contained in"): a `component:DataTable` with one row per containing case or capsule and the collection: name link, kind ("Case", "Capsule", "Collection"), rarity tier (`component:RarityBadge`), drop probability in percent. `null` when the source is unknown.
3. `IndexMembershipSection` (order 1000, H2 "Index membership"): one row per index that holds a variant of the item: index link, variant, weight in percent.
4. `ItemToolsSection` (order 1100, H2 "Tools for this item"): links to the fee, profit and trade-up calculators that are registered in `ToolCatalogue`, prefilled with the selected variant through the query parameter names the TLS tasks define; a tool that is not registered is not linked.
5. `ProvenanceModule.cs` registers the four.
6. End-to-end: `/cs2/items/ak-47-redline/` shows the wear range tiles and a tool link whose target answers 200; `/cs2/items/sticker-crown-foil/` has no "Wear range" heading.

**Acceptance.**
- [ ] Probabilities are shown with their methodology link and never with wording that invites opening a case (POS-5).
- [ ] No section queries the database: all four read `context.Item` only.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** A drawn float bar (follow-up for workstream DES). The tool pages (workstream TLS).

### WEB-023 Item page: related items, data summary, methodology links

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-page-related
- Depends on: milestone:design-foundation, WEB-007, WEB-020, seo:descriptive-text-item, seo:link-modules, component:ItemGrid, component:ItemCard
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/Related/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/Related/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/Related/`, `site/tests/VirtualEconomyIndex.EndToEnd/Items/Related/`
- Read first: `docs/02-product-specification.md` section 3.4 (sections 12 to 14) and 3.5; `docs/03-search-engine-optimisation-playbook.md` sections 3.4, 6.2 (rows Item and Variant) and 6.4; `docs/09-interface-design-system.md` section 4.4; `docs/07-data-model.md` section 7 (row `ItemPage`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Sections 12 to 14 of the item page: the related items grid, the generated "Data summary" and the methodology links.

**Steps.**
1. `RelatedItemsSection : IPageSection<ItemPageContext>` (order 1200, H2 "Related items"): `component:ItemGrid` with up to 8 cards chosen from the read model's related items by `seo:link-modules` (4 same weapon, 2 same collection, 2 same price band; specification 3.4 section 12). `null` below 2 cards.
2. `DataSummarySection` (order 1300, H2 "Data summary"): the sentences of `seo:descriptive-text-item` for the selected variant, 3 to 6 on an item page and exactly 2 when `context.IsVariantPage` (specification 3.5). No other prose is written; `null` when fewer than 2 sentences qualify.
3. `MethodologyLinksSection` (order 1400): a list of links to `/methodology/reference-price/`, `/methodology/spread/`, `/methodology/liquidity-score/`, `/methodology/price-change/` and `/methodology/market-capitalisation/`, plus up to 3 articles and 5 glossary terms when `seo:link-modules` supplies them.
4. `RelatedModule.cs` registers the three.
5. End-to-end: `/cs2/items/ak-47-redline/` shows a "Data summary" with at least 3 sentences, each containing a digit, and related cards that link to item pages.

**Acceptance.**
- [ ] The summary of a page is the same on two renders (stable phrasing).
- [ ] The item page has 20 to 40 links in its content modules on the sample page, counted by the integration test (playbook 6.2).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The sentence families (`seo:descriptive-text-item`). Editorial text per item (no source is specified). Automatic glossary links in fixed text (`seo:link-modules`).

### WEB-024 Variant page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-variant
- Depends on: milestone:design-foundation, WEB-007, WEB-020, read-model:ItemPageQuery, read-model:VariantPageQuery, read-model:MarketplaceComparisonQuery, seo:title-patterns, seo:structured-data-item, component:DataTable, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/Variant/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/Variant/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/Variant/`, `site/tests/VirtualEconomyIndex.EndToEnd/Items/Variant/`
- Read first: `docs/02-product-specification.md` sections 2.1, 2.3 and 3.5; `docs/03-search-engine-optimisation-playbook.md` sections 2.1, 3.2 (row Variant), 3.3 (row Variant), 3.6, 5.1 and 6.2 (row Variant); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `VariantPage`); decisions URL-2, SEO-4; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/items/{item}/{variant}/` shows the item page for one variant, with its own canonical, `noindex, follow` until the gate releases it, and `Product` structured data.

**Steps.**
1. `Variant.cshtml` with `@page "/{gameSlug:game}/items/{itemSlug}/{variantSlug}/"` and `VariantModel`, page type `Variant`, policy `ItemPage`. It builds an `ItemPageContext` with `ItemPageContextFactory` (`WEB-020`) for this variant, `IsVariantPage` true, and the comparison of this variant; an unknown variant is a 404. The view is the partial `~/Pages/Items/Item/_ItemPageBody.cshtml`, so every item section renders for the variant.
2. A link to the parent item is the first line under the H1 (playbook 3.3).
3. `OtherVariantsSection : IPageSection<ItemPageContext>` (order 750, H2 "Other variants"): only when `IsVariantPage`; a `component:DataTable` of all variants of the item with reference price, 30 day change, listings and liquidity score; the current variant is plain text, the others link to their pages.
4. Metadata: playbook 3.2 row Variant; canonical is the variant's own path, never the parent's; index state from `IVariantPageQuery` (W3). Structured data: `IProductNodeBuilder.Build` with full `ProductFacts` when the state is `Indexable` and a current price exists, otherwise with `LowestPrice: null`.
5. End-to-end: `/cs2/items/ak-47-redline/field-tested/` shows the H1 `AK-47 | Redline (Field-Tested)`, marks its cell in the selector and lists the other variants. Integration path the same; `/cs2/items/ak-47-redline/unknown/` is a 404.

**Acceptance.**
- [ ] A `NoIndex` variant page has `noindex, follow` and a self-referencing canonical.
- [ ] An `Indexable` variant with a current price has one `Product` node with `AggregateOffer`.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Releasing variants to the index (`seo:cohort-administration`). The demand test of playbook 2.4 (workstream ING).

### WEB-025 Sticker, agent and charm class pages

- Phase: 1
- Size: S
- Model: standard
- Provides: page:cs2-stickers, page:cs2-agents, page:cs2-charms
- Depends on: milestone:design-foundation, WEB-007, WEB-019, WEB-020, WEB-022, read-model:ItemListQuery, component:Select
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/Classes/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/ItemLists/Classes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/ItemLists/Classes/`, `site/tests/VirtualEconomyIndex.EndToEnd/ItemLists/Classes/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ItemListClasses.json`
- Read first: `docs/02-product-specification.md` sections 2.1 and 3.8; `docs/03-search-engine-optimisation-playbook.md` section 2.2; `docs/07-data-model.md` section 7 (row `ItemList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The lists of stickers, agents and charms work with the general template. Missing: the filters for tournament, team, finish and faction with their settings (`Web.ItemListClasses.json`) and their tests.

**Goal.** `/cs2/stickers/`, `/cs2/agents/` and `/cs2/charms/` work on the list template with their own filters, and their item pages render without variant selector and wear range.

**Steps.**
1. Add `IItemListFilterDefinition` classes (contract of `WEB-019`) in this folder: `tournament`, `team` and `finish` for the category path `stickers`; `faction` for `agents`. Each renders a `component:Select` whose values come from the read model. A filter the query's filter type cannot take is not registered (W10).
2. `ClassListOptions.cs` bound from `Pages:ItemLists:Classes` in `Configuration/Web.ItemListClasses.json`: the category slugs that are classes (`stickers`, `agents`, `charms`), so nothing in code names them.
3. `ClassesModule.cs` registers the definitions and the options.
4. No item page code is written here: the shell already omits the variant selector for one variant (`WEB-020`) and the wear range without a float range (`WEB-022`), and "Contained in" already labels capsules. This task proves it with tests.
5. Tests: unit tests of each definition; integration tests that `/cs2/stickers/` answers 200 with the tournament filter in the form, and that `/cs2/items/sticker-crown-foil/` has no variant selector table and no "Wear range" heading. End-to-end: filtering `/cs2/stickers/` by a team with no sticker is a 404; by an existing value keeps at least one row.

**Acceptance.**
- [ ] The class filters appear on the class lists only, not on `/cs2/rifles/`.
- [ ] The titles of class item pages come from `seo:title-patterns`; if it has no class pattern the Item pattern is used and the gap is reported.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The gate of 20 passing items for class lists (workstream ING). Patches, music kits and graffiti (later classes on the same template).

### WEB-026 Case list page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-case-list
- Depends on: milestone:design-foundation, WEB-007, WEB-014, read-model:ContainerListQuery, read-model:IndexPageQuery, read-model:IndexValuesQuery, seo:structured-data-item-list, component:Breadcrumb, component:DataTable, component:Pagination, component:StatisticTile, component:IndexChart, component:ItemImage, component:PriceDisplay, component:Sparkline, component:Badge, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Containers/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Containers/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Containers/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Containers/List/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Containers.json`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4, 3.6 (list sections and list title) and 4.1; `docs/03-search-engine-optimisation-playbook.md` sections 3.1, 4.4 and 5.1; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `ContainerList`); decisions POS-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/cases/` lists every container with price, expected value and return, under the case index.

**Steps.**
1. `CaseList.cshtml` with `@page "/{gameSlug:game}/cases/"` and `CaseListModel`, page type `ContainerList`, policy `ItemList`. `ContainerPagesOptions.cs` bound from `Pages:Containers`: `CaseIndexSlug` (default `cs2-case-index`) in `Configuration/Web.Containers.json`.
2. View: `component:Breadcrumb`; H1 and a two-sentence introduction from the `.resx` (W15); data-updated line; a `component:StatisticTile` with the case index value and change and a `component:IndexChart` of 90 days (`IIndexPageQuery` and `IIndexValuesQuery` for `CaseIndexSlug`; both omitted when the index is not found); a `component:DataTable` with the columns of specification 3.6 (image, name link, release date, drop status as `component:Badge`, reference price, 7 and 30 day change, listings, expected value, return on investment, sparkline), sortable through `sort` and `direction`, with `component:Pagination` (50 rows); `Rail` and `AfterContent` slots.
3. Metadata: the list title of specification 3.6; H1 `Counter-Strike 2 case prices`; description from the `.resx` with the case count and marketplace count as placeholders; `IndexState.Indexable`; `IItemListNodeBuilder.Build`.
4. `CasesNavigationEntryProvider.cs` with the entries of the navigation table; a `StaticSitemapPathSource` per game.
5. End-to-end: `/cs2/cases/` lists `Kilowatt Case` with a price and an expected value and links to its page. Integration path `/cs2/cases/`.

**Acceptance.**
- [ ] No text says "open" as an invitation and no link leaves the site (POS-5).
- [ ] Sorting links canonicalise to the bare path.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The case page (`WEB-027` to `WEB-029`). The expected value calculation (`calculator:CaseExpectedValue`, workstreams DAT and ING).

### WEB-027 Case page shell: header, headline, marketplace comparison

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-case
- Depends on: milestone:design-foundation, WEB-007, read-model:ContainerPageQuery, read-model:MarketplaceComparisonQuery, seo:title-patterns, seo:image-alternative-text, seo:structured-data-case, component:Breadcrumb, component:ItemImage, component:PriceDisplay, component:FreshnessBadge, component:Badge, component:Button, component:MarketplaceComparisonTable, component:AdvertisingSlot, contract:IOutboundMarketplaceLinkBuilder, feature:affiliate-disclosure
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Containers/Case/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Containers/Case/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Containers/Case/`, `site/tests/VirtualEconomyIndex.EndToEnd/Containers/Case/`
- Read first: `docs/02-product-specification.md` sections 2.3, 2.4, 3.6 (case page sections 1 to 4) and 4.1; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Case), 3.3 (row Case), 5.1 and 5.3; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/09-interface-design-system.md` section 11.4; `docs/07-data-model.md` section 7 (row `ContainerPage`); decisions POS-5, SEO-4; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/cases/{case}/` with its header, headline and marketplace table, and the host for the expected value and contents sections.

**Steps.**
1. `Case.cshtml` with `@page "/{gameSlug:game}/cases/{containerSlug}/"` and `CaseModel`, page type `Case`, policy `ItemPage`. Context record `CasePageContext` with the properties `Container` (`ContainerPageReadModel`), `Comparison` (the read model of `IMarketplaceComparisonQuery`) and `Range` (`ChartRange`), built from `IContainerPageQuery` and `IMarketplaceComparisonQuery` for the container's variant; `range` as in `WEB-020`.
2. View: `component:Breadcrumb` (Home, game, Cases, case); H1; `<item-image size="256" priority>`; headline with the four above-the-fold values of playbook 3.3: case price (`component:PriceDisplay` Large), expected value with its ratio to the price, drop status (`component:Badge`), 30 day change; `component:FreshnessBadge` and the data-updated line; the `component:Button` "Open the expected value calculator" linking to `/{game}/tools/case-expected-value/` prefilled with this case; hosted sections 300 to 399; "Price by marketplace": `<affiliate-disclosure />` and `component:MarketplaceComparisonTable` with row links of placement `ComparisonTable` (W17); hosted sections 450 to 999; `InContent` slot; hosted 1000 to 1199; `InContent` slot; hosted 1200 and above; `AfterContent` and `Rail` slots.
3. Metadata: playbook 3.2 row Case; index state from the read model; `ICaseNodeBuilder.Build(Metadata, containerSlug, facts)` with `ProductFacts` whose description holds no odds, return figure or gambling word.
4. States of specification 2.3 as on the item page (W9).
5. End-to-end: `/cs2/cases/kilowatt-case/` shows the H1, the case price, the expected value and marketplace rows. Integration path the same; an unknown case is a 404.

**Acceptance.**
- [ ] The page contains no "open now" wording and no link to a case-opening site (POS-5).
- [ ] With `StructuredData:CaseProduct:Mode` `None` the graph has no `Product` node.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Expected value panel and contents (`WEB-028`). Watch button and featured marketplace (`WEB-055`). Charts, tiles, facts, related cases (`WEB-029`). Choosing the `Product` test batch (`seo:structured-data-case`).

### WEB-028 Case page: expected value panel and contents table

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:case-page-contents
- Depends on: milestone:design-foundation, WEB-007, WEB-027, component:StatisticTile, component:DataTable, component:RarityBadge, component:PriceDisplay, component:RelativeTime
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Containers/Contents/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Containers/Contents/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Containers/Contents/`, `site/tests/VirtualEconomyIndex.EndToEnd/Containers/Contents/`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.6 (case page sections 8 and 9) and 4.1; `docs/03-search-engine-optimisation-playbook.md` section 3.3 (row Case); `docs/09-interface-design-system.md` sections 4.1, 4.3 and 11.4; `docs/07-data-model.md` section 7 (row `ContainerPage`); decisions POS-5, DATA-3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Sections 8 and 9 of the case page: what one opening is worth on average and what the case contains, as facts.

**Steps.**
1. `ExpectedValueSection : IPageSection<CasePageContext>` (order 800, H2 "Expected value"): `component:StatisticTile` for case price, key price, total cost, expected value, return on investment and chance of profit, each with the methodology link `/methodology/case-expected-value/`; the calculation time as `<time relative-to>` (`component:RelativeTime`). `null` when the read model has no expected value.
2. `ContentsSection` (order 900, H2 "Contents by rarity"): one `component:DataTable` per rarity tier, in descending rarity, with the tier name (`component:RarityBadge`) and the tier probability in the caption; columns: item link, per-item probability, price range across variants, probability-weighted value, contribution to the expected value in dollars and in percent. Items without a price show the missing value and are counted in a sentence under the table.
3. `ContentsModule.cs` registers both. Both read `context.Container` only.
4. End-to-end: `/cs2/cases/kilowatt-case/` shows the six tiles and at least one tier table whose rows link to item pages.

**Acceptance.**
- [ ] The percent contributions of all rows add up to 100 within rounding on the sample case (integration test).
- [ ] Every probability and every derived value has its source or methodology link (DATA-3).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The calculation (`calculator:CaseExpectedValue`). The calculator page (`page:tool-case-expected-value`).

### WEB-029 Case page: price chart, tiles, value chart, facts, related cases

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:case-page-history
- Depends on: milestone:design-foundation, WEB-007, WEB-014, WEB-027, read-model:PriceHistoryQuery, seo:descriptive-text-case, seo:link-modules, component:PriceChart, component:StatisticTile, component:ItemGrid, component:ItemCard
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Containers/History/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Containers/History/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Containers/History/`, `site/tests/VirtualEconomyIndex.EndToEnd/Containers/History/`
- Read first: `docs/02-product-specification.md` sections 3.6 (case page sections 5 to 7 and 10 to 13) and 3.4 (sections 6 and 7); `docs/03-search-engine-optimisation-playbook.md` sections 3.3 (row Case), 3.4 and 6.2 (row Case); `docs/09-interface-design-system.md` sections 4.2 and 6.4; `docs/07-data-model.md` section 7 (rows `ContainerPage`, `PriceHistory`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The remaining sections of the case page: price history, statistic tiles, case price against expected value, facts and related cases.

**Steps.**
1. `CasePriceHistorySection : IPageSection<CasePageContext>` (order 500, H2 "Price history", identifier `chart`): `component:PriceChart` as in `WEB-021`, with the case route of `WEB-014` as `SeriesUrl`.
2. `CaseStatisticsSection` (order 600): the tiles of specification 3.4 section 7 that the container read model supplies.
3. `ValueHistorySection` (order 1000, H2 "Price and expected value"): `component:PriceChart` of 90 days with the case price as the main series and the expected value as one comparison series, from the valuation history of the read model.
4. `CaseFactsSection` (order 1100, H2 "Data summary"): release date, drop status and collection link as a definition list, followed by the 3 to 6 sentences of `seo:descriptive-text-case`.
5. `RelatedCasesSection` (order 1200, H2 "Related cases"): `component:ItemGrid` of the cases `seo:link-modules` picks (nearest release dates), with links to the case index and the release page when the read model has them. `CaseMethodologySection` (order 1300): links to `/methodology/case-expected-value/` and `/methodology/reference-price/`.
6. `HistoryModule.cs` registers the six.
7. End-to-end: `/cs2/cases/kilowatt-case/` shows two chart figures, each with a data table, and a "Data summary" with at least 3 sentences.

**Acceptance.**
- [ ] The whole case page runs at most 8 SQL statements uncached with all sections registered.
- [ ] The value chart has a legend naming both series.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The series endpoint (`WEB-014`). The sentence families (`seo:descriptive-text-case`).

### WEB-030 Collection list page

- Phase: 1
- Size: S
- Model: fast
- Provides: page:cs2-collection-list
- Depends on: milestone:design-foundation, WEB-007, read-model:CollectionListQuery, seo:structured-data-item-list, component:Breadcrumb, component:DataTable, component:PriceDisplay, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Collections/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Collections/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Collections/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Collections/List/`
- Read first: `docs/02-product-specification.md` sections 2.4 and 3.7; `docs/03-search-engine-optimisation-playbook.md` sections 3.1 and 5.1; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `CollectionList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/collections/` lists every collection with its item count and total value.

**Steps.**
1. `CollectionList.cshtml` with `@page "/{gameSlug:game}/collections/"` and `CollectionListModel`, page type `CollectionList`, policy `ItemList`.
2. View: `component:Breadcrumb`; H1 `Counter-Strike 2 collections`; a two-sentence introduction from the `.resx` (W15); data-updated line; a `component:DataTable` (collection link, item count, total value of one of each item through `component:PriceDisplay`, further columns the read model has), sortable; `Rail` and `AfterContent` slots. All collections are on one page.
3. Metadata: title `CS2 Collections: All Skins and Prices by Collection` and a description from the `.resx` (no playbook row exists for this hub); `IndexState.Indexable`; `IItemListNodeBuilder.Build`.
4. `CollectionsNavigationEntryProvider.cs` (footer "Collections") and a `StaticSitemapPathSource` per game.
5. End-to-end: `/cs2/collections/` lists `The Kilowatt Collection` with a link to its page. Integration path `/cs2/collections/`.

**Acceptance.**
- [ ] Every row links to a path the read model supplied.
- [ ] The title is at most 60 characters and the description 120 to 155.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The collection page (`WEB-031`).

### WEB-031 Collection page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-collection
- Depends on: milestone:design-foundation, WEB-007, read-model:CollectionPageQuery, seo:title-patterns, seo:structured-data-item-list, seo:descriptive-text-group, seo:link-modules, contract:IToolDescriptor, component:Breadcrumb, component:StatisticTile, component:DataTable, component:RarityBadge, component:ItemImage, component:PriceDisplay, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Collections/Collection/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Collections/Collection/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Collections/Collection/`, `site/tests/VirtualEconomyIndex.EndToEnd/Collections/Collection/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4 and 3.7; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Collection), 3.3 (row Collection, list), 3.4, 5.1 and 6.2 (row Collection); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `CollectionPage`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/collections/{collection}/` shows every skin of a collection by rarity with prices, float ranges and trade-up paths.

**Steps.**
1. `Collection.cshtml` with `@page "/{gameSlug:game}/collections/{collectionSlug}/"` and `CollectionModel`, page type `Collection`, policy `ItemPage`.
2. View, sections of specification 3.7 with the H2 texts of playbook 3.3: `component:Breadcrumb`; H1, data-updated line and `component:StatisticTile` for item count, cheapest item, most expensive item, cost of one of each item, release date; "Items": one `component:DataTable` per rarity tier (image, name link, float range, reference price, 30 day change, listings); `InContent` slot; "Trade-up paths": for each tier that has a tier above it, the cheapest input and the outcomes one tier above with prices, built by the pure class `TradeUpPathBuilder` from the items of the read model, with a link to the trade-up calculator when `ToolCatalogue` has it; `InContent` slot; "Cases": the cases that contain the collection; "Group summary": 2 to 4 sentences of `seo:descriptive-text-group`; "Related groups": up to 6 sibling collections from `seo:link-modules`; `AfterContent` and `Rail` slots.
3. Metadata: playbook 3.2 row Collection; index state per W3; `IItemListNodeBuilder.Build` with every item shown (at most 100).
4. Tests: `TradeUpPathBuilderTests` (cheapest input, top tier has no path, unpriced items are skipped).
5. End-to-end: `/cs2/collections/the-kilowatt-collection/` shows the tiles and at least one tier table whose rows link to item pages. Integration path the same.

**Acceptance.**
- [ ] `TradeUpPathBuilder` uses only prices from the read model and no probability arithmetic.
- [ ] A collection whose items have no price still answers 200 with the missing value in the price cells.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Trade-up probabilities and profit (`calculator:TradeUpContract`, workstream TLS). The gate of 70 percent passing items (workstream ING).

### WEB-032 Movers pages: gainers and losers

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-movers
- Depends on: milestone:design-foundation, WEB-007, read-model:MoversQuery, seo:title-patterns, seo:structured-data-item-list, component:Breadcrumb, component:Tabs, component:DataTable, component:FormField, component:Select, component:Button, component:ItemImage, component:PriceDisplay, component:Sparkline, component:EmptyState, component:AdvertisingSlot, component:ValidationSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Movers/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Movers/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Movers/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Movers/List/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4 and 3.9; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Movers), 3.2 (row Movers), 3.3 (row Movers), 3.6 and 5.1; `docs/06-architecture.md` sections 3.1, 3.3 and 8 (keys `Movers:*`); `docs/07-data-model.md` section 7 (row `Movers`); decisions PROD-8; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/movers/gainers/` and `/cs2/movers/losers/` show the 50 largest price moves among liquid variants, for three windows.

**Steps.**
1. `Gainers.cshtml` (`@page "/{gameSlug:game}/movers/gainers/"`) and `Losers.cshtml` (`@page "/{gameSlug:game}/movers/losers/"`), both inheriting `MoversPageModelBase`, page type `Movers`, policy `ItemList`, sharing `_MoversBody.cshtml`.
2. Parameters: `window` is `7-days` or `30-days` (absent means 24 hours; `24-hours` is a 404 so that one URL exists per view); filters `minimum-price` (dollars, at least `Movers:MinimumPrice`) and `category` (a category slug of the game). The canonical is always the bare path.
3. View, sections of specification 3.9: `component:Breadcrumb`; H1 and "as of" time (data-updated line); window links as `component:Tabs`; the filter GET form (`component:FormField`, `component:Select`, `component:Button`); H2 from playbook 3.3 and a `component:DataTable` of up to `Movers:ListSize` rows from `IMoversQuery` (rank, image, variant name link, reference price, change in the window, price at window start, 24 hour volume, liquidity score, `component:Sparkline`); `Rail` slot; a link to the opposite page and to `/indexes/`; H2 "How movers are filtered" with one paragraph from the `.resx` stating the eligibility rule with the configured numbers as placeholders; `<vc:validation-slot name="movers-page-footer" />` (W16); `AfterContent` slot.
4. No rows without a filter: `component:EmptyState` with status 200. No rows with a filter: 404 (W6). Index state per W3; `IItemListNodeBuilder.Build`; metadata from playbook 3.2 row Movers (gainers and losers variants).
5. `MoversNavigationEntryProvider.cs` (footer entries of the navigation table).
6. End-to-end: `/cs2/movers/gainers/` shows a ranked table whose first change is positive; the "7 days" tab loads `?window=7-days` with JavaScript off; the losers page links back. Integration path `/cs2/movers/gainers/`.

**Acceptance.**
- [ ] `?window=7-days` has the bare path as canonical.
- [ ] The first 10 rows are in the server HTML (playbook 3.3).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The eligibility filter and hourly recalculation (workstream ING). "Get daily movers" (Phase 2, workstream ACC).

### WEB-033 Updates list page

- Phase: 1
- Size: S
- Model: fast
- Provides: page:cs2-update-list
- Depends on: milestone:design-foundation, WEB-007, read-model:GameUpdateListQuery, seo:structured-data-item-list, component:Breadcrumb, component:EmptyState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Updates/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Updates/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Updates/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Updates/List/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.UpdatesList.json`
- Read first: `docs/02-product-specification.md` section 3.10; `docs/03-search-engine-optimisation-playbook.md` sections 6.1 and 6.2 (rows Game hub and Release); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` sections 2.4 (`game_updates`) and 7 (row `GameUpdateList`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/updates/` lists the published release pages, newest first, so release pages have a parent hub and a breadcrumb target.

**Steps.**
1. `UpdateList.cshtml` with `@page "/{gameSlug:game}/updates/"` and `UpdateListModel`, page type `EditorialHub`, policy `Editorial`, tags `content` and the game tags. `UpdatesListOptions.cs` bound from `Pages:Updates`: `MaximumEntries` (default 100) in `Configuration/Web.UpdatesList.json`.
2. View: `component:Breadcrumb` (Home, game, Updates); H1 `Counter-Strike 2 updates`; one list entry per published update of `IGameUpdateListQuery.GetAsync(gameSlug, MaximumEntries)`: title link, date in `<time>`, update type. Upcoming events and updates without a published page are shown as text without a link. No entry: `component:EmptyState` linking to the game hub.
3. Metadata: title `CS2 Updates: New Cases, Collections and Price Effects` and a description from the `.resx` (no playbook row exists for this hub); `IndexState.Indexable`; `IItemListNodeBuilder.Build` with the linked entries.
4. A `StaticSitemapPathSource` per game.
5. End-to-end: `/cs2/updates/` shows the H1 and, with the sample data, at least one dated entry. Integration path `/cs2/updates/`.

**Acceptance.**
- [ ] An update with status `Detected` or `Drafted` never has a link.
- [ ] The page answers 200 with an empty list.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The release page (`WEB-034`). Detecting updates (workstream ING). Event mode (workstream GRO).

### WEB-034 Update and release page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:cs2-update
- Depends on: milestone:design-foundation, WEB-007, WEB-004, read-model:UpdatePageQuery, seo:title-patterns, seo:structured-data-article, seo:cache-headers, component:Breadcrumb, component:Callout, component:DataTable, component:RarityBadge, component:PriceDisplay, component:MoversList, component:AuthorBox, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Updates/Update/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Updates/Update/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Updates/Update/`, `site/tests/VirtualEconomyIndex.EndToEnd/Updates/Update/`
- Read first: `docs/02-product-specification.md` sections 2.7 (release exception) and 3.10; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Release), 3.3 (row Release), 4.9, 5.5, 6.2 (row Release) and 7.2; `docs/06-architecture.md` sections 3.1, 3.3 and 3.4; `docs/tasks/SEO-search-plumbing.md` task SEO-009 step 1 (`BuildForUpdate`); `docs/07-data-model.md` section 7 (row `UpdatePage`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/updates/{slug}/` shows what an update added, at what prices, and what the market did since, around a hand-written text. Speed after a release matters most, so the page is cached for 60 seconds during its first week.

**Steps.**
1. `Update.cshtml` with `@page "/{gameSlug:game}/updates/{updateSlug}/"` and `UpdateModel : EditorialPageModel`, page type `Release`, policy `Update`. Call `IUpdatePageQuery`; `null` is a 404. Load the text with `LoadDocumentAsync` for the same path; a missing or draft file is a 404.
2. Before returning the page set `Response.Headers.CacheControl` to `ICacheControlHeaderBuilder.BuildForUpdate(publishedOn)`. Tags: `content` and the game tags.
3. View, sections of specification 3.10 with the H2 texts of playbook 3.3: `component:Breadcrumb` (Home, game, Updates, title); H1, published and updated dates, author link; summary: the 3 `takeaways` in a `component:Callout` (variant Takeaways); "New items": `component:DataTable` of the released items with `component:RarityBadge`, first observed price, current reference price and change since first observation, or the text "Price pending" until a first observed price exists; `InContent` slot; "The case or collection": links to the released containers and collections; "What changed": index change since the update and a `component:MoversList` of the top 5 movers since the update, then the body through `_ContentBody` with `InContentSlotCount` 1; "Related": previous and next release pages and the game hub; sources list; `component:AuthorBox`; `AfterContent` and `Rail` slots.
4. Metadata: playbook 3.2 row Release (description from front matter); `IArticleNodeBuilder.Build`; Open Graph type `article`; index state per W3.
5. End-to-end: with the sample update and a fixture file, the page shows the H1, the takeaways and a table row with "Price pending" or a price. Integration: the `Cache-Control` has `s-maxage=60` inside the release window and the configured value after it (`FakeTimeProvider`).

**Acceptance.**
- [ ] The release-window header is set by the page and not overwritten by the cache header filter.
- [ ] Every new item links to its item page only when the read model supplies the path.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Drafting the text (`content:release-templates`, playbook 7.2). IndexNow pings and the edge purge on publish (`seo:indexnow`, workstream ING). "Track these prices" (Phase 2).

### WEB-035 Marketplace list page

- Phase: 1
- Size: S
- Model: standard
- Provides: page:marketplace-list
- Depends on: milestone:design-foundation, WEB-007, read-model:MarketplaceListQuery, seo:structured-data-core, component:Breadcrumb, component:DataTable, component:Badge, component:RelativeTime, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Marketplaces/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Marketplaces/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Marketplaces/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Marketplaces/List/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.4 and 3.11; `docs/03-search-engine-optimisation-playbook.md` section 5.1 (row Marketplace, comparison, tool); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `MarketplaceList`); decisions POS-2, POS-5, DATA-4, MON-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/marketplaces/` compares every displayed marketplace on fees, price level and coverage.

**Steps.**
1. `MarketplaceList.cshtml` with `@page "/marketplaces/"` and `MarketplaceListModel`, page type `MarketplaceList`, policy `Marketplace`, tag `prices:all`.
2. View, sections of specification 3.11: `component:Breadcrumb`; H1 and introduction from the `.resx` (W15); data-updated line; a `component:DataTable` with the columns of specification 3.11 the read model supplies (marketplace name linking to its profile, type as `component:Badge`, seller fee, buyer fee, cash-out possible, items tracked, share of tracked items where it has the lowest ask, median price against Steam in percent, updated as `<time relative-to>`), default order by name, sortable; `InContent` slot; a section "What is not listed and why" from the `.resx`: gambling sites (POS-5) and sites without a permitted data source (DATA-4), naming no site; a link to `/methodology/marketplace-fees/`.
3. Metadata: title, description and H1 of specification 3.11 through the `.resx` (the playbook has no row for this list); `IndexState.Indexable`; `IWebPageNodeBuilder.Build(Metadata)`.
4. `MarketplacesNavigationEntryProvider.cs` with the entries of the navigation table; a `StaticSitemapPathSource` for `/marketplaces/`.
5. End-to-end: `/marketplaces/` lists Skinport with a seller fee and links to `/marketplaces/skinport/`. Integration path `/marketplaces/`.

**Acceptance.**
- [ ] The order of rows does not depend on affiliate status (MON-5).
- [ ] No row links to a profile whose path the read model did not supply.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Profiles (`WEB-036`, `WEB-037`) and comparisons (`WEB-038`). Fee values (configuration, `contract:IMarketplaceFeeScheduleProvider`).

### WEB-036 Marketplace profile shell: tiles, fee table, price level

- Phase: 1
- Size: M
- Model: standard
- Provides: page:marketplace-profile
- Depends on: milestone:design-foundation, WEB-007, read-model:MarketplacePageQuery, seo:title-patterns, seo:structured-data-core, component:Breadcrumb, component:StatisticTile, component:DataTable, component:PriceChart, component:Button, component:Badge, component:AdvertisingSlot, contract:IOutboundMarketplaceLinkBuilder
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Marketplaces/Profile/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Marketplaces/Profile/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Marketplaces/Profile/`, `site/tests/VirtualEconomyIndex.EndToEnd/Marketplaces/Profile/`
- Read first: `docs/02-product-specification.md` sections 2.2, 2.3 and 3.12 (sections 1 to 3); `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Marketplace profile), 3.2 (row Marketplace), 3.3 (row Marketplace) and 5.1; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `MarketplacePage`); decisions MON-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/marketplaces/{marketplace}/` with the data sections of the profile and the host for the editorial sections.

**Steps.**
1. `MarketplaceProfile.cshtml` with `@page "/marketplaces/{marketplaceSlug}/"` and `MarketplaceProfileModel`, page type `MarketplaceProfile`, policy `Marketplace`. Context `MarketplaceProfileContext(MarketplacePageReadModel Marketplace)`; `null` is a 404.
2. View with the H2 texts of playbook 3.3: `component:Breadcrumb` (Home, Marketplaces, name); H1 and logo (alternative text is the name); data-updated line; `component:StatisticTile` for the values of specification 3.12 section 1 that the read model supplies (seller, buyer, deposit and withdrawal fee, items tracked, price level against the cross-market median, founded, operator and country); the `component:Button` "Visit {Marketplace}" built with placement `MarketplaceProfile` (W17); "Fees": a `component:DataTable` of every configured fee with the date it was last checked; "Price level": `component:PriceChart` with `Unit` Percent from the history series of the read model, 90 days; `InContent` slot; "Coverage": items priced per game; hosted sections 400 and above ("Compare with" is among them); `AfterContent` and `Rail` slots.
3. Metadata: playbook 3.2 row Marketplace; index state from the read model (W3); `IWebPageNodeBuilder.Build(Metadata)` with the description.
4. End-to-end: `/marketplaces/skinport/` shows the H1, a seller fee tile and the fee table. Integration path the same; an unknown slug is a 404.

**Acceptance.**
- [ ] Every fee row shows its "last checked" date.
- [ ] The page emits no `review`, rating or `FAQPage` markup.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** "Cheapest here", the review text, questions and comparison links (`WEB-037`). The `/go/` endpoint and the affiliate label text (workstream MON).

### WEB-037 Marketplace profile sections: cheapest items, review, comparisons

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:marketplace-profile-sections
- Depends on: milestone:design-foundation, WEB-007, WEB-004, WEB-036, seo:link-modules, component:DataTable, component:PriceDisplay, component:Notice, component:AuthorBox
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Marketplaces/ProfileSections/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Marketplaces/ProfileSections/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Marketplaces/ProfileSections/`, `site/tests/VirtualEconomyIndex.EndToEnd/Marketplaces/ProfileSections/`
- Read first: `docs/02-product-specification.md` sections 3.12 (sections 4 to 7) and 9.2 (marketplace profile text, disclosure rules); `docs/03-search-engine-optimisation-playbook.md` sections 3.3 (row Marketplace), 5.8 and 6.2 (row Marketplace); `docs/05-monetisation-plan.md` section 5.3; `docs/07-data-model.md` section 7 (row `MarketplacePage`); decisions MON-5, SEO-4; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The profile has the items that are cheapest there, fees, disclosure and links to comparisons; review texts exist in `content/marketplaces/`. Missing: the review text on the page with author and date, and the link to the profit calculator.

**Goal.** Sections 4 to 7 of the marketplace profile, each an `IPageSection<MarketplaceProfileContext>`.

**Steps.**
1. `CheapestHereSection` (order 400, H2 "Cheapest here"): a `component:DataTable` of up to 20 items where this marketplace has the lowest ask, with the saving against the second lowest, from the read model; `null` when the read model has no such list (W10).
2. `ReviewSection` (order 500): the profile text loaded with `IContentDocumentService.GetByUrlPathAsync("/marketplaces/{slug}/")`, rendered through `_ContentBody` with `InContentSlotCount` 0; the questions and answers are plain headings of that text. When front matter `disclosure` is `affiliate`, a `component:Notice` with the one-sentence disclosure and a link to `/legal/affiliate-disclosure/` stands above the text. Below it: author, reviewer and review date, and `component:AuthorBox`. `null` when no published file exists.
3. `CompareWithSection` (order 700, H2 "Compare with"): links to the comparison pages `seo:link-modules` supplies for this marketplace (at most 5), a link to the profit calculator prefilled with this marketplace, and a link to `/methodology/marketplace-fees/`.
4. `ProfileSectionsModule.cs` registers the three.
5. End-to-end: with a published fixture text, `/marketplaces/skinport/` shows the review headings and, for a fixture with `disclosure: affiliate`, the disclosure sentence above the first link. Integration path the same.

**Acceptance.**
- [ ] The review carries no star rating and no `FAQPage` markup.
- [ ] The profile answers 200 without a review file (the gate, not the page, keeps it out of the index).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:marketplace-profile-skinport` and the other CNT profile tasks). The shell (`WEB-036`).

### WEB-038 Marketplace comparison page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:marketplace-comparison
- Depends on: milestone:design-foundation, WEB-007, read-model:MarketplaceVersusQuery, seo:title-patterns, seo:structured-data-core, contract:IToolDescriptor, component:Breadcrumb, component:DataTable, component:PriceDisplay, component:StatisticTile, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Marketplaces/Comparison/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Marketplaces/Comparison/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Marketplaces/Comparison/`, `site/tests/VirtualEconomyIndex.EndToEnd/Marketplaces/Comparison/`
- Read first: `docs/02-product-specification.md` sections 2.2 and 3.13; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Comparison), 3.2 (row Comparison), 3.3 (row Comparison), 4.2, 5.1, 6.2 (row Comparison) and 7.3; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `MarketplaceVersus`); decisions section 5 (alphabetical order is canonical), MON-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/marketplaces/{a}-vs-{b}/` compares two marketplaces on fees and prices. The alphabetical order is the only URL; the reverse order redirects.

**Steps.**
1. `MarketplaceComparison.cshtml` with `@page "/marketplaces/{firstSlug}-vs-{secondSlug}/"` and `MarketplaceComparisonModel`, page type `MarketplaceComparison`, policy `Marketplace`, tags for both marketplaces.
2. Handler: equal slugs are a 404. When `string.CompareOrdinal(firstSlug, secondSlug)` is above 0, return `RedirectPermanent` to `/marketplaces/{secondSlug}-vs-{firstSlug}/` (status 301, one hop) without calling the query. Otherwise call `IMarketplaceVersusQuery`; `null` is a 404.
3. View, sections of specification 3.13 with the H2 texts of playbook 3.3: `component:Breadcrumb` (Home, Marketplaces, "{A} vs {B}"); H1; data-updated line; the above-the-fold two-column table (fee, price level, items priced, share of items where each is cheaper); a verdict of up to 3 bullets built by the pure class `ComparisonVerdictBuilder` from the read model (lower seller fee, lower average price, larger coverage), each stating its number; "Fees": side-by-side `component:DataTable`; "Prices": overlap count, average difference, and a `component:DataTable` of the sample items with the price on each and the difference; `InContent` slot; "Liquidity": listing depth columns the read model has; "Method": one paragraph from the `.resx` and methodology links; links to both profiles and to the profit calculator prefilled with both; `AfterContent` and `Rail` slots.
4. Metadata: playbook 3.2 row Comparison; index state from the read model or the resolver (W3); `IWebPageNodeBuilder.Build(Metadata)`.
5. Tests: `ComparisonVerdictBuilderTests` (ties produce no bullet). End-to-end: `/marketplaces/skinport-vs-waxpeer/` shows the H1 and the fee table; `/marketplaces/waxpeer-vs-skinport/` ends there after one redirect. Integration: the redirect has status 301.

**Acceptance.**
- [ ] The verdict names a marketplace only together with the number that supports it and uses no recommendation wording.
- [ ] The reverse-order URL never renders a page.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Editorial paragraphs per pair (no content task exists; specification 3.13 section 6 is omitted until one does). The gate (workstream ING).

### WEB-039 Index list page

- Phase: 1
- Size: S
- Model: fast
- Provides: page:index-list
- Depends on: milestone:design-foundation, WEB-007, read-model:IndexListQuery, seo:structured-data-core, component:Breadcrumb, component:DataTable, component:PriceDisplay, component:Sparkline, component:EmptyState, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Indexes/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Indexes/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Indexes/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/Indexes/List/`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.14 (list sections) and 4.2; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `IndexList`); decisions POS-3, PROD-3, PROD-6; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/indexes/` lists every published index with value, changes and a one-sentence definition.

**Steps.**
1. `IndexList.cshtml` with `@page "/indexes/"` and `IndexListModel`, page type `IndexList`, policy `Index`, one `index:{indexIdentifier}` tag per row.
2. View: `component:Breadcrumb`; H1 `Indexes`; data-updated line; a `component:DataTable`, one row per index of `IIndexListQuery`: name link, value with two decimals, 24 hour, 7 day and 30 day change, `component:Sparkline` (90 days when the read model has them), the one-sentence definition; a paragraph from the `.resx` on the daily close at 00:00 Coordinated Universal Time and the open licence (PROD-6) with a link to `/methodology/index-rules/`. No index: `component:EmptyState`.
3. Metadata: title `Virtual Item Market Indexes` (the brand suffix is added by the helper of `seo:title-patterns`) and a description from the `.resx` (neither document has a pattern for this list); `IndexState.Indexable`; `IWebPageNodeBuilder.Build(Metadata)`.
4. `IndexesNavigationEntryProvider.cs` with the entries of the navigation table; a `StaticSitemapPathSource` for `/indexes/`.
5. End-to-end: `/indexes/` lists the sample indexes and each name links to a page that answers 200. Integration path `/indexes/`.

**Acceptance.**
- [ ] Index values show two decimals and the change cells show sign and arrow.
- [ ] The page answers 200 with no index.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The index page (`WEB-040`). Index calculation (workstream ING).

### WEB-040 Index page

- Phase: 1
- Size: L
- Model: standard
- Provides: page:index
- Depends on: milestone:design-foundation, WEB-007, WEB-014, read-model:IndexPageQuery, read-model:IndexValuesQuery, read-model:MarketCapitalisationQuery, seo:title-patterns, seo:structured-data-dataset, component:Breadcrumb, component:PriceDisplay, component:IndexChart, component:StatisticTile, component:DataTable, component:Callout, component:IndexCard, component:AdvertisingSlot, component:ValidationSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Indexes/Index/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Indexes/Index/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Indexes/Index/`, `site/tests/VirtualEconomyIndex.EndToEnd/Indexes/Index/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.IndexPage.json`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.14 (index page sections) and 4.2; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Index), 3.2 (row Index), 3.3 (row Index), 5.1, 5.4 and 6.2 (row Index); `docs/06-architecture.md` sections 3.1, 3.3 and 6 (paragraph "Index CSV download"); `docs/07-data-model.md` section 7 (rows `IndexPage`, `IndexValues`, `MarketCapitalisation`); decisions POS-3, PROD-3, PROD-6; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/indexes/{index}/` shows an index with its chart, constituents, methodology summary and a ready-to-quote citation.

**Steps.**
1. `Index.cshtml` with `@page "/indexes/{indexSlug}/"` and `IndexModel`, page type `Index`, policy `Index`. `range` as in `WEB-020`. Context `IndexPageContext(IndexPageReadModel Index, ChartRange Range)` for the section host. `IndexPageOptions.cs` bound from `Pages:Indexes` in `Configuration/Web.IndexPage.json`: `MarketCapitalisationIndexSlug` (default `cs2-market-capitalisation`), `ApiOrigin` (default `https://api.virtualeconomyindex.com`).
2. View, sections of specification 3.14 with the H2 texts of playbook 3.3: `component:Breadcrumb` (Home, Indexes, name); H1; headline: value, 24 hour change, last daily close with its date; data-updated line; hosted sections 200 to 299; "Chart": `component:IndexChart` from `IIndexValuesQuery` with the index route of `WEB-014`, 1 year and All locked; `component:StatisticTile` for 7 day, 30 day and 1 year change, all-time high and low with dates, constituents, base date, last rebalance; `InContent` slot; "Constituents": `component:DataTable` (rank, variant link, weight in percent, reference price, 24 hour change, contribution to the 24 hour change in points); for the slug `MarketCapitalisationIndexSlug` instead the top 100 contributors and value by category from `IMarketCapitalisationQuery`; "Methodology summary": about 100 words from the `.resx` per index key with the link to the read model's methodology path; "Cite this index": a `component:Callout` with the value, the close date and the permanent link as plain text; hosted sections 700 to 799; when `Features:PublicApi` is true a link "Daily closes (CSV)" to `{ApiOrigin}/v1/indexes/{slug}/history.csv`; other indexes as `component:IndexCard`; `<vc:validation-slot name="index-page-footer" />` (W16); `AfterContent` and `Rail` slots.
3. Metadata: playbook 3.2 row Index; index state from the read model (W3); `IDatasetNodeBuilder.Build` with `DownloadUrl` only when `Features:PublicApi` is true.
4. End-to-end: the first index of `/indexes/` shows its value with two decimals, the chart with its data table, a constituents row linking to a variant or item page, and the citation text. Integration path: that index; an unknown slug is a 404.

**Acceptance.**
- [ ] The citation holds the same value and date as the headline.
- [ ] No slug is written in code: the tests take slugs from the sample data.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The watch and alert links (`WEB-055`). The embed snippet (`WEB-056`). The CSV resource itself (workstream API).

### WEB-041 Learn hub and article pages

- Phase: 1
- Size: M
- Model: standard
- Provides: page:learn-hub, page:learn-article
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:structured-data-article, seo:link-modules, component:ArticleLayout, component:AuthorBox, component:Callout, component:Breadcrumb, component:Pagination, component:EmptyState, component:AdvertisingSlot, contract:IToolDescriptor, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Learn/Articles/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Learn/Articles/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Learn/Articles/`, `site/tests/VirtualEconomyIndex.EndToEnd/Learn/Articles/`
- Read first: `docs/02-product-specification.md` sections 3.17, 9.1 and 9.2; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Article), 4.4, 5.5 and 6.2 (row Article); `docs/09-interface-design-system.md` section 4.8 (ArticleLayout); `docs/tasks/DES-design-system.md` task DES-061 step 1 (`ArticleLayoutModel`); `docs/06-architecture.md` sections 3.1 and 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/learn/` lists articles and guides, and `/learn/{slug}/` renders one from `content/articles/` in the article layout with live data from short codes.

**Steps.**
1. `Article.cshtml` with `@page "/learn/{articleSlug}/"` and `ArticleModel : EditorialPageModel`, page type `Article`, policy `Editorial`, `Layout = "_ArticleLayout"`. After `LoadDocumentAsync`, fill `ViewData["ArticleLayout"]` with an `ArticleLayoutModel`: title, breadcrumb (Home, Learn, title), author fields from the author's content file, published and updated dates, the 3 takeaways, `Headings` from the body, `Sources` from front matter, `Related` (3 related articles from `seo:link-modules` and the first registered tool of `related-tools`).
2. Article view: reading time (`ReadingTime.Minutes`) and the body through `_ContentBody` with `InContentSlotCount` 2; the `AfterContent` slot. No rail slot: the rail belongs to the layout's table of contents. An article with `machine-assisted: true` shows the reviewer's name and review date under the byline. A file with affiliate disclosure shows the disclosure sentence above the body.
3. Metadata: front matter title and description; `IArticleNodeBuilder.Build`; Open Graph type `article` with dates and author path.
4. `LearnHub.cshtml` with `@page "/learn/"`, page type `EditorialHub`: `component:Breadcrumb`; H1 `Learn`; articles and guides newest first, 20 per page with `component:Pagination` (W6): title link, description, date, reading time; title `Learn: Counter-Strike 2 Trading Guides and Articles`; `IndexState.Indexable`. No article: `component:EmptyState`.
5. `LearnNavigationEntryProvider.cs` with the entries of the navigation table; a `StaticSitemapPathSource` for `/learn/`.
6. End-to-end: with fixture files `/learn/` links to an article; the article shows byline, takeaways, a table of contents entry per H2 and a resolved price short code. Integration path: the fixture article; a draft is a 404.

**Acceptance.**
- [ ] The JSON-LD graph of an article has one `Article` node with `datePublished` and `dateModified`.
- [ ] A short code that cannot be resolved shows the missing value and the page still answers 200.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:article-01` and the other CNT article tasks). The newsletter form (Phase 2, workstream ACC). Short code resolvers (`WEB-046` to `WEB-049`).

### WEB-042 Glossary hub and term pages

- Phase: 1
- Size: M
- Model: standard
- Provides: page:glossary-hub, page:glossary-term
- Depends on: milestone:design-foundation, WEB-007, WEB-004, seo:title-patterns, seo:structured-data-defined-term, seo:link-modules, component:GlossaryTermLayout, component:Breadcrumb, component:EmptyState, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Glossary/Terms/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Glossary/Terms/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Glossary/Terms/`, `site/tests/VirtualEconomyIndex.EndToEnd/Glossary/Terms/`
- Read first: `docs/02-product-specification.md` sections 3.18, 9.1 (rows `term`, `short-definition`) and 9.2; `docs/03-search-engine-optimisation-playbook.md` sections 3.2 (row Glossary), 5.1 and 6.2 (row Glossary); `docs/09-interface-design-system.md` section 4.8 (GlossaryTermLayout); `docs/tasks/DES-design-system.md` task DES-062 steps 1 and 2; `content/README.md` section 3 (glossary headings); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/glossary/` lists every term, and `/glossary/{term}/` renders one from `content/glossary/` in the glossary layout.

**Steps.**
1. `GlossaryTerm.cshtml` with `@page "/glossary/{termSlug}/"` and `GlossaryTermModel : EditorialPageModel`, page type `Glossary`, policy `Editorial`, `Layout = "_GlossaryTermLayout"`. Fill `ViewData["GlossaryTermLayout"]`: `Term` (front matter `term`), breadcrumb (Home, Glossary, term), `Definition` (front matter `short-definition`, HTML-encoded), `RelatedTerms` (3 to 6 from `related-terms`, each with the title of its file), `SeeAlso` (2 pages from `seo:link-modules`, else the registered tools of `related-tools`).
2. `GlossaryBodySplitter.cs` (pure): splits the body segments at the level 2 headings `Example` and `Related terms` of the glossary template. The segments before `Example` (the explanation) are the page body; the segments under `Example` fill the layout section `Example`; a segment under `Example` that came from a block short code fills `LiveExample` instead; the `Related terms` part of the body is dropped because the layout renders the list. If the layout has no place for the page body, convention W14 applies.
3. Slots: `InContent` once after the explanation, `AfterContent` at the end; no rail.
4. Metadata: playbook 3.2 row Glossary (description: the first sentence of the definition, trimmed to 155 characters); `IDefinedTermNodeBuilder.Build(Metadata, term, shortDefinition)`.
5. `GlossaryHub.cshtml` with `@page "/glossary/"`, page type `EditorialHub`: H1 `Glossary`; every published term (all pages of `ListAsync`) grouped by first letter, each with its short definition; title `Counter-Strike 2 Trading Glossary`; `IndexState.Indexable`; `GlossaryNavigationEntryProvider.cs` and a `StaticSitemapPathSource`.
6. Tests: `GlossaryBodySplitterTests`. End-to-end: with fixture files `/glossary/` links to `/glossary/float-value/`, which shows the definition, an example and related terms. Integration path `/glossary/float-value/`.

**Acceptance.**
- [ ] The definition is within the first 50 words of the page's main content.
- [ ] The JSON-LD graph has a `DefinedTerm` whose `inDefinedTermSet` is the glossary hub.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:glossary-batch-1` to `content:glossary-batch-6`). Automatic links from other pages to terms (`seo:link-modules`).

### WEB-043 Search results page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:search
- Depends on: milestone:design-foundation, WEB-007, read-model:SearchQuery, contract:RateLimitingPolicyNames, component:SearchResults, component:SearchBox, component:AdvertisingSlot
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Search/Results/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Search/Results/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Search/Results/`, `site/tests/VirtualEconomyIndex.EndToEnd/Search/Results/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SearchPage.json`
- Read first: `docs/02-product-specification.md` sections 2.4 and 3.20; `docs/03-search-engine-optimisation-playbook.md` section 3.6; `docs/06-architecture.md` sections 3.1, 3.3 (row "none"), 3.5 and 3.8; `docs/tasks/DES-design-system.md` task DES-055 steps 1 to 3; `docs/07-data-model.md` section 7 (row `Search`); decisions TECH-10; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/search/?q=` shows ranked results for items, cases, collections, marketplaces, articles and glossary terms. It works as a plain GET form and is never cached or indexed.

**Steps.**
1. `Search.cshtml` with `@page "/search/"` and `SearchModel`, page type `SearchResults`, no `OutputCache` attribute (so the response is `private, no-store`), `[EnableRateLimiting(RateLimitingPolicyNames.Search)]`, `Metadata.RobotsDirectiveOverride = "noindex, nofollow"`, title `Search: {Query}`.
2. `SearchPageOptions.cs` bound from `Pages:Search` in `Configuration/Web.SearchPage.json`: `MaximumResults` (default 100), `PageSize` (default 20). Parameters: `q` (trimmed, 2 to 80 characters), `type` (`items`, `cases`, `collections`, `marketplaces`, `articles`, `glossary`), `page`.
3. A missing or too short `q` renders the search form (`component:SearchBox`) and the three suggestions with status 200 and calls no query. Otherwise call `ISearchQuery.GetAsync(q, null, MaximumResults)` once, group the documents by type for the tabs (with counts), filter by `type`, and page in memory. A `type` outside the list or a page beyond the last is a 404.
4. View: `component:SearchResults` with `Query`, `Groups` ("All" first), `CurrentType`, `Rows` (name, path, image key, type label, reference price, 7 day change) and `Pagination`. The component renders the only `h1`, the tabs, the table and the empty state. `Rail` and `AfterContent` slots.
5. End-to-end: searching "redline" from the header form lands on `/search/?q=redline` with `AK-47 | Redline` in the results, with JavaScript off; a query with no match shows the empty state; `<b>x</b>` as a query is shown as text. Integration: `Cache-Control` is `private, no-store` and robots is `noindex, nofollow`.

**Acceptance.**
- [ ] The query text is HTML-encoded everywhere, including the title.
- [ ] One request runs one search query whatever the tab and page.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Suggestions while typing (`WEB-044`). Building search documents (`contract:ISearchDocumentBuilder`). The rate limiter itself (workstream FND).

### WEB-044 Search suggestions endpoint

- Phase: 1
- Size: S
- Model: fast
- Provides: feature:search-suggestions-endpoint
- Depends on: milestone:design-foundation, WEB-006, contract:IEndpointModule, contract:RateLimitingPolicyNames, read-model:SearchQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/PublicData/SearchSuggestions/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/PublicData/SearchSuggestions/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/PublicData/SearchSuggestions/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SearchSuggestions.json`
- Read first: `docs/09-interface-design-system.md` section 4.5 (SearchBox); `docs/tasks/DES-design-system.md` task DES-054 step 2 (expected JSON shape); `docs/06-architecture.md` sections 2.3, 3.5 and 3.8; `docs/07-data-model.md` section 7 (row `Search`); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**Goal.** `GET /search/suggestions.json?q=` feeds the search box combobox with at most 8 grouped suggestions.

**Steps.**
1. `SearchSuggestionsEndpointModule.cs` (`IEndpointModule`) maps `GET /search/suggestions.json` with `RequireRateLimiting(RateLimitingPolicyNames.Search)`. `SearchSuggestionsOptions.cs` bound from `PublicData:SearchSuggestions` in `Configuration/Web.SearchSuggestions.json`: `MaximumOptions` (default 8).
2. `q` is trimmed; fewer than 2 or more than 80 characters gives `{ "groups": [] }` with status 200 and no query. Otherwise call `ISearchQuery.GetAsync(q, null, MaximumOptions)`.
3. Body: `{ "groups": [ { "type": "items", "options": [ { "name", "url", "imageUrl", "priceText" } ] } ] }`. Groups in the order `items`, `cases`, `collections`, `marketplaces`, `articles` (glossary terms go into `articles`); empty groups are left out; inside a group the query's order is kept. `url` is the document's path; `imageUrl` is `IItemImageUrlProvider.GetUrl(imageKey, 64)` or `null`; `priceText` is `IDisplayFormatter.FormatPrice` of the reference price or `null`.
4. Headers: `Cache-Control: private, no-store`; no cookie is read or set.
5. Module and extension method (`AddSearchSuggestionsEndpoint`). Tests: the mapper (group order, limit, missing image and price); integration: `q=redline` returns the sample item in the `items` group; `q=a` returns no group; the header.

**Acceptance.**
- [ ] The shape equals the one `DES-054` states, property for property.
- [ ] The response never holds more than `MaximumOptions` options in total.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `search-suggestions.js` (workstream DES). Item suggestions for tool inputs (`feature:tool-item-suggestions`, workstream TLS).

### WEB-045 HTML sitemap page of all items

- Phase: 1
- Size: S
- Model: fast
- Provides: page:cs2-all-items
- Depends on: milestone:design-foundation, WEB-007, read-model:AllItemsPageQuery, seo:structured-data-core, component:Breadcrumb, component:Pagination, component:EmptyState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/AllItems/List/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/AllItems/List/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/AllItems/List/`, `site/tests/VirtualEconomyIndex.EndToEnd/AllItems/List/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 3.6, 4.4, 6.1, 6.5 and 6.6; `docs/06-architecture.md` sections 3.1 (row `AllItems/`) and 3.3; `docs/07-data-model.md` section 7 (row `AllItemsPage`); decisions section 5 and SEO-2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/cs2/all-items/` links every `Indexable` item page alphabetically, 500 per page, so each has a crawl path that does not depend on link modules.

**Steps.**
1. `AllItems.cshtml` with `@page "/{gameSlug:game}/all-items/"` and `AllItemsModel`, page type `AllItems`, policy `ItemList`.
2. Handler: page number per W6; `IAllItemsPageQuery.GetAsync(gameSlug, page)`; `null` and a page beyond the last are 404.
3. View: `component:Breadcrumb` (Home, game, All items); H1 `All Counter-Strike 2 items`; the total count; the links of this page as one list, grouped under a heading per first letter, the anchor being the item name (playbook 6.4); `component:Pagination` with `PageSize` 500. No table, no prices, no slot. No item: `component:EmptyState` linking to the game hub.
4. Metadata: title `All CS2 Items: Complete Price List` with the page suffix from `seo:title-patterns`; description from the `.resx`; each page self-canonical; `IndexState.Indexable`; `IWebPageNodeBuilder.Build(Metadata)`. A `StaticSitemapPathSource` yields page 1 per game only.
5. End-to-end: `/cs2/all-items/` lists `AK-47 | Redline` and not the `NoIndex` sample item `sticker-crown-foil`. Integration path `/cs2/all-items/`; `?page=99` is a 404.

**Acceptance.**
- [ ] Only `Indexable` items are linked (asserted against the sample data).
- [ ] A page holds at most 500 item links.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The link graph report (`seo:crawl-test`). The footer link to this page (workstream DES reads the navigation entries; the game hub links here in `WEB-017`).

### WEB-046 Short codes: inline values

- Phase: 1
- Size: L
- Model: standard
- Provides: feature:short-codes-inline
- Depends on: WEB-003, milestone:design-foundation, read-model:ItemPageQuery, read-model:VariantPageQuery, read-model:ContainerPageQuery, read-model:IndexPageQuery, read-model:MarketCapitalisationQuery, read-model:MarketplacePageQuery, read-model:MarketplaceListQuery, read-model:GameHubQuery, contract:IOutboundMarketplaceLinkBuilder
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/InlineShortCodes/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Content/InlineShortCodes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/InlineShortCodes/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ContentInlineShortCodes.json`
- Read first: `content/README.md` section 4 (inline value codes); `docs/02-product-specification.md` sections 2.2, 2.3 and 9.2; `docs/07-data-model.md` section 7; `docs/09-interface-design-system.md` sections 4.1 (PriceDisplay markup, `data-currency-amount`) and 5; decisions DATA-3, PROD-8, MON-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W10, W14)

**Goal.** The inline short codes of `content/README.md` section 4 resolve to the site's own numbers, each with its source and time, so no figure is typed in prose.

**Steps.**
1. One `IShortCodeResolver` class per code name, each registered scoped in `InlineShortCodesModule.cs`: `price` and `lowest-ask` (item or `item/variant`; `IItemPageQuery`, `IVariantPageQuery`), `change` (windows `24h`, `7d`, `30d`), `case-price`, `case-expected-value`, `case-return` (`IContainerPageQuery`), `key-price` (the key of the container named by the option `KeyPriceContainerSlug`), `index-value`, `index-change`, `index-base-date` (`IIndexPageQuery`), `market-capitalisation` (`IMarketCapitalisationQuery`), `fee` and `fee-checked` (`IMarketplacePageQuery`), `count` (`marketplaces` from `IMarketplaceListQuery`; `items`, `variants`, `cases`, `collections` from `IGameHubQuery` where it has them), `first-observation-date` (option `FirstObservationDate`), `as-of` (today's date from `TimeProvider`), `marketplace-link` (the marketplace name as anchor; address, `rel` and label from `IOutboundMarketplaceLinkBuilder.Build(slug, null, null, AffiliatePlacement.ItemSummary)`, the label shown in brackets after the link when not `null`; an undisplayed marketplace gives `null`).
2. `InlineShortCodeOptions.cs` bound from `Content:InlineShortCodes` in `Configuration/Web.ContentInlineShortCodes.json`: `GameSlug` (default `cs2`), `KeyPriceContainerSlug`, `FirstObservationDate`.
3. Output through `InlineValueHtml.cs`: a money value is `<data value="31.20" data-currency-amount="31.20" title="{source}, {observed time} UTC">$31.20</data>` formatted by `IDisplayFormatter`; a percentage uses `FormatChangePercent`; an index value has two decimals; a date uses `FormatDate`. Everything is HTML-encoded.
4. Return `null` (the engine then shows the missing value) for an unknown slug, a missing value, a stale or expired price (specification 2.3) and a wrong number of arguments.
5. Tests: one class per resolver with fake queries (found, unknown slug, stale, bad arguments) and one for `InlineValueHtml`.

**Acceptance.**
- [ ] Every code name of the inline list in `content/README.md` section 4 except `statistic` has a resolver (asserted by a test that reads `Content:ShortCodes:KnownNames`).
- [ ] Every money value carries its source and observation time in `title` (DATA-3).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `statistic` (`WEB-050`). Chart and table blocks (`WEB-047` to `WEB-049`). The `/go/` endpoint and the label text (workstream MON).

### WEB-047 Short codes: chart blocks

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:short-codes-charts
- Depends on: WEB-003, WEB-014, milestone:design-foundation, read-model:ItemPageQuery, read-model:PriceHistoryQuery, read-model:ContainerPageQuery, read-model:IndexPageQuery, read-model:IndexValuesQuery, read-model:MarketCapitalisationQuery, component:PriceChart, component:IndexChart
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/ChartShortCodes/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Content/ChartShortCodes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/ChartShortCodes/`, `site/src/VirtualEconomyIndex.Web/Pages/EditorialBlocks/Charts/`
- Read first: `content/README.md` section 4 (block codes `chart`); `docs/02-product-specification.md` section 3.17 (live data embeds); `docs/09-interface-design-system.md` sections 4.2, 6.1 and 6.5; `docs/07-data-model.md` section 7 (rows `PriceHistory`, `IndexValues`, `MarketCapitalisation`); decisions MON-1, PROD-6, PROD-8; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W7, W10, W14)

**Goal.** The four block codes named `chart` (kinds `item`, `case`, `index` and `market-capitalisation`) render a server-drawn chart with its data table inside an article.

**Steps.**
1. `ChartShortCodeResolver.cs` (`CanResolve`: name `chart`): arguments are the kind (`item`, `case`, `index`, `market-capitalisation`), the slug and the range (`30-days`, `90-days`, `1-year`, `all`). It returns a `BlockShortCodeResult` whose partial is `~/Pages/EditorialBlocks/Charts/_ChartBlock.cshtml` and whose model is `ChartBlockViewModel` (title, summary sentence, series, unit, range, series address).
2. Data: item: daily reference closes of the default variant (`IItemPageQuery`, `IPriceHistoryQuery`); case: the container's price history; index: `IIndexPageQuery` and `IIndexValuesQuery`; market capitalisation: `IMarketCapitalisationQuery` for the game scope.
3. Ranges: item and case charts never hold more than 90 days, because public HTML is the same for every visitor and longer history is a paid feature (MON-1); `1-year` and `all` are cut to 90 days there and the summary says so. Index and market capitalisation charts honour every range (PROD-6).
4. `_ChartBlock.cshtml`: `component:PriceChart` (unit Currency) or `component:IndexChart` for an index, with `SeriesUrl` from `WEB-014` only when the range is at most 90 days, and a caption line naming the source and the last observation date.
5. `ChartShortCodesModule.cs` registers the resolver. Tests: each kind, an unknown slug (`null`), a bad range (`null`), the 90-day cut, fewer than two points (the component's empty state is rendered, not `null`).

**Acceptance.**
- [ ] A chart block inside an article is a `<figure>` with a data table and needs no script.
- [ ] No item or case chart block holds a point older than 90 days.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The chart renderer (workstream DES). Table blocks (`WEB-048`, `WEB-049`).

### WEB-048 Short codes: table blocks from list read models

- Phase: 1
- Size: L
- Model: standard
- Provides: feature:short-codes-tables
- Depends on: WEB-003, milestone:design-foundation, read-model:MarketplaceListQuery, read-model:ContainerListQuery, read-model:MoversQuery, read-model:IndexPageQuery, read-model:ItemPageQuery, read-model:MarketplaceComparisonQuery, component:DataTable, component:PriceDisplay, component:MarketplaceComparisonTable, contract:IOutboundMarketplaceLinkBuilder, feature:affiliate-disclosure
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/TableShortCodes/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Content/TableShortCodes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/TableShortCodes/`, `site/src/VirtualEconomyIndex.Web/Pages/EditorialBlocks/Tables/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ContentTableShortCodes.json`
- Read first: `content/README.md` section 4 (block codes `table`); `docs/tasks/CNT-content.md` tasks CNT-006 step 3 and CNT-008 step 2 (the two legal tables); `docs/08-data-sources-and-compliance.md` section 10.6; `docs/07-data-model.md` section 7; `docs/09-interface-design-system.md` section 4.3; decisions DATA-3, MON-5, PROD-1; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W7, W10, W14)

**Goal.** The `{{table:<key>}}` block codes whose data an existing list read model supplies render as data tables inside editorial pages.

**Steps.**
1. `ITableShortCodeSource.cs`: `string Key { get; }` and `ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)`. `TableBlockViewModel(string Caption, IReadOnlyList<ColumnDefinition> Columns, IReadOnlyList<DataTableRow> Rows, string SourceNote)`. `TableShortCodeResolver.cs` (name `table`) picks the source by the first argument and returns the partial `~/Pages/EditorialBlocks/Tables/_TableBlock.cshtml`, which renders one `component:DataTable` (compact density, no sorting, no pagination) and the source note with the observation date.
2. Sources in this task: `marketplace-fees` and `marketplace-price-levels` (`IMarketplaceListQuery`); `case-returns` and `case-prices:<active|discontinued|all>` (`IContainerListQuery`); `movers:<gainers|losers>:<24h|7d|30d>:<count>` (`IMoversQuery`); `index-constituents:<index-slug>:<count>` (`IIndexPageQuery`); `variant-prices:<item-slug>` (`IItemPageQuery`); `marketplace-comparison:<item-slug>` (`IMarketplaceComparisonQuery` for the default variant, rendered through its own partial as `<affiliate-disclosure />` and `component:MarketplaceComparisonTable`, row links built with placement `ComparisonTable`, W17); `data-sources` (per displayed marketplace: source, what is taken, how often, attribution text, link and the date the terms were read, from `Content:TableShortCodes:DataSources` in `Configuration/Web.ContentTableShortCodes.json`, joined to `IMarketplaceListQuery` so that a marketplace that is not displayed is not listed); `paying-marketplaces` (its own partial holding only `<paying-marketplace-list />` of `feature:affiliate-disclosure`; this task keeps no list of its own).
3. Counts are capped at 50. Rows keep the read model's order; affiliate status is never an input (MON-5).
4. `TableShortCodesModule.cs` registers the resolver and the sources. Tests: one class per source with fake queries (rows, unknown slug gives `null`, bad arguments give `null`, count cap).

**Acceptance.**
- [ ] A new source is added by registering one class; the resolver has no list of keys.
- [ ] Every table built from a read model has a caption and a source note with a date.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The keys `cheapest`, `cheapest-under`, `most-expensive`, `premium`, `spread-and-liquidity`, `capitalisation-by-category`, `rarity-prices` and `since-update` (`WEB-049`). `cookie-register` (`WEB-009`).

### WEB-049 Short codes: ranking table blocks

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:short-codes-ranking-tables
- Depends on: WEB-048, read-model:ItemListQuery, read-model:UpdatePageQuery, read-model:MarketCapitalisationQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Content/RankingTableShortCodes/`, `site/src/VirtualEconomyIndex.Web/Resources/Features/Content/RankingTableShortCodes/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Content/RankingTableShortCodes/`
- Read first: `content/README.md` section 4 (block codes `table`); `docs/07-data-model.md` section 7 (rows `ItemList`, `UpdatePage`, `MarketCapitalisation`); `docs/02-product-specification.md` sections 2.2 and 9.3 (the articles that use these tables); `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W10, W14)

**Goal.** The remaining `{{table:<key>}}` codes, which rank items, get sources on the contract of `WEB-048`. Phase 2 articles (cheapest knives, StatTrak premium) need them.

**Steps.**
1. Add one `ITableShortCodeSource` per key: `cheapest:<category-slug>:<count>` and `most-expensive:<category-slug>:<count>` (`IItemListQuery` for the category path, sorted by reference price ascending or descending, page 1, cut to the count); `cheapest-under:<weapon-slug>:<maximum-dollars>:<count>` (the same query with the price range filter; the weapon's category path is found through the game's categories in the query result); `since-update:<update-slug>:<count>` (the released items of `IUpdatePageQuery` with first observed price, current price and change); `capitalisation-by-category` (`IMarketCapitalisationQuery` when it offers the category scope).
2. `premium:<stattrak|souvenir>:<count>`, `spread-and-liquidity:<count>` and `rarity-prices` have no read model in `docs/07-data-model.md` section 7. Register no source for them: the engine then omits the block and logs it. List the three under "Follow-up needed" as read models to request from workstream DAT.
3. Columns: rank, item name as a link to its page, reference price through `component:PriceDisplay`, and the one value the table is about. Counts are capped at 50.
4. `RankingTableShortCodesModule.cs` registers the sources. Tests per source with fake queries.

**Acceptance.**
- [ ] No source computes a ranking in memory beyond cutting the query's first page to the count.
- [ ] The completion note names the three keys without a source.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** New read models (workstream DAT). The articles (workstream CNT).

### WEB-050 Statistics page

- Phase: 2
- Size: M
- Model: standard
- Provides: page:statistics
- Depends on: milestone:design-foundation, WEB-007, WEB-004, WEB-047, WEB-048, read-model:StatisticsQuery, seo:title-patterns, seo:structured-data-dataset, component:Breadcrumb, component:StatisticTile, component:Callout, component:AuthorBox, component:AdvertisingSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Statistics/Topic/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Statistics/Topic/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Statistics/Topic/`, `site/tests/VirtualEconomyIndex.EndToEnd/Statistics/Topic/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.StatisticsPage.json`
- Read first: `docs/02-product-specification.md` sections 2.2 and 3.15; `docs/03-search-engine-optimisation-playbook.md` sections 2.2 (row Statistics, release), 3.2 (row Statistics), 5.1, 5.4 and 9; `content/README.md` sections 3 (statistics headings) and 4; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/07-data-model.md` section 7 (row `Statistics`); decisions PROD-6; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/statistics/{topic}/` shows citation-ready figures that refresh daily around a hand-written text, with a suggested citation.

**Steps.**
1. `StatisticsTopic.cshtml` with `@page "/statistics/{topicSlug}/"` and `StatisticsTopicModel : EditorialPageModel`, page type `Statistics`, policy `Editorial`, tags `content` and `prices:all`. Call `IStatisticsQuery.GetAsync(topicSlug)` and `LoadDocumentAsync` for the same path; either missing is a 404.
2. `StatisticShortCodeResolver` (inline `{{statistic:<figure-key>}}`) in this folder: the named figure of the topic of `context.UrlPath`, formatted by its unit, with source and date in `title`.
3. View, sections of specification 3.15: `component:Breadcrumb` (Home, Statistics, topic); H1 and "as of" date; "Key figures": 5 to 8 sentences, one per figure of the read model, each with value, date and source, plus a `component:StatisticTile` row for the first four; the body through `_ContentBody` with `InContentSlotCount` 1 (its chart and ranking are block short codes; its last section is method and limits); "Cite this page": a `component:Callout` with a suggested citation (site name, page title, month and year, permanent link) as plain text; related indexes and articles; `component:AuthorBox`; `AfterContent` and `Rail` slots.
4. Metadata: playbook 3.2 row Statistics (description from front matter); index state per W3 (the gate requires every key figure to resolve); `IDatasetNodeBuilder.Build` without a download; Open Graph type `article`.
5. `StatisticsNavigationEntryProvider.cs` (footer "Statistics" pointing at `/statistics/{slug}/` for the option `Pages:Statistics:FooterTopicSlug`, default `cs2-market-size`, in `Configuration/Web.StatisticsPage.json`).
6. End-to-end: with a fixture file and the sample figures, `/statistics/cs2-market-size/` shows the key figures with dates and the citation. Integration path the same.

**Acceptance.**
- [ ] Every key figure sentence states its date and source.
- [ ] A figure without a value shows the missing value and the stored state, not the page, keeps the page out of the index.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The texts (`content:statistics-texts`). A statistics hub (not in the URL scheme). Calculating figures (workstream ING).

### WEB-051 Press page and press files

- Phase: 2
- Size: M
- Model: standard
- Provides: page:press
- Depends on: milestone:design-foundation, WEB-007, WEB-004, WEB-046, contract:IEndpointModule, seo:structured-data-core, content:press-page, component:Breadcrumb, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Company/Press/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Company/Press/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Company/Press/`, `site/tests/VirtualEconomyIndex.EndToEnd/Company/Press/`
- Read first: `docs/02-product-specification.md` section 3.21 (row Press); `docs/03-search-engine-optimisation-playbook.md` section 9; `docs/tasks/GRO-growth-and-distribution.md` section "Capabilities requested from other workstreams" (row `page:press`) and task GRO-029 step 2 (file names); `docs/05-monetisation-plan.md` section 3.3 (the forbidden list); `docs/06-architecture.md` sections 2.3, 3.1 and 3.3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/press/` renders the media kit from `content/press/`, further published files of that folder render at `/press/{slug}/`, and the daily chart files are served under `/press/files/`.

**Steps.**
1. `Press.cshtml` (`@page "/press/"`) and `PressDocument.cshtml` (`@page "/press/{pressSlug}/"`), both `EditorialPageModel`, page type `Company`, policy `Editorial`, `HideAdvertising()`. Each calls `LoadDocumentAsync` with its own path. Files or folders starting with an underscore never render (the content service already returns `null` for them because they have no row).
2. View: `component:Breadcrumb`; H1 (front matter `title`, `Press and Media Kit` on the hub); body through `_ContentBody` with `InContentSlotCount` 0 (current index values with their "cite this" text are inline short codes of the file). `IWebPageNodeBuilder.Build(Metadata)`.
3. `PressFilesEndpointModule.cs` (`IEndpointModule`): `GET /press/files/{fileName}` serves a file from `{Distribution:Storage:RootDirectory}/press/`. The name must match `^[a-z0-9-]+\.(png|svg|txt)$`; anything else, a missing file or an unset root is a 404. Content type by extension; `Cache-Control: public, max-age=3600`; `X-Content-Type-Options: nosniff`. SVG files are sent with `Content-Disposition: attachment`.
4. `PressNavigationEntryProvider.cs` (footer "Press") and a `StaticSitemapPathSource` for `/press/`.
5. Tests: the file name rule (including `..`, upper case and other extensions); integration with a temporary root: a PNG is served, a missing file is a 404. End-to-end: with a fixture file `/press/` shows the H1 and a resolved index value.

**Acceptance.**
- [ ] No request can read a file outside the press folder (path traversal test).
- [ ] The press page shows no advertising slot.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The press text and logo files (`content:press-page`). Generating the chart files (workstream GRO). A coverage list editor (the list is part of the content file).

### WEB-052 Visit measurement beacon

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:visit-measurement-beacon
- Depends on: milestone:design-foundation, contract:IEndpointModule, table:growth-and-distribution, contract:IVisitCounterWriter, contract:RateLimitingPolicyNames
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/VisitMeasurement/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/VisitMeasurement/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/visit-beacon.js`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_VisitBeacon.cshtml`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.VisitMeasurement.json`, `site/tests/VirtualEconomyIndex.EndToEnd/VisitMeasurement/`
- Read first: `docs/07-data-model.md` section 2.8 (table `visit_counters`); `docs/tasks/GRO-growth-and-distribution.md` section "Capabilities requested from other workstreams", and task GRO-034 step 1 (source keys and their order); `docs/tasks/DES-design-system.md` section "Component task conventions" (C4) and task DES-008 step 5 (`BodyEnd` partials); `docs/06-architecture.md` sections 2.3, 3.5 and 3.6; decisions HOST-2, HOST-7; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1, W14)

**State on 2026-12-22.** Not built. The estimate of WEB-061 and Google Analytics (MON-044) answer most of its questions; the project manager decides whether it is still needed.

**Goal.** Returning visits are counted per day and source without a cookie or an identifier, through one uncached endpoint that a small first-party script calls once per visit.

**Steps.**
1. `VisitBeaconEndpointModule.cs` maps `POST /account/visit-beacon` (under `/account/` so the edge never caches it and the session cookie is sent). Body: a JSON object with the one property `source`, holding the `utm_source` value of the landing URL or an empty string. `VisitSourceClassifier.cs` (pure) applies the first matching rule of `GRO-034` step 1: `newsletter` gives `Email`, `alert` gives `Alert`, `extension` gives `Extension`, `discord-bot` or `telegram-bot` gives `Bot`, `web-push` gives `WebPush`, otherwise a signed-in request gives `SignedIn`, otherwise nothing is counted.
2. A counted visit calls `IVisitCounterWriter.IncrementAsync(today, sourceKey, cancellationToken)` (workstream DAT; if the contract is missing, convention W14 applies). The response is always status 204 with `Cache-Control: private, no-store`. Nothing about the request is stored or logged beyond the counter. The route requires the rate limiter `Pages` and needs no anti-forgery token because it changes no account data.
3. `wwwroot/scripts/visit-beacon.js` (budget 512 bytes, convention C4 of the DES file): once per browser session (a `sessionStorage` flag), send the beacon with `navigator.sendBeacon`. `Pages/Shared/BodyEnd/_VisitBeacon.cshtml` holds one `<require-script name="visit-beacon" />` and renders it only when `VisitMeasurement:Enabled` (default false, `Configuration/Web.VisitMeasurement.json`) is true. These two files are the only ones this workstream owns outside its own folders.
4. Tests: classifier table; endpoint with a fake writer (each source, unknown source and signed-out gives no call, always 204); end-to-end: two page views in one session send one beacon.

**Acceptance.**
- [ ] No cookie is set and no address, user agent or user identifier reaches the writer.
- [ ] With `VisitMeasurement:Enabled` false no page loads the script.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The table and the writer (workstream DAT). The page-view counter (WEB-057) and the share calculation (workstream GRO). Any analytics tag (workstream MON, behind consent).

### WEB-053 Pricing page shell

- Phase: 1
- Size: M
- Model: standard
- Provides: page:pricing
- Depends on: milestone:design-foundation, WEB-007, seo:structured-data-core, component:Breadcrumb, component:ValidationSlot, contract:INavigationEntryProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Company/Pricing/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Company/Pricing/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Company/Pricing/`, `site/tests/VirtualEconomyIndex.EndToEnd/Company/Pricing/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.PricingPage.json`
- Read first: `docs/02-product-specification.md` sections 3.21 (row Pricing), 8.1 and 8.2; `docs/05-monetisation-plan.md` sections 3.3 (the forbidden list) and 6.1; `docs/14-assumptions-evidence-and-validation.md` section 5 (VAL-E11); `docs/06-architecture.md` sections 3.1, 3.3 and 8 (key `Features:Billing`); decisions MON-1, MON-2, URL-3, URL-4; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** `/pricing/` exists from Phase 1 as a cached public page without plan content of its own: before billing it carries the price test of workstream VAL, afterwards the plan section of `WEB-054`.

**Steps.**
1. `Pricing.cshtml` with `@page "/pricing/"` and `PricingModel`, page type `Pricing`, policy `Editorial`, `HideAdvertising()`. `PricingPageOptions.cs` bound from `Pages:Pricing` in `Configuration/Web.PricingPage.json`: `PreLaunchEnabled` (default false). The page is a 404 unless `PreLaunchEnabled` or `Features:Billing` is true.
2. Parameters: `billing` is `annual` (absent means monthly) and `currency` is `eur` (absent means United States dollars, URL-3); any other value is a 404; the canonical is the bare path. Context `PricingPageContext(bool IsYearly, string CurrencyCode, bool IsBillingEnabled)` for the section host.
3. View: `component:Breadcrumb` (Home, Pricing); H1 `Pricing`; one introduction paragraph from the `.resx` (what stays free, MON-1; no price); while `Features:Billing` is false `<vc:validation-slot name="pricing-plans" />` (W16); hosted sections 100 and above; a link to `/legal/terms/`. No POST form.
4. Metadata: title `Pricing: Free, Plus and Pro`; description from the `.resx`; `IndexState.Indexable` when `Features:Billing` is true, otherwise `IndexState.NoIndex`; `IWebPageNodeBuilder.Build(Metadata)`. `PricingNavigationEntryProvider.cs` (footer "Pricing") and a `StaticSitemapPathSource`, both yielding nothing while `Features:Billing` is false.
5. End-to-end with `PreLaunchEnabled` true: `/pricing/` shows the H1 and the introduction and carries `noindex, follow`. Integration: 404 with both switches off; 200 with either on; `?billing=weekly` is a 404.

**Acceptance.**
- [ ] With `Features:Billing` false the page contains no price, no plan name as a purchasable offer and no link into `/account/billing/`.
- [ ] The page has no advertising slot.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The plan cards, matrix and questions (`WEB-054`). The price test, its notice and its sign-up form (`VAL-012`). Checkout (workstream MON).

### WEB-054 Pricing page: plans section

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:pricing-page-plans
- Depends on: milestone:design-foundation, WEB-007, WEB-053, feature:pricing-plans, component:PricingTable, component:Tabs
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Company/PricingPlans/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Company/PricingPlans/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Company/PricingPlans/`, `site/tests/VirtualEconomyIndex.EndToEnd/Company/PricingPlans/`
- Read first: `docs/02-product-specification.md` sections 3.21 (row Pricing), 8.1 and 8.2; `docs/05-monetisation-plan.md` sections 6.1 and 6.3; `docs/09-interface-design-system.md` section 4.8 (PricingTable); task `MON-031` in `docs/tasks/MON-monetisation.md`; decisions MON-1, MON-2, MON-3, SEO-4; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Once billing exists, `/pricing/` shows Free, Plus and Pro, the comparison rows and the questions exactly as `IPricingPageModelProvider` supplies them.

**Steps.**
1. `PricingPlansSection : IPageSection<PricingPageContext>` (order 100): returns `null` while `context.IsBillingEnabled` is false; otherwise calls `IPricingPageModelProvider.Get` with the yearly or monthly value of `BillingPeriod` from `context.IsYearly` and `context.CurrencyCode`.
2. Partial `_PricingPlans.cshtml`: period links as `component:Tabs` (`/pricing/` and `?billing=annual`, keeping `currency`); a currency link pair (dollars, euro, keeping `billing`); `component:PricingTable` with the plans, feature rows and questions of the model unchanged, including the action links the model carries; H2 "For developers and businesses" with the metered plans of the model as a plain list; one paragraph from the `.resx` with the refund and withdrawal terms (no free trial, 14-day refund, MON-2).
3. `PricingPlansModule.cs` registers the section. The page builds no price, limit or checkout address itself.
4. End-to-end with `Features:Billing` true and the fake provider of the test host: `/pricing/` shows three plan cards; "Annual" loads `?billing=annual` with JavaScript off and shows the yearly prices; the euro link shows euro prices. Unit tests with a fake `IPricingPageModelProvider`: flag off gives `null`; both periods; both currencies.

**Acceptance.**
- [ ] Every price, limit and action link in the HTML is a value of the provider's model.
- [ ] The section emits no `FAQPage` or `Offer` markup and no POST form.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The model, plan order and prices (`MON-031`). The component (`DES-064`). Checkout and the billing page (workstream MON).

### WEB-055 Watch and alert links and the featured marketplace on item, case and index pages

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:page-account-actions
- Depends on: milestone:design-foundation, WEB-007, WEB-020, WEB-024, WEB-027, WEB-040, component:WatchButton, component:Button, feature:featured-marketplace, page:account-watchlist, page:account-alerts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/PageActions/Account/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/PageActions/Account/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/PageActions/Account/`, `site/tests/VirtualEconomyIndex.EndToEnd/PageActions/Account/`
- Read first: `docs/02-product-specification.md` sections 3.4 (section 3), 3.6 and 3.14; `docs/09-interface-design-system.md` section 4.9 (WatchButton); `docs/05-monetisation-plan.md` section 5.4; `docs/06-architecture.md` section 3.1 (rule 6) and section 8 (keys `Features:Watchlists`, `Features:Alerts`); tasks `DES-068`, `ACC-018` step 4 and `ACC-021` step 1, `MON-010` step 3 in their files; decisions HOST-2, MON-5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** The public item, variant, case and index pages get their Watch and "Set alert" links and the labelled featured-marketplace module, as hosted sections, so no shell is edited and the cached HTML stays identical for every visitor.

**Steps.**
1. `ItemActionsSection : IPageSection<ItemPageContext>` (order 300) and `CaseActionsSection : IPageSection<CasePageContext>` (order 300): `<vc:watch-button>` with `RenderForm` false and the identifier of the selected variant (the container's variant on a case page), and a `component:Button` (Secondary) "Set alert" linking to `/account/alerts/create/?variant={identifier}`. The watch button is omitted while `Features:Watchlists` is false, the alert link while `Features:Alerts` is false; with both false the section returns `null`.
2. `IndexActionsSection : IPageSection<IndexPageContext>` (order 200): the "Set alert" link to `/account/alerts/create/?index={indexSlug}` and a Secondary `component:Button` "Watch" linking to `/account/watchlist/add/?index={indexSlug}`; same flags.
3. `ItemFeaturedMarketplaceSection` (order 550) and `CaseFeaturedMarketplaceSection` (order 450): only `<featured-marketplace variant-identifier item-slug variant-slug />` with the values of the context. The tag helper decides whether anything is shown; the comparison table above it is never changed (MON-5).
4. `AccountActionsModule.cs` registers the five sections. Partials and one `.resx` in this folder.
5. End-to-end with both flags on: `/cs2/items/ak-47-redline/` has a Watch link to `/account/watchlist/add/` and a "Set alert" link; with JavaScript off both are plain links. Unit tests: each flag combination per section; the link addresses.

**Acceptance.**
- [ ] The rendered sections contain no form, no anti-forgery token and nothing that differs between visitors.
- [ ] With both flags false and no featured marketplace configured, the four page types render exactly as before this task (integration test).
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The button, its script and the account pages (`DES-068`, workstream ACC). Choosing and labelling the featured marketplace (`MON-010`). "Get daily movers" on the movers page (workstream ACC).

### WEB-056 "Get this chart" embed snippet on item and index pages

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:embed-snippet
- Depends on: milestone:design-foundation, WEB-007, WEB-020, WEB-024, WEB-040, feature:embed-item-chart, feature:embed-index-chart, component:Button, component:Callout
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/PageActions/Embed/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/PageActions/Embed/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.EmbedSnippet.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/PageActions/Embed/`, `site/tests/VirtualEconomyIndex.EndToEnd/PageActions/Embed/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Embeddable widgets": the snippet and its bullets); `docs/06-architecture.md` section 6 (the embed routes); tasks `API-032` and `API-033` in `docs/tasks/API-public-api-and-embeds.md`; decisions PROD-6, HOST-4, MON-1; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** Every item, variant and index page offers the copyable embed snippet of the growth playbook, with the attribution link outside the iframe.

**Steps.**
1. `EmbedSnippetOptions.cs` bound from `Pages:EmbedSnippet` in `Configuration/Web.EmbedSnippet.json`: `EmbedOrigin` (default `https://virtualeconomyindex.com`: embeds are served under `/embed/v1` on the main domain) and `SiteOrigin` (default `https://virtualeconomyindex.com`).
2. `EmbedSnippetBuilder.cs`: `string BuildForIndex(string indexSlug, string indexName)` and `string BuildForItem(string gameSlug, string itemSlug, string? variantSlug, string itemName)` return the snippet of the playbook word for word in structure: the wrapping `div`, the `iframe` with `src` `{EmbedOrigin}/embed/v1/indexes/{indexSlug}/chart?theme=dark&range=90-days` or `{EmbedOrigin}/embed/v1/items/{gameSlug}/{itemSlug}/chart?variant={variantSlug}&theme=dark&range=90-days`, `width`, `height`, `loading`, `style`, a `title` naming the chart, and the paragraph `Data: <a href="{canonical page}">Virtual Economy Index</a>` without `nofollow`. Names and slugs are HTML-encoded.
3. `ItemEmbedSection : IPageSection<ItemPageContext>` (order 650) and `IndexEmbedSection : IPageSection<IndexPageContext>` (order 700): a `<details>` element whose summary is styled as a Secondary `component:Button` "Get this chart"; inside, a `component:Callout` with the snippet in `<pre><code>` (encoded, so it is shown and not executed) and one sentence from the `.resx` stating the Creative Commons Attribution 4.0 terms (PROD-6). No script is needed. Each section returns `null` while `Features:PublicApi` is false.
4. `EmbedSnippetModule.cs` registers the options, the builder and the two sections.
5. End-to-end with the flag on: an index page shows "Get this chart"; opening it shows a snippet whose `iframe` address contains the index slug of the page and whose link is the page's canonical address. Unit tests of the builder for an index, an item and a variant, including a name with `<` and `&`.

**Acceptance.**
- [ ] The snippet's anchor text is exactly `Virtual Economy Index`.
- [ ] The pages load no iframe themselves; the snippet is text.
- [ ] The three kinds of test of convention W12 exist and pass; no file outside the owned paths changed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The embed routes and their headers (`API-032`, `API-033`). The index badge snippet (workstream API documents it).

### WEB-057 First-party page-view counter

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:page-view-counter
- Depends on: milestone:skeleton, seo:middleware-pipeline, contract:IVisitCounterWriter
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Analytics/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Analytics.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Analytics/`
- Read first: `docs/06-architecture.md` sections 1 (paragraph on the page view with an output-cache hit), 8 (`Analytics:PageViewCounter:*`) and 9.7 ("Page-view counter"); `docs/07-data-model.md` section 2.8 (`visit_counters`); decisions HOST-2 and HOST-7; `docs/tasks/SEO-search-plumbing.md` rule S3; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1 and W14)

**Goal.** Every public HTML page view, cache hits included, is counted per day under the key `AllPageViews`, with no cookie, no address, no identifier and no third-party script (HOST-7). This is the site's own traffic measurement beside Search Console.

**Steps.**
1. `PageViewCounterOptions.cs` bound from `Analytics:PageViewCounter`: `Enabled` (true), `FlushIntervalSeconds` (60), and `ExcludedPathPrefixes` (`/account/`, `/owner/`, `/api/`, `/embed/`, `/health`, `/style-guide/`), in `Configuration/Web.Analytics.json`.
2. `PageViewCounterMiddleware.cs`: after `next` returns, counts a `GET` whose status is 200 and whose response content type starts with `text/html`, unless the path starts with an excluded prefix or the user agent contains a token of `CrawlerLogs:Crawlers:*:UserAgentToken`. The count is added to an in-memory total per Coordinated Universal Time day (`PageViewCounterStore`, a singleton with `Interlocked` updates). It reads no cookie and stores nothing about the request.
3. `PageViewCounterMiddlewareRegistration.cs`: an `ISeoMiddlewareRegistration` with `Order` 45, so it runs before the output cache and cache hits are counted (architecture section 1).
4. `PageViewCounterFlusher.cs` (a singleton; not a `BackgroundService` and no timer, because shared IIS hosting keeps no process running, TECH-4): the first counted request after `FlushIntervalSeconds` have passed since the last flush starts one flush without awaiting it in the request (a flag lets only one flush run at a time), and `IHostApplicationLifetime.ApplicationStopping` starts a last flush when IIS stops or recycles the application. A flush takes the totals and calls `IVisitCounterWriter.AddAsync(day, "AllPageViews", count)` (DAT-086); a failed flush is logged at `Warning` and the counts are kept for the next flush.
5. Module registering options, store, middleware registration and the flusher only when `Enabled` is true.
6. Tests: a public 200 HTML response counts once; a 404, a JSON response, an excluded path and a crawler user agent do not count; a response served from the output cache counts; the flush calls the writer with the total and resets it; a throwing writer keeps the total; no `Set-Cookie` is added.

**Acceptance.**
- [ ] With the site running locally, ten requests to `/`, then one more request after the flush interval, add at least 10 to `visit_counters` for today and `AllPageViews`.
- [ ] `Enabled` false registers nothing.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Showing the counts (`WEB-058`). The visit beacon and returning-visitor sources (`WEB-052`, workstream GRO). Any analytics tag (workstream MON, behind consent).

### WEB-058 Owner status page

- Phase: 0
- Size: M
- Model: standard
- Provides: page:owner-status
- Depends on: milestone:design-foundation, contract:RateLimitingPolicyNames, contract:DatabaseFixture, table:urls-indexation-search-content, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Owner/Status/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Owner/Status/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.OwnerStatus.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Owner/Status/`, `site/tests/VirtualEconomyIndex.EndToEnd/Owner/Status/`
- Read first: `docs/06-architecture.md` sections 3.1 (row `Owner/Status/`), 4.1, 3.3 (row "none"), 3.8 (`SignIn` limiter), 8 (`Owner:*`) and 9.7; `docs/07-data-model.md` sections 2.2 (`marketplace_listing_summaries`), 2.6 (`job_runs`, `job_state`, `application_log` and `connector_health`) and 2.8 (`visit_counters`); decisions HOST-7 and MIN-2; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task" (W1 and W12 and W14)

**Goal.** The owner sees in one page, without JavaScript and without an account, whether the site is healthy: the last `/jobs/run` call, the last step and backlog of every job, connector health, the latest warnings and errors from the `application_log` table and the page-view counts (HOST-7). There is no console or container log on shared hosting, so this page is where errors are read. Nothing pages the owner; this page is the monitoring at launch.

**Steps.**
1. `OwnerStatusOptions.cs` bound from `Owner`: `Key` (secret from the environment variable `Owner__Key`, a GitHub secret that the publish workflow writes into `web.config`, never in a committed file), and the thresholds of architecture section 9.7 (`JobRunCallWarningIntervals` 2 and `JobRunCallErrorIntervals` 3, counted in `Jobs:CallIntervalSeconds`; `JobWarningConsecutiveFailures` 2, `JobErrorConsecutiveFailures` 3, `JobPendingWarningMinutes` 60; `ConnectorWarningIntervals` 3, `ConnectorErrorIntervals` 12, `FreshShareWarningPercent` 80, `FreshShareErrorPercent` 50, `DatabaseSizeLimitBytes`, `DatabaseSizeWarningPercent` 70, `DatabaseSizeErrorPercent` 85, `WorkingSetWarningMegabytes` 400, `WorkingSetErrorMegabytes` 600) in `Configuration/Web.OwnerStatus.json`.
2. `Pages/Owner/Status/Index.cshtml` with `@page "/owner/status/"`. With no `Owner:Key` configured the page returns 404. Without a valid `owner-key` cookie it shows one password field; the POST compares the value with `Owner:Key` in constant time, counts against the `SignIn` limiter, and on a match sets the cookie `owner-key` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/owner`, 30 days, an HMAC of the key, not the key) and redirects back with 303. Every response is `noindex, nofollow` and `private, no-store`; anti-forgery applies to the POST.
3. `OwnerStatusReader.cs` in the same folder reads the sections of architecture section 9.7 with parameterised SQL through `MySqlDataSource`: the `job_state` row `JobRunEndpoint` (last call); per job the newest `job_runs` row and its `job_state` row (consecutive failures, pending work, `remaining_count`, last completed run); `connector_health`; the share of fresh summaries per marketplace; the latest 20 rows of `application_log` at `Warning` or above together with `job_runs.error_text`; page views per day for 14 days from `visit_counters` key `AllPageViews`, shown only when that table exists; database size per table from `information_schema.tables`; database facts (version, `@@local_infile`, connection limits, round-trip time of `SELECT 1`); the process start time and working set. Data model section 7 has no read model for this operational page, so this reader is the one exception to convention W2; it holds at most 10 statements. If `job_state` or `application_log` does not exist yet, stop and report.
4. The view renders one table per section with the warning and error states of section 9.7 as text labels; every time is shown in Coordinated Universal Time.
5. Tests: no key configured gives 404; a wrong key gives the form again and counts against the limiter; a right key sets the cookie and shows the tables; a forged cookie is refused; headers are `private, no-store` and `noindex, nofollow`. Integration test with the sample data: each section shows its rows, a job with three failures is labelled as an error, and a missing `/jobs/run` call for three intervals is labelled as an error. One smoke test (TECH-8) logs in with a test key with JavaScript off.

**Acceptance.**
- [ ] `curl -sI https://virtualeconomyindex.com/owner/status/` (after the publish workflow has run) answers 200 with `Cache-Control: private, no-store` and no indexable robots value; the completion note shows the page with the first job runs (a screenshot without the key).
- [ ] No secret appears in a committed file or in a log line.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Alerting and uptime monitoring (upgrades, MIN-6). The `robots.txt` line for `/owner/` (SEO-010). Backups (made by simply.com, HOST-6; the application does not see them). The owner's indexation dashboard (`SEO-037`, phase 2).

### WEB-059 Backfilled history on item and variant pages

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-page-backfilled-history
- Depends on: WEB-021, DAT-089, ING-066, read-model:PriceHistoryQuery, component:PriceChart, component:StatisticTile
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/BackfilledHistory/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/BackfilledHistory/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/BackfilledHistory/`
- Read first: `docs/01-decisions.md` DATA-3, DATA-10, PROD-5; `docs/02-product-specification.md` sections 2.7 and 3.4 (sections 6 and 7); `docs/tasks/done/WEB-021.md`; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**State on 2026-12-22.** The graph marks imported days and names their source (`PriceHistorySection`). Missing: tiles that fall back to `source_sales_statistics`, and the link to `/methodology/data-sources/`.

**Goal.** A visitor sees where every part of the history comes from: the chart marks the backcast days with their source, and the 30-day and 90-day tiles fall back to a source's sales statistics while the daily series is shorter than the window.

**Steps.**
1. A partial for the chart caption: when the variant has `Backcast` rows in the shown range, print "Before {first archive date}: {source attribution} (median sale)" with the source's `AttributionText`, and a link to `/methodology/data-sources/`.
2. Tiles: for "30 day high and low" and "90 day volume" (product specification section 3.4, section 7), when the daily series covers fewer days than the window, use the `source_sales_statistics` row of that window and label the tile "{source} sales, {window} days". Never mix sources inside one tile.
3. Register the partial through the extension point WEB-021 provides; if it provides none, stop and report the exact hook needed.
4. Tests: a variant with backcast rows shows the caption; one with only archive rows shows none; tile fallback and label.

**Acceptance.**
- [ ] Every number from a backfilled source names that source on the page (DATA-3; test).
- [ ] Page works without JavaScript; budgets unchanged.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Index chart captions (they follow the same rule in a later task if needed).

### WEB-060 "Higher or lower" price game

- Phase: 1
- Size: M
- Model: standard
- Provides: page:higher-or-lower
- Depends on: read-model:HigherOrLowerItemsQuery, contract:IItemImageUrlProvider, contract:WebPageTypes, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Play/HigherOrLower/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Play/HigherOrLower/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.HigherOrLower.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Play/HigherOrLower/`, `site/tests/VirtualEconomyIndex.EndToEnd/Play/HigherOrLower/`
- Read first: `docs/01-decisions.md` HOST-2, POS-5, DATA-3 and section 5; `docs/tasks/WEB-pages.md` section "Conventions for every WEB task"

**Goal.** A visitor who only came for one price stays to play: two items, one price shown, does the other cost more or less? Added 2026-12-22 (project manager, growth plan "fun to browse", item 2). No stakes, prizes or virtual money (POS-5).

**Steps.**
1. `/play/higher-or-lower/` starts the daily round: ten questions, the same for everybody, drawn from the closing prices of the newest finished day by a fixed calculation seeded with that day. Free games use the same prices and another number, and end at the first mistake.
2. Neighbouring items differ by at least `MinimumPriceDifferencePercent` and, while possible, by at most `MaximumPriceRatio` times. Every limit is in `Web.HigherOrLower.json`.
3. No cookie, POST form or stored state (HOST-2): a `GET` form carries `round` (the day of the prices), `game` (free games) and `answers`. The page never contains the price or the page link of the item it asks about. Positions are `noindex` and are not stored in the output cache; an impossible position is 404; a round that is over redirects to the bare page.
4. The finished daily round shows a plain-text result without the items, and every finished round lists its items with links to their pages.
5. Footer entry under `/learn/`, because `/cs2/` has no footer column yet; sitemap entry only while there is a round.
6. Tests: the draw, the rules, the whole round played through the form, impossible addresses, too few items, one integration test and one smoke test.

**Acceptance.**
- [ ] The daily round can be played to its result with JavaScript off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Styles (redesign) and the best streak kept on the visitor's device, which needs a script under `wwwroot/` (workstream DES).

### WEB-061 Visit estimate without storage on the device

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:visit-estimate
- Depends on: feature:page-view-counter, page:owner-status, page:higher-or-lower
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Analytics/VisitEstimator.cs`, `site/src/VirtualEconomyIndex.Web/Features/Analytics/VisitCounterKeys.cs`, `site/src/VirtualEconomyIndex.Web/Features/Analytics/VisitPageType.cs`, `site/src/VirtualEconomyIndex.Web/Features/Analytics/VisitPageTypeMapper.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Owner/Status/VisitPageTypeRow.cs`
- Read first: `docs/01-decisions.md` HOST-2, HOST-7; `docs/07-data-model.md` section 2.8 (`visit_counters`); tasks WEB-057, WEB-058 and WEB-060

**Goal.** The owner sees whether people stay: the estimated visits and pages per visit per day, which kind of page visits start on and how often it leads on to another page, and how much the game is played. Added 2026-12-22 (project manager). It extends the page-view counter (WEB-057) and the owner status page (WEB-058). The exact measurement with a session flag stays with WEB-052, switched off until the consent question is answered.

**Steps.**
1. For each page view the counter counts, `VisitEstimator` decides from the request alone which further keys get one. Only a page a browser opened (`Sec-Fetch-Mode: navigate`, no `Sec-Purpose`) takes part. A page opened from itself is not another page; a page not opened from this site is an entry.
2. `VisitPageTypeMapper` reads the kind of page from the path. A page can add its own counter with `HttpContext.AddVisitEvent`; the game adds `GamesStarted` and `QuestionsAnswered`.
3. The store and the flusher hold one total per day and key. The owner status page shows the numbers and calls them an estimate.
4. Tests: a visit of several pages, a missing referrer, crawlers, scripts and pages fetched ahead, the kinds of page, the key lengths, the game's counters, the status page.

**Acceptance.**
- [ ] No cookie, script, device storage, address or identifier; `AllPageViews` counts as before.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The visit beacon (WEB-052) and any analytics tag (workstream MON).

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### WEB-062 Price lists of items for the RuneScape games

- Phase: 1
- Size: M
- Model: standard
- Provides: page:item-price-lists
- Depends on: page:cs2-item, page:methodology-hub, read-model:GameListQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/ItemPriceLists/`, `site/src/VirtualEconomyIndex.Web/Pages/Items/PriceLists/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ItemPriceLists.json`, `site/src/VirtualEconomyIndex.Data/Queries/Pricing/ItemPriceListQuery/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/ItemPriceLists/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/ItemPriceListQuery/`
- Read first: `docs/01-decisions.md` PROD-5, SEO; tasks EXP-010 and EXP-012

**Goal.** Added 2026-12-22 (project manager), after it was built. A player who searches for the price of runes, prayer training or raid gear finds one page that lists those items with today's price: `/{game}/prices/{list}/`.

**Steps.**
1. `Web.ItemPriceLists.json` names the lists and their items for Old School RuneScape and RuneScape 3; a list has its own texts.
2. The query reads price, change and traded amount; an item page links to the lists the item is on.
3. A list exists only for a released game.

**Acceptance.**
- [ ] Before the release of the game the address answers 404; after it the page shows prices in the money of the game.
- [ ] A second game has its own lists, texts and source.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Lists for other games.

### WEB-063 Market map, item panel and budget slider on the game page

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:market-map
- Depends on: page:cs2-game-hub, page:cs2-item
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Games/Hub/_MarketMap.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Games/Hub/_BudgetRow.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Games/Hub/MarketMapBuilder.cs`, `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/MarketMapQuery/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/item-panel.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/budget-row.js`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/MarketMapQuery/`
- Read first: `docs/01-decisions.md` TECH-15; task WEB-017

**Goal.** Added 2026-12-22 (project manager), after it was built. The page of a game shows its market as one picture: a tile per item, coloured by its change, and a row of items from cheap to expensive.

**Steps.**
1. The map: one tile per item, coloured by the change over the chosen range. With a young history it takes the longest range there is.
2. A tile opens the item in a panel beside the map; without JavaScript it is a link to the item.
3. The budget row runs from cheap to expensive, with a slider added by script.

**Acceptance.**
- [ ] The chosen range colours the tiles; Escape closes the panel and gives the focus back.
- [ ] Without JavaScript every tile and card is a link.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** A map across games.

### WEB-064 "Surprise me" page

- Phase: 1
- Size: S
- Model: standard
- Provides: page:surprise-me
- Depends on: page:cs2-item, page:cs2-game-hub
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Items/Surprise/`, `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/SurpriseItemQuery/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Items/Surprise/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Catalogue/SurpriseItemQuery/`
- Read first: `docs/01-decisions.md` section 5 (addresses); task WEB-020

**Goal.** Added 2026-12-22 (project manager), after it was built. One click leads to a random item, so a visitor without a plan sees one more page.

**Steps.**
1. `GET /{game}/surprise-me/` redirects to a random item with a current price, and with a picture where the game has pictures.
2. Without such an item it leads to the page of the game.

**Acceptance.**
- [ ] The answer is never cached and never indexed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** A choice by price or kind.

### WEB-065 Home page with an item of the day and live market cards

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-of-the-day
- Depends on: page:home, DAT-038, DES-076, DES-077
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Home/Shell/Home.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Home/Shell/HomeShellOptions.cs`, `site/src/VirtualEconomyIndex.Data/Queries/Home/HomePageQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Home/HomePageQuery/`
- Read first: `docs/01-decisions.md` TECH-15; tasks WEB-014, WEB-015 and WEB-016

**Goal.** Added 2026-12-22 (project manager), after it was built. The home page opens with something to look at: one item of the day with a colourful picture, the market in one graph, the most valuable items and the largest moves.

**Steps.**
1. The item of the day changes every day and has a coloured picture.
2. The most valuable items count only when at least three marketplaces agree (`HomePage:TopItemMinimumMarketplaces`).
3. A part without data is left out.

**Acceptance.**
- [ ] The next day brings another item; a market value of zero is not shown.
- [ ] Before the first snapshot the market parts are absent and the page answers 200.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The parts that WEB-015 and WEB-016 still ask for.

### WEB-066 Many ways on from every page

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:where-next
- Depends on: page:cs2-item, page:tools-hub, page:learn-article
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Support/WhereNext.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Support/WhereNextPlace.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Support/_WhereNext.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/EditorialSupport/Showcase/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/EditorialSupport/Showcase/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` (internal links); task WEB-024

**Goal.** Added 2026-12-22 (project manager), after it was built. No page is a dead end: each one shows where a visitor can go next.

**Steps.**
1. An item page links to items with a similar name, set per game in `RelatedItems:Games`.
2. `_WhereNext` ends a page with a few places that fit it.
3. Articles and glossary terms show live items that fit the text.

**Acceptance.**
- [ ] Every link leads to a page that is served.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Personal suggestions.

### WEB-067 Links only to pages that exist

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:served-links
- Depends on: seo:index-state-filter, contract:IndexState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/ServedLinks/`, `site/src/VirtualEconomyIndex.Data/Queries/Site/ServedPathsQuery/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/ServedLinks/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5

**Goal.** Added 2026-12-22 (project manager), after it was built. Text and lists never link to a page that answers 404 because its data is not there yet.

**Steps.**
1. A query reads the served addresses; the site keeps them for a set time.
2. A link to a page that is not served becomes plain text; the item of a case leads to the page of the case.
3. When the read fails, the last known list counts.

**Acceptance.**
- [ ] The list is read once per cache time; a failed read removes no link.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Links to other sites.

### WEB-068 Owner status: clicks to marketplaces and state of the releases

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:owner-status-clicks
- Depends on: page:owner-status
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Owner/Status/OutboundClickRow.cs`
- Read first: tasks WEB-058 and WEB-061

**Goal.** Added 2026-12-22 (project manager), after it was built. The owner sees which marketplaces visitors click through to, how many of those clicks can earn money, and how far each game is from being shown.

**Steps.**
1. A table with the clicks per marketplace and the share that carried a referral code.
2. The release state of every game that waits.

**Acceptance.**
- [ ] The page stays behind the owner key and out of search.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The income report (MON-010).

### WEB-069 Share cards for single variants

- Phase: 2
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-072, page:cs2-item
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/ShareCards/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/ShareCards/`
- Read first: task DES-072 and its note

**Goal.** Added 2026-12-22 (project manager). A shared link to one variant, such as "AK-47 | Redline (Field-Tested)", shows that variant and its price. Today `ShareCardLinks` knows items, cases and indexes only, and a variant page shows the picture of the site.

**Steps.**
1. Add the address and the card of a variant from the read model of its page.
2. Set it as the picture of the variant page.
3. Tests: a variant with a price, one without, an unknown one.

**Acceptance.**
- [ ] A variant page names its own card; an unknown variant answers 404.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Cards for tools and lists.

### WEB-075 "Compare with" on item pages

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-comparison
- Depends on: DES-001, DES-047, WEB-020, WEB-021
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Pricing/ComparisonItemQuery/`, `site/src/VirtualEconomyIndex.Web/Pages/Items/Comparison/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Items/Comparison/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ItemComparison.json`, `site/src/VirtualEconomyIndex.Web/Styles/page-components/item-comparison.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/item-comparison.js`, `site/src/VirtualEconomyIndex.Web/Components/ChartRendering/_ComparisonChart.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/ChartRendering/ComparisonChart.cs`, `site/src/VirtualEconomyIndex.Web/Components/ChartRendering/ComparisonChartLegendEntry.cs`
- Read first: `docs/01-decisions.md` URL-4, PROD-5, TECH-6; `docs/09-interface-design-system.md` section 6.4; task DES-049

**Goal.** On an item page a visitor taps a picture (another item, the case or an index) and sees both prices as lines that start at 0 percent, with the answer in one sentence. Added 2026-12-23 (project manager). DES-049, several marketplaces on the price chart, stays as it is.

**Steps.**
1. A section after the marketplace table offers a related item, the case, an index with values and more related items, all with enough history to draw. The bare page draws the first.
2. The parameter `compare` holds an item slug or `index.` and an index slug. The page is then `noindex` with the bare address as canonical. What cannot be compared gets a sentence and status 200.
3. The script swaps the comparison without loading the page and shows both changes of the day under the pointer.
4. Tests: the numbers and sentences, the choices, the parameter on the item page and the variant page.

**Acceptance.**
- [ ] Works without JavaScript, in every game, also in one without pictures.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Comparing two marketplaces (WEB-038).

### WEB-076 Price lists of one kind of item within a budget

- Phase: 1
- Size: M
- Model: standard
- Provides: page:item-price-bracket
- Depends on: WEB-020
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/ItemPriceBrackets/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/ItemPriceBrackets/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ItemPriceBrackets.json`
- Read first: `docs/01-decisions.md` URL-7

**Goal.** People search for "knives under 200 dollars" and "cheapest gloves". Every such list has its own page at `/{game}/prices/{list}/`. Added 2026-12-23 (owner's decision URL-7).

**Steps.**
1. The configuration names each list: its category, a highest price or none, its order and whether the game page shows it.
2. The page shows the items as cards with their price. A list with too few items is not found and is in no sitemap or link.
3. The game page, the category list and the other lists of the kind lead to each list.

**Acceptance.**
- [ ] No item on a page costs more than the list allows.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Lists within a budget for games other than Counter-Strike 2.

### WEB-077 The filters of the item lists in plain sight

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:item-list-filter-bar
- Depends on: WEB-019, WEB-025, DES-047
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ItemListRowQuery/`, `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/ItemListFilterBar.cs`, `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/ItemListFilterBarBuilder.cs`, `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/ItemListFilterValue.cs`, `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/ExteriorFilterDefinition.cs`, `site/src/VirtualEconomyIndex.Web/Pages/ItemLists/List/_ItemListFilterBar.cshtml`, `site/src/VirtualEconomyIndex.Web/Styles/page-components/item-list-filter.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/item-list-filter.js`
- Read first: `docs/01-decisions.md` URL-4, TECH-6; `docs/02-product-specification.md` section 3.3; `docs/09-interface-design-system.md` section 7

**Goal.** On every item list of every game a visitor narrows the list by tapping: groups, teams and factions as pictures, rarities with their colour, wears, and the price on a slider with two ends. Nothing is folded away and nothing is typed. Added 2026-12-23 (project manager).

**Steps.**
1. The choices come from the items of the list. A choice the list has nothing for is not shown; one that finds nothing beside the other filters stays in its place without a link, so no choice leads to a 404.
2. The parameter `exterior` shows the price of every skin in one wear. `rarity` takes the rarity printed on a trading card where the game has no row in `rarities`.
3. Without JavaScript every choice, and a few price ranges, are links. The script swaps the list in place, keeps the address and turns the ranges into the slider.
4. Tests: the rules for the choices agree with the SQL of the list, the chips, the slider, and refused values.

**Acceptance.**
- [ ] Works without JavaScript, in every game, also in one without pictures.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Filters for StatTrak and collection.

### WEB-078 Item and case pages that show instead of tell

- Phase: 1
- Size: L
- Model: standard
- Provides: feature:item-and-case-pages-in-pictures
- Depends on: WEB-075
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Styles/page-components/expected-value.css`, `site/src/VirtualEconomyIndex.Web/Styles/page-components/item-facts.css`, `site/src/VirtualEconomyIndex.Data/Queries/Catalogue/SurpriseItemQuery/SurpriseItemQueryOptions.cs`
- Read first: `docs/02-product-specification.md` sections 3.4 and 4.1; `docs/09-interface-design-system.md` section 7

**Goal.** Item and case pages say everything once, in pictures, bars and one large number, at about half the length. Opening a case is counted with the price of its key in the game. Added 2026-12-23 (project manager, redesign).

**Steps.**
1. Item page: wear as a bar in the prices by wear, where the item is found as cards, what selling it leaves as bars.
2. Case page: every item as a small picture by rarity, the expected value as one large number with the items that make up most of it.
3. The key price is always `ContainerValuation:KeyPrice`; the market price of a key is never used.
4. "Surprise me" picks well-known items whose price has moved.

**Acceptance.**
- [ ] Works without JavaScript.
- [ ] The tests of the changed parts pass.

**Out of scope.** The first screen of the pages.
