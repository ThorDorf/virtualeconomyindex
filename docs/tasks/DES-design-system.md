# DES Design system

## Purpose

This file holds every task of workstream DES: the styles, the shared layout, the reusable components and the static assets of `site/src/VirtualEconomyIndex.Web`. The specification is `docs/09-interface-design-system.md` (called "the design document" below) and `docs/06-architecture.md` sections 2.3, 3.1, 3.6 and 3.7 (called "the architecture document"). Binding decisions are in `docs/01-decisions.md`.

The work has three parts:

1. A foundation chain, `DES-001` to `DES-025`, mostly serial (the small components the header needs, `DES-012` to `DES-020`, can run side by side). It ends with `milestone:design-foundation`.
2. One task per component of section 4 of the design document, plus the chart renderers and scripts, `DES-026` to `DES-072`. These run in parallel after the foundation; a task waits only for the components it uses.
3. Closing tasks: the accessibility audit, the performance budget check and the search head tag, `DES-073` to `DES-075`.

## Owned paths

All paths are under `site/src/VirtualEconomyIndex.Web/` unless they start with `site/tests/` or `infrastructure/`.

| Path | Use |
|---|---|
| `Styles/` | Tokens, base, layout and one CSS file per component |
| `Pages/Shared/` | Layout, header, footer, layout partials; `Pages/Shared/BodyEnd/` holds partials the layout discovers by path |
| `Pages/StyleGuide/` | Style guide pages, one example file and one fixture file per component |
| `Pages/Errors/` | Error pages |
| `Components/` | View components, tag helpers, formatting, chart rendering |
| `wwwroot/` | Scripts, fonts, images, vendored library, the static `errors/500.html` |
| `Resources/Shared.resx`, `Resources/Components/`, `Resources/Pages/Shared/`, `Resources/Pages/StyleGuide/`, `Resources/Pages/Errors/` | Interface text |
| `Configuration/Web.StyleGuide.json`, `Configuration/Web.Freshness.json`, `Configuration/Web.CurrencySelector.json` | Configuration fragments of this workstream |
| `site/tests/VirtualEconomyIndex.Web.Tests/Components/`, `.../Styles/`, `.../StyleGuide/`, `.../Budgets/`, `.../Layout/` | Unit and markup tests |
| `site/tests/VirtualEconomyIndex.EndToEnd/Visual/`, `.../Components/`, `.../Accessibility/`, `.../Budgets/` | Screenshot, behaviour, accessibility and page weight tests |
| `infrastructure/update-visual-baselines.sh` | Baseline script (one file, created by `DES-011` under the `infrastructure` lock) |

These choices go beyond the design document, or settle a difference between documents, and are binding for DES tasks:

- Baselines are stored in one folder per component, `Visual/Baselines/{kebab-name}/{case}.{theme}.{width}.png`, so each component task owns a folder.
- The design document's "tokens: yes" serialisation is expressed through `Depends on`: only foundation tasks edit `Styles/tokens/`, `Styles/base/`, `Styles/layout/`, `Styles/site.css`, the icon sprite or `Pages/Shared/_Layout.cshtml` (`DES-075` makes one further layout edit). A later change to any of them is a new serial DES task.
- Public HTML is identical for every visitor (decision HOST-2). The server always writes `data-theme="dark"`; the head script applies the visitor's choice. Cookie names are `theme`, `change-palette`, `display-currency` and `advertising-free`; the last one is set at sign-in by another workstream and only read here (decision MON-7), which replaces the removal of slots by `account-state.js` described in section 3.5 of the design document.
- There is no preferences endpoint: theme and currency are set by client scripts only (design document section 4.6).
- The Breadcrumb component emits no structured data; workstream SEO writes the `BreadcrumbList` node once in the head.
- The marketplace comparison table is ordered by total buyer price (decision PROD-1); section 4.3 of the design document now says the same.
- Parameters marked "binding addition" in a task are part of the component although the design document does not list them.
- JSON shapes that scripts expect from endpoints of other workstreams (`/data/exchange-rates.json`, `/search/suggestions.json`, the chart series URL) are stated in `DES-018`, `DES-054` and `DES-051`; the endpoint tasks must match them.

## Task table

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| DES-001 | CSS architecture, entry file and build targets | 0 | none |
| DES-002 | Design tokens for both themes | 0 | none |
| DES-003 | Base styles | 0 | none |
| DES-004 | Font, logo, favicon and default social card files | 0 | none |
| DES-005 | Icon sprite and icon tag helper | 0 | none |
| DES-006 | Display formatter: prices, percentages and numbers | 0 | none |
| DES-007 | Display formatter: dates, relative time, missing values, change direction | 0 | none |
| DES-008 | Page skeleton and shared layout | 0 | none |
| DES-009 | No-flash theme and currency head script | 0 | none |
| DES-010 | Style guide pages with example discovery | 0 | none |
| DES-011 | Visual regression test harness | 0 | none |
| DES-012 | Button | 0 | component:Button |
| DES-013 | Toggle | 0 | component:Toggle |
| DES-014 | Menu primitive | 0 | none |
| DES-015 | Navigation service | 0 | contract:NavigationService |
| DES-016 | GameSwitcher | 0 | component:GameSwitcher |
| DES-017 | ThemeSwitch | 0 | component:ThemeSwitch |
| DES-018 | CurrencySelector | 0 | component:CurrencySelector |
| DES-019 | SearchBox | 0 | component:SearchBox |
| DES-020 | Breadcrumb | 0 | component:Breadcrumb |
| DES-021 | Global header | 0 | none |
| DES-022 | Mobile navigation drawer | 0 | none |
| DES-023 | Footer with disclaimer slot | 0 | none |
| DES-024 | Advertising slot container | 0 | component:AdvertisingSlot |
| DES-025 | Foundation style guide pages and baselines | 0 | milestone:design-foundation |
| DES-026 | RelativeTime | 0 | component:RelativeTime |
| DES-027 | FreshnessBadge | 0 | component:FreshnessBadge |
| DES-028 | PriceDisplay | 0 | component:PriceDisplay |
| DES-029 | StatisticTile | 0 | component:StatisticTile |
| DES-030 | RarityBadge | 0 | component:RarityBadge |
| DES-031 | Badge | 0 | component:Badge |
| DES-032 | EmptyState | 0 | component:EmptyState |
| DES-033 | Skeleton | 0 | component:Skeleton |
| DES-034 | Notice | 1 | component:Notice |
| DES-035 | Callout | 0 | component:Callout |
| DES-036 | Tooltip | 1 | component:Tooltip |
| DES-037 | Tabs | 1 | component:Tabs |
| DES-038 | Pagination | 0 | component:Pagination |
| DES-039 | DataTable | 0 | component:DataTable |
| DES-040 | ItemImage | 0 | component:ItemImage |
| DES-041 | ItemCard | 1 | component:ItemCard |
| DES-042 | ItemGrid | 1 | component:ItemGrid |
| DES-043 | MoversList | 1 | component:MoversList |
| DES-044 | Sparkline SVG renderer | 1 | none |
| DES-045 | Sparkline | 1 | component:Sparkline |
| DES-046 | IndexCard | 1 | component:IndexCard |
| DES-047 | Server-side SVG chart renderer | 1 | none |
| DES-048 | PriceChart | 1 | component:PriceChart |
| DES-049 | PriceChart comparison series and legend | 1 | none |
| DES-050 | IndexChart | 1 | component:IndexChart |
| DES-051 | Interactive chart upgrade | 1 | none |
| DES-052 | VariantSelector | 0 | component:VariantSelector |
| DES-053 | MarketplaceComparisonTable | 0 | component:MarketplaceComparisonTable |
| DES-054 | Search suggestions script | 1 | none |
| DES-055 | SearchResults | 1 | component:SearchResults |
| DES-056 | FormField | 0 | component:FormField |
| DES-057 | Select | 0 | component:Select |
| DES-058 | Checkbox | 1 | component:Checkbox |
| DES-059 | CalculatorLayout | 0 | component:CalculatorLayout |
| DES-060 | AuthorBox | 1 | component:AuthorBox |
| DES-061 | ArticleLayout | 1 | component:ArticleLayout |
| DES-062 | GlossaryTermLayout | 1 | component:GlossaryTermLayout |
| DES-063 | UpgradePrompt | 2 | component:UpgradePrompt |
| DES-064 | PricingTable | 3 | component:PricingTable |
| DES-065 | PortfolioTable | 2 | component:PortfolioTable |
| DES-066 | Toast | 2 | component:Toast |
| DES-067 | SignInDialog | 2 | component:SignInDialog |
| DES-068 | WatchButton | 2 | component:WatchButton |
| DES-069 | AlertForm | 2 | component:AlertForm |
| DES-070 | ConsentBanner container | 2 | component:ConsentBannerContainer |
| DES-071 | Error pages | 1 | component:ErrorPages |
| DES-072 | Share card layout | 1 | component:ShareCard |
| DES-073 | Accessibility audit | 1 | none |
| DES-074 | Performance budget check | 1 | none |
| DES-075 | Search head tag in the layout | 1 | none |
| DES-076 | Showroom look: stage, graph on the stage and choice controls | 1 | `component:Stage`, `component:StageGraph`, `component:ChoiceControl`, `component:PictureNavigation`, `component:SentenceMenu`, `component:ItemGraphTile`, `component:ShareBars` |
| DES-077 | A background colour that fits each picture | 1 | `component:ItemTint`, `contract:IItemPictureColour` |
| DES-078 | Very cheap prices on graphs | 1 | none |
| DES-079 | Specification of the item card and the share card | 1 | none |
| DES-080 | Baseline images for the new look | 1 | none |

## Component task conventions

Every task from `DES-012` onward that builds a component follows these rules. A task lists this section under "Read first" and states only what is specific to it. `{Name}` is the component name in Pascal case (for example `PriceDisplay`); `{kebab-name}` is the same name in lowercase with hyphens (`price-display`). Paths are under `site/src/VirtualEconomyIndex.Web/` unless they start with `site/tests/`.

**C1. Files.** A component task creates only these files, and only those its "Owned paths" field lists:

| File | Rule |
|---|---|
| `Components/{Name}/{Name}ViewComponent.cs` | `public sealed class {Name}ViewComponent : ViewComponent` in namespace `VirtualEconomyIndex.Web.Components.{Name}`. One `Invoke` method (or `InvokeAsync` when it awaits). Its parameters are the parameters of the cited subsection of the design document, in camel case, with the stated types and defaults; an asterisk in the design document means the parameter has no default. |
| `Components/{Name}/{Name}ViewModel.cs` | One immutable `sealed record` built by `Invoke` and passed to the view. Further records and enumerations named in the task go in their own files in the same folder (one public type per file). |
| `Components/{Name}/Default.cshtml` | Markup only, exactly as the cited subsection shows it. Invoked as `<vc:{kebab-name} … />`. |
| `Components/TagHelpers/{Name}TagHelper.cs` | Only for the three tag helper components (Button, RelativeTime, ItemImage) and helpers a task names. |
| `Pages/Shared/_{Name}.cshtml` | Only for layout partials (CalculatorLayout, ArticleLayout, GlossaryTermLayout, SignInDialog, ConsentBannerContainer). |
| `Styles/components/{kebab-name}.css` | The component's only CSS. It is picked up by the generated index; never edit `Styles/site.css` or `Styles/components/index.generated.css`. |
| `wwwroot/scripts/{kebab-name}.js` | Only when the task names a script. |
| `Resources/Components/{Name}/{Name}ViewComponent.resx` | Every visible string and every `aria-label`, read through `IStringLocalizer<{Name}ViewComponent>` (decision TECH-12). Tag helpers use `Resources/Components/TagHelpers/{Name}TagHelper.resx`; layout partials use `IViewLocalizer` with `Resources/Pages/Shared/_{Name}.resx`. No literal interface text in `.cshtml`. Numbers that the design document reads from configuration are resource placeholders (`{0}`). |
| `Pages/StyleGuide/Examples/_{Name}.cshtml` | The style guide entry (C5). |
| `Pages/StyleGuide/Fixtures/{Name}Fixtures.cs` | `public static class {Name}Fixtures` with the static sample data the example uses. |
| `site/tests/VirtualEconomyIndex.Web.Tests/Components/{Name}/` | Markup tests (C6) and unit tests. |
| `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/{kebab-name}/` | Committed baseline images (C7). |
| `site/tests/VirtualEconomyIndex.EndToEnd/Components/{Name}/` | Behaviour tests, only when the task names a script (C8). |

**C2. Markup.** Class names follow section 4.0 of the design document: block `{kebab-name}`, element `{block}__{element}`, modifier `{block}--{modifier}`. State comes from attributes (`aria-*`, `disabled`, `data-state="loading|empty|error|stale"`), never from state classes. Component views contain no Tailwind utility classes. A `style` attribute is allowed only to pass a custom property or a server-computed percentage (design document section 9.2). Icons are written `<icon name="…" size="16" />` or `size="20"` (tag helper from `DES-005`); if an icon is missing from the sprite, stop and report. Another component is used only through its view component or tag helper, never by copying its classes. Every number is printed through `IDisplayFormatter` and carries the class `numeric`; "now" is read from `IDisplayClock` (both from `DES-006` and `DES-007`). Missing values are printed with `IDisplayFormatter.MissingValueHtml()`.

**C3. CSS.** Plain CSS with `var(--token)` only. No hexadecimal colour, no `px` font size, no `@apply`, no spacing value outside the steps of section 2.4 of the design document, no selector that targets another component's block. Apply the shared states table of section 4.0 (hover only under `@media (hover: hover)`, `:focus-visible` ring never removed, pressed, disabled, loading, empty, error, stale). Sizes the design document fixes (heights, minimum heights, widths) are written exactly. Component custom properties start with the block name. `StyleRulesTests` (from `DES-001`) checks these rules for every file.

**C4. Script.** Only when the task names one. An ECMAScript module with no imports of third-party code. Its first line is the comment `/* size-budget-bytes: N */` with the number the task states (1 KB is 1024 bytes, measured after gzip compression). It finds its elements by `data-enhance="{value}"`, does nothing when none exist, and never throws when another script is absent. The component view declares it with `<require-script name="{kebab-name}" />` (tag helper from `DES-008`); never write a `<script>` element in a component view. The task states what the component does with scripts disabled; that behaviour must be complete (decision TECH-2).

**C5. Style guide entry.** `Pages/StyleGuide/Examples/_{Name}.cshtml` renders every state of the component. Each case is wrapped exactly as:

```html
<section class="style-guide-case" data-style-guide-case="{kebab-name}--{case-name}">
  <h3>Case title</h3>
  <div class="style-guide-case__stage">…component…</div>
</section>
```

Cases required when they apply to the component (design document section 10.1): every variant and size; default; hover and focus (add `data-force-state="hover"` or `data-force-state="focus"` on the stage); active or selected; disabled; loading; empty; error; stale; longest realistic content (a 60-character item name, a seven-digit price); missing values. The task lists further cases. Components whose colours depend on gain and loss add `data-style-guide-palette="change"` to those cases. Data comes only from `{Name}Fixtures`; the clock is fixed at 16 Dec 2026, 14:05 UTC by the style guide. The page is discovered by file path: do not edit any style guide page.

**C6. Markup tests.** `site/tests/VirtualEconomyIndex.Web.Tests/Components/{Name}/{Name}MarkupTests.cs` (xUnit). Load the page with `await StyleGuideDocument.LoadAsync(factory, "{kebab-name}")` (helper and `StyleGuideApplicationFactory` from `DES-010`), select a case with `document.Case("{kebab-name}--{case-name}")` and assert with AngleSharp selectors. Assert at least every statement in the task's "Acceptance" list that names markup, attributes or text. Pure logic (builders, renderers) gets ordinary unit tests in the same folder.

**C7. Visual baselines and accessibility scan.** Run `infrastructure/update-visual-baselines.sh {kebab-name}` (from `DES-011`; needs Docker) and commit the images it writes to `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/{kebab-name}/`. Then `dotnet test site/tests/VirtualEconomyIndex.EndToEnd --filter "FullyQualifiedName~StyleGuide"` must pass: it compares every case at widths 375 and 1280 in the dark and light themes and runs the axe scan on `/style-guide/{kebab-name}/`. Look at each new baseline image and compare it with the cited subsection before committing.

**C8. Behaviour tests.** Only when the task names a script. `site/tests/VirtualEconomyIndex.EndToEnd/Components/{Name}/{Name}BehaviourTests.cs`, class with `[Trait("Category", "EndToEnd")]`, using `StyleGuideSiteFixture` (from `DES-011`). Open `/style-guide/{kebab-name}/` twice: once with JavaScript enabled and once with `JavaScriptEnabled = false`, and assert the behaviours the task lists, including the keyboard steps.

**C9. Completion.** `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass; `ScriptBudgetTests` passes for any script; the completion note `docs/tasks/done/{task identifier}.md` records every "Verify" item of the cited subsection that was checked.

**C10. Stop conditions.** A component task never edits a token file, `Styles/base/`, `Styles/layout/`, `Styles/site.css`, the icon sprite, `Pages/Shared/_Layout.cshtml`, `Resources/Shared.resx`, `Program.cs` or another component's files. If the work seems to need that, stop and report in the pull request.

**C11. Nested layouts.** CalculatorLayout, ArticleLayout and GlossaryTermLayout are Razor layouts (`Layout = "_Layout"` plus sections), so they cannot be rendered inside a style guide partial. Their `Pages/StyleGuide/Examples/_{Name}.cshtml` repeats the frame markup with fixture content (the one permitted repetition), and `{Name}LayoutTests.cs` renders a real page that uses the layout (a test-only Razor page compiled into the test project, as in `DES-008`) and asserts that its element structure and class names equal the example's.

## Tasks

### DES-001 CSS architecture, entry file and build targets

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Styles/`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/src/VirtualEconomyIndex.Web/wwwroot/styles/.gitignore`, `site/tests/VirtualEconomyIndex.Web.Tests/Styles/`
- Read first: `docs/09-interface-design-system.md` sections 9.1, 9.2, 9.3, 9.6 and principle 5 of section 1.1; `docs/06-architecture.md` section 9.1; decisions TECH-5, TECH-6

**Goal.** The Web project builds one style sheet, `wwwroot/styles/site.css`, from `Styles/site.css`, with a generated index of component files, so that every later component task only adds one CSS file and edits nothing shared.

**Steps.**
1. Create the folders `Styles/tokens/`, `Styles/base/`, `Styles/layout/`, `Styles/components/` and `Styles/build/`. Create these files, each containing only a one-line comment naming the task that fills it: `tokens/tokens.css`, `tokens/theme-light.css`, `tokens/change-palette.css`, `tokens/rarity-cs2.css` (`DES-002`); `base/reset.css`, `base/typography.css`, `base/accessibility.css`, `base/numeric.css`, `base/prose.css` (`DES-003`); `layout/page.css` (`DES-008`), `layout/site-header.css` (`DES-021`), `layout/site-footer.css` (`DES-023`), `layout/advertising-slot.css` (`DES-024`). Write `[data-theme="light"] { }` in `tokens/theme-light.css` so the generator of step 4 has a block to read.
2. Create `Styles/site.css` with exactly this content order: `@layer theme, base, layout, components, utilities;` then `@import "tailwindcss";` then `@source "../Pages";` and `@source "../Components";` then imports of `./tokens/tokens.css`, `./tokens/theme-light.css`, `./tokens/theme-light-system.generated.css`, `./tokens/change-palette.css`, `./tokens/rarity-cs2.css`; then the five `base/` files each as `@import "./base/{file}.css" layer(base);` in the order of step 1; then the four `layout/` files each with `layer(layout)`; last `@import "./components/index.generated.css";`. Verify against the Tailwind CSS 4 documentation that `@source` may stand between imports; if not, move the two `@source` lines after the last import and record it in the completion note.
3. Create `Styles/build/DesignSystem.targets` with an inline task (`RoslynCodeTaskFactory`) `WriteComponentStyleIndex` and a target `GenerateComponentStyleIndex`. The task lists `Styles/components/*.css` except `index.generated.css`, sorts the file names with ordinal comparison, and writes `Styles/components/index.generated.css` with one line per file: `@import "./{file}.css" layer(components);`. It writes the file only when the content differs. With no component file it writes an empty file.
4. In the same targets file add the inline task `WriteLightSystemTheme` and target `GenerateLightSystemTheme`: read `Styles/tokens/theme-light.css`, take the text between the first `{` and the last `}`, and write `Styles/tokens/theme-light-system.generated.css` as `@media (prefers-color-scheme: light) { [data-theme="system"] { …same declarations… } }` (design document section 9.5).
5. In the same targets file add the inline task and target `CheckStyleSheetBudget`: compress `wwwroot/styles/site.css` with gzip at `CompressionLevel.SmallestSize` and raise a build error "site.css is {n} bytes compressed; the limit is 30720" when it is larger than the property `StyleSheetBudgetBytes` (default `30720`).
6. Open `VirtualEconomyIndex.Web.csproj` and `site/Directory.Build.targets` and find the target whose `Exec` runs the Tailwind standalone binary (the skeleton provides it; architecture document section 9.1). Make sure its arguments are `--input Styles/site.css --output wwwroot/styles/site.css --minify`. Give `GenerateComponentStyleIndex` and `GenerateLightSystemTheme` the attribute `BeforeTargets` with that target's name, and `CheckStyleSheetBudget` the attribute `AfterTargets` with that name. Add exactly one line to the project file: `<Import Project="Styles/build/DesignSystem.targets" />`. If no target runs the Tailwind binary, stop and report; do not download a binary.
7. Create `Styles/.gitignore` with the lines `components/index.generated.css` and `tokens/theme-light-system.generated.css`, and `wwwroot/styles/.gitignore` with the line `site.css`.
8. Create `site/tests/VirtualEconomyIndex.Web.Tests/Styles/RepositoryPaths.cs` (static helper that walks up from `AppContext.BaseDirectory` to the folder containing `VirtualEconomyIndex.slnx` and returns the `Styles` folder) and `StyleRulesTests.cs` with one test per rule, each enumerating every `.css` file under `Styles/` outside `Styles/tokens/`: no match of `#[0-9a-fA-F]{3,8}\b`; no `font-size` declaration with a `px` value; no `@apply`; every file name under `Styles/components/` matches `^[a-z]+(-[a-z0-9]+)*\.css$` or is `index.generated.css`.
9. Create `Styles/README.md` of at most 30 lines: the folder layout, the rule "one component, one CSS file, no shared file edited", and the two build commands.

**Acceptance.**
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` writes `Styles/components/index.generated.css`, `Styles/tokens/theme-light-system.generated.css` and `wwwroot/styles/site.css`.
- [ ] Adding a file `Styles/components/zz-probe.css` and building adds the line `@import "./zz-probe.css" layer(components);` as the last line of the index; removing it removes the line (try it, then delete the probe).
- [ ] Building with `-p:StyleSheetBudgetBytes=1` fails with the budget error.
- [ ] `git status` shows no generated file as untracked.
- [ ] `StyleRulesTests` has four passing tests.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Token values (`DES-002`), base rules (`DES-003`), installing the Tailwind binary (workstream FND), hashing of the output file name (the layout adds a version query in `DES-008`).

### DES-002 Design tokens for both themes

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Styles/tokens/`, `site/tests/VirtualEconomyIndex.Web.Tests/Styles/Tokens/`
- Read first: `docs/09-interface-design-system.md` sections 2.1 to 2.5 and 9.5; decisions TECH-5, TECH-14

**Goal.** Every token of section 2 exists as a CSS custom property with the exact dark, light and blue-orange values, and Tailwind's default palette and scales are removed, so components can use tokens only.

**Steps.**
1. Write `Styles/tokens/tokens.css` as one `@theme static { … }` block (Verify in the Tailwind CSS 4 documentation that `static` makes every variable appear in the output even when no utility uses it). First reset the defaults: `--color-*: initial; --text-*: initial; --radius-*: initial; --shadow-*: initial; --breakpoint-*: initial; --container-*: initial; --font-*: initial; --ease-*: initial;`. Keep `--spacing: 0.25rem`.
2. In that block declare, with the dark values and the exact names of the design document: all colour tokens of section 2.2 (background layers, foreground table, tints, the six `--color-series-*`); `--color-neutral: var(--color-ink-secondary)` and `--color-information: var(--color-accent)`; `--font-sans` and `--font-mono` (section 2.3); every `--text-*` step with its `--text-{step}--line-height` and `--text-{step}--font-weight`, sizes in `rem` (12 px is `0.75rem`); `--radius-small`, `--radius-medium`, `--radius-full`, `--border-width`, `--shadow-raised`, `--shadow-overlay` (section 2.4); the four `--breakpoint-*`, four `--container-*`, seven `--layer-*`, three `--duration-*` and `--ease-standard` (section 2.5).
3. After the block add `:root { color-scheme: dark; }` and the reduced-motion rule: under `@media (prefers-reduced-motion: reduce)` set the three duration tokens to `0.01ms` on `:root`.
4. Write `Styles/tokens/theme-light.css` as one block `[data-theme="light"] { … }` holding `color-scheme: light;` and the light value of every colour token and of the two shadow tokens. Nothing else may be in this file (the build copies the block for `data-theme="system"`).
5. Write `Styles/tokens/change-palette.css`: `[data-change-palette="blue-orange"] { … }` with the four dark values, then `[data-change-palette="blue-orange"][data-theme="light"] { … }` with the four light values, then the same four light values under `@media (prefers-color-scheme: light) { [data-change-palette="blue-orange"][data-theme="system"] { … } }`.
6. Write `Styles/tokens/rarity-cs2.css`: `:root { … }` with the nine `--color-rarity-*` and `--color-quality-*` tokens of section 2.2. Keep the "Verify" note as a CSS comment.
7. Tests in `site/tests/VirtualEconomyIndex.Web.Tests/Styles/Tokens/`: `TokenFileParser.cs` (reads custom property names and values per selector from the three files) and `TokenContrastTests.cs`. Implement the relative-luminance contrast formula of the Web Content Accessibility Guidelines. For the dark theme, the light theme and the blue-orange palette in both themes assert: `--color-ink`, `--color-ink-secondary`, `--color-ink-muted`, `--color-accent`, `--color-gain`, `--color-loss`, `--color-warning` reach 4.5 against canvas, surface, raised and overlay; `--color-border-strong`, `--color-focus` and the six series colours reach 3.0 against all four; `--color-on-accent` reaches 4.5 on `--color-accent` and `--color-accent-hover`; each role colour reaches 4.5 on its tint. Add `TokenInventoryTests.cs`: every token name listed in section 2 exists in `tokens.css`, and every colour token has a light value.

**Acceptance.**
- [ ] The built `wwwroot/styles/site.css` contains `--color-canvas:#0d1117` and, under `[data-theme=light]`, `--color-canvas:#f5f7fa`; it contains a `prefers-color-scheme:light` block for `[data-theme=system]`.
- [ ] The built file contains no Tailwind default colour (search for `--color-red-500` finds nothing).
- [ ] `TokenContrastTests` and `TokenInventoryTests` pass with the exact values of the design document; no value was changed to make a test pass (if a documented value fails, stop and report).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Type and reset rules that use the tokens (`DES-003`); rarity tokens of other games (workstream EXP).

### DES-003 Base styles

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Styles/base/`
- Read first: `docs/09-interface-design-system.md` sections 2.3, 2.5, 4.0 (shared states table), 4.8 (prose rules in ArticleLayout), 5.5, 8 and 9.1

**Goal.** The five base files give every page its reset, type scale, focus ring, utility classes and prose rules.

**Steps.**
1. `base/reset.css`: `html { scroll-padding-top: 72px; background: var(--color-canvas); color: var(--color-ink); font-family: var(--font-sans); }`; `body { margin: 0; min-height: 100vh; font-size: var(--text-data); line-height: var(--text-data--line-height); }`; images `max-width: 100%; height: auto`; `:focus-visible { outline: 2px solid var(--color-focus); outline-offset: 2px; }`; links in `--color-accent`, and under `@media (hover: hover)` hover in `--color-accent-hover` with underline; under `@media (prefers-reduced-motion: reduce)` set `scroll-behavior: auto` and `animation: none` on `*`.
2. `base/typography.css`: the `@font-face` for `"Inter"` (`src: url("/fonts/inter-latin-variable.woff2") format("woff2"); font-weight: 400 600; font-display: swap;`) and for `"Inter Fallback"` with `local("Arial")` and the four override values of section 2.3; rules for `h1` to `h4` using the heading tokens; the mobile overrides of `--text-heading-1` (1.5 rem, line height 1.875 rem) and `--text-display` (1.875 rem, line height 2.25 rem) under `@media (width < 48rem)`.
3. `base/accessibility.css`: `.visually-hidden` (clip pattern: `position: absolute; width: 1px; height: 1px; margin: -1px; padding: 0; overflow: hidden; clip-path: inset(50%); white-space: nowrap; border: 0;`) and `.skip-link` (visually hidden until `:focus`, then fixed at top 8 px, left 8 px, surface background, layer `--layer-toast`).
4. `base/numeric.css`: `.numeric { font-variant-numeric: tabular-nums; white-space: nowrap; }` and `.missing-value { color: var(--color-ink-muted); }`.
5. `base/prose.css`: the block `prose` with every prose rule listed under ArticleLayout in section 4.8 (width `--container-prose`, paragraph spacing, `h2` and `h3` margins, underlined accent links, list indent, `figcaption`, `code`).

**Acceptance.**
- [ ] `StyleRulesTests` passes for all five files.
- [ ] The built `site.css` contains `.visually-hidden`, `.numeric`, `.prose` and both `@font-face` rules.
- [ ] No rule in `base/` uses a class of a component or layout block.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The font file (`DES-004`); page grid classes (`DES-008`).

### DES-004 Font, logo, favicon and default social card files

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/fonts/`, `site/src/VirtualEconomyIndex.Web/wwwroot/images/brand/`, `site/src/VirtualEconomyIndex.Web/wwwroot/images/logo-mark.svg`, `site/src/VirtualEconomyIndex.Web/wwwroot/images/logo-full.svg`, `site/src/VirtualEconomyIndex.Web/wwwroot/favicon.svg`, `site/src/VirtualEconomyIndex.Web/wwwroot/favicon.ico`, `site/src/VirtualEconomyIndex.Web/wwwroot/apple-touch-icon.png`, `site/tests/VirtualEconomyIndex.Web.Tests/Layout/StaticAssetTests.cs`
- Read first: `docs/09-interface-design-system.md` sections 1.3, 1.4, 2.3 (self-hosting paragraph) and 7 (font budget)

**Goal.** The self-hosted font and every brand file exist at the documented paths with the documented sizes.

**Steps.**
1. Download the Inter variable font from the official release of the `rsms/inter` project. Confirm the licence is the SIL Open Font License 1.1 (Verify) and save its text as `wwwroot/fonts/OFL.txt`. With `fonttools` (`pip install fonttools brotli`) limit the weight axis to 400 to 600 (`fonttools varLib.instancer InterVariable.ttf wght=400:600`) and subset to Latin (`pyftsubset … --unicodes="U+0000-00FF,U+0131,U+0152-0153,U+02C6,U+02DA,U+02DC,U+2013-2014,U+2018-201D,U+2022,U+2026,U+20AC,U+2122,U+2212" --layout-features="kern,liga,tnum,calt" --flavor=woff2`). Save as `wwwroot/fonts/inter-latin-variable.woff2`.
2. Write `wwwroot/images/logo-mark.svg` exactly per section 1.3: `viewBox="0 0 32 32"`, a square with corner radius 6 filled `#58a6ff`, and the polyline `7,22 13,15 19,19 25,9` with stroke `#0d1117`, stroke width 3, round caps and joins, no fill. Write `wwwroot/images/logo-full.svg`: the mark followed, 8 units to the right, by the text "Virtual Economy Index" converted to outlines from Inter weight 600 with letter spacing −0.01em, filled with `currentColor`.
3. Write `wwwroot/favicon.svg` (the mark, full bleed). Produce the raster files of section 1.4 with `rsvg-convert` and ImageMagick: `wwwroot/favicon.ico` (32 by 32), `wwwroot/apple-touch-icon.png` (180 by 180, mark on `#0d1117` with 20 px padding), `wwwroot/images/brand/icon-512.png`, `wwwroot/images/brand/icon-512-maskable.png` (mark inside the centre 80 percent) and `wwwroot/images/brand/social-default.png` (1200 by 630, laid out exactly as the last row of the table in section 1.4). Do not commit the conversion script.
4. `StaticAssetTests.cs`: the font file exists and is at most 51,200 bytes; `OFL.txt` exists; each PNG has the stated pixel size (read the width and height from the PNG header bytes 16 to 23); `logo-mark.svg` contains the polyline points.

**Acceptance.**
- [ ] All nine files exist at the paths above; no file references a font host or any external URL.
- [ ] The font size and the four fallback override values of section 2.3 were checked and the results are in the completion note (if the font is larger than 50 KB, record the size and the feature list used; do not drop the `tnum` feature).
- [ ] `StaticAssetTests` passes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `<link>` elements that reference these files (`DES-008`); per-page share cards (`DES-072`).

### DES-005 Icon sprite and icon tag helper

- Phase: 0
- Size: S
- Model: fast
- Provides: none
- Depends on: DES-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/images/icons.svg`, `site/src/VirtualEconomyIndex.Web/wwwroot/images/ICONS-LICENSE.txt`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/IconTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/IconNames.cs`, `site/src/VirtualEconomyIndex.Web/Styles/components/icon.css`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Icon/`
- Read first: `docs/09-interface-design-system.md` sections 1.2 (icons), 5.6, 7 (image rules) and 9.6 rule 4

**Goal.** One SVG sprite holds every icon the design document needs, and `<icon name="…" />` is the only way components print one.

**Steps.**
1. Create `wwwroot/images/icons.svg`: one `<svg xmlns="http://www.w3.org/2000/svg">` with one `<symbol id="{name}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">` per icon, paths copied from Lucide (confirm the ISC licence, Verify, and save it as `wwwroot/images/ICONS-LICENSE.txt`). Symbols, by identifier: `arrow-up` and `arrow-down` (per section 5.6 these are filled triangles: use the Lucide `triangle` path with `fill="currentColor"`, pointing up and rotated 180 degrees), `search`, `menu`, `x`, `moon`, `sun`, `monitor`, `star`, `star-filled` (the `star` path with `fill="currentColor"`), `check`, `minus`, `plus`, `chevron-down`, `chevron-up`, `chevron-left`, `chevron-right`, `lock`, `image-off`, `inbox`, `alert-circle`, `alert-triangle`, `info`, `check-circle`, `external-link`, `copy`, `link`, `zoom-in`, `zoom-out`, `rotate-ccw`, `bell`, `download`, `loader`, `list`, `help-circle`, `user`, `trash`, `gamepad`, `coins`.
2. `Components/TagHelpers/IconNames.cs`: `public static class IconNames` with one `public const string` per symbol and `public static readonly IReadOnlySet<string> All`.
3. `Components/TagHelpers/IconTagHelper.cs`: `[HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]`, attributes `name` (required) and `size` (`16` default, or `20`, `24`, `32`). Output: `<svg class="icon icon--{size}" width="{size}" height="{size}" aria-hidden="true" focusable="false"><use href="/images/icons.svg#{name}"/></svg>`. Throw `InvalidOperationException` naming the icon when `name` is not in `IconNames.All`.
4. `Styles/components/icon.css`: `.icon { display: inline-block; flex: none; vertical-align: middle; }` and nothing else.
5. Tests `IconTagHelperTests.cs` (output for a known name and each size; exception for an unknown name) and `IconSpriteTests.cs` (every name in `IconNames.All` has a `<symbol>` in the sprite and the reverse; the sprite contains no `<script>` and no external reference).

**Acceptance.**
- [ ] `icons.svg` holds exactly the symbols listed and is under 20,480 bytes.
- [ ] Both test classes pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Adding `@addTagHelper` (`DES-008`). Later icons are added only by a new serialised DES task.

### DES-006 Display formatter: prices, percentages and numbers

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Formatting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Formatting/`
- Read first: `docs/09-interface-design-system.md` sections 5 (introduction), 5.1, 5.2, 5.3; `docs/06-architecture.md` sections 2.3 (feature module) and 3.7

**Goal.** One service, `IDisplayFormatter`, formats every price, percentage and number so all pages agree.

**Steps.**
1. Create `Components/Formatting/IDisplayFormatter.cs` (namespace `VirtualEconomyIndex.Web.Components.Formatting`) with these members: `string FormatPrice(decimal? amount, string currencyCode = "USD")`; `string FormatCompactPrice(decimal amount, string currencyCode = "USD")`; `string FormatPriceRange(decimal low, decimal high, string currencyCode = "USD")`; `string FormatSignedAmount(decimal amount, string currencyCode = "USD")`; `string FormatChangePercent(decimal? changePercent)`; `string FormatSharePercent(decimal percent)`; `string FormatCount(long count, CountContext context)`; `string FormatMarketValue(decimal amount, string currencyCode = "USD")`; `string FormatIndexValue(decimal value)`; `string FormatFloatValue(decimal value)`; `string FormatInvariantAmount(decimal amount)` (for `value` attributes: invariant culture, point decimal, no separators, two decimals from 0.01 upward, otherwise the same digits as the display). Create `CountContext.cs` (`Table`, `Tile`).
2. Create `DisplayFormatter.cs` implementing it with the `en-US` culture and `MidpointRounding.AwayFromZero`, and these exact rules:
   - Price: absolute value below 0.01 and not zero: 4 significant digits (`$0.0004312`); 0 and 0.01 to 9,999.99: 2 decimals with thousands separators; 10,000 and above: 0 decimals. `null` returns the em dash `—`. Negative: U+2212 before the symbol (`−$4.20`).
   - Symbol placement from a private table: `USD` `$` before; `EUR` `€` before; `GBP` `£` before; `PLN` amount then a space and `zł`; `DKK`, `SEK`, `NOK` `kr` then a space then the amount; every other code: amount, a space, the code.
   - Compact price: below 100,000 the same as `FormatPrice`; from 100,000 one decimal with `K`, `M` or `B` (`$1.2M`).
   - Range: the two prices joined by an en dash without spaces.
   - Signed amount: `+$4.20`, `−$4.20`, `$0.00`.
   - Change percent: one decimal below 100 in absolute value, none from 100; `+` or U+2212 sign; a value that rounds to 0.0 prints `0.0%`; above 999 prints `>+999%`; `null` prints `—`.
   - Share percent: no sign; below 1 two decimals (`0.26%`), otherwise one.
   - Count: `Table` prints the full number with separators up to 999,999 and compact with one decimal from 1,000,000; `Tile` prints compact from 10,000 (`12.4K`).
   - Market value: from one billion two decimals with `B` (`$4.21B`); from one million one decimal with `M`; below that `FormatPrice`.
   - Index value: two decimals (`1,042.37`; decision PROD-3), separators, no unit. Float value: up to 6 decimals, trailing zeros trimmed to at least 2 (`0.15`, `0.070312`).
3. Create `FormattingServiceCollectionExtensions.cs` (`AddFormatting`, registers `IDisplayFormatter` as a singleton) and `FormattingModule.cs` (`IFeatureModule` calling it).
4. Tests `DisplayFormatterPriceTests.cs`, `DisplayFormatterPercentTests.cs`, `DisplayFormatterNumberTests.cs`: one `[Theory]` row for every example printed in sections 5.1 to 5.3 plus the boundaries 0.0099, 0.01, 9999.99, 9999.995, 10000, 99999.99, 100000, 99.95 percent, 100 percent, 999 percent, 999.5 percent, −0.04 percent, 999999 and 1000000 counts.

**Acceptance.**
- [ ] Every example value in sections 5.1 to 5.3 is a test row and passes.
- [ ] `FormatPrice(null)` returns `—`; no method returns `N/A` or an empty string.
- [ ] No method reads the clock or the current culture.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Dates and missing-value markup (`DES-007`); converting between currencies (client script in `DES-018`).

### DES-007 Display formatter: dates, relative time, missing values, change direction

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Formatting/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Formatting/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Freshness.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Formatting/`
- Read first: `docs/09-interface-design-system.md` sections 4.0 (stale data row), 5.4, 5.5, 5.6 and 12.1; `docs/06-architecture.md` section 2.3

**Goal.** The formatter also covers dates, relative time, missing values, change direction and freshness, with a clock the style guide can fix.

**Steps.**
1. Add `IDisplayClock.cs` (`DateTimeOffset UtcNow { get; }`) and `DisplayClock.cs`: returns the value stored in `HttpContext.Items[DisplayClock.FixedUtcNowItemKey]` when present (constant `"DisplayClock.FixedUtcNow"`), otherwise `TimeProvider.GetUtcNow()`. Register it scoped, with `IHttpContextAccessor`, in `AddFormatting`.
2. Add to `IDisplayFormatter` and `DisplayFormatter`: `string FormatDate(DateTimeOffset value)` (`16 Dec 2026`); `string FormatDateTime(DateTimeOffset value)` (`16 Dec 2026, 14:05 UTC`); `string FormatAxisDate(DateTimeOffset value)` (`16 Dec`); `string FormatAxisMonth(DateTimeOffset value)` (`Dec 2026`); `string FormatIsoDateTime(DateTimeOffset value)` (`2026-12-16T14:05:00Z`); `string FormatRelativeTime(DateTimeOffset value, DateTimeOffset now)` with the thresholds of section 5.4 ("just now", "4 minutes ago", "1 minute ago", "3 hours ago", "2 days ago", and the date for 7 days or older; a future value prints the date); `ChangeDirection GetChangeDirection(decimal? changePercent)`; `IHtmlContent MissingValueHtml()`; `FreshnessLevel GetFreshnessLevel(DateTimeOffset observedAt, DateTimeOffset now)`. All values are converted to Coordinated Universal Time first.
3. `ChangeDirection.cs`: `Gain`, `Loss`, `Neutral`, `Missing`. The direction is decided after rounding to one decimal (section 5.6). `FreshnessLevel.cs`: `Fresh`, `Ageing`, `Stale`.
4. `MissingValueHtml()` returns `<span class="missing-value" aria-hidden="true">—</span><span class="visually-hidden">{No data}</span>`; the words come from `Resources/Components/Formatting/DisplayFormatter.resx` through `IStringLocalizer<DisplayFormatter>`, as do the relative-time phrases (keys `JustNow`, `MinutesAgoOne`, `MinutesAgoMany`, `HoursAgoOne`, `HoursAgoMany`, `DaysAgoOne`, `DaysAgoMany`, `NoData`).
5. `FreshnessOptions.cs` bound to section `Freshness` with `AgeingAfterMinutes` (default 15) and `StaleAfterMinutes` (default 360), validated on start (both above 0, stale above ageing). Create `Configuration/Web.Freshness.json` with those two keys and defaults.
6. Tests `DisplayFormatterDateTests.cs`, `DisplayFormatterRelativeTimeTests.cs` (boundaries 59 seconds, 60 seconds, 59 minutes, 60 minutes, 23 hours 59 minutes, 24 hours, 6 days 23 hours, 7 days), `ChangeDirectionTests.cs` (0.04 is `Neutral`, 0.05 is `Gain`, −0.05 is `Loss`, `null` is `Missing`), `FreshnessLevelTests.cs`, `DisplayClockTests.cs`.

**Acceptance.**
- [ ] Every display in the table of section 5.4 is a passing test row; no abbreviation such as "min" appears in the resource file.
- [ ] With `HttpContext.Items["DisplayClock.FixedUtcNow"]` set, `IDisplayClock.UtcNow` returns that value.
- [ ] `Configuration/Web.Freshness.json` contains `Freshness:AgeingAfterMinutes` 15 and `Freshness:StaleAfterMinutes` 360.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `<time>` element and its script (`DES-026`); the freshness badge (`DES-027`).

### DES-008 Page skeleton and shared layout

- Phase: 0
- Size: L
- Model: senior
- Provides: none
- Depends on: DES-003, DES-004, DES-005, DES-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/`, `site/src/VirtualEconomyIndex.Web/Pages/_ViewImports.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/_ViewStart.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/Layout/`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/RequireScriptTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/PageScriptsTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/BodyEndPartialsTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Styles/layout/page.css`, `site/src/VirtualEconomyIndex.Web/Resources/Shared.resx`, `site/src/VirtualEconomyIndex.Web/Resources/Shared.cs`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Shared/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/.gitkeep`, `site/tests/VirtualEconomyIndex.Web.Tests/Layout/`, `site/tests/VirtualEconomyIndex.Web.Tests/Budgets/`
- Read first: `docs/09-interface-design-system.md` sections 3.1, 3.4, 4.0, 7 (script list, font loading, layout shift rules) and 9.5; `docs/06-architecture.md` sections 2.3, 3.1 and 3.7; decisions HOST-2, REPO-3, TECH-2, TECH-12

**Goal.** `_Layout.cshtml` renders the standard page skeleton with the page grid, a head that later tasks and other workstreams extend without editing the layout, and a registry that prints each component script once.

**Steps.**
1. `Pages/_ViewImports.cshtml`: make sure it contains `@using VirtualEconomyIndex.Web`, `@namespace VirtualEconomyIndex.Web.Pages`, `@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers` and `@addTagHelper *, VirtualEconomyIndex.Web`. `Pages/_ViewStart.cshtml`: `@{ Layout = "_Layout"; }`.
2. `Components/Layout/LayoutViewDataKeys.cs`: constants `Title = "Title"`, `PageType = "PageType"`, `RobotsDirective = "RobotsDirective"`, `CurrentGameSlug = "CurrentGameSlug"`, `HideAdvertising = "HideAdvertising"`.
3. `Components/Layout/IPageHeadRenderer.cs`: `ValueTask<IHtmlContent> RenderAsync(ViewContext viewContext, CancellationToken cancellationToken)`. `DefaultPageHeadRenderer.cs` writes `<title>` from `ViewData["Title"]` followed by " | Virtual Economy Index" (resource `Shared.resx`, key `TitleSuffix`) and `<meta name="robots">` from `ViewData["RobotsDirective"]` when set. Register it with `services.TryAddScoped<IPageHeadRenderer, DefaultPageHeadRenderer>()` in `Components/Layout/LayoutServiceCollectionExtensions.cs` (`AddLayout`) and `LayoutModule.cs`. The search workstream replaces it with `services.Replace(…)`; write that sentence in the interface's documentation comment.
4. `Components/Layout/IPageScriptRegistry.cs` and `PageScriptRegistry.cs` (scoped): `void Require(string scriptName)` and `IReadOnlyList<string> RequiredScriptNames` in first-required order, each name once. A name must match `^[a-z]+(-[a-z0-9]+)*$` and a file `wwwroot/scripts/{name}.js` must exist, otherwise throw `InvalidOperationException`.
5. Tag helpers in `Components/TagHelpers/`: `RequireScriptTagHelper` (`<require-script name="…" />`, calls `Require`, prints nothing); `PageScriptsTagHelper` (`<page-scripts />`, prints one `<script type="module" src="/scripts/{name}.js?v={hash}"></script>` per required name, the hash from `IFileVersionProvider`); `BodyEndPartialsTagHelper` (`<body-end-partials />`, renders every compiled view whose path starts with `/Pages/Shared/BodyEnd/_`, in ordinal path order; find them through `ApplicationPartManager` and `ViewsFeature`, not by reading the disk; render with `IHtmlHelper.PartialAsync`).
6. `Pages/Shared/_Layout.cshtml`, in the order of section 3.4: `<html lang="en" data-theme="dark">` (always `dark`: public HTML is identical for every visitor, decision HOST-2). Head: `<meta charset="utf-8">`; the comment `<!-- head-script -->` as the first child after the character set (replaced in `DES-009`); `<meta name="viewport" content="width=device-width, initial-scale=1">`; `<link rel="preload" as="font" type="font/woff2" href="/fonts/inter-latin-variable.woff2" crossorigin>`; `<link rel="stylesheet" href="~/styles/site.css" asp-append-version="true">`; links for `favicon.svg`, `favicon.ico` and `apple-touch-icon.png`; the output of `IPageHeadRenderer`; `@await RenderSectionAsync("Head", required: false)`. Body: `<a class="skip-link" href="#main">`; `<partial name="_Header" />`; `<div class="page">` with class `page--with-rail` added when the section `Rail` is defined; `<main id="main" class="page__main">@RenderBody()</main>`; when `Rail` is defined `<aside class="page__rail hidden wide:block" aria-label="Sidebar">` with the section; `<partial name="_Footer" />`; `<partial name="_ConsentBannerContainer" />`; `<div id="toast-region" role="status" aria-live="polite"></div>`; `<body-end-partials />`; `<page-scripts />` last.
7. Create placeholder partials that later tasks replace: `Pages/Shared/_Header.cshtml` (`<header class="site-header">` with the logo mark linking to `/`), `_Footer.cshtml` (`<footer class="site-footer"><nav id="site-navigation" aria-label="Site"></nav></footer>`), `_ConsentBannerContainer.cshtml` (`<div id="consent-banner"></div>`).
8. `Styles/layout/page.css`: classes `page`, `page__grid`, `page--with-rail`, `page__main`, `page__rail`, `page-header`, `page-section` exactly per sections 3.1 and 3.4 (the five-row grid table; two tracks `minmax(0, 1fr) 300px` with a 32 px gap from 80 rem; `page-section` top margin 32 px, 48 px from 48 rem; main never narrower than 320 px).
9. `Resources/Shared.cs` (`namespace VirtualEconomyIndex.Web; public sealed class Shared { }`) and `Resources/Shared.resx` with keys `SkipToMainContent`, `TitleSuffix`, `SidebarLabel`. `Resources/Pages/Shared/_Layout.resx` is not needed; the layout uses `IStringLocalizer<Shared>`.
10. Tests in `site/tests/VirtualEconomyIndex.Web.Tests/Layout/`: `PageScriptRegistryTests.cs` (order, single entry, invalid name), `LayoutRenderingTests.cs` (render a test page through `WebApplicationFactory<Program>`: the skip link is the first element of `body`; exactly one `main#main`; `data-theme="dark"`; one style sheet link; the font preload; no `<script>` without `type="module"`; the response has no `Set-Cookie` header). In `site/tests/VirtualEconomyIndex.Web.Tests/Budgets/ScriptBudgetTests.cs`: for every `wwwroot/scripts/*.js`, the first line matches `/\* size-budget-bytes: (\d+) \*/` and the gzip size (`CompressionLevel.SmallestSize`) is at most that number; the test passes when the folder has no script.

**Acceptance.**
- [ ] The rendered order of body regions equals section 3.4 (advertising slots are added by `DES-024`).
- [ ] A view that contains `<require-script name="x" />` twice produces one script element, and an unknown name throws.
- [ ] A partial placed at `Pages/Shared/BodyEnd/_Probe.cshtml` appears before the scripts without editing the layout (try it in a test with a compiled test view, or manually, then remove it).
- [ ] The five test classes pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Header content (`DES-021`), footer content (`DES-023`), the head script (`DES-009`), advertising slots (`DES-024`), metadata, canonical and structured data in the head (workstream SEO, through `IPageHeadRenderer`), `Program.cs`.

### DES-009 No-flash theme and currency head script

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-008
- Locks: packages
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/HeadScript/`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/ThemeHeadScriptTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Layout.cshtml`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/HeadScript/`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj` (only the `EmbeddedResource` item for `theme-head.js`), `site/tests/VirtualEconomyIndex.Web.Tests/Layout/LayoutRenderingTests.cs` (only the two tests named in step 5)
- Read first: `docs/09-interface-design-system.md` sections 9.5, 2.2 (colour-blind paragraph), 4.6 and 7 (script list); `docs/06-architecture.md` sections 3.6 and 3.7; decisions HOST-2, MON-7

**Goal.** An inline script of under 400 bytes, the first element in `<head>` after the character set, applies the visitor's theme, change palette, currency and advertising-free marker (decision MON-7) before first paint on edge-cached HTML.

**Steps.**
1. Create `Components/HeadScript/theme-head.js` (embedded resource, hand-minified, at most 399 bytes, no comments). Behaviour: read `document.cookie`; if cookie `theme` is `light` or `system` set `data-theme` on `document.documentElement` to it (anything else leaves `dark`); if cookie `change-palette` is `blue-orange` set `data-change-palette="blue-orange"`; if cookie `display-currency` matches three capital letters and is not `USD` set `data-currency` to it; if cookie `advertising-free` is `1` set the attribute `data-advertising-free` (decision MON-7; CSS from `DES-024` then hides every slot). Wrap in `try { } catch { }`.
2. `Components/HeadScript/ThemeHeadScript.cs`: static class that loads the resource once and exposes `string Content` and `string ContentSecurityPolicyHash` (`"sha256-"` plus the Base64 SHA-256 of the exact content). State in its documentation comment that the content security policy owner must add this hash to `script-src`.
3. `Components/TagHelpers/ThemeHeadScriptTagHelper.cs`: `<theme-head-script />` prints `<script>{Content}</script>` unencoded.
4. In `_Layout.cshtml` replace the comment `<!-- head-script -->` with `<theme-head-script />`. Change nothing else.
5. Update two tests of `Layout/LayoutRenderingTests.cs` that the script contradicts: `The_head_starts_with_the_character_set_and_the_head_script_placeholder` now expects the inline script as the node after the character set, and `Every_script_is_a_module_and_a_required_script_is_printed_once_after_the_body_end_partials` skips the one inline head script. Tests `ThemeHeadScriptTests.cs`: content length under 400 bytes; the hash equals a hash computed in the test; the content contains the four cookie names and no `http`. `ThemeHeadScriptLayoutTests.cs`: in the rendered layout the script is the first `<script>` and is the only script without `src`.

**Acceptance.**
- [ ] The inline script is under 400 bytes and is the only inline and the only render-blocking script of the layout.
- [ ] The server never reads the `theme`, `change-palette`, `display-currency` or `advertising-free` cookie when rendering a public page (the first three are written only by client scripts; the last is set at sign-in by workstream ACC).
- [ ] The completion note records, under "Follow-up needed", that the content security policy of section 3.8 of the architecture document must allow `ThemeHeadScript.ContentSecurityPolicyHash` and `style` attributes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The theme menu (`DES-017`), currency conversion (`DES-018`), security headers (not a DES file).

### DES-010 Style guide pages with example discovery

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-009
- Locks: packages
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/`, `site/src/VirtualEconomyIndex.Web/Components/StyleGuide/`, `site/src/VirtualEconomyIndex.Web/Styles/components/style-guide.css`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.StyleGuide.json`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/StyleGuide/`, `site/tests/VirtualEconomyIndex.Web.Tests/StyleGuide/`, `site/Directory.Packages.props`, `site/tests/VirtualEconomyIndex.Web.Tests/VirtualEconomyIndex.Web.Tests.csproj`
- Read first: `docs/09-interface-design-system.md` sections 10.1 and 9.6; `docs/06-architecture.md` sections 2.3 and 3.1; decisions REPO-3, REPO-5, HOST-4

**Goal.** `/style-guide/` lists every component example found by file path and `/style-guide/{kebab-name}/` renders one, with a fixed clock, so component tasks add an example file and edit nothing shared.

**Steps.**
1. `Components/StyleGuide/StyleGuideOptions.cs` (`bool Enabled`, section `StyleGuide`), `Configuration/Web.StyleGuide.json` (`{ "StyleGuide": { "Enabled": false } }`), `StyleGuideServiceCollectionExtensions.cs` (`AddStyleGuide`) and `StyleGuideModule.cs`. Local development switches it on with the environment variable `StyleGuide__Enabled=true`; note this in the completion note for workstream OPS.
2. `Components/StyleGuide/IStyleGuideExampleCatalogue.cs` and `StyleGuideExampleCatalogue.cs` (singleton): reads `ViewsFeature` from `ApplicationPartManager`, keeps every view whose path matches `/Pages/StyleGuide/Examples/_{Name}.cshtml`, and returns `StyleGuideExample(string Name, string KebabName, string ViewPath)` sorted by name. `KebabName` inserts a hyphen before each capital letter after the first and lowercases (`PriceDisplay` gives `price-display`).
3. `Components/StyleGuide/StyleGuidePageFilter.cs` (an `IAsyncPageFilter` applied to the three pages below by attribute `[StyleGuidePage]`): returns `NotFound()` when `StyleGuideOptions.Enabled` is false; sets `HttpContext.Items[DisplayClock.FixedUtcNowItemKey]` to `2026-12-16T14:05:00Z`; sets `ViewData["RobotsDirective"] = "noindex, nofollow"` and `ViewData["HideAdvertising"] = true`.
4. Pages: `Pages/StyleGuide/Index.cshtml` (`@page "/style-guide/"`, a list of links to every example plus "Tokens" and "Layout"), `Pages/StyleGuide/Component.cshtml` (`@page "/style-guide/{kebabName}/"`; 404 for an unknown name; renders `<h1>` with the name and then the example partial inside `<div class="style-guide" data-style-guide-component="{kebabName}">`). Create the empty folders `Pages/StyleGuide/Examples/` and `Pages/StyleGuide/Fixtures/` with a `README.md` each stating convention C5 of `docs/tasks/DES-design-system.md` in five lines.
5. `Styles/components/style-guide.css`: blocks `style-guide`, `style-guide-case` (bottom margin 32 px), `style-guide-case__stage` (padding 16 px, 1 px `--color-border`, radius medium, `--color-canvas`). Add the forced-state rules: `[data-force-state="hover"]` and `[data-force-state="focus"]` on a stage must show the same look as real hover and focus; implement this generically for the focus ring (`[data-force-state="focus"] :is(a, button, input, select, summary, [tabindex]) { outline: 2px solid var(--color-focus); outline-offset: 2px; }`) and document in the `Examples/README.md` that each component's CSS adds `[data-force-state="hover"] .{block}` beside its own `:hover` selector.
6. Add the package `AngleSharp` to `site/Directory.Packages.props` and reference it from `VirtualEconomyIndex.Web.Tests.csproj` (this is the reason for the `packages` lock).
7. Test helpers in `site/tests/VirtualEconomyIndex.Web.Tests/StyleGuide/`: `StyleGuideApplicationFactory.cs` (`WebApplicationFactory<Program>` that sets `StyleGuide:Enabled` to `true` through in-memory configuration and uses no database); `StyleGuideDocument.cs` with `static Task<StyleGuideDocument> LoadAsync(StyleGuideApplicationFactory factory, string kebabName)` and `IElement Case(string caseName)` (returns the `style-guide-case__stage` of the section with that `data-style-guide-case`; throws with the list of existing cases when not found).
8. Tests: `StyleGuideExampleCatalogueTests.cs` (kebab conversion for `PriceDisplay`, `MarketplaceComparisonTable`, `Tabs`), `StyleGuidePagesTests.cs` (index 200 when enabled and 404 when disabled; unknown component 404; robots directive present; the response for an example added by a test-only compiled view is rendered).

**Acceptance.**
- [ ] With `StyleGuide:Enabled` false every `/style-guide/…` URL returns 404.
- [ ] A new file `Pages/StyleGuide/Examples/_Probe.cshtml` appears on the index and at `/style-guide/probe/` without any other edit (try it, then delete it).
- [ ] `IDisplayClock.UtcNow` inside an example equals 16 Dec 2026, 14:05 UTC.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The tokens and layout pages (`DES-025`); screenshots (`DES-011`); `robots.txt` (workstream SEO; record the needed `Disallow: /style-guide/` in the completion note).

### DES-011 Visual regression test harness

- Phase: 0
- Size: L
- Model: senior
- Provides: none
- Depends on: DES-010
- Locks: packages, infrastructure
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Visual/`, `site/tests/VirtualEconomyIndex.EndToEnd/Accessibility/`, `site/tests/VirtualEconomyIndex.EndToEnd/VirtualEconomyIndex.EndToEnd.csproj`, `site/Directory.Packages.props`, `infrastructure/update-visual-baselines.sh`
- Read first: `docs/09-interface-design-system.md` sections 10.2, 10.1 and 8; `docs/06-architecture.md` section 12; decisions TECH-8, REPO-5

**Goal.** One parameterised Playwright test screenshots every style guide case in both themes at two widths and compares it with a committed baseline, and one test runs the axe scan on every style guide page, so every component task is checked without writing harness code.

**Steps.**
1. Add packages `SkiaSharp`, `SkiaSharp.NativeAssets.Linux.NoDependencies` and `Deque.AxeCore.Playwright` to `site/Directory.Packages.props` and reference them from the EndToEnd project. Verify first that Microsoft Playwright for .NET still has no built-in screenshot assertion; if it has one, still use the helper below and record the finding.
2. `Visual/StyleGuideSiteFixture.cs` (xUnit collection fixture `StyleGuideSiteCollection`): when the environment variable `VISUAL_TEST_BASE_ADDRESS` is set, use it; otherwise start `dotnet run --project site/src/VirtualEconomyIndex.Web --no-build --urls http://127.0.0.1:5199` with `StyleGuide__Enabled=true` and `ASPNETCORE_ENVIRONMENT=Development`, wait until `GET /style-guide/` answers 200 (60 second limit), and stop the process on dispose. It also owns one Chromium `IBrowser`.
3. `Visual/StyleGuideCaseDiscovery.cs`: fetch `/style-guide/`, follow every link, and return each `(pageKebabName, caseName, usesChangePalette)` from the elements with `data-style-guide-case` (palette flag from `data-style-guide-palette="change"`).
4. `Visual/ImageComparer.cs` (SkiaSharp): a case fails when the sizes differ or when more than 0.1 percent of pixels differ by more than 3 percent in any channel; on failure write `{case}.{theme}.{width}.actual.png` and `.difference.png` to `TestResults/visual/`.
5. `Visual/StyleGuideVisualTests.cs` (`[Trait("Category", "EndToEnd")]`): for every case, for widths 375 and 1280 (viewport height 900), for themes `dark` and `light`: new context with `ReducedMotion = Reduce`, add the cookie `theme`, open the page, add a style tag that disables animations and transitions, await `document.fonts.ready`, then `Locator.ScreenshotAsync` of the case's `style-guide-case__stage`. Cases with the change palette get one more run with cookies `theme=dark` and `change-palette=blue-orange` at width 1280, theme label `dark-blue-orange`. Baseline path: `Visual/Baselines/{pageKebabName}/{caseName}.{theme}.{width}.png`. When the environment variable `UPDATE_VISUAL_BASELINES` is `true`, write the baseline instead of comparing. A missing baseline fails the test with the message "Run infrastructure/update-visual-baselines.sh {pageKebabName}". The environment variable `VISUAL_TEST_COMPONENT` limits the run to one page.
6. `Accessibility/StyleGuideAccessibilityTests.cs`: for every style guide page, in both themes at width 1280, run axe with the tags `wcag2a`, `wcag2aa`, `wcag21aa`, `wcag22aa` and fail on any violation, printing rule identifier and target selector.
7. `infrastructure/update-visual-baselines.sh [kebab-name]`: runs the pinned image `mcr.microsoft.com/playwright/dotnet:v{version}-noble` (the version equal to the `Microsoft.Playwright` package version in `Directory.Packages.props`; read it from the file) with the repository mounted, builds the solution inside the container, and runs `dotnet test site/tests/VirtualEconomyIndex.EndToEnd --filter "FullyQualifiedName~StyleGuideVisualTests"` with `UPDATE_VISUAL_BASELINES=true` and `VISUAL_TEST_COMPONENT` set to the argument when given. `set -euo pipefail`; full-word variable names.
8. `Visual/README.md`: how to update baselines, the thresholds, and the rule that baselines are created only by the script.
9. Self-tests `Visual/ImageComparerTests.cs` (no trait): identical images pass; one changed pixel in a 100 by 100 image passes; a changed 10 by 10 block fails; different sizes fail.

**Acceptance.**
- [ ] `infrastructure/update-visual-baselines.sh` with no component in the style guide ends successfully and writes no file.
- [ ] `ImageComparerTests` passes.
- [ ] The completion note records the pinned container image tag and states that the pull-request workflow must run the EndToEnd project inside that image (follow-up for workstream OPS).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Page-level screenshots of real templates and the layout shift assertion (page tasks of workstream WEB add them with these helpers); editing a workflow file.

### DES-012 Button

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Button
- Depends on: DES-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/ButtonTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/Button/`, `site/src/VirtualEconomyIndex.Web/Styles/components/button.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Button.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ButtonFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Button/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/button/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.7 (Button, both tables), 4.0 and 12.2

**Goal.** The Button tag helper styles every `<button>` and `<a>` that acts as a button, in four variants and three sizes.

**Steps.**
1. `Components/Button/ButtonVariant.cs` (`Primary`, `Secondary`, `Tertiary`, `Destructive`) and `ButtonSize.cs` (`Small`, `Medium`, `Large`).
2. `ButtonTagHelper` targets `button[button-variant]` and `a[button-variant]`. Attributes: `button-variant`, `button-size` (default `Medium`), `button-icon` (an `IconNames` value), `button-loading` (bool). It adds `button button--{variant} button--{size}` in lowercase and prepends the icon (16 px). Loading: adds `aria-busy="true"` and `disabled`, and the `loader` icon replaces the icon. With an icon and no content it adds `button--icon-only` and throws `InvalidOperationException` when `aria-label` is missing.
3. `button.css`: the fills and metrics of the two tables exactly; hover, focus, pressed and disabled per section 4.0 (`a[aria-disabled="true"]` looks disabled and has `pointer-events: none`); icon-only is 40 by 40; the spinner rotates only under `@media (prefers-reduced-motion: no-preference)`.
4. Cases: `{variant}-{size}` for all 12 combinations, `with-icon`, `icon-only`, `loading`, `disabled`, `link`, `link-disabled`, `hover`, `focus`.

**Acceptance.**
- [ ] `<button button-variant="Primary">` renders class `button button--primary button--medium`; the `button-*` attributes are not in the output.
- [ ] The loading case has `aria-busy="true"`, `disabled` and the `loader` icon; the test for an icon-only button without `aria-label` expects the exception.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/button/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Form submission behaviour; `WatchButton` (`DES-068`).

### DES-013 Toggle

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Toggle
- Depends on: DES-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Toggle/`, `site/src/VirtualEconomyIndex.Web/Styles/components/toggle.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Toggle.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ToggleFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Toggle/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/toggle/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.7 (Select, Checkbox, Toggle paragraph) and 4.0

**Goal.** A switch built on a native checkbox, used by the theme menu and the chart.

**Steps.**
1. Parameters (the design document lists none; these are binding): `Name*: string`, `Label*: string` (states the on meaning), `Checked: bool = false`, `Disabled: bool = false`, `Identifier: string? = null` (defaults to `Name`), `EnhanceKey: string? = null` (written as `data-enhance` on the input).
2. Markup: `<label class="toggle"><input class="toggle__input" type="checkbox" role="switch" id name value="true"><span class="toggle__track" aria-hidden="true"><span class="toggle__knob"></span></span><span class="toggle__label">…</span></label>`. The view component has no resource file because all text is passed in.
3. `toggle.css`: track 36 by 20, knob 16 px moving from left to right when checked; the native input is visually hidden but focusable and the focus ring is drawn on the track; the row is at least 24 px tall and 44 px below 48 rem; disabled per section 4.0.
4. Cases: `off`, `on`, `disabled-off`, `disabled-on`, `focus`, `long-label`.

**Acceptance.**
- [ ] The input has `role="switch"` and is inside its label; the checked state moves the knob (visible in the baseline), so state does not rely on colour alone.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/toggle/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Persisting any preference (`DES-017`).

### DES-014 Menu primitive

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Styles/components/menu.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/menu.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Menu.cshtml`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/menu/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/Menu/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Menu/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.6 (GameSwitcher paragraph), 4.0, 2.5 (layers) and 8 (focus and keyboard rows)

**Goal.** The shared `menu` block and `menu.js` exist, so the three header menus only add their own content.

**Steps.**
1. The markup contract, written out in `_Menu.cshtml` and used verbatim by `DES-016`, `DES-017` and `DES-018` (the one permitted exception to rule C2 on sharing classes): `<details class="menu" data-enhance="menu"><summary class="menu__trigger">…</summary><div class="menu__panel"><ul class="menu__list"><li><a class="menu__item">…</a></li></ul></div></details>`. A `menu__item` is an `<a>` or a `<button type="button">`.
2. `menu.css`: trigger 40 px tall without the native marker; panel positioned under the trigger, `--color-overlay`, `--shadow-overlay`, radius medium, layer `--layer-menu`, minimum width 200 px, modifier `menu--align-end` aligning it to the right edge; items 40 px tall (44 px below 48 rem) with the shared states; the current or pressed item (`aria-current="page"`, `aria-pressed="true"`) per section 4.0.
3. `menu.js` (first line `/* size-budget-bytes: 1024 */`): Escape closes the open menu and returns focus to its summary; a click outside closes it; opening one menu closes the others.
4. Cases: `closed`, `open`, `open-current-item`, `align-end`, `focus`. Behaviour tests: Escape, outside click, one menu open at a time; with JavaScript off the menu still opens and closes by its summary.

**Acceptance.**
- [ ] `menu.js` is at most 1024 bytes compressed (`ScriptBudgetTests`).
- [ ] Baselines are committed and the axe scan of `/style-guide/menu/` is clean (C7).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Menu content (`DES-016` to `DES-018`); the search suggestion panel (`DES-054`).

### DES-015 Navigation service

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:NavigationService
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Navigation/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Navigation/`
- Read first: `docs/06-architecture.md` section 2.3 (feature module and navigation entry); decision REPO-3

**Goal.** One service merges every `INavigationEntryProvider`, so header, footer and drawer read navigation without a central list.

**Steps.**
1. In `Components/Navigation/`, create `INavigationEntryProvider.cs`, `NavigationEntry.cs` and `NavigationArea.cs` exactly as section 2.3 prints them. If the skeleton already created a file, leave it unchanged.
2. `INavigationService.cs`: `ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken)`. `NavigationService.cs` (singleton): resolves all providers from a new scope, merges, sorts by `Order` then `Path` (ordinal), and caches the merged list for 600 seconds with `IMemoryCache`.
3. `NavigationLabel.cs`: `string Resolve(NavigationEntry entry, IStringLocalizerFactory factory)` returning the localised label from `ResourceType` and `LabelResourceKey`.
4. `NavigationServiceCollectionExtensions.cs` (`AddNavigation`) and `NavigationModule.cs`. This task registers no provider: areas add their own.
5. Tests `NavigationServiceTests.cs` with two fake providers: merge, order, area filter, one provider call inside 600 seconds (`FakeTimeProvider`), empty result with no provider.

**Acceptance.**
- [ ] With no provider registered every area returns an empty list and nothing throws.
- [ ] The three contract files match section 2.3 character for character in member names and order.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering navigation (`DES-021` to `DES-023`); any navigation entry (page workstreams).

### DES-016 GameSwitcher

- Phase: 0
- Size: S
- Model: fast
- Provides: component:GameSwitcher
- Depends on: DES-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/GameSwitcher/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/GameSwitcher/`, `site/src/VirtualEconomyIndex.Web/Styles/components/game-switcher.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_GameSwitcher.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/GameSwitcherFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/GameSwitcher/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/game-switcher/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.6 (introduction and GameSwitcher) and 3.2; decision URL-1

**Goal.** The header menu that links to each game hub.

**Steps.**
1. Parameters: `CurrentGame: string? = null` (a game slug), `Games*: IReadOnlyList<GameSwitcherEntry>`; record `GameSwitcherEntry(string Slug, string Name)`.
2. Markup: the menu contract of `DES-014` inside `<div class="game-switcher">`; the summary shows the current game name or the resource `AllGames` ("All games") followed by the `chevron-down` icon; items link to `/` and to `/{slug}/`; the current one has `aria-current="page"`. Write no `id` attribute (the component is rendered twice on a page). Add `<require-script name="menu" />`.
3. `game-switcher.css`: only the trigger label (weight 500, truncated at 160 px with an ellipsis).
4. Cases: `all-games`, `current-game`, `open`, `long-game-name`.

**Acceptance.**
- [ ] With `CurrentGame` `cs2` the summary reads the name of that game and exactly one item has `aria-current="page"`.
- [ ] Every item is a plain link; the component works with JavaScript off.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/game-switcher/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Where the list of games comes from (`DES-021`).

### DES-017 ThemeSwitch

- Phase: 0
- Size: M
- Model: standard
- Provides: component:ThemeSwitch
- Depends on: DES-013, DES-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/ThemeSwitch/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/ThemeSwitch/`, `site/src/VirtualEconomyIndex.Web/Styles/components/theme-switch.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/theme-switch.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ThemeSwitch.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ThemeSwitchFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ThemeSwitch/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/theme-switch/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/ThemeSwitch/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.6 (introduction and ThemeSwitch), 9.5 and 2.2 (colour-blind paragraph); decision HOST-2

**Goal.** The header menu that sets the theme and the change palette on the client only.

**Steps.**
1. No parameters. Markup: the menu contract inside `<div class="theme-switch" data-enhance="theme-switch">`; the trigger is a 40 by 40 icon button with `aria-label` and both the `moon` and `sun` icons (CSS shows one by `data-theme`); three `<button type="button" class="menu__item" data-theme-choice="dark|light|system" aria-pressed="false">` with icons `moon`, `sun`, `monitor`; then `<vc:toggle name="change-palette" label="…" enhance-key="change-palette" />` ("Blue and orange for change"). No `id` attributes. Require the scripts `menu` and `theme-switch`.
2. `theme-switch.js` (512 bytes): on a choice, set `data-theme` on the root element and the cookie `theme` (one year, `Path=/`, `SameSite=Lax`); on the toggle, set or remove `data-change-palette="blue-orange"` and the cookie `change-palette`; on load mark the active choice with `aria-pressed="true"`, set the toggle, and set `data-ready` on the block.
3. `theme-switch.css`: `.theme-switch:not([data-ready]) { visibility: hidden; }`, so the control is hidden without JavaScript and its space stays reserved.
4. Cases: `closed`, `open-dark`, `open-light`, `open-system`, `palette-on`. Behaviour tests: choosing Light sets the attribute and the cookie without a reload and survives a reload; the palette toggle likewise; with JavaScript off the control is not visible and the page is dark.

**Acceptance.**
- [ ] The server writes no cookie and reads none: the rendered HTML is the same with any `theme` cookie in the request.
- [ ] Exactly one choice has `aria-pressed="true"` after load.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/theme-switch/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The head script (`DES-009`); re-applying chart options (`DES-051`).

### DES-018 CurrencySelector

- Phase: 0
- Size: M
- Model: standard
- Provides: component:CurrencySelector
- Depends on: DES-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/CurrencySelector/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/CurrencySelector/`, `site/src/VirtualEconomyIndex.Web/Styles/components/currency-selector.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/currency.js`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.CurrencySelector.json`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_CurrencySelector.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/CurrencySelectorFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/CurrencySelector/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/currency-selector/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/CurrencySelector/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.6 (CurrencySelector), 4.1 (PriceDisplay markup), 5.1 and 12.3 (conversion note); `docs/06-architecture.md` section 3.7; decisions URL-3, DATA-7, HOST-2

**Goal.** The header menu that converts every printed dollar amount on the client.

**Steps.**
1. `Configuration/Web.CurrencySelector.json`: `CurrencySelector:CurrencyCodes` = `USD, EUR, GBP, PLN, DKK, SEK, NOK, CHF, CAD, AUD, BRL, TRY, CNY`; `CurrencySelectorOptions.cs` validated on start (`USD` first, codes of three capital letters). Names are resources `Currency{Code}`.
2. Parameters per section 4.6; `Currencies` defaults to the options. Markup: menu contract inside `<div class="currency-selector" data-enhance="currency">`; the trigger shows `USD`; items are `<button type="button" class="menu__item" data-currency="{code}" aria-pressed>`; `<p class="currency-selector__note" hidden>` holds the conversion note. No `id` attributes. Require `menu` and `currency`.
3. `currency.js` (2048 bytes): read the cookie `display-currency`; when it is not `USD`, fetch `/data/exchange-rates.json` (expected shape `{ "base": "USD", "rates": { "EUR": 0.95 } }`) and rewrite every `[data-currency-amount]` with the decimals and symbol placement of section 5.1, moving the dollar text to `title` and fixing `min-width` to the rendered dollar width first; show the code in the trigger; insert a copy of the note after the first converted price. A click sets the cookie (one year, `Path=/`, `SameSite=Lax`) and re-applies. A failed fetch leaves dollars. Set `data-ready` last; CSS hides the block until then as in `DES-017`.
4. Cases: `closed`, `open`, `converted` (two fixture `<data>` elements). Behaviour tests with the rates request fulfilled by a Playwright route: conversion to `EUR` and `PLN`, back to `USD`, failed fetch, JavaScript off.

**Acceptance.**
- [ ] The served HTML always contains dollars; no server code reads `display-currency`.
- [ ] Converted elements keep their width (the test compares bounding boxes before and after).
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/currency-selector/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `/data/exchange-rates.json` endpoint (not a DES file; record the expected shape in the completion note); the `Features:CurrencySelector` flag (`DES-021`).

### DES-019 SearchBox

- Phase: 0
- Size: S
- Model: fast
- Provides: component:SearchBox
- Depends on: DES-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/SearchBox/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/SearchBox/`, `site/src/VirtualEconomyIndex.Web/Styles/components/search-box.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_SearchBox.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SearchBoxFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/SearchBox/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/search-box/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.5 (SearchBox markup and the sentence on behaviour without JavaScript) and 3.2

**Goal.** The search form shell: a GET form to `/search/` that later gains suggestions.

**Steps.**
1. Parameters (binding additions): `Identifier: string = "search-input"` (the header keeps the default; a second box on a page passes another value), `Query: string? = null` (prefills `value`).
2. Markup exactly as section 4.5, plus `data-suggestions-url="/search/suggestions.json"` on the form, `minlength="2"` and `maxlength="80"` on the input, and the `search` icon (20 px) in the submit button. All text from resources.
3. `search-box.css`: height 40 px, `--color-raised` fill, 1 px `--color-border-strong`, radius small, input text 16 px, submit button 40 by 40 inside the right edge; the form is `position: relative` (anchor of the later panel).
4. Cases: `default`, `with-query`, `focus`, `narrow` (stage 240 px wide), `long-query`.

**Acceptance.**
- [ ] The form has `role="search"`, `method="get"`, `action="/search/"` and a labelled input named `q`.
- [ ] No script is required by this task.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/search-box/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Suggestions (`DES-054`); the results page (`DES-055` and workstream WEB).

### DES-020 Breadcrumb

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Breadcrumb
- Depends on: DES-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Breadcrumb/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Breadcrumb/`, `site/src/VirtualEconomyIndex.Web/Styles/components/breadcrumb.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Breadcrumb.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/BreadcrumbFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Breadcrumb/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/breadcrumb/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.5 (Breadcrumb); decision SEO-4

**Goal.** The visible breadcrumb trail, the first element in `main`.

**Steps.**
1. Parameter `Trail*: IReadOnlyList<BreadcrumbItem>`; record `BreadcrumbItem(string Text, string? Url)`. An empty trail renders nothing.
2. Markup per section 4.5: `<nav class="breadcrumb" aria-label="…"><ol class="breadcrumb__list"><li class="breadcrumb__item"><a href>…</a></li>…<li class="breadcrumb__item" aria-current="page">…</li></ol></nav>`. The last entry is always text.
3. `breadcrumb.css`: caption size; the separator `/` is generated content before every item but the first; one line with horizontal scroll and no wrapping below 48 rem; links at least 24 px tall.
4. Cases: `two-levels`, `five-levels`, `long-names` (60-character last entry), `mobile-overflow`.

**Acceptance.**
- [ ] The component emits no structured data: the `BreadcrumbList` node is written once in the head by workstream SEO (`seo:structured-data-breadcrumb`), which overrides the sentence in section 4.5.
- [ ] Exactly one element has `aria-current="page"` and it is not a link.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/breadcrumb/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Building the trail (page tasks, from `PageMetadata.Breadcrumb`).

### DES-021 Global header

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-012, DES-015, DES-016, DES-017, DES-018, DES-019
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Header.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/SiteHeader/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/SiteHeader/`, `site/src/VirtualEconomyIndex.Web/Styles/layout/site-header.css`, `site/tests/VirtualEconomyIndex.Web.Tests/Layout/SiteHeader/`
- Read first: `docs/09-interface-design-system.md` sections 3.2, 4.0, 7 (layout shift rule 6) and 8; `docs/06-architecture.md` sections 2.3, 3.6 and 8 (`Features:`); decision HOST-2

**Goal.** The sticky 56 px header with logo, game switcher, primary navigation, search, preference controls and the sign-in entry.

**Steps.**
1. `Components/SiteHeader/SiteHeaderViewComponent.cs` builds `SiteHeaderViewModel` from `INavigationService`: `Header` entries as primary navigation (an entry is current when the request path starts with its `Path`), `HeaderGameMenu` entries as games (slug = the path without slashes), the current game from `ViewData["CurrentGameSlug"]`, and `ShowCurrencySelector` from `Features:CurrencySelector`. `_Header.cshtml` becomes one line invoking it.
2. `Default.cshtml` in the desktop order of section 3.2 (the skip link stays in the layout): logo link (both `logo-full.svg` and `logo-mark.svg` as `<img>` with width and height; CSS shows one), `<vc:game-switcher>`, `<nav class="site-header__navigation" aria-label="Primary">`, `<vc:search-box>`, `<vc:currency-selector>` when enabled, `<vc:theme-switch>`, then `<div class="site-header__account" data-account-region><a button-variant="Secondary" button-size="Small" href="/account/sign-in/" data-sign-in-link>Sign in</a></div>`, then the menu link `<a class="site-header__menu-button" href="#site-navigation" data-enhance="header-menu">` with the `menu` icon and visible label "Menu".
3. `site-header.css`: height 56 px at every width, surface, bottom border, sticky, `--layer-header`; search 240 to 480 px; account region fixed at 104 px; current entry with the 2 px accent underline; below 64 rem only logo mark, search and menu button are shown, at 64 rem and above the menu button is hidden.
4. Tests `SiteHeaderMarkupTests.cs` with fake providers: order of regions, `aria-current`, flag off hides the currency selector, one `nav` labelled "Primary", no `Set-Cookie`.

**Acceptance.**
- [ ] The header markup does not depend on any cookie or on the signed-in state.
- [ ] With no navigation provider the header renders without error and without an empty `<ul>`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The drawer and the hide-on-scroll script (`DES-022`); swapping the sign-in link for the account menu (`account-state.js`, workstream ACC, through `data-account-region`); baselines (`DES-025`).

### DES-022 Mobile navigation drawer

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-021
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/NavigationDrawer/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/NavigationDrawer/`, `site/src/VirtualEconomyIndex.Web/Styles/components/navigation-drawer.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/header-menu.js`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_NavigationDrawer.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_NavigationDrawer.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/NavigationDrawerFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/NavigationDrawer/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/navigation-drawer/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/NavigationDrawer/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 3.2 (mobile and tablet paragraph), 2.5 and 8 (focus, keyboard, motion); decision TECH-2

**Goal.** Below 1024 px the menu button opens a native dialog with the whole navigation; without JavaScript it jumps to the footer navigation.

**Steps.**
1. `NavigationDrawerViewComponent` builds the same data as `SiteHeaderViewComponent` (inject `INavigationService`; do not edit `Components/SiteHeader/`). View: `<dialog class="navigation-drawer" aria-labelledby="navigation-drawer-title">` with a title, a close button (`x` icon, `aria-label`) first in tab order, `<vc:game-switcher>`, the primary navigation as a list, `<vc:currency-selector>` when `Features:CurrencySelector` is true, `<vc:theme-switch>` and the sign-in link.
2. `Pages/Shared/BodyEnd/_NavigationDrawer.cshtml`: one line invoking the component plus `<require-script name="header-menu" />` (discovered by `<body-end-partials />`; the layout is not edited).
3. `header-menu.js` (1536 bytes): intercept the click on `[data-enhance="header-menu"]`, call `showModal()`, close on Escape (native), on the close button and on a backdrop click, return focus to the menu button; below 48 rem hide the header on scroll down and show it on scroll up by toggling `data-header-hidden` on the root element.
4. `navigation-drawer.css`: from the right, 320 px wide (full width below 22.5 rem), full height, surface, `--layer-dialog`, backdrop `rgb(0 0 0 / 0.6)`; slide with `transform` in `--duration-base`; `[data-header-hidden] .site-header { transform: translateY(-100%); }`.
5. Cases: `open` (the example calls `show()` through `data-style-guide-open`, handled inside `header-menu.js`), `open-current-entry`. Behaviour tests at width 375: open, Tab stays inside, Escape closes and focus returns; JavaScript off: the link scrolls to `#site-navigation`.

**Acceptance.**
- [ ] A page with header and drawer has no duplicate `id` and one `<dialog>`.
- [ ] The closed dialog is not in the accessibility tree.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/navigation-drawer/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The footer navigation block (`DES-023`).

### DES-023 Footer with disclaimer slot

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-012, DES-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Footer.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/SiteFooter/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/SiteFooter/`, `site/src/VirtualEconomyIndex.Web/Styles/layout/site-footer.css`, `site/tests/VirtualEconomyIndex.Web.Tests/Layout/SiteFooter/`
- Read first: `docs/09-interface-design-system.md` sections 3.3 and 8 (structure row); `docs/08-data-sources-and-compliance.md` section 5.4; `docs/06-architecture.md` sections 2.3 and 8 (`Consent:Enabled`); decision TECH-7

**Goal.** The footer with the complete site navigation (the no-JavaScript target of the menu button), legal links, data line, disclaimer slot and operator line.

**Steps.**
1. `Components/SiteFooter/SiteFooterViewComponent.cs`: reads `Footer` and `Header` entries from `INavigationService`. A column is one distinct `ParentPath` among the footer entries; its heading is the label of the footer or header entry whose `Path` equals that value; a group without such an entry is skipped and logged as a warning; columns are ordered by the heading entry's `Order`. `_Footer.cshtml` becomes one line invoking it.
2. View in the order of section 3.3: `<nav id="site-navigation" aria-label="Site">` with one `<details class="site-footer__column" open>` per column (summary = heading); the legal links row to the five `/legal/…/` pages plus `<button type="button" button-variant="Tertiary" data-consent-settings>` rendered only when `Consent:Enabled` is true; the data line with the link to `/methodology/data-sources/`; `<p class="footer__disclaimer">`; the operator line.
3. Resources: `Disclaimer` holds the exact text of section 5.4; the view prints `Disclaimer{GameSlug}` when that key exists for `ViewData["CurrentGameSlug"]`, otherwise `Disclaimer`. Operator name, registration number and address are the keys `OperatorName`, `OperatorRegistration`, `OperatorAddress` with the value `TO BE SUPPLIED BY THE OWNER`; the year comes from `IDisplayClock`. "Charts by TradingView" links to `https://www.tradingview.com/`.
4. `site-footer.css`: surface, top border, padding 48 px; four columns from 64 rem, two from 40 rem, one below, where the `<details>` act as an accordion (from 40 rem the summary is not interactive: `pointer-events: none` and no marker); `footer__disclaimer` in caption size and `--color-ink-muted`.
5. Tests `SiteFooterMarkupTests.cs`: column rule, order of the five regions, exact disclaimer text, consent button only when enabled.

**Acceptance.**
- [ ] `#site-navigation` exists on every page and holds every footer entry as a plain link.
- [ ] The disclaimer equals section 5.4 word for word.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Opening the consent platform (workstream MON, through `data-consent-settings`); legal pages; baselines (`DES-025`).

### DES-024 Advertising slot container

- Phase: 0
- Size: M
- Model: senior
- Provides: component:AdvertisingSlot
- Depends on: DES-012, DES-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_AdvertisingSlot.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Layout.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/AdvertisingSlot/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/AdvertisingSlot/`, `site/src/VirtualEconomyIndex.Web/Styles/layout/advertising-slot.css`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/AdvertisingSlot/`
- Read first: `docs/09-interface-design-system.md` sections 3.4, 3.5, 7 (layout shift rules) and 12.3; `docs/06-architecture.md` sections 3.6 and 8 (`Advertising:` keys); decisions MON-4, MON-7, HOST-2

**Goal.** Every template can include a slot that takes no space when disabled, reserves its exact size when enabled, shows the house promotion, and disappears before first paint for subscribers.

**Steps.**
1. `Components/AdvertisingSlot/AdvertisingSlotName.cs` (`Leaderboard`, `Rail`, `InContent`, `AfterContent`, `Anchor`), `AdvertisingSlotOptions.cs` (binds `Advertising:Enabled`, `Advertising:Network`, `Advertising:Slots:{SlotName}:Enabled`; defaults false, `None`, false) and `IAdvertisingSlotPolicy.cs` with `bool IsRendered(AdvertisingSlotName slot, ViewContext viewContext)`. `DefaultAdvertisingSlotPolicy`: true only when `Advertising:Enabled` and the slot are enabled and `ViewData["HideAdvertising"]` is not true. `AdvertisingSlotOverride.cs`: record `(bool Rendered, string Network)` with the constant `ItemKey`; when `HttpContext.Items[ItemKey]` holds one, policy and view component use it instead of configuration (only the style guide sets it). Register with `TryAddScoped` in `AdvertisingSlotModule.cs`; workstream MON replaces it for per-page-type rules.
2. `AdvertisingSlotViewComponent` (parameter `Slot*`) and `Pages/Shared/_AdvertisingSlot.cshtml` (model `AdvertisingSlotName`, one line invoking it). Not rendered: no markup at all. Rendered: `<div class="advertising-slot advertising-slot--{kebab-slot}" data-advertising-slot="{kebab-slot}">` with the label row and `<div class="advertising-slot__creative">`. Network `None`: the house promotion of section 3.5 inside the creative box, label "From Virtual Economy Index", and no anchor slot. A named network: label "Advertisement", empty creative box, the house promotion present with the `hidden` attribute (the network script of workstream MON reveals it after 3 seconds), and in the anchor a 24 by 24 close button.
3. `advertising-slot.css`: the sizes, margins and positions of the table in section 3.5 as fixed `width` and `height` per breakpoint, 20 px label row, `overflow: hidden`, `contain: layout paint`; `rail` and `anchor` are `display: none` outside their breakpoints; `[data-advertising-free] .advertising-slot { display: none; }`; `body:has(.advertising-slot--anchor)` gets the bottom padding and `scroll-padding-bottom: 66px` below 48 rem, except under `[data-advertising-free]`.
4. In `_Layout.cshtml` add `<partial name="_AdvertisingSlot" model="AdvertisingSlotName.Leaderboard" />` between the header and `<div class="page">`, and the `Anchor` slot after the footer. Change nothing else.
5. Tests `AdvertisingSlotMarkupTests.cs`: nothing rendered by default; each slot in each mode through the override; `HideAdvertising`; the built `site.css` contains the `[data-advertising-free]` rule (the attribute is set by the head script of `DES-009`).

**Acceptance.**
- [ ] With default configuration the layout HTML is byte-identical to the HTML before this task.
- [ ] The server never reads the `advertising-free` cookie; a subscriber gets the same HTML and no slot is painted.
- [ ] Each enabled slot has the exact width and height of section 3.5 at 375, 768 and 1280 px (asserted in `DES-025`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Network scripts, the 3-second fallback timer, consent, lazy requests, per-page-type rules and setting the marker cookie (workstreams MON and ACC); placing `Rail`, `InContent` and `AfterContent` slots (page tasks).

### DES-025 Foundation style guide pages and baselines

- Phase: 0
- Size: M
- Model: standard
- Provides: milestone:design-foundation
- Depends on: DES-020, DES-021, DES-022, DES-023, DES-024
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Tokens.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Tokens.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Layout.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Layout.cshtml.cs`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/FoundationFixtures.cs`, `site/src/VirtualEconomyIndex.Web/Components/StyleGuide/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/StyleGuide/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/tokens/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/layout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/LayoutSlotSizeTests.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/StyleGuide/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions" (C5, C7); `docs/09-interface-design-system.md` sections 10.1 (foundation pages), 2.2 to 2.5, 3.1 to 3.5 and 8

**Goal.** The tokens page and the layout page exist with committed baselines, which closes the foundation.

**Steps.**
1. `Pages/StyleGuide/Tokens.cshtml` (`@page "/style-guide/tokens/"`, `[StyleGuidePage]`): cases `colours` (every colour token as a swatch with its name, the value read from `Styles/tokens/` at start by `Components/StyleGuide/TokenCatalogue.cs`, and its contrast against the four background layers), `type-scale`, `spacing`, `radius-and-shadow`, `series-palette`, `rarity`, and `change-palette` (marked `data-style-guide-palette="change"`).
2. `Pages/StyleGuide/Layout.cshtml` (`@page "/style-guide/layout/"`): the standard skeleton of section 3.4 with a breadcrumb, a page header, two page sections and a rail. The query parameter `advertising` (`none`, `house`, `network`) makes the page model set `HttpContext.Items[AdvertisingSlotOverride.ItemKey]` (not rendered, network `None`, network `Example`), showing every slot in that mode. Cases wrap the header, the footer, and each slot in each mode.
3. Make sure `StyleGuideCaseDiscovery` (from `DES-011`) reaches both pages and the three `advertising` variants; if it only follows `Examples`, add the links on the index page through the catalogue in `Components/StyleGuide/`.
4. `Visual/LayoutSlotSizeTests.cs`: at 375, 768 and 1280 px every rendered slot's creative box has exactly the size of section 3.5; with the cookie `advertising-free=1` no slot has a layout box; the header is 56 px tall at every width; no horizontal page scroll at 320 px.
5. Run `infrastructure/update-visual-baselines.sh tokens` and `… layout`, review the images against sections 2 and 3, and commit them.

**Acceptance.**
- [ ] `/style-guide/tokens/` and `/style-guide/layout/` answer 200 when the style guide is enabled and 404 otherwise.
- [ ] The axe scan of both pages reports no violation in either theme.
- [ ] The completion note lists the capabilities now available: tokens, CSS pipeline, layout, header, drawer, footer, advertising slot, style guide, visual harness.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any change to tokens, base or layout files: a defect found here is fixed in the owning task's files by a follow-up, not in this task.

### DES-026 RelativeTime

- Phase: 0
- Size: S
- Model: fast
- Provides: component:RelativeTime
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/RelativeTimeTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/RelativeTime/`, `site/src/VirtualEconomyIndex.Web/Styles/components/relative-time.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/relative-time.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_RelativeTime.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/RelativeTimeFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/RelativeTime/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/relative-time/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/RelativeTime/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (RelativeTime), 5.4 and 8 (motion row)

**Goal.** A `<time>` element with relative text that stays right on cached pages.

**Steps.**
1. `RelativeTimeTagHelper` targets `time[relative-to]`; attributes `relative-to` (`DateTimeOffset`, required) and `relative-prefix` (`string?`). Output: class `relative-time`, `datetime` from `FormatIsoDateTime`, `title` from `FormatDateTime`, `data-enhance="relative-time"`, and the text from `FormatRelativeTime(value, clock.UtcNow)` after the prefix and a space, which sits in `<span class="relative-time__prefix">`. It registers the script through `IPageScriptRegistry`.
2. `relative-time.js` (1024 bytes): on load and every 60 seconds recompute the text with the thresholds and wording of section 5.4 (read the phrase templates from `data-` attributes the tag helper writes from `DisplayFormatter.resx`), and rewrite `title` in the visitor's time zone followed by the zone name. Elements have no `aria-live`.
3. `relative-time.css`: `white-space: nowrap` only.
4. Cases: `just-now`, `minutes`, `hours`, `days`, `older-than-seven-days` (prints the date), `with-prefix`. Behaviour tests with the Playwright clock: text changes from "4 minutes ago" to "5 minutes ago" after 60 seconds; with JavaScript off, text, `datetime` and `title` are the server values.

**Acceptance.**
- [ ] At the fixed style guide clock, a value of 14:01 UTC renders "4 minutes ago" with `datetime="2026-12-16T14:01:00Z"`.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/relative-time/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Freshness colouring (`DES-027`).

### DES-027 FreshnessBadge

- Phase: 0
- Size: S
- Model: fast
- Provides: component:FreshnessBadge
- Depends on: DES-025, DES-026
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/FreshnessBadge/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/FreshnessBadge/`, `site/src/VirtualEconomyIndex.Web/Styles/components/freshness-badge.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_FreshnessBadge.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/FreshnessBadgeFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/FreshnessBadge/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/freshness-badge/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (FreshnessBadge), 4.0 (stale row) and 12.3 (stale price)

**Goal.** A dot and text that say how old a price is.

**Steps.**
1. Parameters per section 4.1. The level comes from `GetFreshnessLevel(observedAt, clock.UtcNow)`.
2. Markup: `<span class="freshness-badge freshness-badge--{fresh|ageing|stale}"><span class="freshness-badge__dot" aria-hidden="true"></span>…</span>`. Fresh and ageing: the relative time (`<time relative-to>`), omitted when `ShowTime` is false, in which case a visually hidden word ("Fresh", "Ageing") is printed. Stale: the word "Stale" always, then the relative time.
3. `freshness-badge.css`: 6 px round dot in `--color-gain` (fresh) or `--color-warning`; stale has the warning tint background, label size, padding 2 by 8, radius small.
4. Cases: `fresh`, `ageing`, `stale`, each also `-without-time`; the fresh cases carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] The stale case contains the visible word "Stale"; no case conveys its level by colour only.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/freshness-badge/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Hiding expired rows (the read model does that).

### DES-028 PriceDisplay

- Phase: 0
- Size: M
- Model: fast
- Provides: component:PriceDisplay
- Depends on: DES-025, DES-027
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/PriceDisplay/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/PriceDisplay/`, `site/src/VirtualEconomyIndex.Web/Styles/components/price-display.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PriceDisplay.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PriceDisplayFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/PriceDisplay/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/price-display/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (PriceDisplay), 4.0 (stale row), 5.1, 5.2, 5.5 and 5.6; `docs/06-architecture.md` section 3.1 rule 7; decisions URL-3, DATA-3

**Goal.** The one component that prints a price, with optional change, source and observation time.

**Steps.**
1. `PriceDisplaySize.cs` (`Small`, `Medium`, `Large`). Parameters exactly as section 4.1.
2. Markup exactly as section 4.1. `value` and `data-currency-amount` come from `FormatInvariantAmount`; the text from `FormatPrice`; the change from `FormatChangePercent` with the modifier from `GetChangeDirection` and the hidden text " in {ChangeWindow}" (resource `InWindow`); the neutral change has no icon; a missing change prints nothing. A missing amount prints `MissingValueHtml()` and no `<data>` element.
3. When `Source` or `ObservedAt` is given, the `<data>` element gets `title` "{Source}, {FormatDateTime}". When `ObservedAt` is at the `Stale` level the root gets `data-state="stale"` and `<vc:freshness-badge observed-at="…" />` follows the value.
4. `price-display.css`: the three sizes, the three change colours, stale value in `--color-ink-muted`.
5. Cases: `small`, `medium`, `large`, `gain`, `loss`, `neutral`, `missing-amount`, `missing-change`, `stale`, `seven-digit-price`, `sub-cent-price`; the gain and loss cases carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] `Amount` 31.20 with `ChangePercent` 4.1 renders the markup of section 4.1 (the icon through the icon tag helper).
- [ ] Only the change is coloured; the price stays in an ink colour.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/price-display/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Currency conversion (`currency.js`, `DES-018`).

### DES-029 StatisticTile

- Phase: 0
- Size: S
- Model: fast
- Provides: component:StatisticTile
- Depends on: DES-025, DES-026
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/StatisticTile/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/StatisticTile/`, `site/src/VirtualEconomyIndex.Web/Styles/components/statistic-tile.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_StatisticTile.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/StatisticTileFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/StatisticTile/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/statistic-tile/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (StatisticTile), 5.5 and 5.6

**Goal.** A labelled figure for the statistic grids of item, case and index pages.

**Steps.**
1. Parameters and markup exactly as section 4.1. `title` on the value is `FullValue` when given. `MethodologyUrl` adds the `statistic-tile__method` link with `aria-label` from the resource `HowWeCalculate` ("How we calculate {0}"). `ChangePercent` adds `<dd class="statistic-tile__change statistic-tile__change--{direction} numeric">` with arrow icon and signed percentage. `ObservedAt` adds a `<dd class="statistic-tile__note">` holding `<time relative-to>`. An empty `Value` prints `MissingValueHtml()`.
2. `statistic-tile.css`: the tile (minimum height 88 px, padding 16, surface, border, radius medium, value in heading-2 size) and the block `statistic-grid` (2 columns, 3 from 48 rem, 4 from 64 rem, gap 16). The methodology link is at least 24 by 24.
3. Cases: `default`, `with-method-link`, `with-note`, `gain`, `loss`, `compact-value-with-title`, `missing-value`, `long-label`, `grid-of-eight` (inside `<dl class="statistic-grid">`).

**Acceptance.**
- [ ] The tile renders `<dt>` and `<dd>` elements inside a `<div>` and is valid only inside a `<dl>`; the example always wraps it.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/statistic-tile/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Formatting the value (the caller passes text from `IDisplayFormatter`).

### DES-030 RarityBadge

- Phase: 0
- Size: S
- Model: fast
- Provides: component:RarityBadge
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/RarityBadge/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/RarityBadge/`, `site/src/VirtualEconomyIndex.Web/Styles/components/rarity-badge.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_RarityBadge.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/RarityBadgeFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/RarityBadge/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/rarity-badge/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (RarityBadge), 2.2 (rarity table) and 9.2 (inline style rule)

**Goal.** A rarity grade as a colour swatch plus its text label.

**Steps.**
1. `RarityGrade.cs` (`Consumer`, `Industrial`, `MilSpec`, `Restricted`, `Classified`, `Covert`, `Extraordinary`), `ItemQuality.cs` (`None`, `StatTrak`, `Souvenir`) and `RarityTokens.cs` with `string GetColourToken(RarityGrade)` and `GetColourToken(ItemQuality)` returning the token names of section 2.2 (other components reuse it).
2. Markup per section 4.1. The labels are the grade labels of the table in section 2.2, from resources. With a quality other than `None` a second swatch and the quality label follow inside the same `rarity-badge`.
3. `rarity-badge.css`: swatch 10 by 10, radius 2 px, `background: var(--swatch)`, 1 px `--color-border-strong` outline; label size; text in `--color-ink`.
4. Cases: one per grade, `stattrak`, `souvenir`.

**Acceptance.**
- [ ] The only `style` attribute is `--swatch: var(--color-rarity-…)`; the colour is never the text colour.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/rarity-badge/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rarity tokens of other games (workstream EXP).

### DES-031 Badge

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Badge
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Badge/`, `site/src/VirtualEconomyIndex.Web/Styles/components/badge.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Badge.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/BadgeFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Badge/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/badge/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.1 (Badge) and 5.5

**Goal.** A small text label with a role colour.

**Steps.**
1. `BadgeVariant.cs` (`Neutral`, `Gain`, `Loss`, `Warning`, `Accent`). Parameters `Text*: string`, `Variant = Neutral`.
2. Markup `<span class="badge badge--{variant}">{Text}</span>`. No resource file: the caller passes localised text.
3. `badge.css`: tint background and role-coloured text per variant (neutral: `--color-raised` and `--color-ink-secondary`), label size, padding 2 by 8, radius small, no wrapping.
4. Cases: one per variant with the texts "Lowest", "New", "Sponsored", "Low confidence", "Plus"; `long-text`; the gain and loss cases carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] Every variant's text reaches 4.5 to 1 on its tint in both themes (the axe scan passes).
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/badge/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The tooltip beside "Low confidence" (`DES-036`).

### DES-032 EmptyState

- Phase: 0
- Size: S
- Model: fast
- Provides: component:EmptyState
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/EmptyState/`, `site/src/VirtualEconomyIndex.Web/Styles/components/empty-state.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_EmptyState.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/EmptyStateFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/EmptyState/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/empty-state/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.10 (EmptyState), 4.0 (empty row) and 12.3

**Goal.** The centred message a component shows when it has nothing to list.

**Steps.**
1. Parameters per section 4.10 (`Icon` is an `IconNames` value).
2. Markup: `<div class="empty-state"><icon name size="32" /><p class="empty-state__title">…</p><p class="empty-state__text">…</p><a button-variant="Secondary" href>…</a></div>`; the button only when both action values are given.
3. `empty-state.css`: centred column, icon in `--color-ink-muted`, title in heading-4 size, muted sentence, padding 32, `min-height: 100%` so it fills the reserved height of its parent.
4. Cases: `default`, `with-action`, `custom-icon`, `inside-fixed-height-frame` (stage 320 px tall), `long-text`.

**Acceptance.**
- [ ] The title is a paragraph, not a heading, so it never breaks the heading order of a page.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/empty-state/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The messages themselves (callers pass text from their own resources).

### DES-033 Skeleton

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Skeleton
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Skeleton/`, `site/src/VirtualEconomyIndex.Web/Styles/components/skeleton.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Skeleton.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SkeletonFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Skeleton/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/skeleton/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.10 (Skeleton), 4.0 (loading row) and 2.5 (reduced motion)

**Goal.** Placeholder blocks for regions that a script fills.

**Steps.**
1. `SkeletonShape.cs` (`Text`, `Tile`, `Row`, `Chart`, `Image`). Parameters `Shape*`, `Count: int = 1`.
2. Markup: `Count` times `<span class="skeleton skeleton--{shape}" aria-hidden="true"></span>`. The caller sets `aria-busy="true"` on its own container.
3. `skeleton.css`: `--color-raised`, radius small; dimensions equal to the final content: text 16 px tall and 60 percent wide, tile 88 px, row 40 px, chart 320 px (240 px below 48 rem), image with aspect ratio 4 to 3; the opacity pulse of section 4.10 in a `@keyframes` rule applied only under `@media (prefers-reduced-motion: no-preference)`.
4. Cases: one per shape, `three-rows`.

**Acceptance.**
- [ ] Every element has `aria-hidden="true"`; with reduced motion emulated there is no animation (the baselines are stable).
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/skeleton/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Using skeletons for server-rendered primary content, which section 4.10 forbids.

### DES-034 Notice

- Phase: 1
- Size: S
- Model: fast
- Provides: component:Notice
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Notice/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Notice/`, `site/src/VirtualEconomyIndex.Web/Styles/components/notice.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/notice.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Notice.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/NoticeFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Notice/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/notice/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/Notice/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.8 (Callout and Notice paragraph), 4.0 (error row) and 12.3

**Goal.** A full-width status bar for a page or a component.

**Steps.**
1. `NoticeVariant.cs` (`Information`, `Success`, `Warning`, `Error`). Parameters per section 4.8.
2. Markup: `<div class="notice notice--{variant}" role="status">` (`role="alert"` for `Error`) with the icon (`info`, `check-circle`, `alert-triangle`, `alert-circle`; 20 px), `<strong class="notice__title">` (the variant word from resources), `<span class="notice__text">`, the optional action link, and when `Dismissible` a `<button type="button" class="notice__dismiss" data-enhance="notice-dismiss" hidden>` with the `x` icon and `aria-label`.
3. `notice.js` (512 bytes): unhide the dismiss button; a click removes the notice. `notice.css`: in-flow bar, tint background, role-coloured icon, padding 12 by 16, radius medium.
4. Cases: one per variant, `with-action`, `dismissible`, `long-text`. Behaviour tests: dismiss removes the element; with JavaScript off the button stays hidden.

**Acceptance.**
- [ ] Each variant shows its title word and its own icon, so meaning does not depend on colour.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/notice/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Toasts (`DES-066`).

### DES-035 Callout

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Callout
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Callout/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Callout/`, `site/src/VirtualEconomyIndex.Web/Styles/components/callout.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Callout.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/CalloutFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Callout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/callout/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.8 (Callout and Notice paragraph)

**Goal.** A highlighted block inside editorial content.

**Steps.**
1. `CalloutVariant.cs` (`Information`, `Warning`, `Takeaways`). Parameters `Variant = Information`, `Title: string? = null`, `Body*: IHtmlContent` (the content).
2. Markup: `<aside class="callout callout--{variant}">` with the icon (`info`, `alert-triangle`, `list`; 20 px), `<p class="callout__title">` (the given title, or the variant word from resources for `Warning` and `Takeaways`) and `<div class="callout__body">`.
3. `callout.css`: tint background (`Takeaways` uses `--color-raised`), 3 px left edge in the role colour, padding 16, radius medium; lists inside the body indented 24 px.
4. Cases: one per variant, `with-title`, `takeaways-with-list`, `long-body`.

**Acceptance.**
- [ ] The warning variant shows the word "Warning" and an icon.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/callout/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering Markdown into `Body` (content pipeline, workstream WEB).

### DES-036 Tooltip

- Phase: 1
- Size: S
- Model: standard
- Provides: component:Tooltip
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Tooltip/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Tooltip/`, `site/src/VirtualEconomyIndex.Web/Styles/components/tooltip.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Tooltip.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/TooltipFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Tooltip/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/tooltip/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/Tooltip/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.9 (Tooltip), 2.5 (layers) and 8 (keyboard row)

**Goal.** Supplementary text on a small trigger, built on the Popover interface without first-party script.

**Steps.**
1. Parameters `Text*`, `Label*`. `TooltipIdentifierSource.cs`: returns `tooltip-1`, `tooltip-2`, … from a counter kept in `HttpContext.Items`, so identifiers are unique and stable per page.
2. Markup exactly as section 4.9 inside `<span class="tooltip-anchor">`; the trigger has `aria-label="{Label}"`, `popovertarget` and `aria-describedby` pointing at the popover's identifier.
3. `tooltip.css`: trigger 24 by 24, round, 1 px `--color-border-strong`; popover maximum width 280 px, `--color-overlay`, label size, padding 8, radius small, `--layer-menu`, placed under the trigger with CSS anchor positioning and, as the fallback, `position: absolute` inside the anchor span; shown also on `:hover` (under `@media (hover: hover)`) and `:focus-visible` of the trigger. Verify browser support for the Popover interface and record the result.
4. Cases: `closed`, `open` (attribute `data-force-state="open"` on the stage plus a matching CSS rule), `long-text`.
5. Behaviour tests (no script file; owned folder `site/tests/VirtualEconomyIndex.EndToEnd/Components/Tooltip/`): Enter opens, Escape closes, focus stays on the trigger.

**Acceptance.**
- [ ] Two tooltips on one page have different identifiers.
- [ ] No script is required.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/tooltip/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Essential information: section 4.9 forbids putting it in a tooltip.

### DES-037 Tabs

- Phase: 1
- Size: S
- Model: fast
- Provides: component:Tabs
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Tabs/`, `site/src/VirtualEconomyIndex.Web/Styles/components/tabs.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Tabs.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/TabsFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Tabs/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/tabs/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.5 (Tabs)

**Goal.** A row of links that switch between URLs of one page family.

**Steps.**
1. Parameters `Items*: IReadOnlyList<TabItem>` and `Label*`; record `TabItem(string Text, string Url, bool Current)`.
2. Markup: `<nav class="tabs" aria-label="{Label}"><a class="tabs__item" href aria-current="page">…</a>…</nav>`; `aria-current` only on the current item. No `role="tablist"`.
3. `tabs.css`: items 40 px tall, padding 0 by 16, current item with accent text and a 2 px accent bottom edge, bottom border under the row, horizontal scroll without wrapping below 48 rem.
4. Cases: `three-items`, `seven-items-mobile-overflow`, `second-current`, `hover`, `focus`.

**Acceptance.**
- [ ] Every item is a link and exactly one has `aria-current="page"`; no script.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/tabs/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Client-side panels, which the design document excludes.

### DES-038 Pagination

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Pagination
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Pagination/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Pagination/`, `site/src/VirtualEconomyIndex.Web/Styles/components/pagination.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Pagination.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PaginationFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Pagination/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/pagination/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.3 (Pagination); decision URL-4

**Goal.** Page links for lists, with a compact mobile form.

**Steps.**
1. `PaginationModel.cs`: record `(int CurrentPage, int TotalPages, string BaseUrl, int PageSize = 50)`. `PaginationBuilder.cs` (pure): returns the entries Previous, first page, up to five neighbours centred on the current page, last page, Next, with ellipsis entries where numbers are skipped. The URL of page 1 is `BaseUrl`; other pages add or replace the query parameter `page` and keep the other parameters.
2. Markup: `<nav class="pagination" aria-label="…"><ul class="pagination__list">…</ul><p class="pagination__status">Page 3 of 40</p></nav>`; current page is `<a aria-current="page">`; ellipsis is `<span aria-hidden="true">…</span>`; Previous and Next are omitted on the first and last page; one total page renders nothing.
3. `pagination.css`: targets 40 by 40 with an 8 px gap; below 48 rem only Previous, the status text and Next are shown.
4. Cases: `first-page`, `middle-page`, `last-page`, `three-pages`, `forty-pages`. Unit tests `PaginationBuilderTests.cs` for pages 1, 2, 20 and 40 of 40 and for a `BaseUrl` with a query string.

**Acceptance.**
- [ ] Page 1 links to the bare `BaseUrl`.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/pagination/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Canonical and `rel` links in the head (workstream SEO).

### DES-039 DataTable

- Phase: 0
- Size: L
- Model: standard
- Provides: component:DataTable
- Depends on: DES-025, DES-032, DES-038
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/DataTable/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/DataTable/`, `site/src/VirtualEconomyIndex.Web/Styles/components/data-table.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_DataTable.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/DataTableFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/DataTable/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/data-table/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.3 (DataTable), 4.0, 2.5 (layers) and 8 (tables, touch targets, reflow); decision URL-4

**Goal.** The one table component: sortable by links, filterable by a GET form, responsive by column priority.

**Steps.**
1. Types, one file each: `ColumnDefinition` (`Key`, `Header`, `Numeric`, `Sortable`, `Priority` 1 to 3, `Width`), `DataTableRow` (`IReadOnlyDictionary<string, IHtmlContent> Cells`, `bool Stale = false`), `SortState(string Key, SortDirection Direction)`, `SortDirection` (`Ascending`, `Descending`), `TableDensity`, `DataTableUrlBuilder` (pure: sort and `columns=all` links built from the current path and query; removing `sort`, `direction` or `columns` yields the bare form).
2. Parameters per section 4.3, plus `Footer: DataTableRow? = null` (rendered in `<tfoot>`) and `CaptionHidden: bool = false`. `Rows` is `IReadOnlyList<DataTableRow>`; the first column's cell is `<th scope="row">`.
3. Markup exactly as section 4.3: the filter partial inside `<form class="data-table-filter" method="get">` with "Apply filters" and "Clear"; the focusable scroll region; `aria-sort` on every sortable header; the arrow icon on the active one; the "Show all columns" link under the table when any column has priority 2 or 3; `<vc:pagination>` when given; with no rows, `<vc:empty-state>` in place of the body rows inside one full-width cell.
4. `data-table.css`: every metric of the bullet list in section 4.3 (row heights, sticky header at 56 px, numeric alignment, priority hiding at 48 rem and 64 rem, sticky first column with `--layer-sticky` when all columns are shown, stale rows muted).
5. Cases: `default`, `sorted-descending`, `compact`, `with-filter`, `with-pagination`, `all-columns`, `empty`, `stale-row`, `with-footer`, `long-content`, `hidden-caption`. Unit tests for `DataTableUrlBuilder`.

**Acceptance.**
- [ ] The table is a real `<table>` with `<caption>`, `scope` on every header cell and a named focusable scroll region.
- [ ] At width 375 the page has no horizontal scroll outside `data-table__scroll`.
- [ ] No script.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/data-table/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Sorting, filtering and paging the data (page models and queries); card layouts (`DES-065`).

### DES-040 ItemImage

- Phase: 0
- Size: M
- Model: standard
- Provides: component:ItemImage
- Depends on: DES-025, contract:IItemImageUrlProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/ItemImageTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Components/ItemImage/`, `site/src/VirtualEconomyIndex.Web/Styles/components/item-image.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/images/style-guide/`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ItemImage.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ItemImageFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ItemImage/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/item-image/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.4 (ItemImage) and 7 (image rules); `docs/08-data-sources-and-compliance.md` section 2.2

**Goal.** Every item image is printed by one tag helper with fixed dimensions, in the three image modes.

**Steps.**
1. `ItemImageTagHelper` targets `<item-image>` with attributes `image-key`, `alt`, `size` (64, 128, 256 or 512; anything else throws) and `priority`. It asks `IItemImageUrlProvider` for every address and never builds one itself. If that interface does not exist in the solution, stop and report.
2. Output by `Images:Mode`: `SteamHotLink` one `<img class="item-image item-image--{size}">` with `src`, a `2x` `srcset`, `width`, `height` (4 to 3), `alt`, `loading="lazy" decoding="async"`; `SelfHosted` the `<picture>` markup of section 4.4; `Placeholder`, or an empty key, `<span class="item-image item-image--{size} item-image--missing" role="img" aria-label="{alt}">` with the 24 px `image-off` icon (no `role` and no label when `alt` is empty). `priority` sets `loading="eager" fetchpriority="high"`.
3. `item-image.css`: fixed width and height per size, `object-fit: contain`, `--color-raised` box, radius small; the alternative text of a failed image stays readable in caption size.
4. Cases: one per size, `priority`, `missing`, `placeholder-mode`, `decorative-empty-alt`; fixtures use a fake provider that returns a local test image under `wwwroot/images/style-guide/`.

**Acceptance.**
- [ ] Every `<img>` has `width` and `height`; size 256 gives 256 by 192.
- [ ] In `Placeholder` mode no request leaves for an image host.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/item-image/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The provider and its configuration; the error-swap script, which is not needed because the box is the background.

### DES-041 ItemCard

- Phase: 1
- Size: S
- Model: fast
- Provides: component:ItemCard
- Depends on: DES-028, DES-030, DES-040
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/ItemCard/`, `site/src/VirtualEconomyIndex.Web/Styles/components/item-card.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ItemCard.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ItemCardFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ItemCard/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/item-card/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.4 (ItemCard and ItemGrid) and 9.2

**State on 2026-12-22.** The component, its fixtures and markup tests exist in the look of TECH-15, which replaces the height of 208 pixels and the rarity edge. Missing: baseline images `item-card` and the accessibility scan (with DES-080).

**Goal.** A fixed-height card for one item: image, name, price and change.

**Steps.**
1. Parameters per section 4.4 (`Grade` is `RarityGrade?` from `DES-030`).
2. Markup: `<article class="item-card" style="--item-card-edge: var({token})">` (token from `RarityTokens`; no `style` without a grade), `<item-image size="128" alt="">`, `<h3 class="item-card__name"><a class="item-card__link" href>…</a></h3>`, `<vc:price-display size="Small">` with the change and window.
3. `item-card.css`: height 208 px, surface, border, radius medium, 3 px left edge in `--item-card-edge`, name limited to two lines with an ellipsis, the link stretched over the card with `::after`, hover and focus per section 4.0 on the card.
4. Cases: `default`, `gain`, `loss`, `no-grade`, `missing-price`, `sixty-character-name`, `hover`, `focus`.

**Acceptance.**
- [ ] The card contains exactly one link and the image has `alt=""`.
- [ ] The card is 208 px tall in every case.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/item-card/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The grid (`DES-042`).

### DES-042 ItemGrid

- Phase: 1
- Size: S
- Model: fast
- Provides: component:ItemGrid
- Depends on: DES-041
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/ItemGrid/`, `site/src/VirtualEconomyIndex.Web/Styles/components/item-grid.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ItemGrid.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ItemGridFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ItemGrid/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/item-grid/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.4 (ItemCard and ItemGrid)

**State on 2026-12-22.** The component, its fixtures and markup tests exist in the look of TECH-15, which replaces the six columns. Missing: baseline images `item-grid` and the accessibility scan (with DES-080).

**Goal.** A headed grid of item cards.

**Steps.**
1. Parameters `Items*: IReadOnlyList<ItemGridEntry>` and `Heading*`; record `ItemGridEntry` with the parameters of ItemCard. Binding additions: `HeadingLevel: int = 2` (2 or 3) and `MaximumColumns: int = 6` (4 or 6; pages with a rail pass 4).
2. Markup: `<section class="item-grid-section" aria-labelledby>`, the heading, `<ul class="item-grid"><li><vc:item-card … /></li>…</ul>`. The heading identifier is `item-grid-` plus the slug of the heading text. An empty list renders nothing.
3. `item-grid.css`: 2 columns, 3 from 40 rem, 4 from 64 rem, 6 from 80 rem unless the modifier `item-grid--four-columns` is set; gap 16.
4. Cases: `six-items`, `twelve-items`, `four-columns`.

**Acceptance.**
- [ ] Twelve items at width 1280 form two rows of six.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/item-grid/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing the items (page queries).

### DES-043 MoversList

- Phase: 1
- Size: M
- Model: fast
- Provides: component:MoversList
- Depends on: DES-028, DES-032, DES-040
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/MoversList/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/MoversList/`, `site/src/VirtualEconomyIndex.Web/Styles/components/movers-list.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_MoversList.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/MoversListFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/MoversList/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/movers-list/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.4 (MoversList), 4.2 (range buttons) and 12.1

**State on 2026-12-22.** Not built. The home page and the movers pages use item cards (`Pages/Movers/`), so this list is probably not needed any more; the project manager decides. WEB-034 still depends on it.

**Goal.** A card listing the top gainers or losers of one window.

**Steps.**
1. `MoversDirection.cs` (`Gainers`, `Losers`), `MoversWindow.cs` (`TwentyFourHours`, `SevenDays`, `ThirtyDays`), record `MoversEntry(Name, Url, ImageKey, Price, ChangePercent)`. Parameters per section 4.4 plus `WindowUrls: IReadOnlyDictionary<MoversWindow, string>` (empty: no window row).
2. Markup: `<section class="movers-list">`, heading from resources ("Top gainers, 24 hours"), `<nav class="movers-list__windows" aria-label>` of links with `aria-current="true"` on the active window, `<ol>` of rows (`<item-image size="64" alt="">`, name link, `<vc:price-display size="Small">`), footer link "See all gainers" or "See all losers". No items: `<vc:empty-state>` with the text of section 4.4.
3. `movers-list.css`: surface card, rows 56 px, window links 36 px tall in the range button style.
4. Cases: `gainers-five`, `losers-ten`, `with-window-links`, `empty`, `long-names`; the first two carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] Window labels are written in full ("24 hours", "7 days", "30 days").
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/movers-list/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The liquidity filter (worker and queries).

### DES-044 Sparkline SVG renderer

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/SparklineRendering/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/SparklineRendering/`
- Read first: `docs/09-interface-design-system.md` sections 6.2, 4.2 (Sparkline) and 5.6

**Goal.** A pure function turns a series of daily closes into the points and direction of a sparkline.

**Steps.**
1. `SparklineRenderer.cs` (static, namespace `VirtualEconomyIndex.Web.Components.SparklineRendering`): `SparklineRendering Render(IReadOnlyList<decimal> points, int width = 120, int height = 32)`.
2. Record `SparklineRendering(string PolylinePoints, ChangeDirection Direction, bool IsEmpty, int Width, int Height)`. Rules of section 6.2: 2 units of padding on every side; x spread evenly; y scaled to the series' own minimum and maximum; a flat series at mid-height; coordinates printed with the invariant culture and at most one decimal; direction from the percentage change between first and last point rounded to one decimal (`Neutral` when it rounds to 0.0 or the first point is 0). Fewer than two points: `IsEmpty` true and an empty string.
3. Tests `SparklineRendererTests.cs`: rising, falling, flat, two points, one point, empty, a 30-point fixture with the exact expected string, and a culture test (run under `da-DK`, expect points with a decimal point).

**Acceptance.**
- [ ] The renderer has no dependency on ASP.NET Core types and allocates one string.
- [ ] Output for the same input is identical on every run and culture.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `<svg>` element and its colours (`DES-045`).

### DES-045 Sparkline

- Phase: 1
- Size: S
- Model: fast
- Provides: component:Sparkline
- Depends on: DES-044
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Sparkline/`, `site/src/VirtualEconomyIndex.Web/Styles/components/sparkline.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Sparkline.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SparklineFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Sparkline/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/sparkline/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.2 (Sparkline) and 6.2

**Goal.** The inline SVG sparkline for tables and cards.

**Steps.**
1. Parameters per section 4.2. The view calls `SparklineRenderer.Render`.
2. Markup exactly as section 4.2: `<svg class="sparkline sparkline--{gain|loss|neutral}" width height viewBox aria-hidden="true" focusable="false"><polyline class="sparkline__line" points="…" /></svg>`. Empty: the same `<svg>` with class `sparkline--empty` and one centred 16-unit `<line>`.
3. `sparkline.css`: `fill: none`, stroke 1.5 px, round joins, `vector-effect: non-scaling-stroke`; stroke `--color-gain`, `--color-loss` or `--color-ink-muted`; the empty dash in `--color-ink-disabled`.
4. Cases: `gain`, `loss`, `neutral`, `flat`, `empty`, `thirty-points`, `custom-size`, and `beside-percentage` (shows the required neighbour); gain and loss carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] The SVG has no `<title>`, no fill and no script, and is hidden from assistive technology.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/sparkline/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Printing the percentage that must stand beside it (the caller).

### DES-046 IndexCard

- Phase: 1
- Size: S
- Model: fast
- Provides: component:IndexCard
- Depends on: DES-026, DES-045
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/IndexCard/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/IndexCard/`, `site/src/VirtualEconomyIndex.Web/Styles/components/index-card.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_IndexCard.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/IndexCardFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/IndexCard/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/index-card/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.2 (IndexCard), 5.3 (index values) and 5.6; decision PROD-3

**Goal.** A card for one named index: value, change, sparkline and age.

**Steps.**
1. Parameters per section 4.2 (`Points` is `IReadOnlyList<decimal>`).
2. Markup: `<article class="index-card">`, `<h3 class="index-card__name"><a href>…</a></h3>`, `<p class="index-card__value numeric">` from `FormatIndexValue` (two decimal places), the change (`index-card__change--{direction}` with arrow icon, signed percentage and the hidden text " in 24 hours"), `<vc:sparkline>` at 120 by 32, and `<time relative-to>` with the prefix "Updated".
3. `index-card.css`: minimum height 112 px, surface, border, radius medium, padding 16, name in heading-4 size, value in heading-2 size, sparkline at the right edge; block `index-card-grid` (1 column, 3 from 64 rem, gap 16).
4. Cases: `gain`, `loss`, `neutral`, `missing-change`, `long-name`, `grid-of-three`; gain and loss carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] The value 1042.37 prints as `1,042.37`.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/index-card/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Index pages and charts (`DES-050`).

### DES-047 Server-side SVG chart renderer

- Phase: 1
- Size: L
- Model: senior
- Provides: none
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/ChartRendering/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ChartRendering/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/ChartRendering/`
- Read first: `docs/09-interface-design-system.md` sections 6.1, 6.4, 6.5, 5.1 to 5.4 and 4.2 (PriceChart parameters)

**Goal.** Pure code turns one to six series into everything the chart view prints: paths, ticks, labels, the last-value marker, the summary sentence and the data table rows.

**Steps.**
1. Types in `Components/ChartRendering/`, one file each: `ChartPoint(DateOnly Date, decimal Value, bool CarriedForward = false)`, `NamedSeries(string Name, int Slot, IReadOnlyList<ChartPoint> Points)`, `ChartRange` (`SevenDays`, `ThirtyDays`, `NinetyDays`, `OneYear`, `All`), `ChartUnit` (`Currency`, `IndexPoints`, `Percent`), and the result records `ChartRendering`, `ChartSeriesPath(string LinePath, string? AreaPath, int Slot)`, `ChartTick(string Label, decimal PositionPercent)`, `ChartLastValue(string Label, decimal LeftPercent, decimal TopPercent)`.
2. `NiceScale.cs`: 5 ticks at steps of 1, 2, 2.5 or 5 times a power of ten over the data range padded by 8 percent; never forced to zero. `LargestTriangleThreeBuckets.cs`: down-sample to at most 400 points. `GapFiller.cs`: carry the previous close forward for missing days and mark them.
3. `SvgChartRenderer.cs`: `ChartRendering Render(IReadOnlyList<NamedSeries> series, ChartUnit unit, IDisplayFormatter formatter)` for the `viewBox` 0 0 1000 300; one line path per series, an area path only for a single series; with more than one series of different scale index each to 100 at the range start (section 6.4); 5 time labels by section 5.4; value labels by unit. Coordinates use the invariant culture with one decimal.
4. `ChartSummaryBuilder.cs`: the sentence template of section 6.5 from a resource (`Resources/Components/ChartRendering/ChartSummaryBuilder.resx`). `ChartDataTableBuilder.cs`: the last 90 rows (date, close per series, carried-forward flag).
5. Tests, one class per file above: tick fixtures (0.03 to 0.05; 28.9 to 33.1; 950 to 18,450), exact path for a five-point series, 1,000 points reduced to 400 keeping first and last, gaps, six series, summary text for a rise and a fall, culture independence.

**Acceptance.**
- [ ] Fewer than two points gives `ChartRendering.IsEmpty` and no path.
- [ ] No type in the folder references `Microsoft.AspNetCore.Mvc`.
- [ ] A seventh series throws `ArgumentException`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Markup and CSS (`DES-048`, `DES-049`); the interactive chart (`DES-051`).

### DES-048 PriceChart

- Phase: 1
- Size: L
- Model: standard
- Provides: component:PriceChart
- Depends on: DES-032, DES-039, DES-047
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/PriceChart/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/PriceChart/`, `site/src/VirtualEconomyIndex.Web/Styles/components/price-chart.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PriceChart.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PriceChartFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/PriceChart/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/price-chart/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.2 (PriceChart), 6.1, 6.5 and 12.3 (no history, locked range); decisions MON-1, PROD-8, TECH-7

**Goal.** The default chart: a server-drawn SVG with HTML axes, range links, a printed summary and a data table, complete without JavaScript.

**Steps.**
1. Parameters exactly as section 4.2, using the types of `DES-047`; `ComparisonSeries` is accepted and ignored until `DES-049`. `ChartRangeLinks.cs` (pure): the five links with the values `7-days`, `30-days`, `90-days`, `1-year`, `all`; 90 days is the bare URL; every link ends in `#chart`; a locked range links to `/pricing/` with the `lock` icon and the hidden text "(Plus)".
2. Markup exactly as section 4.2 with `id="chart"` on the figure: plot paths with the classes `price-chart__line` and `price-chart__area`, grid lines as SVG `<line>` elements, axes as `<ol>` whose items are positioned by `style="top: {percent}%"` or `left`, the last-value dot and pill as HTML, the summary paragraph, and `<details class="price-chart__data">` holding `<vc:data-table density="Compact">` with the columns Date, Close, Source. Do not write `data-enhance` yet: `DES-051` adds it.
3. Empty (fewer than two points): the frame keeps its height and holds `<vc:empty-state>` with "Not enough price history yet" and the sentence of section 12.3 (the number of days is a placeholder).
4. `price-chart.css`: frame 320 px (240 px below 48 rem), right gutter 64 px, bottom gutter 24 px, the stroke, fill, grid, marker and pill rules of section 6.1, `vector-effect: non-scaling-stroke`, range buttons 36 px tall in a horizontally scrollable row, second and fourth time label hidden below 48 rem.
5. Cases: `ninety-days`, `seven-days`, `locked-ranges`, `index-points-unit`, `percent-unit`, `empty`, `four-hundred-points`, `sub-cent-values`, `data-table-open`.

**Acceptance.**
- [ ] The `<svg>` has `role="img"` and `aria-label` equal to the printed summary.
- [ ] No value of a locked range is in the HTML.
- [ ] The frame height is the same in the empty and filled cases.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/price-chart/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Comparison series (`DES-049`); script and library (`DES-051`).

### DES-049 PriceChart comparison series and legend

- Phase: 1
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-048
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/PriceChart/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/PriceChart/`, `site/src/VirtualEconomyIndex.Web/Styles/components/price-chart.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PriceChart.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PriceChartFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/PriceChart/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/price-chart/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 6.4, 2.2 (series palette) and 6.5

**State on 2026-12-22.** `PriceChart` draws up to six comparison series. Missing: the legend, the form to choose the series, the table columns and the style guide cases.

**Goal.** PriceChart draws up to six marketplace series with a legend and a selection form.

**Steps.**
1. When `ComparisonSeries` is not empty, render every series as a 2 px line without area fill, coloured by its `Slot`: class `price-chart__line--series-{slot}` using `--color-series-{slot}`. Colour follows the slot, never the order.
2. Above the plot print `<ul class="chart-legend">` (12 px swatch, name, last value in ink) and, when the binding new parameter `AvailableSeries: IReadOnlyList<ChartSeriesChoice> = []` (name, value, selected) has more than six entries, a GET form `<form class="chart-series-form" method="get" action="#chart">` of checkboxes named `series` with a Secondary "Update chart" button. The server draws at most six.
3. The data table gains one column per series. When scales differ the value axis shows index values and the summary says "indexed to 100 at the start of the range".
4. Add the cases `comparison-two`, `comparison-six`, `comparison-indexed`, `comparison-selection-form`; update the baselines of `price-chart` with the script.

**Acceptance.**
- [ ] The legend is present whenever more than one series is drawn; there is no second axis.
- [ ] The six series colours reach 3 to 1 in both themes (axe scan and `TokenContrastTests` already cover the tokens).
- [ ] All earlier `price-chart` cases are unchanged pixel for pixel.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing the default six marketplaces (the page query).

### DES-050 IndexChart

- Phase: 1
- Size: S
- Model: fast
- Provides: component:IndexChart
- Depends on: DES-048
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/IndexChart/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/IndexChart/`, `site/src/VirtualEconomyIndex.Web/Styles/components/index-chart.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_IndexChart.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/IndexChartFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/IndexChart/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/index-chart/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.2 (IndexChart) and 5.3; decision PROD-3

**Goal.** The chart of an index: PriceChart in index points plus a footer line.

**Steps.**
1. Parameters: those of PriceChart without `Unit`, plus `ConstituentsUrl*`, `MethodologyUrl*` and `BaseStatement*: string` (as supplied by the caller).
2. Markup: `<div class="index-chart">` containing `<vc:price-chart unit="IndexPoints" … />` and `<p class="index-chart__footer">` with the base statement and the links "Constituents" and "Methodology".
3. `index-chart.css`: the footer line only (caption size, muted, 8 px top margin, links 24 px tall).
4. Cases: `default`, `locked-ranges`, `empty`.

**Acceptance.**
- [ ] The component contains no chart markup of its own; values print with two decimal places.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/index-chart/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Constituent tables (page tasks).

### DES-051 Interactive chart upgrade

- Phase: 1
- Size: L
- Model: senior
- Provides: none
- Depends on: DES-012, DES-013, DES-049
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/price-chart.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/vendor/lightweight-charts/`, `site/src/VirtualEconomyIndex.Web/Components/PriceChart/Default.cshtml`, `site/src/VirtualEconomyIndex.Web/Styles/components/price-chart.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PriceChart.cshtml`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/PriceChart/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/price-chart/`, `site/tests/VirtualEconomyIndex.Web.Tests/Budgets/VendorBudgetTests.cs`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions" (C4, C8); `docs/09-interface-design-system.md` sections 6.3, 6.5, 7 and 8 (charts row); `docs/06-architecture.md` section 8 (`Features:InteractiveChart`); decisions TECH-6, TECH-7

**Goal.** Near the viewport the SVG chart is replaced by TradingView Lightweight Charts; on any failure the SVG stays.

**Steps.**
1. Vendor the library: download the pinned release of Lightweight Charts 5 (Verify the version, the standalone ECMAScript module file name and its compressed size, at most 51,200 bytes) into `wwwroot/vendor/lightweight-charts/` with its `LICENSE`, `NOTICE` and a `VERSION.txt`. No package manager file is added.
2. In `Default.cshtml`, when `Features:InteractiveChart` is true and `SeriesUrl` is set, add `data-enhance="price-chart"`, `data-series-url`, `data-unit`, and `<require-script name="price-chart" />`. Add the hidden controls: three `<button button-variant="Tertiary" button-size="Small">` "Zoom in", "Zoom out", "Reset" (icons `zoom-in`, `zoom-out`, `rotate-ccw`) and, on the All range, `<vc:toggle>` "Logarithmic scale"; and the pinned tooltip element with `aria-hidden="true"`.
3. `price-chart.js` (4096 bytes): `IntersectionObserver` with `rootMargin: "200px"`; then dynamic `import()` of the vendored module and `fetch` of the series (expected shape `{ "series": [ { "name", "slot", "points": [ { "time": "2026-12-16", "value": 31.2 } ] } ] }`); create the chart in `price-chart__frame` with every option of the table in section 6.3, colours read from the custom properties; remove the SVG and HTML axes only after the first render; give up silently after 5 seconds or on any error; wire the buttons; re-apply options when `data-theme` or `data-currency` changes on the root element (`MutationObserver`).
4. Behaviour tests with the series request fulfilled by a Playwright route: upgrade happens after scrolling near; a failed fetch, a failed import and a 6-second delay each leave the SVG; zoom buttons work by keyboard; the canvas is not a tab stop; JavaScript off shows the SVG. `VendorBudgetTests.cs`: the vendored module is at most 51,200 bytes compressed and the licence files exist.

**Acceptance.**
- [ ] No request for the library or the series is made for a chart that is never approached.
- [ ] The attribution logo of the library is visible in the upgraded chart.
- [ ] The frame height does not change during the upgrade (layout shift 0).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The series endpoints (page tasks; record the expected JSON shape in the completion note); the notice text on `/methodology/data-sources/` (workstream CNT).

### DES-052 VariantSelector

- Phase: 0
- Size: M
- Model: standard
- Provides: component:VariantSelector
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/VariantSelector/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/VariantSelector/`, `site/src/VirtualEconomyIndex.Web/Styles/components/variant-selector.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_VariantSelector.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/VariantSelectorFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/VariantSelector/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/variant-selector/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.3 (VariantSelector), 5.5 and 8 (tables, touch targets); decision URL-2

**Goal.** The table of prices by exterior and quality that links to every variant page.

**Steps.**
1. Record `VariantCell(VariantQuality Quality, VariantExterior Exterior, decimal? Price, string? Url, bool Available)`; `VariantExterior.cs` (`FactoryNew`, `MinimalWear`, `FieldTested`, `WellWorn`, `BattleScarred`); `VariantQuality.cs` (`Normal`, `StatTrak`, `Souvenir`; declared here so the task does not depend on `DES-030`). Parameters `Variants*`, `CurrentVariant: string? = null` (the URL of the current variant).
2. Markup: `<table class="variant-selector">` with the caption of section 4.3, exteriors written in full as column headers, one row per quality that has a variant; a cell is `<a href><span class="numeric">{price}</span></a>` with `aria-current="page"` on the current one; unavailable cells print `—` with `aria-label="Not available"` and no link. Then the transposed table `<table class="variant-selector variant-selector--stacked">` with the same caption.
3. `variant-selector.css`: cells at least 44 px tall, accent outline on the current cell, the first table hidden below 40 rem and the stacked one hidden from 40 rem (`display: none`, so only one is exposed to assistive technology).
4. Cases: `all-fifteen`, `normal-only`, `current-variant`, `unavailable-cells`, `stacked-mobile`, `seven-digit-price`.

**Acceptance.**
- [ ] Rows without any variant are absent; exactly one cell per visible table has `aria-current="page"`.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/variant-selector/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Items without exteriors (stickers, cases): pages do not render the component.

### DES-053 MarketplaceComparisonTable

- Phase: 0
- Size: M
- Model: standard
- Provides: component:MarketplaceComparisonTable
- Depends on: DES-012, DES-028, DES-027, DES-031, DES-039
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/MarketplaceComparisonTable/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/MarketplaceComparisonTable/`, `site/src/VirtualEconomyIndex.Web/Styles/components/marketplace-comparison-table.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_MarketplaceComparisonTable.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/MarketplaceComparisonTableFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/MarketplaceComparisonTable/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/marketplace-comparison-table/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.3 (MarketplaceComparisonTable), 12.2 and 12.3; decisions PROD-1, MON-5, DATA-3

**Goal.** The cross-marketplace price table of item pages, with labelled outbound links.

**Steps.**
1. Record `MarketplaceOffer(string Name, string ProfileUrl, string? LogoUrl, decimal? LowestAsk, decimal? HighestBid, decimal? TotalBuyerPrice, long? Listings, DateTimeOffset ObservedAt, string OutboundUrl, bool IsAffiliate, bool IsSponsored)`. Parameters per section 4.3 plus `MethodologyUrl*`.
2. The component renders `Offers` in the order given and never sorts. Decision PROD-1 overrides the design document here: the page passes offers ordered by total buyer price ascending, and the "Lowest" badge (neutral) marks the offer with the lowest `TotalBuyerPrice`.
3. It builds a `<vc:data-table>` with the seven columns of section 4.3 (priorities: Marketplace, Lowest ask and Action 1; After fees 2; Highest bid, Listings, Updated 3). Marketplace cell: 20 px logo with `alt=""`, name link, "Sponsored" badge when set, and the second line `marketplace-comparison-table__summary` ("After fees $x · n listings · time") shown only below 48 rem. Action cell exactly as section 4.3: `rel="sponsored nofollow noopener"` plus the `affiliate-label` for affiliate links, `rel="nofollow noopener"` and no label otherwise. Rows at the `Stale` level set `DataTableRow.Stale`. Below the table: the sentence linking to `/legal/affiliate-disclosure/`.
4. `marketplace-comparison-table.css`: only the logo, the summary line and `affiliate-label` (caption size, muted).
5. Cases: `eight-offers`, `one-offer`, `affiliate-and-plain`, `sponsored-row`, `stale-row`, `missing-bid`, `empty`.

**Acceptance.**
- [ ] Affiliate status changes neither order nor badge; the test passes the same offers with the flags swapped and compares row order.
- [ ] Every outbound link has `target="_blank"`, the hidden text "(opens in a new tab)" and a label naming the marketplace.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/marketplace-comparison-table/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fee mathematics and ordering (queries and Domain); the `/go/` redirect (workstream MON).

### DES-054 Search suggestions script

- Phase: 1
- Size: M
- Model: senior
- Provides: none
- Depends on: DES-019, DES-033
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/search-box.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/search-suggestions.js`, `site/src/VirtualEconomyIndex.Web/Components/SearchBox/Default.cshtml`, `site/src/VirtualEconomyIndex.Web/Resources/Components/SearchBox/`, `site/src/VirtualEconomyIndex.Web/Styles/components/search-suggestions.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_SearchSuggestions.cshtml`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/SearchSuggestions/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/search-suggestions/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions" (C3, C4, C5, C7, C8); `docs/09-interface-design-system.md` sections 4.5 (SearchBox paragraph on `search-suggestions.js`), 7 and 8 (keyboard row)

**Goal.** The search box becomes an ARIA 1.2 combobox with grouped suggestions, loaded on first focus.

**Steps.**
1. `search-box.js` (384 bytes): on the first `focus` of a `[data-enhance="search-suggestions"]` input, or on `/` outside inputs or Control+K (which also focus the input), import `./search-suggestions.js` once. Add `<require-script name="search-box" />` and a `<template class="search-box__loading"><vc:skeleton shape="Row" count="3" /></template>` to `Components/SearchBox/Default.cshtml`, and the new strings as `data-` attributes from resources.
2. `search-suggestions.js` (4096 bytes): the combobox pattern of section 4.5 (roles and `aria-` attributes, listbox panel, groups Items, Cases, Collections, Marketplaces, Articles, at most 8 options, 150 ms debounce, Up, Down, Enter, Escape, last option "See all results"). Request `{data-suggestions-url}?q={text}` from 2 characters; expected shape `{ "groups": [ { "type": "items", "options": [ { "name", "url", "imageUrl", "priceText" } ] } ] }`; abort the previous request. Loading shows the template; empty shows the sentence of section 4.5; an error closes the panel.
3. `search-suggestions.css`: panel on `--color-overlay`, `--layer-menu`, under the form; options 48 px with a 32 px image; the active option with `--color-raised`.
4. Cases in `_SearchSuggestions.cshtml` (static markup of the panel): `open-with-groups`, `active-option`, `loading`, `empty`. Behaviour tests with the request fulfilled by a Playwright route: every key, `/` and Control+K, error, and JavaScript off (plain form submit to `/search/`).

**Acceptance.**
- [ ] Nothing but `search-box.js` loads before the first focus.
- [ ] `aria-activedescendant` always names an existing option; focus never leaves the input.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `/search/suggestions.json` endpoint (search page task of workstream WEB; record the expected shape in the completion note).

### DES-055 SearchResults

- Phase: 1
- Size: M
- Model: standard
- Provides: component:SearchResults
- Depends on: DES-028, DES-032, DES-037, DES-038, DES-039, DES-040
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/SearchResults/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/SearchResults/`, `site/src/VirtualEconomyIndex.Web/Styles/components/search-results.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_SearchResults.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SearchResultsFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/SearchResults/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/search-results/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.5 (SearchResults sentences); `docs/02-product-specification.md` section 3.20

**Goal.** The body of the search page: query echo, type tabs, result table, pagination and the empty state.

**Steps.**
1. Records `SearchResultGroup(string Type, string Label, int Count, string Url)` and `SearchResultRow(string Name, string Url, string? ImageKey, string TypeLabel, decimal? Price, decimal? ChangePercent)`. Parameters `Query*`, `Groups*`, `CurrentType: string? = null`, plus the binding additions `Rows*: IReadOnlyList<SearchResultRow>` and `Pagination: PaginationModel? = null`.
2. Markup: `<h1 class="search-results__title">` ("Results for '{query}'", HTML-encoded), `<vc:tabs>` built from the groups ("All" first), `<vc:data-table>` with the columns image, Name, Type, Price, 7 days (priority 2 for Type and 7 days; price and change through `<vc:price-display size="Small">`), then pagination through the table.
3. No rows: `<vc:empty-state>` titled "No results for '{query}'" followed by three suggestion links (game hub `/cs2/`, `/cs2/cases/`, `/cs2/tools/`).
4. `search-results.css`: spacing between title, tabs and table only.
5. Cases: `results`, `filtered-by-type`, `empty`, `long-query` (80 characters), `markup-in-query` (the query `<b>x</b>` is shown as text).

**Acceptance.**
- [ ] The query is never written unencoded.
- [ ] The component has exactly one `h1`.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/search-results/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The search query, the page, its `noindex` and its status code (workstream WEB).

### DES-056 FormField

- Phase: 0
- Size: M
- Model: standard
- Provides: component:FormField
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/FormField/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/FormField/`, `site/src/VirtualEconomyIndex.Web/Styles/components/form-field.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/form-validation.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_FormField.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/FormFieldFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/FormField/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/form-field/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/FormField/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.7 (FormField), 8 (forms row) and 12.3 (field errors)

**Goal.** The labelled input with help, server-side errors, an error summary and optional client hints.

**Steps.**
1. `FormFieldType.cs` (`Text`, `Email`, `Number`, `Url`). Parameters per section 4.7, plus `Autocomplete: string? = null` and `Required: bool = false`. Identifier and name come from the `ModelExpression`; the value and the first error from `ModelState`.
2. Markup exactly as section 4.7: `data-state="error"` and `aria-invalid="true"` only with an error; `aria-describedby` lists only the elements present; `Number` sets `inputmode="decimal"` and the class `numeric` on a `type="text"` input; `Email` sets `type="email"` and `autocomplete="email"`; an optional field appends "(optional)" to the label; `Suffix` renders `<span class="form-field__suffix">` inside `form-field__control`; the error paragraph starts with the `alert-circle` icon.
3. Second view component in the same folder, `FormErrorSummaryViewComponent` (`<vc:form-error-summary>`): when `ModelState` is invalid, `<div class="form-error-summary" role="alert" tabindex="-1" data-enhance="form-error-summary">` with a title and one link per error to its field.
4. `form-validation.js` (2048 bytes): focus the summary on load; on `blur`, show the browser's Constraint Validation message state using the server-rendered texts in `data-error-required` and `data-error-format`; never call `preventDefault` on submit.
5. `form-field.css`: the metrics of section 4.7 (40 px, 48 px below 48 rem, 16 px text, error border 2 px).
6. Cases: one per type, `with-help`, `with-suffix`, `optional`, `error`, `disabled`, `focus`, `error-summary`. Behaviour tests: blur message, summary focus, and JavaScript off.

**Acceptance.**
- [ ] The label is always visible and tied to the input by `for`; no placeholder replaces it.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/form-field/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Validation rules (page models); Select and Checkbox (`DES-057`, `DES-058`).

### DES-057 Select

- Phase: 0
- Size: S
- Model: fast
- Provides: component:Select
- Depends on: DES-056
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Select/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/Select/`, `site/src/VirtualEconomyIndex.Web/Styles/components/select.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Select.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SelectFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Select/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/select/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.7 (FormField; Select, Checkbox, Toggle paragraph) and 8 (forms row)

**Goal.** A native select with the label, help and error layout of FormField.

**Steps.**
1. Parameters (binding): `For*: ModelExpression`, `Label*`, `Options*: IReadOnlyList<SelectListItem>`, `Help: string? = null`, `Required: bool = false`.
2. A view component cannot wrap child content, so Select prints its own frame with the block `select`: `<div class="select" data-state><label class="select__label" for>`, `<select class="select__control" id name aria-describedby aria-invalid>`, `<p class="select__help">`, `<p class="select__error">`. This replaces the `<select class="select">` of the design document.
3. `select.css`: the same metrics as FormField (40 px, 48 px below 48 rem, 16 px text, `--color-raised`, 1 px `--color-border-strong`, radius small, error border 2 px `--color-loss`), `appearance: none` and the chevron as a CSS mask on a pseudo-element of the frame coloured `--color-ink-secondary` (no image file, no hexadecimal colour).
4. Cases: `default`, `selected`, `with-help`, `error`, `disabled`, `focus`, `long-option`.

**Acceptance.**
- [ ] The control is a native `<select>`; the error text is tied by `aria-describedby`.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/select/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Custom listboxes, which the design document excludes.

### DES-058 Checkbox

- Phase: 1
- Size: S
- Model: fast
- Provides: component:Checkbox
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Checkbox/`, `site/src/VirtualEconomyIndex.Web/Styles/components/checkbox.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Checkbox.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/CheckboxFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Checkbox/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/checkbox/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.7 (Select, Checkbox, Toggle paragraph) and 8 (touch targets)

**Goal.** A native checkbox whose whole row is the target.

**Steps.**
1. Parameters (binding): `Name*`, `Label*`, `Value: string = "true"`, `Checked: bool = false`, `Disabled: bool = false`, `Identifier: string? = null`, `Error: string? = null`.
2. Markup: `<label class="checkbox"><input class="checkbox__input" type="checkbox" …><span class="checkbox__label">…</span></label>`, then `<p class="checkbox__error" id>` tied by `aria-describedby` when `Error` is set.
3. `checkbox.css`: box 20 by 20, radius small, 1 px `--color-border-strong`, accent fill with a check mark drawn in CSS when checked, label to the right with an 8 px gap, row at least 24 px tall and 44 px below 48 rem, disabled and focus per section 4.0.
4. Cases: `unchecked`, `checked`, `disabled`, `disabled-checked`, `error`, `focus`, `long-label`, `group-of-four` (inside a `<fieldset>` with a `<legend>`).

**Acceptance.**
- [ ] Clicking the label text toggles the input (it is inside the label).
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/checkbox/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The fieldset markup of real forms (their own tasks).

### DES-059 CalculatorLayout

- Phase: 0
- Size: M
- Model: standard
- Provides: component:CalculatorLayout
- Depends on: DES-012, DES-033
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_CalculatorLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/CalculatorLayout/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Shared/_CalculatorLayout.resx`, `site/src/VirtualEconomyIndex.Web/Styles/components/calculator-layout.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/calculator.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/copy-link.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_CalculatorLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/CalculatorLayoutFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/CalculatorLayout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/calculator-layout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/CalculatorLayout/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.8 (CalculatorLayout), 7 (layout shift rule 2) and 8 (motion row); decisions MON-4, TECH-2

**Goal.** The nested layout every tool page uses, with live recalculation and a copy-link button.

**Steps.**
1. `Components/CalculatorLayout/CalculatorLayoutModel.cs`: record `(string Title, string Purpose, string ResultsHeading = "Result")`, read from `ViewData["CalculatorLayout"]` (constant `CalculatorLayoutModel.ViewDataKey`); missing model throws.
2. `Pages/Shared/_CalculatorLayout.cshtml`: `Layout = "_Layout"`; `<h1>`, the purpose paragraph, then the markup of section 4.8 with `@RenderSection("Inputs")`, `@RenderSection("Results")`, `@RenderSection("Formula")`, the results heading as a visually available `<h2>` inside the output, the "Copy link" button (`button-variant="Tertiary"`, `data-enhance="copy-link"`, `hidden`), then `@RenderBody()` for the rest of the page; it passes on the sections `Head` and `Rail`.
3. `calculator.js` (3072 bytes): on `input` inside `[data-enhance="calculator"]`, after 300 ms, `fetch` the form's action with the serialised fields, take the `output.calculator__results` of the response and swap its content, call `history.replaceState`, set `aria-busy` while waiting; on failure submit the form normally. `copy-link.js` (512 bytes): unhide the button, copy `location.href`, and show the resource text "Link copied" in the button for 2 seconds.
4. `calculator-layout.css`: block `calculator`: two columns 5 and 7 of 12 from 64 rem with the results sticky at 72 px; one column below; `calculator__results` keeps `min-height` (custom property `--calculator-results-minimum-height`, default 240 px).
5. Style guide entry and layout test per convention C11, with fixture inputs and a fixture result. Cases: `desktop`, `mobile`, `formula-open`. Behaviour tests: recalculation updates output and URL; copy link; JavaScript off submits by GET.

**Acceptance.**
- [ ] Nothing stands above the calculator except title and purpose.
- [ ] The form method is GET and the page is complete without JavaScript.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/calculator-layout/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any calculator (workstream TLS); FormField (`DES-056`).

### DES-060 AuthorBox

- Phase: 1
- Size: S
- Model: fast
- Provides: component:AuthorBox
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/AuthorBox/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/AuthorBox/`, `site/src/VirtualEconomyIndex.Web/Styles/components/author-box.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_AuthorBox.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/AuthorBoxFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/AuthorBox/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/author-box/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.8 (ArticleLayout paragraph, AuthorBox sentence)

**Goal.** The card that introduces the author under an article.

**Steps.**
1. Parameters (binding): `Name*`, `Role*`, `Biography*`, `ProfileUrl*`, `PortraitUrl: string? = null`.
2. Markup: `<aside class="author-box" aria-label="…">`, `<img class="author-box__portrait" width="64" height="64" alt="" loading="lazy" decoding="async">` (omitted without a URL), `<p class="author-box__name">`, `<p class="author-box__role">`, `<p class="author-box__biography">`, and the profile link whose text names the author ("More about {0}").
3. `author-box.css`: surface card, border, radius medium, padding 16, round portrait, portrait left of the text from 40 rem and above it below.
4. Cases: `default`, `without-portrait`, `long-biography`.

**Acceptance.**
- [ ] The profile link text reads sensibly out of context.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/author-box/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Author pages (workstream WEB).

### DES-061 ArticleLayout

- Phase: 1
- Size: M
- Model: standard
- Provides: component:ArticleLayout
- Depends on: DES-020, DES-035, DES-039, DES-060
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_ArticleLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/ArticleLayout/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Shared/_ArticleLayout.resx`, `site/src/VirtualEconomyIndex.Web/Styles/components/article-layout.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ArticleLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ArticleLayoutFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ArticleLayout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/article-layout/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.8 (ArticleLayout) and 5.4; `docs/tasks/DES-design-system.md` task `DES-003` (prose rules already in `base/prose.css`)

**Goal.** The nested layout of articles: byline, takeaways, table of contents, prose body, sources, author box and related links.

**Steps.**
1. `Components/ArticleLayout/ArticleLayoutModel.cs`: record with `Title`, `Breadcrumb` (`IReadOnlyList<BreadcrumbItem>`), `AuthorName`, `AuthorSlug`, `AuthorPortraitUrl`, `AuthorRole`, `AuthorBiography`, `PublishedOn`, `UpdatedOn` (`DateTimeOffset?`), `Takeaways` (`IReadOnlyList<string>`), `Headings` (`IReadOnlyList<ArticleHeading(string Text, string Identifier)>`), `Sources` and `Related` (`IReadOnlyList<ArticleLink(string Text, string Url)>`); read from `ViewData["ArticleLayout"]`.
2. `Pages/Shared/_ArticleLayout.cshtml`: `Layout = "_Layout"`; in the order of section 4.8: `<vc:breadcrumb>`, `<h1>`, the byline row (40 px round portrait with width and height, name link to `/authors/{slug}/`, "Published" and "Updated" as `<time datetime>` with `FormatDate`), `<vc:callout variant="Takeaways">` when there are takeaways, the table of contents `<nav class="article-contents" aria-label="On this page">` as a `<details>` (also emitted in the `Rail` section from 80 rem), `<article class="prose">@RenderBody()</article>`, the sources list, `<vc:author-box>`, the related links.
3. `article-layout.css`: the byline row, the contents block (sticky at 72 px in the rail), sources and related lists. Prose rules are not repeated here.
4. Style guide entry and layout test per convention C11. Cases: `full`, `without-takeaways`, `without-update-date`, `long-title`, `contents-open-mobile`.

**Acceptance.**
- [ ] One `h1`; the headings of the fixture body do not skip a level; both dates are `<time>` elements.
- [ ] The layout has no script.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/article-layout/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering Markdown and collecting headings (workstream WEB); `Article` structured data (workstream SEO).

### DES-062 GlossaryTermLayout

- Phase: 1
- Size: S
- Model: fast
- Provides: component:GlossaryTermLayout
- Depends on: DES-020
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_GlossaryTermLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/GlossaryTermLayout/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Shared/_GlossaryTermLayout.resx`, `site/src/VirtualEconomyIndex.Web/Styles/components/glossary-term-layout.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_GlossaryTermLayout.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/GlossaryTermLayoutFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/GlossaryTermLayout/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/glossary-term-layout/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.8 (GlossaryTermLayout)

**Goal.** The nested layout of a glossary term page.

**Steps.**
1. `Components/GlossaryTermLayout/GlossaryTermLayoutModel.cs`: record with `Term`, `Breadcrumb`, `Definition` (`IHtmlContent`), `RelatedTerms` and `SeeAlso` (`IReadOnlyList<GlossaryLink(string Text, string Url)>`); read from `ViewData["GlossaryTermLayout"]`.
2. `Pages/Shared/_GlossaryTermLayout.cshtml`: `Layout = "_Layout"`; order of section 4.8: `<vc:breadcrumb>`, `<h1>` (the term), `<p class="glossary-term__definition">`, `<section>` "Example" with `@RenderSection("Example")`, `<section>` "Live example" with `@RenderSection("LiveExample", required: false)` (the whole section is omitted when not defined), "Related terms" and "Where you can see this" as link lists; each section starts with an `h2`; everything inside `<div class="glossary-term prose">`.
3. `glossary-term-layout.css`: the definition in lead size (18 px with line height 28 px, as tokens) and the two link lists.
4. Style guide entry and layout test per convention C11. Cases: `full`, `without-live-example`, `long-term`.

**Acceptance.**
- [ ] The section headings come from resources; a missing optional section leaves no empty heading.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/glossary-term-layout/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `DefinedTerm` structured data (workstream SEO); the term text (workstream CNT).

### DES-063 UpgradePrompt

- Phase: 2
- Size: S
- Model: fast
- Provides: component:UpgradePrompt
- Depends on: DES-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/UpgradePrompt/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/UpgradePrompt/`, `site/src/VirtualEconomyIndex.Web/Styles/components/upgrade-prompt.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_UpgradePrompt.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/UpgradePromptFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/UpgradePrompt/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/upgrade-prompt/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.8 (UpgradePrompt) and 12.3 (locked range); `docs/05-monetisation-plan.md` section 6.4; decisions PROD-10, MON-1

**Goal.** The inline sentence or panel that points to the plans where a feature is locked.

**Steps.**
1. `UpgradePromptVariant.cs` (`Inline`, `Panel`). Parameters `Feature*: string` (the already localised sentence, for example "Full history is part of Plus."), `Variant = Inline`, and the binding addition `MinimumHeight: string? = null` (a CSS length passed as the custom property `--upgrade-prompt-minimum-height`).
2. Markup. Inline: `<p class="upgrade-prompt upgrade-prompt--inline">{Feature} <a button-variant="Tertiary" button-size="Small" href="/pricing/">See plans</a></p>`. Panel: `<div class="upgrade-prompt upgrade-prompt--panel">` with the `lock` icon (32 px), the sentence and one `<a button-variant="Primary" href="/pricing/">See plans</a>`.
3. `upgrade-prompt.css`: panel with border, radius medium, surface, centred content, minimum height from the custom property (default 240 px). No blur, no overlay, no dialog.
4. Cases: `inline`, `panel`, `panel-chart-height` (320 px), `long-sentence`.

**Acceptance.**
- [ ] The component contains no locked data and no script, and is never positioned over other content.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/upgrade-prompt/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Where prompts appear (only the placements of section 6.4 of the monetisation plan, in page tasks).

### DES-064 PricingTable

- Phase: 3
- Size: M
- Model: standard
- Provides: component:PricingTable
- Depends on: DES-012, DES-031, DES-037, DES-039
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/PricingTable/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/PricingTable/`, `site/src/VirtualEconomyIndex.Web/Styles/components/pricing-table.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PricingTable.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PricingTableFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/PricingTable/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/pricing-table/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` section 4.8 (PricingTable); `docs/02-product-specification.md` section 3 (row "Pricing `/pricing/`"); decisions MON-1, MON-2, SEO-4

**Goal.** The plan cards, feature comparison and questions of the pricing page.

**Steps.**
1. Types: `BillingPeriod` (`Monthly`, `Annual`), `PricingCurrency` (`Euro`, `UnitedStatesDollar`), `PricingPlan(string Name, decimal Price, string Description, IReadOnlyList<string> Features, string ActionText, string ActionUrl, bool Highlighted, bool MostPopular)`, `PricingFeatureRow(string Feature, IReadOnlyList<string?> Values)` (`"true"` = included, `null` = not included, other text is printed), `PricingQuestion(string Question, IHtmlContent Answer)`. Parameters `Plans*`, `Billing`, `Currency`, plus the binding additions `FeatureRows*` and `Questions*`. Prices are parameters: no amount is typed into the view or resources.
2. Markup: `<vc:tabs>` for the billing choice (`/pricing/` and `?billing=annual`); `<ul class="pricing-table__plans">` of `<article class="pricing-table__plan">` cards (name as `h2`, price in display size with "per month" or "per year", description, Primary button on the highlighted plan and Secondary on the others, five features with `check` icons, the "Most popular" `<vc:badge>` only when `MostPopular`); the comparison `<vc:data-table>` (check icon with hidden "Included", `—` with hidden "Not included", or the value); questions as `<details>`.
3. `pricing-table.css`: three cards in a row from 64 rem, stacked below; the highlighted card with a 2 px accent border.
4. Cases: `monthly-euro`, `annual-dollar`, `most-popular`, `mobile-stacked`, `question-open`.

**Acceptance.**
- [ ] The page fragment emits no `FAQPage` markup and no advertising slot.
- [ ] At most one Primary button is rendered.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/pricing-table/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Checkout and plan data (workstream MON).

### DES-065 PortfolioTable

- Phase: 2
- Size: M
- Model: standard
- Provides: component:PortfolioTable
- Depends on: DES-012, DES-028, DES-032, DES-039, DES-063
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/PortfolioTable/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/PortfolioTable/`, `site/src/VirtualEconomyIndex.Web/Styles/components/portfolio-table.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_PortfolioTable.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/PortfolioTableFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/PortfolioTable/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/portfolio-table/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.3 (PortfolioTable), 5.6 and 12.3; decisions MON-1, MON-2

**Goal.** The holdings table of a portfolio, which becomes cards on mobile.

**Steps.**
1. Records `PortfolioHolding(string Name, string Url, string? ImageKey, int Quantity, decimal? CostBasis, decimal? CurrentValue, decimal? ProfitAmount, decimal? ProfitPercent, decimal? ChangeSevenDaysPercent, decimal? SharePercent)` and `PortfolioTotals(decimal? CostBasis, decimal? CurrentValue, decimal? ProfitAmount, decimal? ProfitPercent)`. Parameters per section 4.3, plus `ExportUrl*` and `ImportUrl*`.
2. A `<vc:data-table>` with the seven columns of section 4.3 and the totals as `Footer`; profit cells print `FormatSignedAmount` and the percentage with arrow icon and the gain or loss modifier; share through `FormatSharePercent`. The table is wrapped in `<div class="portfolio-table portfolio-table--cards">`.
3. Under the table: when `CanExport`, `<a button-variant="Secondary" button-icon="download" href="{ExportUrl}">Export CSV</a>`; otherwise `<vc:upgrade-prompt variant="Inline">`. No holdings: `<vc:empty-state>` "No items yet" with the action "Import Steam inventory".
4. `portfolio-table.css`: below 48 rem each row is a two-line card built with CSS grid on the row (`display: grid` on `tr`, header row visually hidden, not `display: none`); cell labels come from `data-label` attributes printed by this component's cell templates.
5. Cases: `default`, `loss-row`, `totals`, `cannot-export`, `empty`, `mobile-cards`; profit cases carry `data-style-guide-palette="change"`.

**Acceptance.**
- [ ] Totals are in `<tfoot>` in weight 600; profit and loss always carry sign and arrow.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/portfolio-table/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Portfolio data and the export endpoint (workstream ACC).

### DES-066 Toast

- Phase: 2
- Size: S
- Model: standard
- Provides: component:Toast
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/toast.js`, `site/src/VirtualEconomyIndex.Web/Styles/components/toast.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_Toast.cshtml`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/Toast/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/toast/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions" (C3, C4, C5, C7, C8); `docs/09-interface-design-system.md` sections 4.9 (Toast), 3.4 (`#toast-region`), 2.5 and 8 (motion row)

**Goal.** A script module shows one short confirmation at a time in the live region of the layout.

**Steps.**
1. `toast.js` (1024 bytes) exports `showToast(text, options)` with `options.actionText` and `options.onAction`. It creates `<div class="toast">text <button type="button" class="toast__action">…</button></div>` with `textContent` (never `innerHTML`) inside `#toast-region`, replaces a visible toast, removes it after 5 seconds, pauses the timer while hovered or focused, and does nothing when the region is absent. It also shows a toast for an element `[data-enhance="toast"][data-toast-text]` present at load (used by the style guide and by redirects).
2. `toast.css`: `#toast-region` fixed, bottom centre below 48 rem (16 px above the bottom, plus 66 px when `body:has(.advertising-slot--anchor)`), bottom right from 48 rem, `--layer-toast`; the toast on `--color-overlay` with `--shadow-overlay`, radius medium, padding 12 by 16, enter by opacity in `--duration-base`. This file is the one place that styles `#toast-region`.
3. Cases: `text-only`, `with-undo`, `long-text` (static markup of a toast inside a stage). Behaviour tests: appears, is announced in the `role="status"` region, disappears after 5 seconds (Playwright clock), pauses on focus, the action calls back, a second toast replaces the first.

**Acceptance.**
- [ ] Errors are never shown as toasts: the module has no error variant.
- [ ] The toast region is not edited in `_Layout.cshtml`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Notice shown after a redirect without JavaScript (`DES-034`, placed by page tasks).

### DES-067 SignInDialog

- Phase: 2
- Size: M
- Model: standard
- Provides: component:SignInDialog
- Depends on: DES-012, DES-056
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_SignInDialog.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/SignInDialog/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Shared/_SignInDialog.resx`, `site/src/VirtualEconomyIndex.Web/Styles/components/sign-in-dialog.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/dialog.js`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/BodyEnd/_SignInDialogScript.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_SignInDialog.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/SignInDialogFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/SignInDialog/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/sign-in-dialog/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/SignInDialog/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.9 (SignInDialog), 8 (focus, forms rows) and 12.3; `docs/06-architecture.md` sections 3.1 rule 6 and 3.6; decisions TECH-11, HOST-2

**Goal.** The sign-in panel, shown as a page under `/account/sign-in/` and, with JavaScript, as a native dialog fetched on demand.

**Steps.**
1. `Pages/Shared/_SignInDialog.cshtml` (model `SignInDialogModel(string ReturnPath, bool GoogleEnabled, string SteamActionUrl, string EmailActionUrl, IHtmlContent FormFields)` in `Components/SignInDialog/`): `<dialog class="dialog sign-in-dialog" aria-labelledby="sign-in-title" open>` with the contents and tab order of section 4.9. The Steam and email forms use `method="post"` and are valid only under `/account/`; `FormFields` carries the anti-forgery field from the account page and is printed inside both forms. The email field is `<vc:form-field type="Email">`.
2. Public pages contain no dialog and no POST form: `dialog.js` (1536 bytes) intercepts clicks on `[data-sign-in-link]`, fetches `/account/sign-in/?return={path}`, takes the `dialog.sign-in-dialog` element from the response, appends it to `body` without `open`, calls `showModal()`, closes on Escape, the close button and a backdrop click, removes it and returns focus to the trigger. Any failure follows the link. The script is required by this task through `Pages/Shared/BodyEnd/_SignInDialogScript.cshtml` (one line).
3. `sign-in-dialog.css`: width `--container-form`, padding 24, radius medium, backdrop `rgb(0 0 0 / 0.6)`, `--layer-dialog`; full height and width below 40 rem; the "or" divider.
4. Cases: `default`, `with-google`, `email-error`, `mobile-full-height`. Behaviour tests with the fetch fulfilled by a route: open, focus order, Escape, focus return, failure follows the link; JavaScript off navigates.

**Acceptance.**
- [ ] No public page HTML contains a `<form method="post">`.
- [ ] The close button is the first tab stop after the title.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/sign-in-dialog/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `/account/sign-in/` page, the sign-in handlers and the caption numbers (workstream ACC).

### DES-068 WatchButton

- Phase: 2
- Size: M
- Model: standard
- Provides: component:WatchButton
- Depends on: DES-012, DES-066
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/WatchButton/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/WatchButton/`, `site/src/VirtualEconomyIndex.Web/Styles/components/watch-button.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/watch-button.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_WatchButton.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/WatchButtonFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/WatchButton/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/watch-button/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/WatchButton/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.9 (WatchButton), 12.2 and 12.3; `docs/06-architecture.md` sections 3.1 rule 6, 3.6 and 3.8 (anti-forgery); decision HOST-2

**Goal.** The Watch control: a link on public pages, a POST form under `/account/`, upgraded to an in-place toggle.

**Steps.**
1. Parameters per section 4.9 (`Size` is `ButtonSize`), plus the binding addition `RenderForm: bool = false`.
2. Markup. `RenderForm` false (public pages; `Watching` is ignored and treated as false): `<a class="watch-button" button-variant="Secondary" button-icon="star" href="/account/watchlist/add/?item={ItemIdentifier}" data-enhance="watch-button" data-item-identifier aria-pressed="false">` with both labels in spans ("Watch", "Watching"; CSS shows one by `aria-pressed`). `RenderForm` true: the form of section 4.9 with a real `<button>` and the `star-filled` icon when watching.
3. `watch-button.js` (1536 bytes): fetch `/account/state.json` once (shared promise on `window`, so it tolerates `account-state.js` doing the same); when signed in, set `aria-pressed` from `watchedVariantIdentifiers` and add `role="button"`; on click post to `/account/watchlist/toggle/` with the header `RequestVerificationToken`, flip optimistically, call `showToast` ("Added to watchlist." with Undo), and on failure revert and show `<span class="watch-button__error" role="alert">`. Signed out or any failure before the click: the link works as rendered.
4. `watch-button.css`: label width fixed to the longer label (both spans in one grid cell, the inactive one `visibility: hidden`).
5. Cases: `not-watching`, `watching`, `small`, `error`. Behaviour tests with routes for the state and toggle requests: mark on load, toggle, undo, failure, signed out, JavaScript off.

**Acceptance.**
- [ ] The public rendering contains no form and no token, and is identical for every visitor.
- [ ] The button width is the same in both states.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/watch-button/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The watchlist pages and endpoints (workstream ACC, `feature:watchlist`).

### DES-069 AlertForm

- Phase: 2
- Size: M
- Model: standard
- Provides: component:AlertForm
- Depends on: DES-028, DES-040, DES-056, DES-057, DES-058, DES-063
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/AlertForm/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/AlertForm/`, `site/src/VirtualEconomyIndex.Web/Styles/components/alert-form.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/alert-form.js`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_AlertForm.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/AlertFormFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/AlertForm/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/alert-form/`, `site/tests/VirtualEconomyIndex.EndToEnd/Components/AlertForm/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.9 (AlertForm), 8 (forms row) and 12.3 (quota); `docs/02-product-specification.md` section 6.3; decision MON-1

**Goal.** The form that creates or edits a price alert (rendered only under `/account/`).

**Steps.**
1. Records `AlertFormItem(string Name, string? ImageKey, decimal? CurrentPrice)`, `AlertModel` (condition, threshold, window, channels) and `AlertQuota(int Used, int Limit)`. Parameters per section 4.9, plus the binding additions `Quota*`, `ActionUrl*`, `AvailableChannels*: IReadOnlyList<AlertChannelChoice>` (name, label, connected) and `FormFields: IHtmlContent?` (the anti-forgery field from the page).
2. Markup: `<form class="alert-form" method="post" data-enhance="alert-form">`; the read-only item summary (`<item-image size="64">`, name, `<vc:price-display>`); fields in the order of section 4.9 using `<vc:select>`, `<vc:form-field type="Number">` (suffix "$" or "%"), `<vc:select>` for the window inside `<div data-alert-window>`, a `<fieldset>` of `<vc:checkbox>` for channels; the quota line "{0} of {1} alerts used"; then the Primary "Create alert" (or "Save alert" when editing). At the limit and not editing, the button is replaced by `<vc:upgrade-prompt variant="Panel">`.
3. `alert-form.js` (1536 bytes): show the window field only for the percentage condition and switch the suffix. `alert-form.css`: width `--container-form`, 16 px between fields.
4. Cases: `create`, `edit`, `percentage-condition`, `at-limit`, `with-errors`. Behaviour tests: the window field toggles; JavaScript off shows it always.

**Acceptance.**
- [ ] Numbers in the quota line are placeholders filled from `Quota`.
- [ ] Every field has a visible label and errors are tied to their fields.
- [ ] Conventions C4 to C8 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/alert-form/` is clean; the behaviour tests pass with JavaScript on and off.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Saving alerts and channel connection (workstream ACC).

### DES-070 ConsentBanner container

- Phase: 2
- Size: S
- Model: fast
- Provides: component:ConsentBannerContainer
- Depends on: DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_ConsentBannerContainer.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/ConsentBannerContainer/`, `site/src/VirtualEconomyIndex.Web/Styles/components/consent-banner-container.css`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ConsentBannerContainer.cshtml`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Fixtures/ConsentBannerContainerFixtures.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ConsentBannerContainer/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/consent-banner-container/`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions"; `docs/09-interface-design-system.md` sections 4.9 (ConsentBanner container), 3.4, 2.5 and 7 (layout shift rule 4); decision MON-6

**State on 2026-12-22.** The container exists and shows the cookie choice of the site itself (MON-044). Missing: the place for a consent platform, the style guide entry and the baseline images.

**Goal.** The fixed, empty container into which the consent platform renders, sized so it never shifts or dominates the page.

**Steps.**
1. Replace the placeholder `Pages/Shared/_ConsentBannerContainer.cshtml` with `<div id="consent-banner" class="consent-banner-container"></div>` (no text, no model).
2. `consent-banner-container.css`: fixed to the bottom, full width, `--layer-consent`, `max-height: 40vh`, `overflow: auto`, `--color-overlay` background, 14 px text (as `rem`); `:empty` gives `display: none`, so the empty container has zero height; token custom properties `--consent-banner-*` (accept and reject as two Secondary buttons of equal size, settings as Tertiary) documented in a comment for the platform theme.
3. Style guide entry: cases `empty` and `with-sample-banner` (static sample markup with two equal Secondary buttons and one Tertiary). The fixture file is not needed; do not create it.

**Acceptance.**
- [ ] With no platform installed the container takes no space and paints nothing.
- [ ] The sample banner overlays content and is at most 40 percent of the viewport height at width 375.
- [ ] Conventions C5 to C7 are met: the style guide entry shows every listed case, the markup tests pass, the baselines are committed and the axe scan of `/style-guide/consent-banner-container/` is clean.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Installing and theming the consent platform (workstream MON, `owner:consent-platform`).

### DES-071 Error pages

- Phase: 1
- Size: M
- Model: standard
- Provides: component:ErrorPages
- Depends on: DES-012, DES-019, DES-025
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Errors/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Errors/`, `site/src/VirtualEconomyIndex.Web/Styles/components/error-page.css`, `site/src/VirtualEconomyIndex.Web/wwwroot/errors/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ErrorPages/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/error-page/`, `site/src/VirtualEconomyIndex.Web/Pages/StyleGuide/Examples/_ErrorPage.cshtml`
- Read first: `docs/tasks/DES-design-system.md` section "Component task conventions" (C2, C3, C5, C7); `docs/09-interface-design-system.md` sections 4.10 (Error pages) and 12.3; `docs/06-architecture.md` sections 3.1 (folder `Errors/`), 3.3 (last paragraph) and 3.7 (errors); decision MON-4

**Goal.** The 404 and 500 pages, plus a static 500 file for when the application cannot answer.

**Steps.**
1. `Pages/Errors/NotFound.cshtml` (`@page "/errors/404/"`): full layout, `ViewData["RobotsDirective"] = "noindex, follow"`, `ViewData["HideAdvertising"] = true`; `h1` "Page not found", the sentence of section 4.10, `<vc:search-box identifier="error-search-input" />`, links to `/`, `/cs2/` and `/cs2/tools/`.
2. `Pages/Errors/ServerError.cshtml` (`@page "/errors/{statusCode:int}/"`; the literal 404 route wins): `h1` "Something went wrong", the sentence of section 4.10, `<a button-variant="Secondary" href="">Reload page</a>` and the request identifier (`Activity.Current?.Id ?? HttpContext.TraceIdentifier`) in caption text. Both pages keep the response status code set by the re-execute middleware and contain a shared partial `_ErrorPageBody.cshtml` in the same folder that the style guide example also renders.
3. `wwwroot/errors/500.html`: static, self-contained, no script, no external request; the same text without header navigation; its CSS inlined in a `<style>` element using literal dark-theme values (the one file exempt from the token rule; it is served by IIS when the application cannot answer, for example while `app_offline.htm` is in place during a publish or after a failed start, outside the content security policy of the application). Record in the completion note that workstream OPS must point the error handling of the published `web.config` (and the `app_offline.htm` of the publish workflow) at it.
4. `error-page.css`: centred column in prose width, 48 px top padding.
5. Tests `ErrorPagesTests.cs`: an unknown URL answers 404 with the page body and one `h1`; `/errors/500/` answers with the text and an identifier; both carry `noindex`; neither renders an advertising slot; `500.html` contains no `http` reference. Cases: `not-found`, `server-error`.

**Acceptance.**
- [ ] The 404 page offers search and the three links; the 500 text states that the error was logged and what to do.
- [ ] Status codes are preserved (404 stays 404).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Registering `UseStatusCodePagesWithReExecute` and `UseExceptionHandler` (the host, workstream FND); the maintenance page.

### DES-072 Share card layout

- Phase: 1
- Size: M
- Model: standard
- Provides: component:ShareCard
- Depends on: DES-004, DES-007, DES-044
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/ShareCard/`, `site/src/VirtualEconomyIndex.Web/Resources/Components/ShareCard/`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/ShareCard/`
- Read first: `docs/09-interface-design-system.md` sections 4.11, 1.3, 5.1 to 5.4 and 5.6; `docs/06-architecture.md` sections 2.3 and 3.7

**Goal.** A pure renderer produces the 1200 by 630 share card as one self-contained SVG document for the three card kinds; turning it into PNG is a separate concern.

**Steps.**
1. Types in `Components/ShareCard/`: `ShareCardKind` (`Item`, `Index`, `InventoryValue`), `ShareCardModel(ShareCardKind Kind, string Title, decimal Value, decimal? ChangePercent, string ChangeWindow, IReadOnlyList<decimal> DailyCloses, DateTimeOffset Date, string SourceNote, int? ItemCount = null)`.
2. `IShareCardSvgRenderer.cs` with `string Render(ShareCardModel model)` and `ShareCardSvgRenderer.cs`: an `<svg width="1200" height="630" viewBox="0 0 1200 630">` with every region of the table in section 4.11 at the stated position, size and literal colour (the card is always dark; this folder is exempt from the token rule because the output is not CSS). Value: `FormatPrice` (compact from 100,000) for `Item` and `InventoryValue`, `FormatIndexValue` for `Index`. Change: triangle path, signed percentage and window; gain `#16c784`, loss `#ff5f70`, neutral `#b1bac4`. Chart: line and 12 percent area from the last 30 closes scaled into the chart region. Title: at most two lines of 30 characters, broken at spaces, the second ending in an ellipsis when cut. The image region stays empty for `Item`; `InventoryValue` prints "{n} items" there and the fixed title from resources; no account name is accepted by the model.
3. Text uses `font-family="Inter"` with weight attributes; the logo is inlined as paths from `wwwroot/images/logo-full.svg` (embedded resource copy `Components/ShareCard/logo-full.svg`). All text is XML-escaped.
4. `ShareCardModule.cs` registers the renderer as a singleton.
5. Tests `ShareCardSvgRendererTests.cs`: well-formed XML; the coordinates of each region; escaping of `<` and `&` in the title; two-line break and ellipsis; each kind; fewer than two closes omits the chart; deterministic output (compare with three committed `.svg` fixtures).

**Acceptance.**
- [ ] The output references no external resource (no `href` to a URL, no `<image>`).
- [ ] No Steam identifier or account name can appear: the model has no such field.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rasterising to PNG, caching and the `og:image` route: the architecture document does not yet name the rasteriser, so that work needs its own task once it does (report this under "Follow-up needed"); `og:image` tags (workstream SEO).

### DES-073 Accessibility audit

- Phase: 1
- Size: L
- Model: senior
- Provides: none
- Depends on: DES-028, DES-026, DES-027, DES-029, DES-030, DES-031, DES-032, DES-033, DES-034, DES-035, DES-036, DES-037, DES-038, DES-039, DES-040, DES-041, DES-042, DES-043, DES-045, DES-046, DES-048, DES-049, DES-050, DES-051, DES-052, DES-053, DES-054, DES-055, DES-056, DES-057, DES-058, DES-059, DES-061, DES-060, DES-062, DES-071
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Accessibility/`, `docs/tasks/done/DES-073-findings.md`
- Read first: `docs/09-interface-design-system.md` sections 8 (every row), 4.0, 2.2 and 10; decision TECH-8

**Goal.** Every phase 0 and phase 1 component is checked against the whole accessibility checklist, with tests for what a machine can check and a findings list for the rest.

**Steps.**
1. Add to `site/tests/VirtualEconomyIndex.EndToEnd/Accessibility/`, one class per file, each running over every style guide page in both themes: `KeyboardOrderTests` (Tab reaches every interactive element in document order and never gets trapped; the skip link is first on `/style-guide/layout/`), `FocusVisibilityTests` (the focused element has a 2 px outline and is not covered by the sticky header or the anchor slot), `TargetSizeTests` (every link, button and form control is at least 24 by 24 CSS px; at width 375 header buttons, pagination and form controls are at least 44 by 44), `ReflowTests` (no horizontal page scroll at 320 px outside `data-table__scroll`; no clipped text with the text-spacing overrides of criterion 1.4.12), `ZoomTests` (200 percent zoom at width 1280), `ChangePaletteTests` (gain and loss cases still show arrow and sign under `change-palette=blue-orange`), `StructureTests` (one `main`, labelled `nav` elements, `lang`, heading levels on `/style-guide/layout/`).
2. Go through each row of section 8 by hand for every component, with a screen reader for the header, drawer, search suggestions, data table, chart and form field. Write `docs/tasks/done/DES-073-findings.md`: one table row per finding (component, checklist row, what is wrong, severity, owning task).
3. Fix nothing outside the owned paths. Every finding becomes a suggested follow-up task in the completion note: a fix in one component names that component's files; a fix in `Styles/tokens/`, `Styles/base/` or `Styles/layout/` is one serial task that also updates the affected baselines.

**Acceptance.**
- [ ] The seven new test classes pass, or each failure is listed as a finding with an owning task and the test is marked with `Skip` naming that finding.
- [ ] The findings file exists and covers every row of section 8.
- [ ] The existing axe scan still reports no violation.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Editing component, token, base or layout files; phase 2 and 3 components (their own axe scans cover them; a second audit is a follow-up); the `/legal/accessibility/` statement (workstream CNT).

### DES-074 Performance budget check

- Phase: 1
- Size: M
- Model: senior
- Provides: none
- Depends on: DES-051, DES-054, DES-059, DES-071
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Web.Tests/Budgets/`, `site/tests/VirtualEconomyIndex.EndToEnd/Budgets/`, `site/src/VirtualEconomyIndex.Web/Styles/build/DesignSystem.targets`
- Read first: `docs/09-interface-design-system.md` section 7 (budget table, script list, per-page checklist); `docs/06-architecture.md` sections 9.4 and 12; decisions TECH-6, TECH-7

**Goal.** The size limits of section 7 are enforced by tests that run in continuous integration with every `dotnet test`, so a pull request that breaks a budget fails.

**Steps.**
1. `site/tests/VirtualEconomyIndex.Web.Tests/Budgets/BudgetLimits.cs`: constants in bytes (1 KB = 1024, gzip at `CompressionLevel.SmallestSize`): style sheet 30,720; scripts on every page 12,288 in total; scripts per page including the chart library 102,400; font 51,200; head script 399; icon sprite 20,480.
2. `AssetBudgetTests.cs` (same folder): the built `wwwroot/styles/site.css`; the sum of `currency.js`, `relative-time.js`, `header-menu.js`, `menu.js`, `theme-switch.js`, `search-box.js` and the head script (the set that may load before interaction; `account-state.js` is added to the sum when the file exists); the sum of every file under `wwwroot/scripts/` plus the vendored chart module; the font; the sprite. Each failure message names the file, its size and the limit. Keep `ScriptBudgetTests` unchanged.
3. `site/tests/VirtualEconomyIndex.EndToEnd/Budgets/PageWeightTests.cs` (`[Trait("Category", "EndToEnd")]`, `StyleGuideSiteFixture`): load `/style-guide/layout/?advertising=house` at widths 375 and 1280 and assert from the recorded responses: one style sheet request; no request to another host; compressed script transferred before any interaction at most 12,288 bytes; no `<script>` in `<head>` other than the inline one; cumulative layout shift at most 0.05 (read through `PerformanceObserver` with `layout-shift` entries, also after a simulated late fill that inserts a 300 by 250 element into a slot's creative box).
4. In `Styles/build/DesignSystem.targets` make sure `CheckStyleSheetBudget` runs in Release and Debug builds (it must not be conditioned on configuration).
5. Record the measured sizes in the completion note as a table, and state that no workflow file needs a change because the pull-request workflow already runs both test projects (if it does not run the EndToEnd project, report it as a follow-up for workstream OPS; do not edit `.github/workflows/`).

**Acceptance.**
- [ ] Adding 20 KB of comments to a script, or 40 KB of rules to a component CSS file, makes `dotnet build` or `dotnet test` fail with a message naming the budget (try both, then revert).
- [ ] All budget tests pass on the current tree.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** HTML document size and Largest Contentful Paint of real pages (page tasks, per-page checklist of section 7); field data.

### DES-075 Search head tag in the layout

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-025, seo:head-meta
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Layout.cshtml`, `site/src/VirtualEconomyIndex.Web/Components/Layout/`, `site/tests/VirtualEconomyIndex.Web.Tests/Layout/`
- Read first: `docs/06-architecture.md` section 3.1 rule 3; `docs/tasks/SEO-search-plumbing.md` task `SEO-002` (the `<seo-head />` tag helper); `docs/tasks/DES-design-system.md` task `DES-008` step 3

**Goal.** The layout prints the head through the `<seo-head />` tag of workstream SEO, so titles, canonical links, robots directives and structured data come from `PageMetadata`.

**Steps.**
1. In `_Layout.cshtml` replace the call that prints the output of `IPageHeadRenderer` with `<seo-head />`, at the same position. Change nothing else.
2. Delete `IPageHeadRenderer.cs` and `DefaultPageHeadRenderer.cs` from `Components/Layout/` and their registration in `LayoutServiceCollectionExtensions.cs`. Keep `LayoutViewDataKeys`: `RobotsDirective` and `Title` stay in use by the style guide and error pages only if the search tag reads them; if it does not, list those pages in the completion note as needing `PageMetadata` (follow-up for workstream SEO) and leave their code unchanged.
3. Update `LayoutRenderingTests.cs`: a page whose model is a `PublicPageModel` renders exactly one `<title>`, one canonical link and one robots meta, all after the inline head script and the style sheet link stays present; a page without such a model renders `noindex, nofollow`.
4. Update the `layout` baselines only if an image changed (it should not).

**Acceptance.**
- [ ] `_Layout.cshtml` contains `<seo-head />` once and no reference to `IPageHeadRenderer` remains in the solution.
- [ ] The inline head script is still the first element after the character set declaration.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any file under `Seo/`.

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### DES-076 Showroom look: stage, graph on the stage and choice controls

- Phase: 1
- Size: L
- Model: standard
- Provides: component:Stage, component:StageGraph, component:ChoiceControl, component:PictureNavigation, component:SentenceMenu, component:ItemGraphTile, component:ShareBars
- Depends on: DES-004, DES-007, DES-044
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Stage/`, `site/src/VirtualEconomyIndex.Web/Components/StageGraph/`, `site/src/VirtualEconomyIndex.Web/Components/ChoiceControl/`, `site/src/VirtualEconomyIndex.Web/Components/PictureNavigation/`, `site/src/VirtualEconomyIndex.Web/Components/SentenceMenu/`, `site/src/VirtualEconomyIndex.Web/Components/ItemGraphTile/`, `site/src/VirtualEconomyIndex.Web/Components/ShareBars/`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/stage-graph.js`, `site/src/VirtualEconomyIndex.Web/wwwroot/scripts/count-up.js`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Stage/`
- Read first: `docs/01-decisions.md` TECH-15; `docs/09-interface-design-system.md` section 7

**Goal.** Added 2026-12-22 (project manager), after it was built. Every page opens with one subject on a coloured stage: its picture, one large number and its graph. The choices are large and read like a sentence.

**Steps.**
1. The stage and its graph, drawn on the server; a script reads out the day under the pointer.
2. The controls to choose with pictures, buttons and a sentence.
3. Tiles with a graph and bars for shares.

**Acceptance.**
- [ ] Every component has a case in the style guide.
- [ ] Every page works without JavaScript and keeps to the budgets.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Baseline images (DES-080).

### DES-077 A background colour that fits each picture

- Phase: 1
- Size: S
- Model: standard
- Provides: component:ItemTint, contract:IItemPictureColour
- Depends on: DES-076, contract:IItemImageUrlProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/Images/ItemPictureColour.cs`, `site/src/VirtualEconomyIndex.Web/Features/Images/item-picture-colours.txt`, `site/src/VirtualEconomyIndex.Web/Components/ItemTint/`, `infrastructure/item_picture_colours.py`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/Images/ItemPictureColourTests.cs`
- Read first: `docs/01-decisions.md` TECH-15

**Goal.** Added 2026-12-22 (project manager), after it was built. The stage and the cards take a soft colour from the picture of the item.

**Steps.**
1. A script works out one of twelve hues per picture and writes them to a file.
2. The site reads the file at start; a picture without a line stays neutral.

**Acceptance.**
- [ ] An unknown picture is neutral and never an error.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** A colour for games without pictures.

### DES-078 Very cheap prices on graphs

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-076, component:PriceChart
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/Stage/StageNumberFormat.cs`, `site/src/VirtualEconomyIndex.Web/Components/ChartRendering/SvgChartRenderer.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/Stage/StageNumberFormatTests.cs`
- Read first: `docs/09-interface-design-system.md` (charts); note of DES-076

**Goal.** Added 2026-12-22 (project manager). The graph of an item that costs less than a cent shows its price, not "$0.00". `StageNumberFormat` and `stage-graph.js` write two decimals and the values in the page are cut to four; the price line of the same page is right.

**Steps.**
1. Give the graph the same rule for small amounts as the price line, on the server and in `stage-graph.js`.
2. Keep enough digits in the values the script reads (`StageGraphViewComponent`).
3. Check the axis: neighbouring labels are never the same text.

**Acceptance.**
- [ ] A series between $0.002 and $0.009 shows different labels and no "$0.00", with and without JavaScript.
- [ ] A series above one dollar looks as before.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Amounts in the money of a game.

### DES-079 Specification of the item card and the share card

- Phase: 1
- Size: S
- Model: standard
- Provides: none
- Depends on: DES-072, DES-076
- Locks: none
- Owned paths: `docs/09-interface-design-system.md`
- Read first: `docs/01-decisions.md` TECH-15; notes of DES-072, DES-076 and DES-077

**Goal.** Added 2026-12-22 (project manager). `docs/09-interface-design-system.md` still describes the look before TECH-15. Section 4.4 has the old item card (208 pixels high, a rarity edge, six columns) and section 4.11 the old dark share card.

**Steps.**
1. Rewrite the item card and the item grid in section 4.4 from the component as built.
2. Rewrite the share card in section 4.11.
3. Add the components of DES-076 and `ItemTint` in the same form.

**Acceptance.**
- [ ] Sections 4.4 and 4.11 match the code; every component of DES-076 has a paragraph.
- [ ] `python3 docs/tasks/tools/task_index.py check` reports 0 problems.

**Out of scope.** Changing any component.

### DES-080 Baseline images for the new look

- Phase: 1
- Size: M
- Model: standard
- Provides: none
- Depends on: DES-076, component:ShareCard, component:SearchResults
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/stage/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/stage-graph/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/choice-control/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/picture-navigation/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/sentence-menu/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/item-graph-tile/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/share-bars/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/search-results/`, `site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/share-card/`
- Read first: `docs/09-interface-design-system.md`; `infrastructure/update-visual-baselines.sh`

**Goal.** Added 2026-12-22 (project manager). A change of the look is seen before it is published. The components of DES-076 and the search results have no baseline image, and the images of older components show the look before TECH-15.

**Steps.**
1. Give the graph of the stage a case in the style guide; it has none yet. Make every baseline again with the script and look through all of them. The images of older components change in the same run; the pull request names them as an exception to the owned paths.
2. Correct what the accessibility scan reports.

**Acceptance.**
- [ ] Every component in the style guide has a current image in light and dark.
- [ ] The visual and accessibility tests pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** New components. The images of `item-card` and `item-grid` belong to DES-041 and DES-042.
