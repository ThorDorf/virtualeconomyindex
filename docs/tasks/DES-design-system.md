# DES Design system

## Purpose

This file holds every task of workstream DES: the styles, the shared layout, the reusable components and the static assets of `site/src/VirtualEconomyIndex.Web`. The specification is `docs/09-interface-design-system.md` (called "the design document" below) and `docs/06-architecture.md` sections 2.3, 3.1, 3.6 and 3.7 (called "the architecture document"). Binding decisions are in `docs/01-decisions.md`.

The work has three parts:

1. A foundation chain, `DES-001` to `DES-025`, mostly serial. It ends with `milestone:design-foundation`.
2. One task per component of section 4 of the design document, `DES-026` to `DES-070`. These run in parallel after the foundation (a few wait for another component they use).
3. Closing tasks: error pages, the share card renderer, the accessibility audit and the performance budget check, `DES-071` to `DES-074`.

## Owned paths

All paths are under `site/src/VirtualEconomyIndex.Web/` unless they start with `site/tests/` or `infrastructure/`.

| Path | Use |
|---|---|
| `Styles/` | Tokens, base, layout and one CSS file per component |
| `Pages/Shared/` | Layout, header, footer, layout partials |
| `Pages/StyleGuide/` | Style guide pages, one example file and one fixture file per component |
| `Pages/Errors/` | Error pages |
| `Components/` | View components, tag helpers, formatting, chart rendering |
| `wwwroot/` | Scripts, fonts, images, vendored library |
| `Resources/Shared.resx`, `Resources/Components/`, `Resources/Pages/Shared/`, `Resources/Pages/StyleGuide/`, `Resources/Pages/Errors/` | Interface text |
| `Configuration/Web.StyleGuide.json`, `Configuration/Web.Freshness.json` | Configuration fragments of this workstream |
| `site/tests/VirtualEconomyIndex.Web.Tests/Components/`, `.../Styles/`, `.../StyleGuide/`, `.../Budgets/`, `.../Layout/` | Unit and markup tests |
| `site/tests/VirtualEconomyIndex.EndToEnd/Visual/`, `.../Components/`, `.../Accessibility/` | Screenshot, behaviour and accessibility tests |
| `infrastructure/update-visual-baselines.sh` | Baseline script (one file, created by `DES-011` under the `infrastructure` lock) |

Three choices in this file go beyond the design document and are binding for DES tasks:

- Baselines are stored in one folder per component, `Visual/Baselines/{kebab-name}/{case}.{theme}.{width}.png`, so each component task owns a folder.
- The design document's "tokens: yes" serialisation is expressed through `Depends on`: only foundation tasks and `DES-073` edit `Styles/tokens/`, `Styles/base/`, `Styles/layout/`, `Styles/site.css`, the icon sprite or `Pages/Shared/_Layout.cshtml`.
- Public HTML is identical for every visitor (decision HOST-2). The server always writes `data-theme="dark"`; the head script applies the visitor's choice. Cookie names are `theme`, `change-palette` and `currency`.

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
| DES-015 | Preference endpoints | 0 | none |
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
| DES-026 | PriceDisplay | 1 | component:PriceDisplay |
| DES-027 | RelativeTime | 1 | component:RelativeTime |
| DES-028 | FreshnessBadge | 1 | component:FreshnessBadge |
| DES-029 | StatisticTile | 1 | component:StatisticTile |
| DES-030 | RarityBadge | 1 | component:RarityBadge |
| DES-031 | Badge | 1 | component:Badge |
| DES-032 | EmptyState | 1 | component:EmptyState |
| DES-033 | Skeleton | 1 | component:Skeleton |
| DES-034 | Notice | 1 | component:Notice |
| DES-035 | Callout | 1 | component:Callout |
| DES-036 | Tooltip | 1 | component:Tooltip |
| DES-037 | Tabs | 1 | component:Tabs |
| DES-038 | Pagination | 1 | component:Pagination |
| DES-039 | DataTable | 1 | component:DataTable |
| DES-040 | ItemImage | 1 | component:ItemImage |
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
| DES-052 | VariantSelector | 1 | component:VariantSelector |
| DES-053 | MarketplaceComparisonTable | 1 | component:MarketplaceComparisonTable |
| DES-054 | Search suggestions script | 1 | none |
| DES-055 | SearchResults | 1 | component:SearchResults |
| DES-056 | FormField | 1 | component:FormField |
| DES-057 | Select | 1 | component:Select |
| DES-058 | Checkbox | 1 | component:Checkbox |
| DES-059 | CalculatorLayout | 1 | component:CalculatorLayout |
| DES-060 | ArticleLayout | 1 | component:ArticleLayout |
| DES-061 | AuthorBox | 1 | component:AuthorBox |
| DES-062 | GlossaryTermLayout | 1 | component:GlossaryTermLayout |
| DES-063 | UpgradePrompt | 2 | component:UpgradePrompt |
| DES-064 | PricingTable | 3 | component:PricingTable |
| DES-065 | PortfolioTable | 2 | component:PortfolioTable |
| DES-066 | Toast | 2 | component:Toast |
| DES-067 | SignInDialog | 2 | component:SignInDialog |
| DES-068 | WatchButton | 2 | component:WatchButton |
| DES-069 | AlertForm | 2 | component:AlertForm |
| DES-070 | ConsentBanner container | 1 | component:ConsentBannerContainer |
| DES-071 | Error pages | 1 | component:ErrorPages |
| DES-072 | Share card image renderer | 1 | component:ShareCard |
| DES-073 | Accessibility audit | 1 | none |
| DES-074 | Performance budget check | 1 | none |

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
   - Index value: one decimal, separators, no unit. Float value: up to 6 decimals, trailing zeros trimmed to at least 2 (`0.15`, `0.070312`).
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

**Out of scope.** The `<time>` element and its script (`DES-027`); the freshness badge (`DES-028`).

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
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Components/HeadScript/`, `site/src/VirtualEconomyIndex.Web/Components/TagHelpers/ThemeHeadScriptTagHelper.cs`, `site/src/VirtualEconomyIndex.Web/Pages/Shared/_Layout.cshtml`, `site/tests/VirtualEconomyIndex.Web.Tests/Components/HeadScript/`
- Read first: `docs/09-interface-design-system.md` sections 9.5, 2.2 (colour-blind paragraph), 4.6 and 7 (script list); `docs/06-architecture.md` sections 3.6 and 3.7; decision HOST-2

**Goal.** An inline script of under 400 bytes, the first element in `<head>` after the character set, applies the visitor's theme, change palette and currency before first paint on edge-cached HTML.

**Steps.**
1. Create `Components/HeadScript/theme-head.js` (embedded resource, hand-minified, at most 399 bytes, no comments). Behaviour: read `document.cookie`; if cookie `theme` is `light` or `system` set `data-theme` on `document.documentElement` to it (anything else leaves `dark`); if cookie `change-palette` is `blue-orange` set `data-change-palette="blue-orange"`; if cookie `currency` matches three capital letters and is not `USD` set `data-currency` to it. Wrap in `try { } catch { }`.
2. `Components/HeadScript/ThemeHeadScript.cs`: static class that loads the resource once and exposes `string Content` and `string ContentSecurityPolicyHash` (`"sha256-"` plus the Base64 SHA-256 of the exact content). State in its documentation comment that the content security policy owner must add this hash to `script-src`.
3. `Components/TagHelpers/ThemeHeadScriptTagHelper.cs`: `<theme-head-script />` prints `<script>{Content}</script>` unencoded.
4. In `_Layout.cshtml` replace the comment `<!-- head-script -->` with `<theme-head-script />`. Change nothing else.
5. Tests `ThemeHeadScriptTests.cs`: content length under 400 bytes; the hash equals a hash computed in the test; the content contains the three cookie names and no `http`. `ThemeHeadScriptLayoutTests.cs`: in the rendered layout the script is the first `<script>` and is the only script without `src`.

**Acceptance.**
- [ ] The inline script is under 400 bytes and is the only inline and the only render-blocking script of the layout.
- [ ] The server never reads the `theme`, `change-palette` or `currency` cookie when rendering a page (search the Web project: only `Components/Preferences/` writes them, later).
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
1. `Components/StyleGuide/StyleGuideOptions.cs` (`bool Enabled`, section `StyleGuide`), `Configuration/Web.StyleGuide.json` (`{ "StyleGuide": { "Enabled": false } }`), `StyleGuideServiceCollectionExtensions.cs` (`AddStyleGuide`) and `StyleGuideModule.cs`. Development and staging switch it on with the environment variable `StyleGuide__Enabled=true`; note this in the completion note for workstream OPS.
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

