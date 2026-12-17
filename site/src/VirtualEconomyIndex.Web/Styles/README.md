# Styles

The Web project builds one style sheet, `wwwroot/styles/site.css`, from `site.css` in this folder with the
Tailwind CSS 4 standalone binary (decision TECH-5; design document section 9).

```
site.css                     entry file: imports only, in a fixed order
tokens/                      design tokens: tokens.css, theme-light.css, change-palette.css, rarity-{game}.css
base/                        reset, typography, accessibility, numeric, prose
layout/                      page, site header, site footer, advertising slot
components/{kebab-name}.css  exactly one file per component
build/DesignSystem.targets   build steps around the Tailwind run
```

Generated, never committed: `components/index.generated.css` (one `@import` per component file, sorted by name)
and `tokens/theme-light-system.generated.css` (the light block repeated for `[data-theme="system"]`).

**One component, one CSS file, no shared file edited.** A component task adds `components/{kebab-name}.css`
and nothing else here; the index is generated. Token, base, layout and `site.css` changes are serial DES tasks.
CSS outside `tokens/` uses `var(--token)` only: no hexadecimal colour, no pixel font size, no `@apply`
(`StyleRulesTests`). The build fails when the compressed `site.css` exceeds `StyleSheetBudgetBytes` (30720).

Build commands, from the repository root:

```
dotnet build site/src/VirtualEconomyIndex.Web
dotnet test site/tests/VirtualEconomyIndex.Web.Tests --filter "FullyQualifiedName~Styles"
```
