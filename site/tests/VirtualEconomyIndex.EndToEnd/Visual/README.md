# Visual regression tests

`StyleGuideVisualTests` screenshots the `.style-guide-case__stage` of every `data-style-guide-case` on every page below `/style-guide/` and compares it with a committed baseline (design document section 10.2). `StyleGuideAccessibilityTests` (in `../Accessibility/`) runs the axe scan on the same pages. Both use `StyleGuideSiteFixture`, which starts the Web project with the style guide switched on (or uses `VISUAL_TEST_BASE_ADDRESS`).

## Matrix and files

- Widths 375 and 1280 (height 900), themes `dark` and `light` (cookie `theme`); cases marked `data-style-guide-palette="change"` also run at 1280 with `theme=dark` and `change-palette=blue-orange`, theme label `dark-blue-orange`.
- Reduced motion is emulated, animations and transitions are switched off, and the capture waits for `document.fonts.ready`.
- The browser clock is fixed at 16 Dec 2026 14:05 UTC, the style guide's server clock (`StyleGuideSiteFixture.FixedBrowserTime`, `Date.now()` only; timers keep running), so scripts render the same text as the server.
- Baselines: `Baselines/{page-kebab-name}/{case}.{theme}.{width}.png`, where `{case}` is the full `data-style-guide-case` value.
- A failed comparison writes `{case}.{theme}.{width}.actual.png` and `.difference.png` (differing pixels in red) to `site/tests/VirtualEconomyIndex.EndToEnd/TestResults/visual/`.

## Thresholds

A case fails when the image sizes differ, or when more than 0.1 percent of the pixels differ by more than 3 percent in any channel (red, green, blue or alpha). The values are the constants of `ImageComparer`.

## Updating baselines

Baselines are created only by the script, never by hand or by a test run on your own machine, because fonts and anti-aliasing differ between systems. The script runs the tests inside the pinned image `mcr.microsoft.com/playwright/dotnet:v{Microsoft.Playwright version}-noble` and needs Docker:

```bash
infrastructure/update-visual-baselines.sh price-display   # one component: rewrites Baselines/price-display/
infrastructure/update-visual-baselines.sh                 # every component that has cases
```

Look at every new or changed image before committing it. To limit an ordinary run to one page, set `VISUAL_TEST_COMPONENT={kebab-name}`. `UPDATE_VISUAL_BASELINES=true` is set by the script only.

Run the comparison in the same image, as continuous integration must:

```bash
dotnet test site/tests/VirtualEconomyIndex.EndToEnd --filter "FullyQualifiedName~StyleGuide"
```
