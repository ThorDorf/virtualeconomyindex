# TLS: Tools (calculators)

## Purpose

The free tools of `docs/02-product-specification.md` section 5: one pure calculator in the Domain project and one tool page per tool, plus the tools hub. Tools are a priority page class (decision SEO-7), free on every tier (MON-1), usable without JavaScript as GET forms (TECH-2) and always indexable (SEO-2, cohort 0).

## Owned paths

- `site/src/VirtualEconomyIndex.Domain/Calculators/` and `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/`
- `site/src/VirtualEconomyIndex.Web/Pages/Tools/` and `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/`
- `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/` (one `.resx` per page, mirrored path, `docs/06-architecture.md` section 3.7)
- `site/src/VirtualEconomyIndex.Web/Configuration/Web.Tools*.json` (configuration fragments, `docs/06-architecture.md` section 2.3)
- `site/tests/VirtualEconomyIndex.EndToEnd/Tools/`
- Two named script files in the design-system folder: `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/tool-item-suggestions.js` (TLS-012) and `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/tool-inventory-status.js` (TLS-016). Recalculation while typing and "Copy link" are done by `calculator.js` and `copy-link.js`, which belong to `component:CalculatorLayout` (workstream DES); tool tasks never write those.

Calculators that belong to `docs/tasks/DAT-data-platform.md` and are not created here: reference price, spread, liquidity score, change, market capitalisation, case expected value (`calculator:CaseExpectedValue`) and index value.

## Conventions for every TLS task

1. **Calculators** are `public static` classes in `site/src/VirtualEconomyIndex.Domain/Calculators/<CalculatorName>/`, namespace `VirtualEconomyIndex.Domain.Calculators.<CalculatorName>`, one public type per file, no package references, no `double` or `float` arithmetic (money is `long` cents, ratios are `decimal`), no reading of configuration (rates arrive as parameters), no clock, no input or output. Invalid arguments throw `ArgumentOutOfRangeException`. Tests are xUnit `[Theory]` tables in `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/<CalculatorName>/<CalculatorName>CalculatorTests.cs`.
2. **Tool pages** live in `site/src/VirtualEconomyIndex.Web/Pages/Tools/<ToolName>/` as `<ToolName>.cshtml` and `<ToolName>.cshtml.cs`, with the route `@page "/{gameSlug:game}/tools/<tool-slug>/"`. The page model inherits `ToolPageModel` (TLS-004). Query string names are bound with `[BindProperty(SupportsGet = true, Name = "<name>")]` on `string?` properties, parsed by the page model, never by model-binding conversion, so a bad value produces a field message and not status 400.
3. **Rendering rules** (product specification sections 3.16 and 5): a GET form inside `component:CalculatorLayout`; with no query string the page renders the result for the default inputs; with invalid input it re-renders the form with a message beside each bad field (`component:FormField` error state), renders no result, and still answers status 200; the canonical is always the bare path (URL-4); no POST form, no `Set-Cookie`, output cache policy `Tool`.
4. **Text.** All interface text, the worked example, the formula text and the questions and answers come from the page's `.resx` file (TECH-12). No literal text in `.cshtml`.
5. **Formats** follow product specification section 2.2: money `$1,234.56`, percent with one decimal, sign and arrow, floats with two or four decimals.
6. **Tests per page:** page model unit tests with fake queries in `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/<ToolName>/`; one `WebApplicationFactory` integration test (trait `Category=Integration`) asserting status 200, canonical, robots, absence of `Set-Cookie` and the cache header; one Playwright class in `site/tests/VirtualEconomyIndex.EndToEnd/Tools/<ToolName>EndToEndTests.cs` (trait `Category=EndToEnd`) that runs the worked example once with JavaScript enabled and once with JavaScript disabled.

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| TLS-001 | Calculator shared primitives | 0 | `calculator:MoneyAmountParser` |
| TLS-002 | Steam Market fee calculator | 0 | `calculator:SteamMarketFee` |
| TLS-003 | Float range calculator | 1 | `calculator:FloatRange` |
| TLS-004 | Tool page foundations | 0 | `contract:ToolPageModel`, `contract:IToolDescriptor` |
| TLS-005 | Tools hub page | 1 | `page:tools-hub` |
| TLS-006 | Tools sitemap section and navigation entries | 0 | `seo:sitemap-tools` |
| TLS-007 | Steam Market fee calculator page | 0 | `page:tool-steam-fee-calculator` |
| TLS-008 | Float ranges page, static table and range lookup | 1 | `page:tool-float-ranges` |
| TLS-009 | Marketplace profit calculator | 0 | `calculator:MarketplaceProfit` |
| TLS-010 | Marketplace fee settings for tools | 1 | `contract:IToolMarketplaceFeeProvider` |
| TLS-011 | Marketplace profit calculator page | 1 | `page:tool-profit-calculator` |
| TLS-012 | Item suggestions for tool inputs | 1 | `feature:tool-item-suggestions` |
| TLS-013 | Float ranges page, item lookup | 1 | `feature:tool-float-ranges-item-lookup` |
| TLS-014 | Case expected value calculator page | 1 | `page:tool-case-expected-value` |
| TLS-015 | Inventory value calculator | 2 | `calculator:InventoryValue` |
| TLS-016 | Inventory value page | 2 | `page:tool-inventory-value` |
| TLS-017 | Trade-up contract calculator | 2 | `calculator:TradeUpContract` |
| TLS-018 | Trade-up contract calculator page | 2 | `page:tool-trade-up-calculator` |
| TLS-019 | Sticker craft calculator and pattern lookup (coarse) | 3 | `page:tool-sticker-craft-calculator`, `page:tool-pattern-lookup` |
| TLS-020 | Game currency converter (coarse) | 4 | `page:tool-currency-converter` |
| TLS-021 | What if you had bought it? | 1 | `page:tool-what-if-you-had-bought` |
| TLS-022 | Trade-up calculator opens with a real example | 1 | `feature:trade-up-example` |

## Tasks

### TLS-001 Calculator shared primitives

- Phase: 0
- Size: S
- Model: fast
- Provides: calculator:MoneyAmountParser
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/Shared/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/Shared/`
- Read first: `docs/02-product-specification.md` sections 2.2 and 5 (first paragraph); `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** Two small pure helpers every calculator and tool page uses: parsing a money input into cents and rounding a decimal amount of cents half up.

**Steps.**
1. Create `site/src/VirtualEconomyIndex.Domain/Calculators/Shared/MoneyAmountParser.cs`: `public static class MoneyAmountParser` with `public static bool TryParseCents(string? text, out long cents)`. Rules: trim white space; remove one leading `$`; accept digits with at most one decimal separator, which may be `.` or `,`; at most two digits after the separator; no thousands separators, no sign, no exponent; an empty or `null` text fails. `"1"` gives 100, `"1.5"` gives 150, `"0,03"` gives 3, `"1000000.00"` gives 100000000. Parse with integer arithmetic only.
2. Add `public const long MinimumCents = 1;` and `public const long MaximumCents = 100_000_000;` and `public static bool IsInRange(long cents)` (inclusive on both ends: 0.01 to 1,000,000.00).
3. Create `CentRounding.cs`: `public static class CentRounding` with `public static long RoundHalfUp(decimal cents)` (`Math.Round(cents, 0, MidpointRounding.AwayFromZero)` for non-negative input; negative input throws `ArgumentOutOfRangeException`) and `public static long PercentOf(long cents, decimal percent)` returning `RoundHalfUp(cents * percent / 100m)`.
4. Tests in `MoneyAmountParserTests.cs` and `CentRoundingTests.cs`: every example above; rejected inputs `""`, `"abc"`, `"1.234"`, `"1,2,3"`, `"-1"`, `"1e3"`, `"1 000"`; `PercentOf(25, 2)` is 1 (0.5 rounds up); `PercentOf(24, 2)` is 0; `PercentOf(5600, 2)` is 112.

**Acceptance.**
- [ ] Both classes exist with the signatures above and contain no `double` or `float`.
- [ ] The test tables include every listed value.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Formatting money for display (the `PriceDisplay` component of workstream DES does that). Currency conversion.

### TLS-002 Steam Market fee calculator

- Phase: 0
- Size: S
- Model: standard
- Provides: calculator:SteamMarketFee
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/SteamMarketFee/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/SteamMarketFee/`
- Read first: `docs/02-product-specification.md` section 5.1; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** The exact Steam Community Market fee rule, in integer cents, in both directions. Every other Steam-related number on the site (profit calculator, trade-up calculator, fee-adjusted proceeds) calls this class, so it must be exact to the cent and must never use a flat percentage.

**Steps.**
1. Create `SteamMarketFeeRates.cs`: `public sealed record SteamMarketFeeRates(decimal SteamFeePercent, decimal PublisherFeePercent)` with `public static SteamMarketFeeRates Default { get; } = new(5m, 10m);`. Both must be from 0 to 100, otherwise the constructor throws.
2. Create `SteamMarketFeeBreakdown.cs`: `public sealed record SteamMarketFeeBreakdown(long SellerReceivesCents, long SteamFeeCents, long PublisherFeeCents, long BuyerPaysCents)` with computed properties `long TotalFeeCents` (the two fees added) and `decimal EffectiveFeePercent` (`TotalFeeCents * 100m / BuyerPaysCents`, the share of the buyer's payment that is fee).
3. Create `SteamMarketFeeCalculator.cs`, `public static class SteamMarketFeeCalculator`:
   - `public static SteamMarketFeeBreakdown FromSellerProceeds(long sellerReceivesCents, SteamMarketFeeRates rates)`. For seller proceeds `r` (at least 1): `SteamFeeCents = max(1, floor(r × SteamFeePercent ÷ 100))`, `PublisherFeeCents = max(1, floor(r × PublisherFeePercent ÷ 100))`, `BuyerPaysCents = r + both fees`. Use `decimal` multiplication and `decimal.Floor`. With the default rates this is `fee(r) = max(1, floor(0.05 × r)) + max(1, floor(0.10 × r))`.
   - `public static long MinimumBuyerPriceCents(SteamMarketFeeRates rates)`: `FromSellerProceeds(1, rates).BuyerPaysCents` (3 with the default rates).
   - `public static SteamMarketFeeBreakdown FromBuyerPrice(long buyerPriceCents, SteamMarketFeeRates rates)`: the largest `r` with `r + fee(r) ≤ buyerPriceCents`. Start at `r = floor(buyerPriceCents ÷ (1 + (SteamFeePercent + PublisherFeePercent) ÷ 100)) + 2` and decrease `r` by one until the condition holds; return `FromSellerProceeds(r, rates)`. The returned `BuyerPaysCents` is the "actual buyer price" and may be below the argument. A price below `MinimumBuyerPriceCents` throws `ArgumentOutOfRangeException`.
   - `public static SteamMarketFeeBreakdown Multiply(SteamMarketFeeBreakdown single, int quantity)` returning every amount times the quantity (quantity 1 to 1,000).
4. Tests in `SteamMarketFeeCalculatorTests.cs`, default rates. `[Theory]` for `FromBuyerPrice` with exactly these rows (buyer price → seller receives, Steam fee, publisher fee, actual buyer price), all in cents:

   | Buyer price | Seller receives | Steam fee | Publisher fee | Actual buyer price |
   |---|---|---|---|---|
   | 3 | 1 | 1 | 1 | 3 |
   | 4 | 2 | 1 | 1 | 4 |
   | 5 | 3 | 1 | 1 | 5 |
   | 12 | 10 | 1 | 1 | 12 |
   | 21 | 19 | 1 | 1 | 21 |
   | 22 | 19 | 1 | 1 | 21 |
   | 23 | 20 | 1 | 2 | 23 |
   | 25 | 22 | 1 | 2 | 25 |
   | 45 | 39 | 1 | 3 | 43 |
   | 100 | 88 | 4 | 8 | 100 |
   | 115 | 100 | 5 | 10 | 115 |
   | 150 | 131 | 6 | 13 | 150 |
   | 230 | 200 | 10 | 20 | 230 |
   | 1000 | 870 | 43 | 87 | 1000 |
   | 2875 | 2500 | 125 | 250 | 2875 |
   | 10000 | 8697 | 434 | 869 | 10000 |
   | 123456 | 107354 | 5367 | 10735 | 123456 |
   | 100000000 | 86956522 | 4347826 | 8695652 | 100000000 |

   `[Theory]` for `FromSellerProceeds` (seller receives → Steam fee, publisher fee, buyer pays): 1 → 1, 1, 3; 9 → 1, 1, 11; 10 → 1, 1, 12; 19 → 1, 1, 21; 20 → 1, 2, 23; 39 → 1, 3, 43; 40 → 2, 4, 46; 88 → 4, 8, 100; 131 → 6, 13, 150; 2500 → 125, 250, 2875; 100000000 → 5000000, 10000000, 115000000.
5. Further tests: buyer prices 1 and 2 throw; a property test loops every buyer price from 3 to 5,000 and asserts that the result `r` satisfies `r + fee(r) ≤ price` and `(r + 1) + fee(r + 1) > price`; `EffectiveFeePercent` for buyer price 100 is exactly 12; `Multiply` of the 100 row by 3 gives 264, 12, 24, 300; with rates `new(5m, 0m)` seller proceeds 100 give Steam fee 5, publisher fee 1 (the minimum still applies), buyer pays 106.

**Acceptance.**
- [ ] Every row of both tables is a test case and passes.
- [ ] The three worked examples of section 5.1 pass: seller receives 2500 gives buyer pays 2875; buyer pays 100 gives 88; buyer pays 45 gives 39 with actual buyer price 43.
- [ ] No flat percentage and no `double` appear in the class.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The page (TLS-007). Reading the rates from configuration (TLS-004 binds them). Fee rules of other marketplaces (TLS-009).

### TLS-003 Float range calculator

- Phase: 1
- Size: S
- Model: fast
- Provides: calculator:FloatRange
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/FloatRange/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/FloatRange/`
- Read first: `docs/02-product-specification.md` section 5.2; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** Map a float value to its exterior and split an item's float range into the exteriors that exist for it, with each exterior's share of the range.

**Steps.**
1. Create `WearBand.cs`: `public enum WearBand { FactoryNew, MinimalWear, FieldTested, WellWorn, BattleScarred }` (the member names equal the `exterior` values of `item_variants.attributes`).
2. Create `WearBandInterval.cs`: `public sealed record WearBandInterval(WearBand WearBand, decimal LowerFloat, decimal UpperFloat, decimal SharePercent)`.
3. Create `FloatRangeCalculator.cs`, `public static class FloatRangeCalculator`:
   - `public static WearBand GetWearBand(decimal floatValue)`: Factory New `0.00 ≤ f < 0.07`, Minimal Wear `0.07 ≤ f < 0.15`, Field-Tested `0.15 ≤ f < 0.38`, Well-Worn `0.38 ≤ f < 0.45`, Battle-Scarred `0.45 ≤ f ≤ 1.00`. Outside 0 to 1 throws.
   - `public static IReadOnlyList<WearBandInterval> GetIntervals(decimal minimumFloat, decimal maximumFloat)`: requires `0 ≤ minimum < maximum ≤ 1`, otherwise throws. For each band in order, intersect the band with the range; skip a band whose intersection has zero width; `SharePercent = (upper − lower) ÷ (maximum − minimum) × 100`, unrounded.
   - `public static bool IsWithinRange(decimal floatValue, decimal minimumFloat, decimal maximumFloat)` (inclusive).
   - `public static decimal MapToRange(decimal rawFloat, decimal minimumFloat, decimal maximumFloat)` returning `minimum + raw × (maximum − minimum)`.
4. Tests in `FloatRangeCalculatorTests.cs`: boundaries 0, 0.0699, 0.07, 0.1499, 0.15 (Field-Tested), 0.3799, 0.38, 0.4499, 0.45, 1; the worked example range 0.10 to 0.70 gives four intervals: Minimal Wear 0.10 to 0.15 (8.3 percent after rounding to one decimal), Field-Tested 0.15 to 0.38 (38.3), Well-Worn 0.38 to 0.45 (11.7), Battle-Scarred 0.45 to 0.70 (41.7), no Factory New; range 0.00 to 1.00 gives shares 7, 8, 23, 7, 55; range 0.00 to 0.07 gives Factory New only with 100; shares always sum to 100; `MapToRange(0.12, 0.00, 0.80)` is 0.096; invalid ranges throw.

**Acceptance.**
- [ ] The worked example of section 5.2 is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Prices per exterior and the item lookup (TLS-013). The page (TLS-008).

### TLS-004 Tool page foundations

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:ToolPageModel, contract:IToolDescriptor
- Depends on: milestone:skeleton, milestone:design-foundation, contract:PublicPageModel, seo:output-cache-policies, TLS-001, TLS-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/Shared/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/Shared/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Tools.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Shared/`
- Read first: `docs/02-product-specification.md` sections 3.16 and 5 (first paragraph); `docs/06-architecture.md` sections 2.3, 3.1, 3.3 and 8; `docs/08-data-sources-and-compliance.md` section 9.7; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** The shared base every tool page builds on, so that each tool task only writes its own inputs and outputs and no tool task edits a central list.

**Steps.**
1. `IToolDescriptor.cs`: `public interface IToolDescriptor { string ToolSlug { get; } string GameSlug { get; } string TitleResourceKey { get; } string SummaryResourceKey { get; } Type ResourceType { get; } int Order { get; } IReadOnlyList<string> RelatedToolSlugs { get; } IReadOnlyList<string> RelatedGlossarySlugs { get; } string? MethodologySlug { get; } DateOnly LastModifiedOn { get; } }`. Each tool page task adds one implementation in its own folder and registers it in its own module with `services.AddSingleton<IToolDescriptor, …>()`.
2. `ToolCatalogue.cs`: `public sealed class ToolCatalogue(IEnumerable<IToolDescriptor> descriptors)` with `IReadOnlyList<IToolDescriptor> GetTools(string gameSlug)` (sorted by `Order`, then `ToolSlug`) and `IToolDescriptor? Find(string gameSlug, string toolSlug)`.
3. `ToolPageModel.cs`: `public abstract class ToolPageModel : PublicPageModel` with `[BindProperty(SupportsGet = true)] public string GameSlug`, an abstract `string ToolSlug`, and `protected IActionResult? PrepareToolPage()` which: returns `NotFound()` when `ToolCatalogue.Find(GameSlug, ToolSlug)` is `null`; otherwise sets `Metadata` canonical path to `/{GameSlug}/tools/{ToolSlug}/` (never with the query string, URL-4), robots `index, follow`, breadcrumb Home → game → Tools → this tool, cache tag `prices:{gameIdentifier}`; and returns `null`. Add `protected void AddFieldError(string fieldName, string resourceKey)` and `public bool HasFieldErrors`, plus `public IReadOnlyDictionary<string, string> FieldErrors`. Derived classes carry `[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]`.
4. `ToolInputReader.cs`: static helpers used by every page model: `bool TryReadMoney(string? text, long minimumCents, out long cents)` (uses `MoneyAmountParser`, range `minimumCents` to `MoneyAmountParser.MaximumCents`), `bool TryReadInteger(string? text, int minimum, int maximum, int defaultValue, out int value)` (empty text gives the default), `bool TryReadFloat(string? text, out decimal value)` (0 to 1, dot or comma, at most 6 decimals), `bool TryReadSlug(string? text, out string slug)` (lowercase letters, digits and hyphens, at most 120 characters).
5. `SteamMarketFeeOptions.cs`: options class bound from section `Tools:SteamMarketFee` with `SteamFeePercent` (default 5) and `PublisherFeePercent` (default 10), both `[Range(0, 100)]`, and `SteamMarketFeeRates ToRates()`. Create `site/src/VirtualEconomyIndex.Web/Configuration/Web.Tools.json` with these two keys and `Tools:GlossaryLinksEnabled` (false), `Tools:MethodologyLinksEnabled` (false). `ToolsOptions.cs` binds the last two.
6. Partials: `_ToolRelatedLinks.cshtml` (takes an `IToolDescriptor`; renders links to the related tools from `ToolCatalogue`, to `/glossary/{slug}/` for each related glossary slug only when `Tools:GlossaryLinksEnabled` is true, and to `/methodology/{slug}/` only when `Tools:MethodologyLinksEnabled` is true and the slug is set; a group with no links is omitted) and `_ToolDisclaimer.cshtml` (the exact disclaimer text of compliance section 9.7, from `Resources/Pages/Tools/Shared/ToolShared.resx`).
7. `ToolsServiceCollectionExtensions.cs` (`AddTools`) and `ToolsModule.cs` (`IFeatureModule`) registering `ToolCatalogue` and both options classes with `ValidateDataAnnotations().ValidateOnStart()`.
8. Tests: `ToolCatalogue` ordering and lookup; `PrepareToolPage` returns `NotFound` for an unknown game or tool and sets the bare canonical path when the request has a query string; every `ToolInputReader` method with valid, empty, out-of-range and malformed input; options validation rejects 101.

**Acceptance.**
- [ ] No file outside the owned paths is changed; `Program.cs` is not edited.
- [ ] `ToolPageModel`, `IToolDescriptor`, `ToolCatalogue`, `ToolInputReader`, `SteamMarketFeeOptions` exist with the members above.
- [ ] `Web.Tools.json` contains the four keys with the stated defaults.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any concrete tool page. The scripts `calculator.js` and `copy-link.js` (workstream DES, `component:CalculatorLayout`). Advertising slots: tool pages include the shared `_AdvertisingSlot` partial for slots A2 and A3 below the result exactly as the layout of workstream DES provides it and add nothing of their own.

### TLS-005 Tools hub page

- Phase: 1
- Size: S
- Model: fast
- Provides: page:tools-hub
- Depends on: TLS-004, component:Breadcrumb
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/Hub/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/Hub/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Hub/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/ToolsHubEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.6 and 3.16; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** The hub at `/cs2/tools/` that lists every registered tool, so that each new tool appears there without editing the hub.

**Steps.**
1. Create `ToolsHub.cshtml` with `@page "/{gameSlug:game}/tools/"` and `ToolsHub.cshtml.cs` (`ToolsHubModel : PublicPageModel`, `[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]`). `OnGet` reads `ToolCatalogue.GetTools(GameSlug)`; an empty list returns `NotFound()`.
2. Metadata: title `CS2 Tools and Calculators`, meta description `Free Counter-Strike 2 calculators: exact Steam Market fees, float ranges, marketplace profit, case expected value and more. No account needed.`, H1 `Counter-Strike 2 tools`, canonical `/{gameSlug}/tools/`, robots `index, follow`, breadcrumb Home → Counter-Strike 2 → Tools.
3. View: H1, one sentence of purpose, then a list (`<ul>`) with one card per tool: the tool title as a link to `/{gameSlug}/tools/{ToolSlug}/` and its one-sentence summary, both resolved through `IStringLocalizerFactory.Create(descriptor.ResourceType)`. Below the list: the `_ToolDisclaimer` partial.
4. All text in `Resources/Pages/Tools/Hub/ToolsHub.resx`.
5. Tests: page model test with two fake descriptors (order respected, 404 when none); integration test for status, canonical, robots and no `Set-Cookie`; Playwright test that the hub renders and every card link answers 200.

**Acceptance.**
- [ ] `/cs2/tools/` lists exactly the registered descriptors and needs no edit when a tool is added.
- [ ] Title is at most 60 characters and the description at most 155.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The header "Tools" navigation entry and the sitemap (TLS-006). Structured data beyond the breadcrumb.

### TLS-006 Tools sitemap section and navigation entries

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:sitemap-tools
- Depends on: TLS-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/Discovery/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/Discovery/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Discovery/`
- Read first: `docs/06-architecture.md` section 2.3 (sitemap section and navigation entry contracts); `docs/01-decisions.md` decisions SEO-2 and SEO-5

**Goal.** Tool pages and the hub appear in the sitemap and in the header and footer navigation through the discovery interfaces, without touching a central list.

**Steps.**
1. `ToolsSitemapSectionProvider.cs` implementing `ISitemapSectionProvider`: `SectionName` is `tools`; `GetFilesAsync` returns one file `tools` whose `LastModifiedUtc` is the newest `LastModifiedOn` of all descriptors; `GetUrlsAsync("tools")` yields `/{GameSlug}/tools/` for each game that has at least one tool and `/{GameSlug}/tools/{ToolSlug}/` for each descriptor, each with the descriptor's `LastModifiedOn` at 00:00 Coordinated Universal Time. Tools are cohort 0 (SEO-2): always included.
2. `ToolsNavigationEntryProvider.cs` implementing `INavigationEntryProvider`: one `NavigationArea.Header` entry (label resource key `Tools`, path `/cs2/tools/`, `Order` 50, no parent), and one `NavigationArea.Footer` entry per descriptor with `ParentPath` `/cs2/tools/` and `Order` equal to the descriptor's `Order`. Labels in `Resources/Pages/Tools/Discovery/ToolsNavigation.resx` for the header entry; footer entries use the descriptor's own resource type and title key.
3. `ToolsDiscoveryModule.cs` (`IFeatureModule`) registering both providers.
4. Tests with two fake descriptors: the URL list, the `lastmod` values, the navigation entries and their order.

**Acceptance.**
- [ ] With two registered tools the provider yields three URLs for `cs2`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `/sitemap.xml` itself and the navigation service (workstreams SEO and DES).

### TLS-007 Steam Market fee calculator page

- Phase: 0
- Size: M
- Model: standard
- Provides: page:tool-steam-fee-calculator
- Depends on: TLS-002, TLS-004, component:CalculatorLayout, component:FormField, component:Select, component:Button, component:StatisticTile, component:DataTable, component:Callout
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/SteamFeeCalculator/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/SteamFeeCalculator/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/SteamFeeCalculator/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/SteamFeeCalculatorEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.16 and 5.1; `docs/06-architecture.md` sections 3.1 and 3.3; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** The first tool page, live in Phase 0 at `/cs2/tools/steam-fee-calculator/`: exact Steam fees in both directions, shareable by link, complete without JavaScript.

**Steps.**
1. Create `SteamFeeCalculator.cshtml` (`@page "/{gameSlug:game}/tools/steam-fee-calculator/"`) and `SteamFeeCalculator.cshtml.cs` (`SteamFeeCalculatorModel : ToolPageModel`, `ToolSlug` = `steam-fee-calculator`).
2. Inputs, all `string?` query properties: `mode` (`buyer-pays` or `seller-receives`; missing gives `buyer-pays`; any other value is a field error), `amount` (missing gives `1.00`), `quantity` (missing gives 1; integer 1 to 1,000). Minimum amount: in `buyer-pays` mode `SteamMarketFeeCalculator.MinimumBuyerPriceCents(rates)` (0.03 with default rates), in `seller-receives` mode 0.01; maximum 1,000,000.00. Rates come from `IOptions<SteamMarketFeeOptions>`.
3. Field messages (resource keys): `ModeInvalid` "Choose who the amount applies to."; `AmountInvalid` "Enter an amount from {0} to $1,000,000.00, for example 1.00."; `QuantityInvalid` "Enter a whole number from 1 to 1,000." With any field error the result area shows nothing and the entered text stays in the fields.
4. Result (`SteamFeeCalculatorResult` record built by the page model from `FromBuyerPrice` or `FromSellerProceeds`, then `Multiply`): StatisticTiles "Seller receives", "Buyer pays", "Effective fee" (one decimal, percent of the buyer's payment); a result table with rows Seller receives, Steam fee (with the rate), Counter-Strike 2 fee (with the rate), Buyer pays, each with a "Per item" and a "Total for {quantity}" column (the total column is omitted when quantity is 1). In `buyer-pays` mode, when the actual buyer price is below the entered amount, a Callout (variant Information): "Not every buyer price is possible on Steam. The nearest price at or below {entered} is {actual}." and a table row "Actual buyer price".
5. View inside `_CalculatorLayout` (sections `Inputs`, `Results`, `Formula`): `mode` as a Select (or two radio inputs) labelled "The amount is what"; `amount` FormField with type Text, `inputmode="decimal"` and help "In US dollars"; `quantity` FormField; Primary button "Calculate". Section order on the page follows specification 3.16: H1 and purpose, calculator, "Copy link", worked example, how it works, questions and answers, related links (`_ToolRelatedLinks`), `_ToolDisclaimer`.
6. Text in `SteamFeeCalculator.resx`: title `Steam Market Fee Calculator (Exact to the Cent)`; H1 `Steam Market fee calculator`; meta description `Work out exactly what a Steam Community Market seller receives and what the buyer pays, to the cent, with Steam's minimum fees and rounding applied.`; purpose sentence; the worked example with the three cases of section 5.1 written out (25.00 → 28.75; 1.00 → 0.88; 0.45 → 0.39 with actual price 0.43); the formula in plain text with both rates and their minimum of one cent; four questions as `h3` headings with answers of 40 to 80 words each: "How much does Steam take from a sale?", "Why is the fee not exactly 15 percent?", "Why can a buyer price not be reached?", "Can I withdraw the money I receive on Steam?" (answer: proceeds are Steam Wallet balance and cannot be cashed out).
7. `SteamFeeCalculatorToolDescriptor.cs` (`IToolDescriptor`: order 10, related tools `profit-calculator` and `float-ranges`, related glossary slugs `steam-market-fee`, `steam-community-market`, `steam-wallet`, no methodology slug, `LastModifiedOn` the day the task is done) and `SteamFeeCalculatorModule.cs` registering it.
8. Tests. Page model: defaults render the 1.00 result (seller receives 0.88); `?mode=seller-receives&amount=25.00` gives buyer pays 28.75; `?amount=0.45` shows actual buyer price 0.43; `?amount=0,45` (comma) equals the previous case; `?amount=0.02` and `?amount=abc` and `?quantity=0` and `?mode=x` give field errors, no result and status 200; quantity 10 multiplies totals. Integration: canonical is the bare path for a request with a query string; no `Set-Cookie`; `Cache-Control` contains `s-maxage=300`. Playwright, JavaScript on and off: enter 0.45, submit, read "$0.39" and "$0.43"; the address bar contains `?mode=buyer-pays&amount=0.45&quantity=1`.

**Acceptance.**
- [ ] The three worked examples render the stated numbers on the page.
- [ ] The page works with JavaScript disabled and contains no POST form and no inline script.
- [ ] Title at most 60 characters, description at most 155; the H1 is exactly `Steam Market fee calculator`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** Other marketplaces' fees (TLS-011). Currency conversion (done on the client by `currency.js`, workstream DES). Glossary and methodology pages (workstream CNT); their links stay hidden until `Tools:GlossaryLinksEnabled` is switched on.

### TLS-008 Float ranges page, static table and range lookup

- Phase: 1
- Size: M
- Model: standard
- Provides: page:tool-float-ranges
- Depends on: TLS-003, TLS-004, component:CalculatorLayout, component:FormField, component:Button, component:DataTable
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/FloatRanges/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/FloatRanges/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/FloatRanges/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/FloatRangesEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.16 and 5.2; `docs/06-architecture.md` section 3.1; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** The first version of `/cs2/tools/float-ranges/`: the static table of the five exteriors and a lookup by float range and float value. It needs no database.

**Steps.**
1. Create `FloatRanges.cshtml` (`@page "/{gameSlug:game}/tools/float-ranges/"`) and `FloatRanges.cshtml.cs` (`FloatRangesModel : ToolPageModel`, `ToolSlug` = `float-ranges`).
2. Inputs: `minimum` (missing gives `0.00`), `maximum` (missing gives `1.00`), `float` (optional). Validation: each from 0.00 to 1.00, `minimum` below `maximum`, `float` inside the range when given. Messages: `MinimumInvalid` "Enter a value from 0.00 to 1.00.", `MaximumInvalid` "Enter a value from 0.00 to 1.00 that is above the minimum.", `FloatInvalid` "Enter a float from {minimum} to {maximum}." The query name `item` is bound but ignored in this task (TLS-013 uses it).
3. Result from `FloatRangeCalculator.GetIntervals`: a DataTable with columns Exterior, Float from, Float to (two decimals), Share of range (one decimal, percent); exteriors that do not exist for the range are listed below the table in one sentence ("Not available in this range: Factory New."). When `float` is given: a line "Float {value, four decimals} is {Exterior}".
4. A second, static table under the heading "Standard float ranges" with the five rules of section 5.2, always shown.
5. Text in `FloatRanges.resx`: title `CS2 Float Ranges and Wear Values Lookup`; H1 `CS2 float ranges and wear values`; meta description `Float ranges for every Counter-Strike 2 exterior, from Factory New to Battle-Scarred. Enter a skin's range to see which exteriors exist and how common each is.`; the worked example of section 5.2 (range 0.10 to 0.70, float 0.1500 is Field-Tested); "how it works" text; three questions: "What is a float value?", "Why do some skins have no Factory New version?", "Does the float change over time?" (no).
6. `FloatRangesToolDescriptor.cs` (order 20, related tools `trade-up-calculator` and `steam-fee-calculator`, glossary slugs `float-value`, `factory-new`, `battle-scarred`) and `FloatRangesModule.cs`.
7. Tests. Page model: defaults give five rows with shares 7.0, 8.0, 23.0, 7.0, 55.0; `?minimum=0.10&maximum=0.70&float=0.15` gives the worked example and "Field-Tested"; `minimum` equal to `maximum`, `maximum=1.2`, `float` outside the range give field errors. Integration and Playwright tests as in the conventions, using the worked example.

**Acceptance.**
- [ ] The worked example renders 8.3, 38.3, 11.7 and 41.7 percent and no Factory New row.
- [ ] The page renders without a database query (the page model receives no query interface).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** Lookup by item and prices per exterior (TLS-013).

### TLS-009 Marketplace profit calculator

- Phase: 0
- Size: M
- Model: standard
- Provides: calculator:MarketplaceProfit
- Depends on: TLS-001, TLS-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/MarketplaceProfit/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/MarketplaceProfit/`
- Read first: `docs/02-product-specification.md` section 5.3; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** Cost, proceeds, profit, return on investment and break-even sell price for buying on one marketplace and selling on another, with every fee as its own line.

**Steps.**
1. `MarketplaceFeeModel.cs`: `public enum MarketplaceFeeModel { Percentage, SteamExact }`.
2. `MarketplaceFeeSchedule.cs`: `public sealed record MarketplaceFeeSchedule(MarketplaceFeeModel FeeModel, decimal BuyerFeePercent, decimal SellerFeePercent, decimal DepositFeePercent, decimal WithdrawalFeePercent)`; every percentage from 0 to below 100.
3. `MarketplaceProfitInput.cs`: `public sealed record MarketplaceProfitInput(long BuyPriceCents, long SellPriceCents, MarketplaceFeeSchedule BuyMarketplace, MarketplaceFeeSchedule SellMarketplace, bool IncludeWithdrawal, int Quantity, SteamMarketFeeRates SteamRates)`.
4. `MarketplaceProfitResult.cs`: record with `BuyerFeeCents`, `DepositFeeCents`, `CostCents`, `SellerFeeCents`, `WithdrawalFeeCents`, `ProceedsCents`, `ProfitCents`, `decimal ReturnOnInvestmentPercent`, `long? BreakEvenSellPriceCents`, `bool ProceedsAreSteamWalletBalance`, and `TotalCostCents`, `TotalProceedsCents`, `TotalProfitCents` (single values times quantity).
5. `MarketplaceProfitCalculator.cs`, `public static MarketplaceProfitResult Calculate(MarketplaceProfitInput input)`:
   - Cost, buy side `Percentage`: `BuyerFeeCents = CentRounding.PercentOf(buy, BuyerFeePercent)`, `DepositFeeCents = CentRounding.PercentOf(buy, DepositFeePercent)`, `CostCents = buy + both`. Buy side `SteamExact`: the buy price is what the buyer pays; both fees are 0 and `CostCents = buy`.
   - Proceeds, sell side `Percentage`: `SellerFeeCents = PercentOf(sell, SellerFeePercent)`; `afterSellerFee = sell − SellerFeeCents`; when `IncludeWithdrawal`, `WithdrawalFeeCents = PercentOf(afterSellerFee, WithdrawalFeePercent)`, otherwise 0; `ProceedsCents = afterSellerFee − WithdrawalFeeCents`.
   - Proceeds, sell side `SteamExact`: `ProceedsCents = SteamMarketFeeCalculator.FromBuyerPrice(sell, SteamRates).SellerReceivesCents`; `SellerFeeCents = sell − ProceedsCents`; `WithdrawalFeeCents = 0` whatever `IncludeWithdrawal` says; `ProceedsAreSteamWalletBalance = true`. A sell price below the Steam minimum throws.
   - `ProfitCents = ProceedsCents − CostCents`; `ReturnOnInvestmentPercent = ProfitCents × 100 ÷ CostCents` (unrounded `decimal`).
   - Break-even, sell side `Percentage`: the lowest whole number of cents `s` with `s × (1 − SellerFeePercent ÷ 100) × (1 − w) ≥ CostCents`, where `w` is `WithdrawalFeePercent ÷ 100` when included and 0 otherwise; compute as `decimal.Ceiling(CostCents ÷ ((1 − sellerRate) × (1 − w)))`. This uses unrounded fee amounts on purpose, so that the worked example of the specification (51.03) holds; state this in an XML comment. Sell side `SteamExact`: `SteamMarketFeeCalculator.FromSellerProceeds(CostCents, SteamRates).BuyerPaysCents`. A break-even above `MoneyAmountParser.MaximumCents` returns `null`.
   - Prices must be within `MoneyAmountParser` range and quantity 1 to 1,000, otherwise throw.
6. Tests (`MarketplaceProfitCalculatorTests.cs`), all in cents:
   - Worked example: buy 5000 with no fees, sell 5600 with seller fee 2: seller fee 112, proceeds 5488, profit 488, return 9.76 (9.8 after rounding to one decimal), break-even 5103.
   - Buy 1000 with buyer fee 5 and deposit fee 2.5: fees 50 and 25, cost 1075. Sell 2000 with seller fee 8 and withdrawal fee 1.5 included: seller fee 160, withdrawal fee 28 (27.6 rounded), proceeds 1812, profit 737, return 68.558… , break-even 1187. Same without withdrawal: proceeds 1840, break-even 1169.
   - Half-up rounding: sell 25 with seller fee 2 gives seller fee 1 and proceeds 24.
   - Steam sell side: buy 50 (percentage, no fees), sell 100 on `SteamExact`: proceeds 88, seller fee 12, profit 38, wallet flag true, break-even 57.
   - Steam buy side: buy 100 on `SteamExact` with `BuyerFeePercent` 15 in the schedule: cost is 100 (the schedule's percentages are ignored).
   - Equal buy and sell marketplace is allowed; a loss gives a negative profit and return; quantity 3 triples the totals.

**Acceptance.**
- [ ] Every listed case is a passing test, including break-even 5103 for the worked example.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading fees from configuration (TLS-010). Minimum fee amounts and tiered fees: the specification's fee model has neither; do not add them.

### TLS-010 Marketplace fee settings for tools

- Phase: 1
- Size: S
- Model: standard
- Provides: contract:IToolMarketplaceFeeProvider
- Depends on: TLS-004, TLS-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/Shared/MarketplaceFees/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Shared/MarketplaceFees/`
- Read first: `docs/06-architecture.md` section 8 (keys `Marketplaces:<Name>:*` and `Connectors:<Name>:DisplayEnabled`); `docs/08-data-sources-and-compliance.md` section 2.12; `docs/02-product-specification.md` section 5.3; `docs/01-decisions.md` decision TECH-13

**Goal.** One place where tool pages read marketplace fees from configuration, so that no fee is a constant in code and a fee that nobody has verified is shown as "fee not confirmed".

**Steps.**
1. `ToolMarketplaceFee.cs`: `public sealed record ToolMarketplaceFee(string ConfigurationName, string Name, string Slug, MarketplaceFeeSchedule Schedule, DateOnly? VerifiedOn, string? SourceUrl, bool IsConfirmed)`.
2. `IToolMarketplaceFeeProvider.cs`: `IReadOnlyList<ToolMarketplaceFee> GetAll()` (sorted by `Name`) and `ToolMarketplaceFee? FindBySlug(string slug)`.
3. `ConfigurationToolMarketplaceFeeProvider.cs` reading `IConfiguration` section `Marketplaces` on every call (so a changed setting applies after the next publish, which restarts the application, without code). For each child `<Name>`: skip it when `Connectors:<Name>:DisplayEnabled` is `false`; `Name` and `Slug` from `Marketplaces:<Name>:Name` and `:Slug` (skip the child when the slug is empty); from `Marketplaces:<Name>:Fees`: `SellerFeePercent`, `BuyerFeePercent`, `WithdrawalFeePercent` (keys of the architecture document), `DepositFeePercent` (default 0), `FeeModel` (`Percentage` or `SteamExact`; default `Percentage`), `VerifiedOnDate` (`yyyy-MM-dd`), `SourceUrl`. A missing percentage counts as 0. `IsConfirmed` is true only when `VerifiedOnDate` and `SourceUrl` are both present. Parse with `CultureInfo.InvariantCulture`.
4. `ToolMarketplaceFeesModule.cs` registering the provider as a singleton.
5. Tests with in-memory configuration: two marketplaces sorted by name; display switch off hides one; `FeeModel` `SteamExact` is read; missing `VerifiedOnDate` gives `IsConfirmed` false; an invalid percentage (text or 100 and above) throws `OptionsValidationException` naming the key.

**Acceptance.**
- [ ] No fee value appears in a `.cs` file of this task.
- [ ] This task writes no configuration fragment: the `Marketplaces:<Name>` values are supplied by the connector tasks of workstream ING.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Verifying any marketplace's real fees (connector tasks and the owner do that, compliance section 2.12). The specification names the date key `LastVerifiedDate` in section 5.3 and `CheckedOn` in compliance section 2.12; this task uses the architecture key `VerifiedOnDate` only.

### TLS-011 Marketplace profit calculator page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:tool-profit-calculator
- Depends on: TLS-009, TLS-010, TLS-012, read-model:CalculatorPricesQuery, read-model:ItemPageQuery, component:CalculatorLayout, component:FormField, component:Select, component:Button, component:StatisticTile, component:DataTable, component:Callout
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/ProfitCalculator/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/ProfitCalculator/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/ProfitCalculator/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/ProfitCalculatorEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.16 and 5.3; `docs/07-data-model.md` section 7 (rows `CalculatorPrices`, `ItemPage`); `docs/08-data-sources-and-compliance.md` section 2.12 (last paragraph); `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** `/cs2/tools/profit-calculator/`: what is left after every fee when an item is bought on one marketplace and sold on another.

**Steps.**
1. Create `ProfitCalculator.cshtml` (`@page "/{gameSlug:game}/tools/profit-calculator/"`) and `ProfitCalculator.cshtml.cs` (`ProfitCalculatorModel : ToolPageModel`, `ToolSlug` = `profit-calculator`), receiving `IToolMarketplaceFeeProvider`, `ICalculatorPricesQuery`, `IItemPageQuery` and `IOptions<SteamMarketFeeOptions>`.
2. Inputs: `buy`, `sell` (marketplace slugs, required, may be equal; defaults: the first two marketplaces of `GetAll()` by name, or the same one when only one exists), `buy-price` (default `50.00`), `sell-price` (default `56.00`), `item` (optional item slug, rendered with the `_ToolItemInput` partial of TLS-012, kind `items`), `include-withdrawal` (`on`, `true` or `1` means on; default off), `quantity` (1 to 1,000, default 1). When `item` is given and a price field is empty: resolve the item with `IItemPageQuery.GetAsync(GameSlug, item)`, take its default variant, ask `ICalculatorPricesQuery` for that variant and fill `buy-price` with the lowest ask on the `buy` marketplace and `sell-price` with the lowest ask on the `sell` marketplace; a marketplace without a current price leaves the field empty with the message `NoCurrentPrice` "No current price on {Marketplace}. Enter a price."
3. Messages: `MarketplaceUnknown` "Choose a marketplace from the list."; `PriceInvalid` "Enter a price from $0.01 to $1,000,000.00."; `SteamPriceTooLow` "The lowest possible Steam price is {0}."; `QuantityInvalid` as in TLS-007; `ItemUnknown` "We do not know this item. Check the name or leave the field empty."
4. Result from `MarketplaceProfitCalculator.Calculate`: StatisticTiles Profit (with gain or loss arrow, never colour alone), Return on investment (one decimal), Break-even sell price; a table of lines: Buy price, Buyer fee, Deposit fee, Cost, Sell price, Seller fee, Withdrawal fee (only when included), Proceeds, Profit, with "Per item" and "Total" columns. Beside each fee line: the rate, and "checked {VerifiedOn}" with the source link, or the text "fee not confirmed" when `IsConfirmed` is false. When `ProceedsAreSteamWalletBalance`: Callout (Warning) "Proceeds on Steam are Steam Wallet balance and cannot be withdrawn as money." When the buy marketplace charges a buyer fee: the line "The buy price excludes a {rate} buyer fee" (compliance section 2.12).
5. Text in `ProfitCalculator.resx`: title `CS2 Marketplace Profit Calculator (All Fees Included)`; H1 `CS2 marketplace profit calculator`; meta description `See the real profit of buying a Counter-Strike 2 skin on one marketplace and selling on another: seller, buyer and withdrawal fees included.`; the worked example of section 5.3 labelled "illustrative fees"; formulas; questions: "Which fees does the calculator include?", "What is the break-even sell price?", "Why is Steam different?", "How current are the fees?".
6. `ProfitCalculatorToolDescriptor.cs` (order 30, related tools `steam-fee-calculator` and `case-expected-value`, glossary slugs `arbitrage`, `cash-out`, `lowest-ask`) and `ProfitCalculatorModule.cs`.
7. Tests. Page model with a fake fee provider (marketplace `alpha` no fees, `beta` seller fee 2, `steam` `SteamExact`): `?buy=alpha&sell=beta&buy-price=50.00&sell-price=56.00` gives proceeds 54.88, profit 4.88, return 9.8 percent, break-even 51.03; `sell=steam&sell-price=1.00` shows the wallet note and proceeds 0.88; unknown slug, bad price and `sell=steam&sell-price=0.02` give field errors; `item` fills prices from the fake query; unconfirmed fee shows "fee not confirmed". Integration and Playwright tests as in the conventions with the worked example.

**Acceptance.**
- [ ] The worked example renders 54.88, 4.88, 9.8 percent and 51.03.
- [ ] Marketplace order in both selects is alphabetical and independent of any affiliate setting (MON-5).
- [ ] No fee constant in code; with an empty `Marketplaces` section the page shows an EmptyState sentence instead of the form and still answers 200.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** The suggestions endpoint and script (TLS-012). Outbound marketplace links (`/go/`, workstream MON). An arbitrage finder across all items: the site does not offer one (POS-2).

### TLS-012 Item suggestions for tool inputs

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:tool-item-suggestions
- Depends on: TLS-004, read-model:SearchQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/Shared/ItemSuggestions/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/tool-item-suggestions.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Shared/ItemSuggestions/`
- Read first: `docs/02-product-specification.md` section 5 (first paragraph); `docs/07-data-model.md` section 7 (row `Search`); `docs/06-architecture.md` sections 2.3 (endpoint module), 3.3 and 3.8; `docs/09-interface-design-system.md` section 4.0

**Goal.** Tool inputs that take an item slug offer suggestions while the visitor types. Without JavaScript the field stays a plain text input that accepts a slug.

**Steps.**
1. `ToolItemSuggestionsEndpointModule.cs` (`IEndpointModule`) mapping `GET /{gameSlug:game}/tools/item-suggestions.json?q={text}&kind={items|variants|cases}`. `q` 2 to 80 characters, otherwise an empty list with status 200. Calls `ISearchQuery.GetAsync(text, gameSlug, limit: 8)` and returns `[{ "slug": "...", "name": "...", "kind": "..." }]`, filtered to the requested kind (`items` default). For `variants` the `slug` value is `{itemSlug}.{variantSlug}`. Response headers `Cache-Control: public, max-age=300, s-maxage=300` and `X-Robots-Tag: noindex`; no `Set-Cookie`; rate limiter `Search`.
2. `_ToolItemInput.cshtml` partial: parameters field name, label, current value, kind. Renders a `component:FormField` text input with `list="{name}-suggestions"`, an empty `<datalist id="{name}-suggestions">`, `data-enhance="tool-item-suggestions"`, `data-suggestions-url` and `data-kind`.
3. `wwwroot/scripts/tool-item-suggestions.js`: an ECMAScript module, at most 1.5 KB compressed, that finds `[data-enhance="tool-item-suggestions"]`, and on `input` (250 ms debounce, at least 2 characters) fetches the URL and fills the `<datalist>` with `<option value="{slug}" label="{name}">`. It tolerates being absent and fails silently on a network error. The partial includes it with `<script type="module" src="…">`; no inline script (content security policy).
4. Tests: endpoint returns at most 8 entries from a fake query, filters by kind, returns `[]` for a one-character query, sends the cache header and no cookie; the partial renders the attributes.

**Acceptance.**
- [ ] The endpoint is mapped through `IEndpointModule`, not in `Program.cs`.
- [ ] The script file is at most 1.5 KB after gzip (`gzip -c file | wc -c` is at most 1536).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The site search box and `search-suggestions.js` (workstream DES and the search page task). Using the partial inside a tool page: the page tasks TLS-011, TLS-013, TLS-014 and TLS-018 do that.

### TLS-013 Float ranges page, item lookup

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:tool-float-ranges-item-lookup
- Depends on: TLS-008, TLS-012, read-model:ItemPageQuery, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/FloatRanges/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/FloatRanges/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/FloatRanges/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/FloatRangesEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` section 5.2; `docs/07-data-model.md` sections 0 (multiple games: the `attributes` JSON) and 7 (row `ItemPage`); `docs/06-architecture.md` section 3.1 rule 7

**Goal.** The float ranges page accepts `?item=ak-47-redline`, takes the float range from the catalogue and shows the reference price of each exterior.

**Steps.**
1. In `FloatRangesModel` inject `IItemPageQuery`. When `item` is a valid slug: call `GetAsync(GameSlug, item)`. `null`, an index state of `Hidden`, or an item without `minimumFloat` and `maximumFloat` attributes gives the field message `ItemUnknown` "We do not know this item, or it has no float range." and no result. Otherwise `minimum` and `maximum` come from the item and the two range fields are rendered read-only with the item's values. If the `ItemPage` read model does not expose the two float attributes, stop and report (the read model belongs to workstream DAT).
2. Add the `_ToolItemInput` partial (kind `items`) above the range fields, labelled "Skin (optional)".
3. Extend the result table with a column "Reference price": for each exterior interval, the reference price of the normal (not StatTrak, not Souvenir) variant with that exterior, rendered with the `PriceDisplay` component including source and observation time (DATA-3); `—` when the variant has no reference price. Add the item name as a link to `/{gameSlug}/items/{itemSlug}/` above the table.
4. Change the page's output cache tag list to include `item:{itemIdentifier}` when an item is chosen.
5. Update `FloatRanges.resx` with the new labels and one more question, "How much more is a low float worth?", answered in general terms without advice.
6. Tests: fake query returns an item with range 0.10 to 0.70 and four priced variants: the table shows four rows with prices and the worked-example shares; unknown item gives the field error; `?item=…&float=0.15` shows Field-Tested. Extend the Playwright class with one item case against the sample data set, JavaScript on and off.

**Acceptance.**
- [ ] `?item=` works without JavaScript by typing a slug and submitting.
- [ ] Every price carries marketplace source and time through `PriceDisplay`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** Float checking by inspect link (deferred, specification section 5.7).

### TLS-014 Case expected value calculator page

- Phase: 1
- Size: M
- Model: standard
- Provides: page:tool-case-expected-value
- Depends on: TLS-004, TLS-012, calculator:CaseExpectedValue, read-model:ContainerPageQuery, read-model:ContainerListQuery, component:CalculatorLayout, component:FormField, component:Select, component:Button, component:StatisticTile, component:DataTable, component:Callout, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/CaseExpectedValue/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/CaseExpectedValue/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ToolsCaseExpectedValue.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/CaseExpectedValue/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/CaseExpectedValueEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.16, 4.1 and 5.4; `docs/07-data-model.md` section 7 (rows `ContainerList`, `ContainerPage`); `docs/01-decisions.md` decision POS-5; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** `/cs2/tools/case-expected-value/`: cost, expected value, return on investment and chance of profit of opening a case, with optional price overrides. The mathematics is `calculator:CaseExpectedValue` of workstream DAT; this task creates no formula of its own.

**Steps.**
1. Create `CaseExpectedValue.cshtml` (`@page "/{gameSlug:game}/tools/case-expected-value/"`) and `CaseExpectedValue.cshtml.cs` (`CaseExpectedValueModel : ToolPageModel`, `ToolSlug` = `case-expected-value`), receiving `IContainerListQuery` and `IContainerPageQuery`.
2. Inputs: `case` (container slug; missing gives the newest case: the first row of `IContainerListQuery` sorted by release date descending), `case-price` and `key-price` (optional overrides, money, `key-price` may be 0), `quantity` (1 to 10,000, default 1). Default key price: `Tools:CaseExpectedValue:DefaultKeyPrice` (2.49) in `Web.ToolsCaseExpectedValue.json`, used when the read model carries no key price; a case that needs no key uses 0.
3. Calculation: load `ContainerPageReadModel`; build the calculator's input from its contents (rarity tier odds and reference prices); `Cost = case price + key price` with overrides applied; call `calculator:CaseExpectedValue` for expected value, return on investment and chance of profit against that cost. If the calculator's public methods cannot take a caller-supplied cost, stop and report; do not copy its formula. Expected result for the quantity = `quantity × (ExpectedValue − Cost)`.
4. States: unknown case gives the field message `CaseUnknown`; when under 90 percent of variants are priced (the calculator reports "not available") show a Callout "We cannot calculate an expected value for this case yet: too few of its items have a current price." with the contents table still shown; containers without expected value mechanics show the contents only.
5. Result: StatisticTiles Cost, Expected value, Return on investment, Chance of profit; the line "Expected result for {quantity} openings: {amount}"; the contents table grouped by rarity: item (link to its page), probability, price (`PriceDisplay`), contribution to expected value. Directly under the tiles the fixed sentence: "Expected value is a long-run average. Most openings return less than they cost." A "How we calculate this" link to `/methodology/case-expected-value/` when `Tools:MethodologyLinksEnabled` is true.
6. Text in `CaseExpectedValue.resx`: title `CS2 Case Expected Value and Return Calculator`; H1 `CS2 case expected value calculator`; meta description `Expected value, return and chance of profit for every Counter-Strike 2 case, from current prices across marketplaces and the published drop odds.`; the worked example of section 5.4 labelled illustrative (2.88, 3.39, −15.1 percent); the formula of section 4.1; questions: "What does expected value mean?", "Where do the odds come from?", "Why do most openings lose money?", "Does the calculator include StatTrak and wear?". The words "returns" as a promise, "guaranteed", "win" and "bet" do not appear (compliance wording rules, POS-5).
7. `CaseExpectedValueToolDescriptor.cs` (order 40, related tools `profit-calculator` and `trade-up-calculator`, glossary slugs `expected-value`, `return-on-investment`, `drop-rate`, methodology slug `case-expected-value`) and `CaseExpectedValueModule.cs`.
8. Tests. Page model with fake queries whose contents reproduce the worked example (tier means 0.40, 2.10, 9.50, 48.00, 620.00; case 0.90): expected value 2.88, cost 3.39, return −15.1 percent; `?key-price=0` changes the cost to 0.90; `?quantity=10` multiplies the expected result; unknown case gives the field error; the under-90-percent state shows the Callout and no tiles. Integration and Playwright tests as in the conventions against the sample data set.

**Acceptance.**
- [ ] The worked example renders 2.88, 3.39 and −15.1 percent.
- [ ] The fixed long-run-average sentence is present on every successful result.
- [ ] The page contains no link to any case-opening or gambling site (POS-5).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** The expected-value formula itself and `ContainerValuationJob` (workstreams DAT and ING). The case page (workstream WEB), which links here.

### TLS-015 Inventory value calculator

- Phase: 2
- Size: S
- Model: standard
- Provides: calculator:InventoryValue
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/InventoryValue/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/InventoryValue/`
- Read first: `docs/02-product-specification.md` sections 5.5 and 6.4 (valuation); `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** Value a list of holdings at reference prices: totals, counts, top items, value by category and the change of the same holdings over 24 hours and 7 days. Used by the inventory value page and by the portfolio features of workstream ACC.

**Steps.**
1. `InventoryHolding.cs`: `public sealed record InventoryHolding(string Key, string Name, string CategoryName, decimal Quantity, long? ReferencePriceCents, long? ReferencePriceCents24HoursAgo, long? ReferencePriceCents7DaysAgo)`.
2. `InventoryValuedHolding.cs`: `Holding`, `long? TotalCents` (`RoundHalfUp(Quantity × ReferencePriceCents)`), `decimal? SevenDayChangeRatio`.
3. `InventoryValuation.cs`: `TotalValueCents`, `decimal ItemCount` (sum of quantities), `decimal PricedCount`, `decimal UnpricedCount` (sums of quantities with and without a reference price), `IReadOnlyList<InventoryValuedHolding> Holdings` (sorted by `TotalCents` descending, unpriced last, then by `Name`), `TopHoldings` (first 10 priced), `IReadOnlyList<InventoryCategoryValue> ValueByCategory` (`CategoryName`, `TotalCents`, `SharePercent`; sorted by total descending), `decimal? Change24HoursRatio`, `decimal? Change7DaysRatio`.
4. `InventoryValueCalculator.cs`: `public static InventoryValuation Calculate(IReadOnlyList<InventoryHolding> holdings)`. Unpriced holdings are excluded from every total. A change ratio is `Σ quantity × price now ÷ Σ quantity × earlier price − 1` over the holdings that have both prices; `null` when none has. Quantities must be above 0. At most 5,000 holdings, otherwise throw.
5. Tests: the worked example of section 5.5 (2 × case at 90, 1 × skin at 3120, 1 × sticker without a price) gives total 3300, item count 4, priced 3, unpriced 1; an empty list gives zeros and `null` changes; change calculation with one holding lacking the earlier price; top list capped at 10; category shares sum to 100; 5,001 holdings throw.

**Acceptance.**
- [ ] The worked example is a passing test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fetching an inventory from Steam and matching names to variants (ACC, `feature:steam-inventory-fetch`). Profit and loss against purchase prices (the portfolio page of ACC).

### TLS-016 Inventory value page

- Phase: 2
- Size: L
- Model: standard
- Provides: page:tool-inventory-value
- Depends on: TLS-004, TLS-015, contract:IInventoryFetchRequestService, feature:steam-inventory-fetch, component:CalculatorLayout, component:FormField, component:Button, component:StatisticTile, component:DataTable, component:Callout, component:EmptyState, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/InventoryValue/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/InventoryValue/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/tool-inventory-status.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/InventoryValue/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/InventoryValueEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 3.16 and 5.5; `docs/08-data-sources-and-compliance.md` sections 2.10 (paragraph "Steam Web API key") and 8.3; `docs/06-architecture.md` sections 3.3, 3.5 and 3.6; `docs/tasks/ACC-accounts-and-retention.md` task ACC-036 (the service contract); `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** `/cs2/tools/inventory-value/`: a visitor pastes a Steam profile and receives the value of its public Counter-Strike 2 inventory, on a result link that holds only an unguessable token.

**Steps.**
1. Create `InventoryValue.cshtml` (`@page "/{gameSlug:game}/tools/inventory-value/"`) and `InventoryValue.cshtml.cs` (`InventoryValueModel : ToolPageModel`, `ToolSlug` = `inventory-value`), receiving `IInventoryFetchRequestService`.
2. The form page (no query string, or `profile` invalid) is cached with policy `Tool`. Input `profile`: a Steam profile URL of the form `https://steamcommunity.com/id/{name}` or `https://steamcommunity.com/profiles/{17 digits}` (with or without scheme and trailing slash) or 17 digits. This is the one GET form on the site whose submission starts work: `GET ?profile=…` calls `IInventoryFetchRequestService.RequestAsync(profileText, clientAddressHash, cancellationToken)` and answers `303 See Other` to `?result={token}` with `Cache-Control: no-store`, so the profile never stays in the address bar or in a cache. Messages from the service result: `ProfileInvalid` "Enter a Steam profile address or a 17 digit Steam identifier."; `VisitorLimitReached` "You have valued 5 profiles in the last hour. Try again later."; `FeatureDisabled` (kill switch `Features:InventoryValue`) "Inventory valuation is switched off at the moment."
3. The result page (`?result={token}`, 22 characters) calls `GetAsync(token)` and is served with `Cache-Control: private, no-store` and robots `noindex, nofollow` (override the policy for this branch). States: unknown or expired token → status 404; `Queued` or `Fetching` → a status line saying that the fetch runs at the next scheduled update, usually within 5 minutes (the import job runs inside the `/jobs/run` calls, TECH-4), plus `<meta http-equiv="refresh" content="15">` so the page works without JavaScript; `PrivateInventory` → instructions in three numbered steps to make the inventory public, and a "Try again" link; `NotFound` → "This Steam profile does not exist."; `SteamUnavailable` → "Steam did not answer. Try again in a few minutes." plus the cached earlier result with its date when the service returns one; `Done` → the result.
4. Result (from `InventoryValueCalculator.Calculate` over the holdings the service returns): StatisticTiles Total value, Items, Priced, Not priced, 24 hour change, 7 day change; "Top 10 items" list; "Value by category" table; the table of all holdings: item (link), quantity, reference price (`PriceDisplay`), total, 7 day change; unpriced rows say "Not priced". Buttons as links: "Track this daily" → `/account/portfolios/import/?result={token}` and "Create value card" → `/account/portfolios/import/?result={token}&card=1` (both handled by workstream ACC, which asks for sign-in first). The newsletter checkbox of specification 6.5 is not part of this task.
5. `wwwroot/scripts/tool-inventory-status.js` (at most 1 KB compressed): on a page with `data-enhance="tool-inventory-status"` it removes the meta refresh and polls the same URL every 15 seconds with `fetch`, replacing the status region when the state changes.
6. Privacy text under the form: "We read only the public inventory of the profile you enter. Results are kept for 24 hours and can be opened only through your result link." The result page shows no Steam name, avatar or identifier.
7. Text in `InventoryValue.resx`: title `CS2 Inventory Value Calculator (Steam)`; H1 `CS2 inventory value calculator`; meta description `Paste a Steam profile and see what its Counter-Strike 2 inventory is worth at current cross-market prices. Public inventories only, no sign-in needed.`; the worked example of section 5.5; "how it works" (reference price, unpriced items); questions: "Does my inventory have to be public?", "Which price do you use?", "Do you store my inventory?", "Why are some items not priced?".
8. `InventoryValueToolDescriptor.cs` (order 50, related tools `profit-calculator` and `trade-up-calculator`, glossary slugs `reference-price`, `steam-community-market`, `liquidity`, methodology slug `reference-price`) and `InventoryValueModule.cs`.
9. Tests with a fake service: each state renders its text; `?profile=` redirects with 303 to a `?result=` URL and the redirect target does not contain the profile; unknown token gives 404; the result branch sends `no-store` and `noindex, nofollow`; the done state reproduces the worked example (33.00, 4, 3, 1). Playwright against a fake service registered in the test host: paste, wait, see the total, JavaScript on and off.

**Acceptance.**
- [ ] The profile text never appears in a URL after the redirect, in a log line or in the HTML of the result page.
- [ ] The queued state works with JavaScript disabled through the meta refresh.
- [ ] The cached form page carries no `Set-Cookie`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** Fetching from Steam, limits, storage and expiry of results (ACC-035 to ACC-037). "Use my Steam account" for signed-in visitors and the portfolio import target page (ACC-040). The value card (ACC-043).

### TLS-017 Trade-up contract calculator

- Phase: 2
- Size: M
- Model: senior
- Provides: calculator:TradeUpContract
- Depends on: TLS-002, TLS-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/TradeUpContract/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/TradeUpContract/`
- Read first: `docs/02-product-specification.md` sections 4.1 (last bullet) and 5.6; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** Outcome odds, output float, expected value, profit and chance of profit of a ten-item trade-up contract.

**Steps.**
1. `TradeUpInput.cs`: `public sealed record TradeUpInput(string VariantKey, string CollectionKey, int RarityRank, bool IsStatTrak, bool IsSouvenir, decimal FloatValue, decimal MinimumFloat, decimal MaximumFloat, long PriceCents)`.
2. `TradeUpOutcomeCandidate.cs`: `public sealed record TradeUpOutcomeCandidate(string ItemKey, string Name, string CollectionKey, decimal MinimumFloat, decimal MaximumFloat, IReadOnlyDictionary<WearBand, long?> ReferencePriceCentsByWearBand)` (the items one rarity above, of the same StatTrak kind as the inputs).
3. `TradeUpOptions.cs`: `public sealed record TradeUpOptions(int CovertRarityRank, bool NormaliseInputFloats, bool ApplySteamFeeToOutcomes, SteamMarketFeeRates SteamRates)`.
4. `TradeUpValidator.cs`: `public static IReadOnlyList<TradeUpValidationError> Validate(IReadOnlyList<TradeUpInput> inputs, TradeUpOptions options)` with the enumeration `TradeUpValidationError { NotTenInputs, MixedRarity, MixedStatTrak, SouvenirNotAllowed, CovertNotSupported, FloatOutsideRange, NoOutcomes }`. Rules: exactly 10 inputs; all the same `RarityRank`; all StatTrak or all normal; no Souvenir; `RarityRank` below `CovertRarityRank` (Covert inputs are rejected with an explanation: this is the fallback of section 5.6 until the 2025 rule is verified); each float inside its own range.
5. `TradeUpCalculator.cs`: `public static TradeUpResult Calculate(IReadOnlyList<TradeUpInput> inputs, IReadOnlyList<TradeUpOutcomeCandidate> candidates, TradeUpOptions options)`; throws when `Validate` returns errors or when a collection of the inputs has no candidate.
   - For each collection `c` with `n_c` inputs and `m_c` candidates: every candidate has probability `(n_c ÷ 10) × (1 ÷ m_c)`.
   - Mean float: the mean of the input floats; when `NormaliseInputFloats` is true, the mean of `(float − minimum) ÷ (maximum − minimum)` of each input instead.
   - Output float of a candidate: `candidate.MinimumFloat + mean × (candidate.MaximumFloat − candidate.MinimumFloat)`; exterior from `FloatRangeCalculator.GetWearBand`.
   - Outcome price: the candidate's reference price for that exterior; when `ApplySteamFeeToOutcomes`, replace it with `SteamMarketFeeCalculator.FromBuyerPrice(price, SteamRates).SellerReceivesCents` (prices below the Steam minimum become 0).
   - `CostCents = Σ input prices`. When every outcome has a price: `ExpectedValueCents = RoundHalfUp(Σ probability × price)`, `ProfitCents`, `ReturnOnInvestmentPercent = Profit × 100 ÷ Cost`, `ChanceOfProfitPercent = 100 × Σ probability of outcomes whose price exceeds Cost`. When any outcome lacks a price these four are `null` and `UnpricedOutcomeCount` says how many.
   - `TradeUpResult` holds the outcome list (`ItemKey`, `Name`, `CollectionKey`, `ProbabilityPercent`, `OutputFloat`, `WearBand`, `long? PriceCents`), sorted by probability descending then name, and the values above.
6. Tests: the worked example of section 5.6: 7 inputs from collection A (2 candidates priced 3000 and 1200), 3 from collection B (3 candidates priced 4000, 800 and 500), every input float 0.12 and price 180, every candidate range 0.00 to 0.80: probabilities 35, 35, 10, 10, 10; output float 0.0960, Minimal Wear; expected value 2000; cost 1800; profit 200; return 11.1 (one decimal); chance of profit 45. Further: probabilities always sum to 100; normalised formula with inputs of range 0.06 to 0.80 gives a different output float than the plain formula; Steam fee toggle turns price 100 into 88; one unpriced outcome gives `null` expected value; each validation error is produced by one failing input set.

**Acceptance.**
- [ ] The worked example passes with every stated number.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Covert-to-knife rule of 2025 (a follow-up task after verification, noted in the completion note). Loading candidates from the catalogue (TLS-018).

### TLS-018 Trade-up contract calculator page

- Phase: 2
- Size: L
- Model: standard
- Provides: page:tool-trade-up-calculator
- Depends on: TLS-004, TLS-012, TLS-017, DAT-091, component:CalculatorLayout, component:FormField, component:Button, component:StatisticTile, component:DataTable, component:Callout, component:PriceDisplay
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/TradeUpCalculator/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/TradeUpCalculator/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ToolsTradeUpCalculator.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/TradeUpCalculator/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/TradeUpCalculatorEndToEndTests.cs`
- Read first: `docs/02-product-specification.md` sections 2.2, 3.16 and 5.6; `docs/06-architecture.md` section 3.2; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** `/cs2/tools/trade-up-calculator/`: ten input rows, outcome odds, output float and exterior, expected value, profit and chance of profit.

**Steps.**
1. Create `TradeUpCalculator.cshtml` (`@page "/{gameSlug:game}/tools/trade-up-calculator/"`) and `TradeUpCalculator.cshtml.cs` (`TradeUpCalculatorModel : ToolPageModel`, `ToolSlug` = `trade-up-calculator`).
2. Query string: `i1` to `i10`, each `{itemSlug}.{variantSlug}:{float}:{price}` (for example `ak-47-redline.field-tested:0.12:1.80`; the price part may be empty and then means the reference price), `stattrak` (`0` or `1`, default `0`; kept for the specification's format and checked against the variants), `steam-fee` (`1` applies the exact Steam fee to outcomes; default off). A text in the item field may also be the exact market hash name. The form has three fields per row (variant with the `_ToolItemInput` partial of kind `variants`, float, price) named `i{n}-variant`, `i{n}-float`, `i{n}-price`; the page model accepts both the three-field form and the compact `i{n}` form and, after a valid three-field submission, answers `302` to the compact form so shared links are short.
3. Loading: one call of `ITradeUpContractQuery` (DAT-091) with the distinct references of the ten rows gives the inputs and the candidate outcomes with their prices.
4. Configuration `Web.ToolsTradeUpCalculator.json`: `Tools:TradeUpCalculator:NormaliseInputFloats` (false) and `Tools:TradeUpCalculator:CovertRarityName` (`Covert`). The rank of Covert is 6 in the imported catalogue and 4 in the sample data, so the page finds it by name.
5. With no query string the page shows the empty form and, instead of a default result, the worked example as static text. Validation messages, one per `TradeUpValidationError`, shown at the top of the form in a Callout (Error) and beside the offending row: "Fill all ten rows.", "All ten items must have the same rarity.", "Use only StatTrak or only normal items.", "Souvenir items cannot be traded up.", "Covert items are not supported yet: the 2025 trade-up rule for knives and gloves is not confirmed.", "Row {n}: the float must be from {minimum} to {maximum} for this item.", "Row {n}: we do not know this item."
6. Result: StatisticTiles Cost, Expected value, Profit, Return on investment, Chance of profit; outcome table: item (link), collection, probability (one decimal), output float (four decimals), exterior, price (`PriceDisplay`); a note when outcomes are unpriced and the expected value is not shown. The `_ToolDisclaimer` partial follows.
7. Text in `TradeUpCalculator.resx`: title `CS2 Trade-Up Calculator: Odds, Float and Profit`; H1 `CS2 trade-up calculator`; meta description `Enter ten skins to see every possible trade-up outcome with its odds, output float and exterior, plus expected value and chance of profit.`; the worked example of section 5.6; formulas; questions: "How are trade-up odds calculated?", "How is the output float calculated?", "Can I trade up StatTrak with normal skins?", "Are Steam fees included?".
8. `TradeUpCalculatorToolDescriptor.cs` (order 60, related tools `float-ranges` and `steam-fee-calculator`, glossary slugs `trade-up-contract`, `float-value`, `rarity-grade`) and `TradeUpCalculatorModule.cs`.
9. Tests. Page model with fake queries reproducing the worked example through the compact query string: 35 and 10 percent, 0.0960 Minimal Wear, expected value 20.00, cost 18.00, profit 2.00, 11.1 percent, 45 percent; each validation message; the three-field form redirects to the compact form; `steam-fee=1` lowers outcome prices. Integration and Playwright tests as in the conventions against the sample data set.

**Acceptance.**
- [ ] The worked example renders every stated number from a shared link.
- [ ] The whole flow works with JavaScript disabled.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; the end-to-end class passes.

**Out of scope.** A search for profitable trade-ups across the catalogue. Covert inputs.

### TLS-019 Sticker craft calculator and pattern lookup (coarse)

- Phase: 3
- Size: L
- Model: standard
- Provides: page:tool-sticker-craft-calculator, page:tool-pattern-lookup
- Depends on: TLS-004, TLS-012, read-model:CalculatorPricesQuery, milestone:phase-1-live
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/StickerCraft/`, `site/src/VirtualEconomyIndex.Web/Pages/Tools/StickerCraftCalculator/`, `site/src/VirtualEconomyIndex.Web/Pages/Tools/PatternLookup/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/StickerCraftCalculator/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/PatternLookup/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/StickerCraft/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/StickerCraftCalculator/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/PatternLookup/`
- Read first: `docs/02-product-specification.md` sections 3.16 and 5.7; `docs/01-decisions.md` decision DATA-4

**Goal.** Coarse task, to be split into one calculator task and one page task per tool before work starts, once the specification of both tools is written. Section 5.7 defers them to Phase 3: a sticker craft calculator (sum of a skin and up to five stickers at reference prices) and a pattern lookup (Case Hardened, Fade, Doppler), which needs a licensed or self-generated pattern data set.

**Steps.**
1. Write the missing specification as a new subsection of `docs/02-product-specification.md` section 5 in a separate documentation pull request (inputs, formula, worked example, title, query string) and have the owner confirm the pattern data source and its licence.
2. Split this task into four tasks following the pattern of TLS-009 and TLS-011.
3. Implement the split tasks.

**Acceptance.**
- [ ] The specification subsection exists and names a permitted pattern data source, or the pattern lookup is dropped with a note in the completion note.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Float checking by inspect link, float databases, screenshots and 3D inspection: these need game coordinator accounts and are excluded by DATA-4.

### TLS-020 Game currency converter (coarse)

- Phase: 4
- Size: L
- Model: standard
- Provides: page:tool-currency-converter
- Depends on: TLS-004, milestone:phase-1-live
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/GameCurrencyConversion/`, `site/src/VirtualEconomyIndex.Web/Pages/Tools/CurrencyConverter/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/CurrencyConverter/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/GameCurrencyConversion/`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/CurrencyConverter/`
- Read first: `docs/02-product-specification.md` section 5.7; `docs/01-decisions.md` decisions POS-6 and URL-1

**Goal.** Coarse Phase 4 task, to be split later: a converter between game currencies (WoW Token, EVE PLEX, RuneScape bonds and gold) and real money, which belongs to the currency board of the expansion workstream. It can start only when the currency pages and their read models exist.

**Steps.**
1. When workstream EXP has specified `/currencies/` and its read models, write the tool's specification subsection and split this task into a calculator task and a page task.
2. Implement them on the pattern of TLS-002 and TLS-007. The tool lives under the game slug it applies to or, if it spans games, the specification pull request decides its path and amends the URL scheme in the decisions file.

**Acceptance.**
- [ ] The split tasks exist and are done.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Currency price ingestion and currency pages (workstream EXP).

### TLS-021 What if you had bought it?

- Phase: 1
- Size: M
- Model: standard
- Provides: page:tool-what-if-you-had-bought
- Depends on: TLS-004, TLS-005, TLS-012, DAT-049, DES-071, ING-066
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Domain/Calculators/WhatIfPurchase/`, `site/tests/VirtualEconomyIndex.Domain.Tests/Calculators/WhatIfPurchase/`, `site/src/VirtualEconomyIndex.Data/Queries/Pricing/PurchaseHistoryQuery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Queries/Pricing/PurchaseHistoryQuery/`, `site/src/VirtualEconomyIndex.Web/Pages/Tools/WhatIfPurchase/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Tools/WhatIfPurchase/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.ToolsWhatIfPurchase.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/WhatIfPurchase/`, `site/tests/VirtualEconomyIndex.EndToEnd/Tools/WhatIfPurchaseTests.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Pages/Tools/Hub/ToolsHubWebApplicationFactory.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ErrorPages/ErrorPagesTests.cs`, `docs/tasks/TLS-tools.md`, `docs/tasks/index.md`
- Read first: `docs/01-decisions.md` decisions MON-1, DATA-3, DATA-10 and POS-5; `docs/tasks/TLS-tools.md` section "Conventions for every TLS task"

**Goal.** A visitor picks an item, a day and an amount and sees what that money would be worth at the latest price, with the graph. Every answer has its own address to share. Losses are shown as clearly as gains.

**Steps.**
1. `WhatIfPurchaseCalculator`: worth = amount × latest price ÷ price on the day. Proportional, without fees.
2. `IPurchaseHistoryQuery`: the days of `reference_price_daily` with a close, and whether each day is reconstructed (`history_basis`).
3. The page `/{gameSlug}/tools/what-if-you-had-bought/`: a GET form with `item` (`item-slug.variant-slug`, an item slug or an item name), `date` and `amount`. Only days with a price are accepted; a message names the nearest ones. The answer says which prices are reconstructed, that selling fees are not included, and that it is no advice.
4. Without a question the page is indexable and shows the items that rose most and fell most in the 30-day movers. With a question it is `noindex, follow` and its canonical is the bare address.
5. The oldest day is `Tools:WhatIfPurchase:MaximumDays` back: 365, the exception of MON-1 for this tool.

**Acceptance.**
- [ ] A gain, a loss, every wrong input and a day without a price are tested, and the form works with JavaScript disabled.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Selling fees, whole items only, several purchases, and anything with stakes, prizes or virtual money (POS-5).

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### TLS-022 Trade-up calculator opens with a real example

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:trade-up-example
- Depends on: TLS-018
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Tools/TradeUpCalculator/TradeUpExampleOptions.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Tools/TradeUpCalculator/_TradeUpWorkedExample.cshtml`
- Read first: task TLS-018

**Goal.** Added 2026-12-22 (project manager), after it was built. A visitor sees a finished trade-up with pictures before typing anything, and fills in one row instead of ten.

**Steps.**
1. The page shows the first example from the settings that has a price for everything.
2. An empty row takes the values of the row above; a name without its exterior takes the one of its float.

**Acceptance.**
- [ ] Without an example that can be priced the form is empty.
- [ ] A mistake that fills several rows is named once.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Suggesting profitable trade-ups.
