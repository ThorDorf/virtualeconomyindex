# 09 Interface design system

Date: 2026-12-16. Binding source: `docs/01-decisions.md` (cited by identifier). Research source: `docs/research/07-interface-and-product.md`. `docs/02-product-specification.md` says which sections and data each page type shows; this document says how every part looks and behaves. "Verify" marks a fact research did not confirm; the first task that depends on it confirms it.

Rule for implementers: build only from the tokens and components here. If a page needs something that is missing, add a component (section 9.4); never write one-off colours, sizes or scripts in a page.

## 1. Principles and identity

### 1.1 Principles (each is a test)

| # | Principle | Test |
|---|---|---|
| 1 | Complete without JavaScript (TECH-2) | With scripts disabled every link, sort, filter, page, chart range, form and calculator works and every number is in the HTML. |
| 2 | Nothing moves after first paint | Cumulative Layout Shift is 0.05 or less on every template; every image, chart, advertising slot and late-filled region has reserved size. |
| 3 | Every number carries source and time (DATA-3) | Each price is within one component of a marketplace name and a `<time>` element. |
| 4 | Change is never colour alone | Every gain or loss shows an arrow, a sign and a colour. A greyscale screenshot stays readable. |
| 5 | Tokens only | Searching component CSS for `#` followed by a hexadecimal colour, or a raw pixel font size, finds nothing outside `Styles/tokens/`. |
| 6 | Numbers align | Every number uses the `numeric` class (tabular figures) and numeric table columns are right-aligned. |
| 7 | One component, one look | A component renders from its view component only; the same markup is not hand-copied into pages. The style guide (section 10) shows every state. |
| 8 | Neutral presentation (POS-2, MON-5) | Affiliate links are labelled at the link; no row, card or button is visually promoted because it pays. |

### 1.2 Brand character

A neutral, trustworthy index that looks and feels like a premium consumer product presenting financial data (TECH-15): calm, precise, generous, closer to Apple's own product pages than to a gaming site or a developer dashboard. Rules that follow:

- Hierarchy first. Each view has one headline, one lead line and at most one primary action; everything else is quieter. Size, weight and white space carry the hierarchy, not colour or boxes.
- Fills, not outlines. Cards and tiles are a surface one step away from the canvas, radius 12 or 18 px, no border, no shadow. Hairline dividers separate rows and footer groups. Buttons are pills.
- The stage leads (TECH-15, 2026-12-22). A page opens with one thing on a flat ground in the main colour of its own picture, from edge to edge: name, one large number, its line, one button. Item cards and tiles use the same colour. Text on a coloured ground is ink; a rise or fall is its sign and arrow. Everything below the stage is quiet: white ground, large headings, hairlines.
- Flat surfaces, no gradients, no glows, no textures, no stock illustration, no game artwork as decoration, no mascots, no emoji. The only images are item renders, marketplace logos and author portraits. The header's translucent backdrop blur is the one material effect.
- One accent colour (blue). Green and red are reserved for gain and loss; amber for warnings; rarity colours appear only in rarity badges and card edges.
- Prose and page furniture are generous (17 px body, large tight headings); data stays dense where it is compared: 14 px table text, 40 px rows, tabular figures.
- Icons: Lucide (ISC licence; Verify), inlined from one server-side SVG sprite (`wwwroot/images/icons.svg`), 16 px or 20 px, stroke 1.5, `currentColor`. No icon font. No emoji in the interface.

### 1.3 Logo and wordmark brief

- Mark: a 32 by 32 unit square with 7 unit corner radius filled with `#0071e3` (the action blue, identical in both themes so the file needs no theme); inside it a three-segment rising line (points 7,22 → 13,15 → 19,19 → 25,9) with stroke 3, round caps and joins, in white. No other detail.
- Wordmark: "Virtual Economy Index" set as live HTML text (never an image, so it takes `--color-ink` in either theme), Inter weight 600, 17 px, letter spacing −0.02em, to the right of a 28 px mark with a 10 px gap. Never abbreviated in the header. The short form "VEI" appears only inside index names (POS-3). `logo-full.svg` is kept only for places outside the page (share cards, press kit).
- Files: `wwwroot/images/logo-mark.svg`, `logo-full.svg` (uses `currentColor` for text). Minimum height 24 px. Clear space equals half the mark height.
- In a game and below 1280 px the header shows the mark alone; the wordmark stays in the markup as the link's accessible name.

### 1.4 Favicon and social card brief

| Asset | Specification |
|---|---|
| `favicon.svg` | The mark, full bleed |
| `favicon.ico` | 32 by 32 raster of the mark |
| `apple-touch-icon.png` | 180 by 180, mark on `#0d1117` with 20 px padding |
| `icon-512.png`, `icon-512-maskable.png` | 512 by 512; maskable keeps the mark inside the centre 80 percent |
| Default social card `social-default.png` | 1200 by 630, background `#0d1117`, full logo 64 px tall at left 80, top 80; line "Prices, history and indexes for virtual economies" in 48 px weight 600 `#e6edf3` at left 80, top 260, maximum width 900; `virtualeconomyindex.com` in 28 px `#b1bac4` at left 80, bottom 80 |

Per-page share cards are in section 4.11.

## 2. Design tokens

### 2.1 Naming convention

- Tokens are CSS custom properties declared in Tailwind's `@theme` block (TECH-5), so each token also produces utilities. Pattern: `--{category}-{role}[-{modifier}]`, lowercase, hyphenated, full words (TECH-14). Categories: `color`, `font`, `text`, `spacing`, `radius`, `shadow`, `breakpoint`, `container`, `layer`, `duration`, `ease`.
- Tailwind's default colour palette, breakpoints, text sizes, radii and shadows are removed (`--color-*: initial;` and so on) so only the tokens below exist. Tailwind utility names themselves (`px-4`, `mt-6`) are framework vocabulary and are allowed.
- Role names describe use, never appearance: `--color-gain`, not `--color-green`.

### 2.2 Colour

Since 28 December 2026 the owner's choice "Night" is the look of every page: without a choice of the visitor the page is dark (`data-theme="dark"`), pictures stand on the lighter ground `--color-picture`, no game has a colour of its own, and a change or a graph is green when it went up and red when it went down. Graphs have a price scale, few dates, the highest and the lowest named, and a dotted line at the first price; lists of what moved are bars (`_MoveBars.cshtml`). Where the tables below differ, `Styles/tokens/tokens.css` and `theme-light.css` hold the current values.

A visitor can choose light, or to follow the device (`data-theme="system"`); the dark values sit on `:root`, the light values under `[data-theme="light"]` and, inside `@media (prefers-color-scheme: light)`, under `[data-theme="system"]` (section 9.5). Contrast ratios were calculated with the relative-luminance formula of the Web Content Accessibility Guidelines; the four numbers are against canvas / surface / raised / overlay of the same theme.

Background layers:

| Token | Use | Dark | Light |
|---|---|---|---|
| `--color-canvas` | Page background, header (at 80 percent opacity with backdrop blur) | `#000000` | `#ffffff` |
| `--color-surface` | Cards, tiles, footer, table header row | `#161617` | `#f5f5f7` |
| `--color-raised` | Inputs, search field, segmented control track, zebra hover, skeleton | `#1d1d1f` | `#ededf0` |
| `--color-overlay` | Menus, tooltips, dialogs, pressed state | `#2c2c2e` | `#e5e5ea` |

Foreground:

| Token | Use | Dark | Dark contrast | Light | Light contrast |
|---|---|---|---|---|---|
| `--color-ink` | Primary text, values | `#f5f5f7` | 19.29 / 16.61 / 15.46 / 12.80 | `#1d1d1f` | 16.83 / 15.46 / 14.40 / 13.41 |
| `--color-ink-secondary` | Labels, captions, neutral change | `#aeaeb2` | 9.50 / 8.18 / 7.61 / 6.30 | `#424245` | 10.01 / 9.20 / 8.57 / 7.98 |
| `--color-ink-muted` | Timestamps, help text, stale values, axis labels | `#98989d` | 7.31 / 6.30 / 5.86 / 4.85 | `#5e5e63` | 6.45 / 5.92 / 5.52 / 5.14 |
| `--color-ink-disabled` | Disabled controls only (exempt from contrast) | `#5c5c60` | exempt | `#a1a1a6` | exempt |
| `--color-border` | Decorative hairlines, row dividers, chart grid | `#2c2c2e` | decorative | `#d2d2d7` | decorative |
| `--color-border-strong` | Input, checkbox, toggle and swatch outlines (needs 3:1) | `#7c7c80` | 5.05 / 4.35 / 4.05 / 3.35 | `#7c7c80` | 4.16 / 3.82 / 3.56 / 3.31 |
| `--color-accent` | Links, single-series chart line, selected state | `#2997ff` | 6.96 / 6.00 / 5.58 / 4.62 | `#0062c4` | 5.93 / 5.44 / 5.07 / 4.72 |
| `--color-accent-hover` | Hover of the above | `#5cb0ff` | 9.11 / 7.84 / 7.30 / 6.05 | `#004a94` | 8.72 / 8.01 / 7.47 / 6.95 |
| `--color-action` | Primary button fill, the mark | `#0071e3` | fill (text on it: `--color-on-action`) | `#0071e3` | fill |
| `--color-action-hover` | Hover and pressed fill of the primary button | `#0062c4` | fill (text on it: `--color-on-action`) | `#0062c4` | fill |
| `--color-on-action` | Text on the action fill | `#ffffff` | 4.70 on action, 5.93 on hover | `#ffffff` | same |
| `--color-on-accent` | Text and knobs on an accent fill (toggle) | `#000000` | 6.96 on accent | `#ffffff` | 5.93 on accent |
| `--color-gain` | Positive change | `#30d158` | 10.39 / 8.94 / 8.32 / 6.89 | `#0f7033` | 6.20 / 5.70 / 5.31 / 4.94 |
| `--color-loss` | Negative change, errors, destructive button | `#ff6961` | 7.45 / 6.41 / 5.97 / 4.94 | `#c8102e` | 5.88 / 5.40 / 5.04 / 4.69 |
| `--color-neutral` | Zero change | same as `--color-ink-secondary` | | | |
| `--color-warning` | Stale, low confidence, caution | `#ffb340` | 11.77 / 10.14 / 9.44 / 7.81 | `#8a5300` | 6.33 / 5.81 / 5.42 / 5.04 |
| `--color-information` | Informational callouts | same as `--color-accent` | | | |
| `--color-focus` | Focus ring | `#5cb0ff` | 9.11 / 7.84 / 7.30 / 6.05 | `#0062c4` | 5.93 / 5.44 / 5.07 / 4.72 |
| `--color-on-loss` | Text on a loss-coloured fill | `#000000` | 7.45 | `#ffffff` | 5.88 |

Tinted backgrounds (badges, callouts); the coloured text of the same role and `--color-ink` both pass on them:

| Token | Dark | Role text on it | Light | Role text on it |
|---|---|---|---|---|
| `--color-gain-tint` | `#0c2414` | 8.13 | `#e6f4ea` | 5.46 |
| `--color-loss-tint` | `#2c1212` | 6.19 | `#fdecee` | 5.16 |
| `--color-warning-tint` | `#2b2010` | 8.94 | `#fdf3dc` | 5.74 |
| `--color-accent-tint` | `#0b2140` | 5.33 | `#e8f1fc` | 5.20 |

Colour-blind safe alternative. A preference "Blue and orange for change" sets `data-change-palette="blue-orange"` on `<html>` (cookie `change-palette`). It reassigns only `--color-gain`, `--color-loss` and their tints. Values derive from the Okabe-Ito palette, adjusted to pass contrast:

| Token under `[data-change-palette="blue-orange"]` | Dark | Dark contrast | Light | Light contrast |
|---|---|---|---|---|
| `--color-gain` | `#56b4e9` | 8.20 / 7.50 / 6.83 / 5.92 | `#005f99` | 6.32 / 6.78 / 5.99 / 5.51 |
| `--color-loss` | `#f0883e` | 7.48 / 6.83 / 6.23 / 5.40 | `#a84300` | 5.64 / 6.06 / 5.35 / 4.92 |
| `--color-gain-tint` | `#11233d` | | `#e4eefc` | |
| `--color-loss-tint` | `#2a2110` | | `#fdf3d7` | |

Colours are not reversed by locale.

Chart series palette (multi-series comparison; fixed order, never cycled, maximum six). The series and rarity contrast numbers below were measured against the backgrounds of 2026-12-16; the TECH-15 backgrounds are darker (dark) and almost the same (light), so the dark numbers only rise; the light numbers are re-measured by the first task that touches a chart. Validated for colour-vision-deficiency separation between adjacent slots and for 3:1 against every background layer:

| Token | Hue | Dark | Dark contrast | Light | Light contrast |
|---|---|---|---|---|---|
| `--color-series-1` | blue | `#338ced` | 5.51 / 5.04 / 4.59 / 3.98 | `#1f6fd0` | 4.61 / 4.95 / 4.37 / 4.02 |
| `--color-series-2` | orange | `#e76624` | 5.70 / 5.21 / 4.75 / 4.12 | `#c2500f` | 4.40 / 4.72 / 4.17 / 3.84 |
| `--color-series-3` | aqua | `#00a888` | 6.27 / 5.73 / 5.22 / 4.53 | `#007f68` | 4.62 / 4.96 / 4.38 / 4.03 |
| `--color-series-4` | yellow | `#d28e05` | 6.86 / 6.27 / 5.71 / 4.95 | `#946a00` | 4.53 / 4.86 / 4.29 / 3.95 |
| `--color-series-5` | magenta | `#e24d8b` | 5.11 / 4.67 / 4.25 / 3.69 | `#c9367a` | 4.56 / 4.89 / 4.32 / 3.98 |
| `--color-series-6` | green | `#0aac23` | 6.25 / 5.72 / 5.21 / 4.52 | `#0a7a1f` | 5.13 / 5.50 / 4.86 / 4.47 |

Counter-Strike rarity colours (Verify every hexadecimal value against game files; these are community-standard values). The same value is used in both themes. They are used only as a swatch or a 3 px card edge beside a text label in `--color-ink`, never as text colour. Because several fall below 3:1 (most on light), every swatch carries a 1 px `--color-border-strong` outline.

| Token | Grade label | Value | On dark surface | On light surface |
|---|---|---|---|---|
| `--color-rarity-consumer` | Consumer Grade | `#b0c3d9` | 9.60 | 1.80 |
| `--color-rarity-industrial` | Industrial Grade | `#5e98d9` | 5.74 | 3.01 |
| `--color-rarity-mil-spec` | Mil-Spec | `#4b69ff` | 3.92 | 4.41 |
| `--color-rarity-restricted` | Restricted | `#8847ff` | 3.62 | 4.78 |
| `--color-rarity-classified` | Classified | `#d32ce6` | 4.34 | 3.98 |
| `--color-rarity-covert` | Covert | `#eb4b4b` | 4.65 | 3.72 |
| `--color-rarity-extraordinary` | Extraordinary, Contraband | `#e4ae39` | 8.58 | 2.02 |
| `--color-quality-stattrak` | StatTrak | `#cf6a32` | 4.75 | 3.65 |
| `--color-quality-souvenir` | Souvenir | `#ffd700` | 12.33 | 1.40 |

Other games add `--color-rarity-{game}-{grade}` tokens in their own token file.

### 2.3 Typography

| Token | Value |
|---|---|
| `--font-sans` | `"Inter", "Inter Fallback", system-ui, -apple-system, "Segoe UI", Roboto, sans-serif` |
| `--font-mono` | `ui-monospace, "SFMono-Regular", Menlo, Consolas, monospace` (code and embed snippets only; no file shipped) |

Self-hosting and licence: Inter variable font, SIL Open Font License 1.1 (Verify), one WOFF2 file, Latin subset, weight axis 400 to 600, at `wwwroot/fonts/inter-latin-variable.woff2` (target 50 KB or less; Verify) with the licence text beside it as `OFL.txt`. No request to any font host. A Latin Extended file is added only when a translated language needs it (URL-6). "Inter Fallback" is an `@font-face` using `local("Arial")` with `size-adjust: 107.4%; ascent-override: 90.2%; descent-override: 22.5%; line-gap-override: 0%` (Verify the four values with a font metrics tool).

Type scale (TECH-15). Weights are 400, 500 and 600 only. Each step is a Tailwind `--text-*` token with paired `--text-{step}--line-height`, `--text-{step}--font-weight` and, for headings, `--text-{step}--letter-spacing`. Large type is set tight, small type is not: Inter is drawn for text sizes, so headings need negative tracking to look composed.

| Token | Size | Line height | Weight | Letter spacing | Use |
|---|---|---|---|---|---|
| `--text-caption` | 12 px | 16 px | 400 | 0 | Timestamps, axis labels, advertising label, footer legal text |
| `--text-label` | 13 px | 18 px | 500 | 0 | Tile labels, table headers, badges, form labels, footer |
| `--text-data` | 14 px | 20 px | 400 | 0 | Table body, compact interface text, header navigation |
| `--text-body` | 17 px | 26 px | 400 | −0.01em | Prose, page text, inputs, buttons (500) |
| `--text-lead` | 21 px (19 px below 768) | 30 px (28 px) | 400 | −0.015em | Lead line under a page title, article introduction |
| `--text-heading-4` | 17 px | 24 px | 600 | −0.01em | Card titles |
| `--text-heading-3` | 21 px | 28 px | 600 | −0.015em | Subsections |
| `--text-heading-2` | 32 px (26 px below 768) | 38 px (32 px) | 600 | −0.02em | Page sections |
| `--text-heading-1` | 48 px (34 px below 768) | 52 px (40 px) | 600 | −0.025em | Page title |
| `--text-display` | 64 px (40 px below 768) | 68 px (44 px) | 600 | −0.03em | Home headline, headline price, index value |

Sizes are declared in `rem` (16 px = 1 rem). Numbers: the class `numeric` sets `font-variant-numeric: tabular-nums; white-space: nowrap;`. It is applied by every component that prints a number. Prose measure is 68 characters (`max-width: 42.5rem`).

### 2.4 Spacing, radius, border, shadow

Spacing uses Tailwind's single `--spacing: 0.25rem` multiplier. Only these steps are allowed:

| Step (utility suffix) | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 10 | 12 | 16 | 20 | 24 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pixels | 4 | 8 | 12 | 16 | 20 | 24 | 32 | 40 | 48 | 64 | 80 | 96 |

Usage: inside components 4 to 20; between components in a section 16 or 24; between page sections 48 (below 768) or 64; the home page's opening section has 64 (below 768) or 96 above and below.

| Token | Value | Use |
|---|---|---|
| `--radius-small` | 6 px | Badges, small controls, table corners |
| `--radius-medium` | 12 px | Cards, tiles, inputs, search field, menus, advertising slots |
| `--radius-large` | 18 px | Feature cards, dialogs, the home search field |
| `--radius-full` | 9999 px | Buttons (pills), toggle, avatar, dots |
| `--border-width` | 1 px | Every border; rarity edge is 3 px |
| `--shadow-raised` | dark `0 1px 2px rgb(0 0 0 / 0.4)`; light `0 1px 2px rgb(16 22 29 / 0.08)` | Sticky header and sticky column edge |
| `--shadow-overlay` | dark `0 8px 24px rgb(0 0 0 / 0.5)`; light `0 8px 24px rgb(16 22 29 / 0.16)` | Menus, dialogs, toasts, tooltips |

Cards and tiles are a `--color-surface` fill with no border and no shadow (TECH-15); a card on a surface-coloured region uses `--color-canvas` instead.

### 2.5 Breakpoints, containers, layers, motion

| Token | Value | Utility prefix |
|---|---|---|
| `--breakpoint-small` | 40 rem (640 px) | `small:` |
| `--breakpoint-medium` | 48 rem (768 px) | `medium:` |
| `--breakpoint-large` | 64 rem (1024 px) | `large:` |
| `--breakpoint-wide` | 80 rem (1280 px) | `wide:` |

Styles are mobile first. "Mobile" in this document means below 768 px; "desktop" means 1024 px and above.

| Token | Value | Use |
|---|---|---|
| `--container-page` | 80 rem (1280 px) | Page maximum width including padding |
| `--container-prose` | 42.5 rem (680 px) | Articles, glossary, legal |
| `--container-form` | 30 rem (480 px) | Sign-in, alert form, dialogs |
| `--container-rail` | 18.75 rem (300 px) | Right rail |

| Token | Value | Use |
|---|---|---|
| `--layer-sticky` | 10 | Sticky table header and first column |
| `--layer-header` | 20 | Global header |
| `--layer-anchor` | 30 | Mobile anchor advertising slot |
| `--layer-menu` | 40 | Menus, suggestions, tooltips |
| `--layer-dialog` | 50 | Dialog and backdrop |
| `--layer-toast` | 60 | Toasts |
| `--layer-consent` | 70 | Consent banner |

| Token | Value | Use |
|---|---|---|
| `--duration-fast` | 120 ms | Hover, focus, pressed colour changes |
| `--duration-base` | 200 ms | Menus, tooltips, toasts, header hide |
| `--duration-slow` | 320 ms | Dialog open, skeleton pulse step |
| `--ease-standard` | `cubic-bezier(0.2, 0, 0, 1)` | Everything |

Reduced-motion rule: under `@media (prefers-reduced-motion: reduce)` all three duration tokens are set to `0.01ms`, the skeleton pulse is removed, smooth scrolling is off, and the interactive chart is created without animation. Only `opacity`, `transform` and colour properties are ever animated. Nothing loops except the skeleton pulse. Numbers never tick or count up.

## 3. Layout

### 3.1 Page grid

| Width | Columns | Gutter | Side padding | Right rail |
|---|---|---|---|---|
| below 640 | 4 | 16 | 16 | none |
| 640 to 767 | 8 | 16 | 16 | none |
| 768 to 1023 | 8 | 24 | 24 | none |
| 1024 to 1279 | 12 | 24 | 24 | none |
| 1280 and above | 12 | 24 | 32 | 300 px, 32 px gap, on templates that declare one |

Classes: `page` (centred, `max-width: var(--container-page)`, side padding), `page__grid` (the column grid), `page--with-rail` (two tracks `minmax(0, 1fr) 300px` at 1280 and above; a single column below, where the rail's content is not rendered at all, so the server emits the rail markup with `hidden wide:block`). Main content never becomes narrower than 320 px. `html` has `scroll-padding-top: 72px`.

### 3.2 Global header (`Pages/Shared/_Header.cshtml`)

One bar for every page, the front page included: know where you are, change the game, search, go to two or three places. Everything else stands in its one menu. 68 px high (60 px below 1024 px, `--header-height`), sticky, layer `--layer-header`, 4 % room at both edges.

**Colour.** The bar has none of its own. On a page that opens with a stage (the list of classes at the top of `site-header.css`) it is clear, with white words, and the stage reaches under it: such a stage adds `var(--header-room, 0px)` to its padding at the top. On every other page it has the colour of the page. As soon as something is under it (`data-header-scrolled`, `header-menu.js`), it gets a ground with a blur. Without JavaScript the clear bar scrolls away. The moving prices (`PriceTape`) stand above it.

Desktop order, in three columns so that the words stand in the middle of the window:

1. Skip link "Skip to main content" (first focusable element, visible on focus).
2. Link to `/`: the mark as a line; outside a game, from 1280 px, with the name of the site as live text. Then the one menu (section 4.6): the name of the game, or "All games".
3. `<nav aria-label="Primary">`: three words, the current one with a line under it. In a game: Database (also current on the page of an item), Markets, or Up and down in a game without a comparison of markets, and Play. Outside a game: Up and down, Markets, Play. A page the game does not have is that of the whole site.
4. The search, a `<details class="header-search">` that looks like a field and opens a sheet with a large field, known items of the game, and the suggestions in their place while typing; it is absent on `/search/`. Then the profile as an icon, absent while accounts are off.

Below 1024 px: mark, menu, search and profile as icons. Home and the three words stand with icons in a bar fixed to the foot of the window (`foot-bar`), also under an open sheet; everything else that is fixed to the foot stands above it (`--foot-inset`). Menu and search open without JavaScript. `header-menu.js` (0.5 KB) also hides the header on scroll down and shows it on scroll up below 768 px (transform only), never while something in it is open.

### 3.3 Footer (`Pages/Shared/_Footer.cshtml`)

Short, and the same on every page of every game: no page of one game is listed here. `--color-surface`, no top border, all text `--text-label` in `--color-ink-secondary`, headings weight 600 in `--color-ink`, links turning `--color-ink` with an underline on hover. Order:

1. The mark and the name of the site, beside `<nav id="site-navigation" aria-label="Site">` with three columns: "Explore" (marketplaces, indexes, what moved, the price game), "Learn" (articles, glossary, methodology), "Company" (about, press, contact, pricing, free data). Two columns below 768.
2. After a hairline: the legal links (Privacy, Terms, Cookies, Affiliate disclosure, Accessibility), "Cookie settings" where a consent platform is on, and at the end of the row the currency selector and the theme switch, whose menus open upwards.
3. Small print, caption size, muted: the data line "Prices come from the marketplaces named beside each price. Exchange rates: European Central Bank." with a link to `/methodology/data-sources/`; the not-affiliated disclaimer `footer__disclaimer`, a localised resource filled per game, whose default is the exact text of `docs/08-data-sources-and-compliance.md` section 5.4; and the operator line: company name, registration number, address (resource placeholders), copyright year, and "Charts by TradingView" linking to tradingview.com (TECH-7).

### 3.4 Standard page skeleton (`Pages/Shared/_Layout.cshtml`)

Regions in order. Pages fill sections; they never reorder regions.

```html
<html lang="en" data-theme="system">
<body>
  <a class="skip-link" href="#main">Skip to main content</a>
  <header class="site-header">…</header>
  <div class="advertising-slot advertising-slot--leaderboard">…</div>   <!-- optional per template -->
  <div class="page page--with-rail">
    <main id="main" class="page__main">
      <nav class="breadcrumb">…</nav>
      <header class="page-header">h1, summary line, headline value, actions</header>
      <section class="page-section" aria-labelledby="…">…</section>   <!-- repeated; each starts with an h2 -->
      <div class="advertising-slot advertising-slot--in-content">…</div>
      <div class="advertising-slot advertising-slot--after-content">…</div>
    </main>
    <aside class="page__rail" aria-label="Sidebar">rail advertising slot, related links</aside>
  </div>
  <footer class="site-footer">…</footer>
  <div class="advertising-slot advertising-slot--anchor">…</div>
  <div id="consent-banner"></div>
  <div id="toast-region" role="status" aria-live="polite"></div>
</body>
```

One `h1` per page. `page-section` has 32 px (mobile) or 48 px top margin and an `h2` in `--text-heading-2`.

### 3.5 Advertising slot containers (MON-4, MON-7)

Partial `Pages/Shared/_AdvertisingSlot.cshtml`, parameter `Slot` (enumeration). Research names A1 to A5 map to the full names below. A slot is rendered only when it is enabled in configuration for the page type (`Advertising:Slots:<SlotName>:Enabled`, default false; `docs/06-architecture.md` section 8); a disabled slot emits no markup and takes no space (MON-7). Every rendered container has a 20 px label row ("Advertisement", caption size, muted, centred) above the reserved creative box; the reserved height below excludes the label row. The container is centred, has `overflow: hidden`, `contain: layout paint`, and fixed `width` and `height` (not only `min-height`), so it never collapses and never grows.

| Slot (research name) | Below 768 | 768 to 1279 | 1280 and above | Position |
|---|---|---|---|---|
| `leaderboard` (A1) | 320 by 100 | 728 by 90 | 970 by 90 | Between header and page, 16 px vertical margin |
| `rail` (A2) | not rendered | not rendered | 300 by 600, `position: sticky; top: 72px` | Top of right rail |
| `in-content` (A3) | 300 by 250 | 300 by 250 | 300 by 250 | Between two page sections, 32 px vertical margin; maximum three per page |
| `after-content` (A5) | 300 by 250 | 728 by 90 | 728 by 90 | After the last page section |
| `anchor` (A4) | 320 by 50, fixed to the bottom, with a 24 by 24 "Close advertisement" button | not rendered | not rendered | `body` gets `padding-bottom: 50px` plus the safe-area inset while it is present |

The desktop leaderboard is capped at 90 px tall (research proposed 250) so the headline price stays in the first viewport.

Appearance of an enabled slot (configuration key `Advertising:Network`, TECH-13; MON-7):

| Mode | What the container shows |
|---|---|
| House promotion (`Advertising:Network` is `None`) | A house promotion at the reserved size: `--color-surface`, 1 px `--color-border`, radius medium, one line of heading-4 text, one line of muted text and one tertiary button, all centred (for example "Get an alert when a price moves" → "Create alert"). Label row reads "From Virtual Economy Index". The anchor slot is not rendered in this mode. |
| Network (`Advertising:Network` names a network) | Empty box with `--color-raised` background and radius medium until the creative arrives. If nothing fills within 3 seconds the house promotion is shown in the same box. |
| Visitor on Plus or Pro (MON-2) | Public HTML is identical for every visitor (HOST-2), so the server cannot omit slots by tier. `account-state.js` removes the slot containers and no advertising script loads (`docs/06-architecture.md` section 3.6). |

Placement rules: never inside a table, chart, calculator or between a page title and its headline value; never above a calculator on mobile; none on account, pricing, legal, sign-in or checkout pages. Network scripts load only after consent (MON-6) and after first paint; slots below the first viewport request a creative when within one viewport height.

## 4. Component library

### 4.0 Conventions for every component

- Kind and location (TECH-14 naming, DES workstream paths):
  - View component: class `{Name}ViewComponent` in `Components/{Name}/{Name}ViewComponent.cs`, view `Components/{Name}/Default.cshtml`, invoked `<vc:{kebab-name} … />`. Used for everything unless stated.
  - Layout partial: `Pages/Shared/_{Name}.cshtml`.
  - Tag helper: `Components/TagHelpers/{Name}TagHelper.cs`.
- Each component owns `Styles/components/{kebab-name}.css`, an optional `wwwroot/scripts/{kebab-name}.js`, and `Pages/StyleGuide/Examples/_{Name}.cshtml`.
- Class names: block `{kebab-name}`, element `{block}__{element}`, modifier `{block}--{modifier}`. State comes from attributes (`aria-*`, `disabled`, `data-state="loading|empty|error|stale"`), never from extra state classes.
- Parameters are written `Name: type = default`; an asterisk means required. All visible text comes from `IStringLocalizer` (TECH-12).
- Script budgets are compressed sizes. Scripts are ECMAScript modules loaded with `<script type="module">`, find their elements by `data-enhance="{kebab-name}"`, and must tolerate being absent.

Shared states, applied identically everywhere unless a component says otherwise:

| State | Rule |
|---|---|
| Hover | Links: `--color-accent-hover` plus underline. Rows and cards: background `--color-raised`. Only under `@media (hover: hover)`. |
| Focus | `:focus-visible` shows `outline: 2px solid var(--color-focus); outline-offset: 2px`. Never removed. |
| Active (pressed) | Background `--color-overlay`. Selected or current: accent text plus 2 px accent underline or left edge, plus `aria-current` or `aria-pressed`. |
| Disabled | `--color-ink-disabled`, `cursor: not-allowed`, `disabled` attribute (or `aria-disabled="true"` on links). |
| Loading | Skeleton (section 4.10) of the final dimensions with `aria-busy="true"` on the container. |
| Empty | Empty state component (section 4.10) inside the component's own frame, same minimum height. |
| Error | Notice with variant `error` inside the frame; layout kept; a retry link reloads the page. |
| Stale data | Value in `--color-ink-muted`, freshness badge "Stale" beside it. Thresholds from configuration: `Freshness:AgeingAfterMinutes` (default 15), `Freshness:StaleAfterMinutes` (default 360) and `Freshness:ExpiredAfterMinutes` (default 4320: a marketplace row older than 72 hours is not shown; product specification section 2.3). |

### 4.1 Values and badges

**PriceDisplay** (`<vc:price-display>`). Purpose: one price with optional change.
Parameters: `Amount*: decimal?` (United States dollars, URL-3), `ChangePercent: decimal? = null`, `ChangeWindow: string = "24 hours"`, `Size: Small|Medium|Large = Medium`, `ObservedAt: DateTimeOffset? = null`, `Source: string? = null`.

```html
<span class="price-display price-display--medium">
  <data class="price-display__value numeric" value="31.20" data-currency-amount="31.20">$31.20</data>
  <span class="price-display__change price-display__change--gain numeric">
    <svg class="icon" aria-hidden="true"><use href="/images/icons.svg#arrow-up"/></svg>
    +4.1%<span class="visually-hidden"> in 24 hours</span>
  </span>
</span>
```

Sizes: Small data/14, Medium body/16 weight 500, Large display. Change modifiers `--gain`, `--loss`, `--neutral` (section 5.6). Missing amount renders `—` (section 5.5). Stale as shared. No JavaScript needed; `currency.js` (2 KB) converts `[data-currency-amount]` when the `display-currency` cookie is not `USD` (section 4.6).

**RelativeTime** (tag helper on `<time relative-to="…">`). Parameters: `Value*: DateTimeOffset`, `Prefix: string? = null` ("Updated"). Output `<time class="relative-time" datetime="2026-12-16T14:05:00Z" title="16 Dec 2026, 14:05 UTC">4 minutes ago</time>`. The server writes the relative text at render time; `relative-time.js` (1 KB) recomputes it on load and every 60 seconds and rewrites `title` in the visitor's time zone. Without JavaScript the `title` and `datetime` stay correct.

**FreshnessBadge** (`<vc:freshness-badge>`). Parameters: `ObservedAt*: DateTimeOffset`, `ShowTime: bool = true`. A 6 px dot plus text: fresh = gain-coloured dot and relative time; ageing = warning dot and relative time; stale = warning tint badge with the word "Stale" and relative time. The word carries the meaning; the dot is `aria-hidden`.

**StatisticTile** (`<vc:statistic-tile>`). Parameters: `Label*: string`, `Value*: string` (already formatted), `FullValue: string? = null` (for `title` when compact), `ChangePercent: decimal? = null`, `ObservedAt: DateTimeOffset? = null`, `MethodologyUrl: string? = null`, `Note: string? = null` (for example a date for an all-time high).

```html
<div class="statistic-tile">
  <dt class="statistic-tile__label">30 day high <a class="statistic-tile__method" href="/methodology/price/" aria-label="How we calculate 30 day high">?</a></dt>
  <dd class="statistic-tile__value numeric" title="$33.10">$33.10</dd>
  <dd class="statistic-tile__note">12 Dec 2026</dd>
</div>
```

Tiles sit in `<dl class="statistic-grid">`: 2 columns on mobile, 3 at 768, 4 at 1024. Fixed minimum height 88 px, padding 16, surface, border, radius medium. Value in heading-2 size.

**RarityBadge** (`<vc:rarity-badge>`). Parameters: `Grade*: RarityGrade`, `Quality: None|StatTrak|Souvenir = None`. `<span class="rarity-badge"><span class="rarity-badge__swatch rarity-badge__swatch--rarity-covert" aria-hidden="true"></span>Covert</span>`. Swatch 10 by 10, radius 2, outline per section 2.2; label size, `--color-ink`. Not interactive.

**Badge** (`<vc:badge>`). Parameters: `Text*`, `Variant: Neutral|Gain|Loss|Warning|Accent = Neutral`. Tint background, role-coloured text, label size, padding 2 by 8, radius small. Used for "Sponsored", "Affiliate link", "Low confidence", "New", "Plus".

### 4.2 Charts

Full drawing rules are in section 6.

**Sparkline** (`<vc:sparkline>`). Parameters: `Points*: IReadOnlyList<decimal>` (7 or 30 daily closes), `Width: int = 120`, `Height: int = 32`. Inline `<svg class="sparkline sparkline--gain" width="120" height="32" viewBox="0 0 120 32" aria-hidden="true" focusable="false"><polyline …/></svg>`. Fewer than two points: a centred 16 px dash in `--color-ink-disabled`. No script, no states beyond gain, loss, neutral, empty. Hidden from assistive technology because the adjacent percentage cell carries the information; it must never appear without one.

**PriceChart** (`<vc:price-chart>`). Parameters: `Series*: IReadOnlyList<ChartPoint>` (date, value), `Title*: string`, `Summary*: string` (generated sentence, section 6.5), `Range*: SevenDays|ThirtyDays|NinetyDays|OneYear|All`, `LockedRanges: IReadOnlyList<ChartRange> = []`, `SeriesUrl: string? = null` (JSON for the upgrade), `Unit: Currency|IndexPoints|Percent = Currency`, `ComparisonSeries: IReadOnlyList<NamedSeries> = []` (maximum five more).

```html
<figure class="price-chart" data-enhance="price-chart" data-series-url="…">
  <figcaption class="price-chart__header">
    <h2 class="price-chart__title">Price history</h2>
    <nav class="range-buttons" aria-label="Chart range">
      <a href="?range=7-days#chart">7 days</a>
      <a href="?range=30-days#chart">30 days</a>
      <a href="?range=90-days#chart" aria-current="true">90 days</a>
      <a href="/pricing/" class="range-buttons__locked">1 year <svg class="icon" aria-hidden="true">…</svg><span class="visually-hidden">(Plus)</span></a>
    </nav>
  </figcaption>
  <div class="price-chart__frame">
    <svg class="price-chart__plot" role="img" aria-label="{Summary}" viewBox="0 0 1000 300" preserveAspectRatio="none">…</svg>
    <svg class="price-chart__axis price-chart__axis--value" aria-hidden="true">…<svg class="price-chart__last" y="34%">…$31.20…</svg></svg>
    <svg class="price-chart__axis price-chart__axis--time" aria-hidden="true">…</svg>
    <svg class="price-chart__marker" aria-hidden="true"><circle class="price-chart__dot" cx="100%" cy="34%" r="5" /></svg>
  </div>
  <p class="price-chart__summary">{Summary}</p>
  <details class="price-chart__data"><summary>Show data table</summary><table class="data-table data-table--compact">…</table></details>
</figure>
```

Range buttons are links (range parameter values `7-days`, `30-days`, `90-days`, `1-year`, `all`); the default range is 90 days (bare URL; product specification section 3.4); row of 36 px tall buttons, horizontally scrollable on mobile. Locked ranges (MON-1: free tier has a year) link to `/pricing/` with a lock icon; locked data is never in the HTML. Frame height is fixed: 320 px desktop, 240 px mobile. States: loading is not used for the SVG; empty (fewer than two points) shows the empty state "Not enough price history yet" in the frame; error keeps the SVG. Upgrade script `price-chart.js` (4 KB) plus the vendored library (section 6.3). Keyboard: range links are ordinary links; the upgraded chart adds zoom buttons.

**IndexChart** (`<vc:index-chart>`). PriceChart with `Unit = IndexPoints`, plus a footer line with links "Constituents" and "Methodology" and the base statement ("Base 1,000 on 1 January 2027" as supplied). Same script.

**IndexCard** (`<vc:index-card>`). Parameters: `Name*`, `Url*`, `Value*: decimal`, `ChangePercent*: decimal?`, `Points*` (30 daily closes), `ObservedAt*`. An `<article class="index-card">` with name (heading-4, the link), value (heading-2, numeric, two decimal places), change, 120 by 32 sparkline at the right, and relative time. Minimum height 112 px. Grid: 1 column mobile, 3 desktop.

### 4.3 Tables

**DataTable** (`<vc:data-table>` wrapping a typed column definition list). Parameters: `Caption*: string`, `Columns*: IReadOnlyList<ColumnDefinition>` (`Key`, `Header`, `Numeric: bool`, `Sortable: bool`, `Priority: 1|2|3`, `Width: string?`), `Rows*`, `Sort: SortState?`, `Density: Regular|Compact = Regular`, `StickyFirstColumn: bool = true`, `Filter: partial name? = null`, `Pagination: PaginationModel? = null`, `ShowAllColumns: bool = false`.

```html
<form class="data-table-filter" method="get">…fields… <button class="button button--secondary">Apply filters</button> <a href="{bare URL}">Clear</a></form>
<div class="data-table__scroll" tabindex="0" role="region" aria-labelledby="caption-identifier">
  <table class="data-table">
    <caption id="caption-identifier" class="data-table__caption">AK-47 skins by price</caption>
    <thead><tr>
      <th scope="col" aria-sort="none"><a href="?sort=name&amp;direction=ascending">Name</a></th>
      <th scope="col" class="data-table__numeric" aria-sort="descending"><a href="?sort=price&amp;direction=ascending">Price <svg class="icon" aria-hidden="true">…</svg></a></th>
    </tr></thead>
    <tbody><tr><th scope="row">…</th><td class="data-table__numeric numeric">…</td></tr></tbody>
  </table>
</div>
```

- Sorting: each sortable header is a link that toggles direction; parameters `sort` and `direction` (`ascending`, `descending`); such URLs canonicalise to the bare URL (URL-4). The active header shows an arrow icon and `aria-sort`.
- Filtering: a GET form above the table. A combination with no results is a 404 page (URL-4) that shows the empty state.
- Rows 40 px (Compact 36 px), 14 px text, cell padding 12 px horizontal, bottom border, no zebra. Header row `--color-raised`, label size, `position: sticky; top: 56px`.
- Numeric columns right-aligned; text left; image cells 40 px wide.
- Mobile: columns with `Priority` 2 or 3 are hidden below 768 px (priority 3 also below 1024). A link under the table, "Show all columns" (`?columns=all`), renders every column; the wrapper then scrolls horizontally with the first column sticky (`left: 0`, `--color-surface`, `--shadow-raised` on its right edge). Ranking tables are never converted to cards.
- Accessibility: real `<table>`, `<caption>` (may be visually hidden), `<th scope>`; the scroll wrapper is focusable with an accessible name; nothing interactive is hidden inside hover.
- No script.

**Pagination** (`<vc:pagination>`). Parameters: `CurrentPage*`, `TotalPages*`, `BaseUrl*`, `PageSize: int = 50`. `<nav class="pagination" aria-label="Pagination">` with Previous, first page, up to five neighbours, last page, Next; a list of more than ten pages also links every tenth page, and there ten neighbours, so that every page is two clicks from the first; `aria-current="page"` on the current; ellipsis as non-interactive text; each target 40 by 40. On mobile only Previous, "Page 3 of 40", Next. Page 1 is the bare URL. No infinite scroll.

**MarketplaceComparisonTable** (`<vc:marketplace-comparison-table>`). Parameters: `Offers*: IReadOnlyList<MarketplaceOffer>`, `ItemName*`, `Sort: SortState?`. A DataTable with fixed columns: Marketplace (logo 20 px plus name, links to the profile), Lowest ask, Highest bid, After fees (the total buyer price: lowest ask plus that marketplace's buyer fee; with methodology link), Listings, Updated (FreshnessBadge), Action. Highest bid is left out when no marketplace has one, After fees (with its methodology link) when no marketplace adds a buyer fee. The action shows "View" at every width; its full text "View on Skinport" is for assistive technology. Default order: total buyer price ascending (PROD-1); affiliate status never changes order (MON-5). The lowest total buyer price carries a "Lowest" badge (neutral variant). An offer whose buyer fee is not confirmed shows "Fee not confirmed" instead of a total and is placed by its listed ask; no row carries the badge while such an offer asks less than the lowest known total.

Action cell:

```html
<a class="button button--secondary button--small" href="…" rel="sponsored nofollow noopener" target="_blank">
  View on Skinport<span class="visually-hidden"> (opens in a new tab)</span>
</a>
<span class="affiliate-label">Affiliate link</span>
```

`affiliate-label` is caption size, muted, directly under the button, present on every affiliate link; non-affiliate links use `rel="nofollow noopener"` and no label. A paid placement row, if ever sold, carries a "Sponsored" badge in the first cell and still sorts by price. The sentence linking to `/legal/affiliate-disclosure/` stands once, above the table (`<affiliate-disclosure />`, decision MON-5), on every page where a link carries the affiliate label and on no other; below the table is only the link to how the price after fees is calculated. Mobile: columns Marketplace, Lowest ask, Action; a second line in the first cell shows "After fees $x · n listings · time". Rows with stale data are muted and sort after fresh rows of equal price.

**PortfolioTable** (`<vc:portfolio-table>`). Parameters: `Holdings*`, `Totals*`, `CanExport: bool`. DataTable columns: Item, Quantity, Cost basis, Current value, Profit or loss (amount and percent, coloured with arrow), 7 days, Share of portfolio; `<tfoot>` totals row in weight 600. Below 768 px each row becomes a card (`portfolio-table--cards`: item and value on line one, profit and quantity on line two) using CSS only. "Export CSV" button: enabled for Plus, otherwise an UpgradePrompt inline variant. Empty state: "No items yet" with the action "Import Steam inventory".

**VariantSelector** (`<vc:variant-selector>`). Parameters: `Variants*: IReadOnlyList<VariantCell>` (quality, exterior, price, URL, available), `CurrentVariant: string? = null`. A `<table class="variant-selector">` with caption "Prices by exterior and quality"; column headers are the five exteriors written in full (Factory New, Minimal Wear, Field-Tested, Well-Worn, Battle-Scarred), row headers Normal, StatTrak, Souvenir (rows with no variants omitted). Each cell is a link containing the price (`numeric`); current variant has `aria-current="page"` and an accent outline; unavailable cells show `—` with `aria-label="Not available"` and no link. Cell minimum 44 px tall. Mobile: the table is transposed by the server-rendered alternative markup `variant-selector--stacked` (exteriors as rows, qualities as columns) shown below 640 px.

### 4.4 Items and lists

**ItemImage** (tag helper `<item-image>`). Parameters: `ImageKey*: string`, `Alt*: string`, `Size*: 64|128|256|512`, `Priority: bool = false`.

```html
<picture class="item-image item-image--256">
  <source type="image/avif" srcset="/images/items/{key}-256.avif 1x, /images/items/{key}-512.avif 2x">
  <img src="/images/items/{key}-256.webp" srcset="/images/items/{key}-512.webp 2x" width="256" height="192" alt="AK-47 Redline" loading="lazy" decoding="async">
</picture>
```

Every image address comes from `IItemImageUrlProvider` (`docs/08-data-sources-and-compliance.md` section 2.2, setting `Images:Mode`). At launch the mode is `SteamHotLink`: the helper emits one `<img>` whose `src` and `srcset` point at the Steam content delivery network with the size suffix, and no `<picture>` or AVIF source. The self-hosted markup above applies only in `SelfHosted` mode; `Placeholder` mode renders the placeholder box. Aspect ratio 4:3 always (64 by 48, 128 by 96, 256 by 192, 512 by 384), `object-fit: contain`, transparent background on `--color-raised` with radius small. `Priority = true` (only the item page hero) sets `loading="eager" fetchpriority="high"`. Placeholder before load and on error: the `--color-raised` box; a missing image renders the box with a 24 px `image-off` icon in `--color-ink-disabled` and keeps the `alt` text. Table and card images: `alt=""` when the name is printed beside it.

**ItemCard** and **ItemGrid** (`<vc:item-card>`, `<vc:item-grid>`). Card parameters: `Name*`, `Url*`, `ImageKey*`, `Price*: decimal?`, `ChangePercent: decimal?`, `ChangeWindow = "7 days"`, `Grade: RarityGrade?`. Structure: `<article class="item-card">` with 3 px left edge in the rarity colour, ItemImage 128, name as the only link (`item-card__link`, stretched over the card with `::after`), PriceDisplay Small. Fixed height 208 px. Grid parameters: `Items*` (6 to 12), `Heading*`. `<ul class="item-grid">`: 2 columns mobile, 3 at 640, 4 at 1024, 6 at 1280 without a rail; gap 16.

**Stage** (`<vc:stage content="@stage">`, model `StageContent`). The opening of a page, or a second subject further down (`heading-level="2"`; two side by side in `.stage-pair`). Every part but the name is optional and left out when null: kind, lead, picture, colour (`Tint`, 0 to 11, null is neutral; `IItemPictureColour.GetHueStep` gives that of a picture), number and unit, change, note, update time, line, range choices, one button. The change printed beside a line covers the days the line draws: leave `ChangePercent` out and the stage works it out (`PeriodChange`). A dotted line marks the starting price; moving over the ground reads the price of a day. The scale of the line is that of its own lowest and highest value.

**Picture navigation**, **item graph tile**, **choice control** and **sentence menu**: pictures as categories, an item with its line, links that change the view, and a choice inside a sentence for long lists. Examples: `/style-guide/{name}/`. A card whose price is that of one variant names it in `note`.

**MoversList** (`<vc:movers-list>`). Parameters: `Direction*: Gainers|Losers`, `Window*: TwentyFourHours|SevenDays|ThirtyDays`, `Items*` (5 or 10), `FullListUrl*`. A card with heading ("Top gainers, 24 hours"), an `<ol>` of rows (ItemImage 64, name link, price, change), and a footer link "See all gainers". Row height 56 px. Window choice is a row of links, same style as range buttons. Empty: "No items passed the liquidity filter in this window."

### 4.5 Navigation

**Breadcrumb** (`<vc:breadcrumb>`). Parameters: `Trail*: IReadOnlyList<(string Text, string Url)>`. `<nav class="breadcrumb" aria-label="Breadcrumb"><ol>…</ol></nav>`; separator is a CSS `/` (`aria-hidden` by being generated content); last entry is text with `aria-current="page"`; caption size; emits `BreadcrumbList` structured data (SEO-4). Mobile: one line, horizontal scroll, no wrapping. Always the first element in `main`.

**Tabs** (`<vc:tabs>`). Parameters: `Items*: IReadOnlyList<(string Text, string Url, bool Current)>`, `Label*`. Tabs are links to URLs, not client panels: `<nav class="tabs" aria-label="…"><a aria-current="page">…</a></nav>`. No `role="tablist"`. 40 px tall, current tab has a 2 px accent bottom edge. Scrolls horizontally on mobile. No script.

**SearchBox** (`<vc:search-box>`) and **SearchResults** (`<vc:search-results>`).

```html
<form class="search-box" action="/search/" method="get" role="search" data-enhance="search-suggestions">
  <label class="visually-hidden" for="search-input">Search items, cases and marketplaces</label>
  <input id="search-input" name="q" type="search" autocomplete="off" placeholder="Search items, cases, marketplaces">
  <button type="submit" aria-label="Search">…icon…</button>
</form>
```

Height 40 px. Without JavaScript it submits to `/search/`. `search-suggestions.js` (4 KB, imported on first focus) upgrades the input to the ARIA 1.2 combobox pattern: `role="combobox"`, `aria-expanded`, `aria-controls`, `aria-activedescendant`; a `role="listbox"` panel on `--color-overlay` with groups Items, Cases, Collections, Marketplaces, Articles; at most 8 options, each 48 px with image 64 scaled to 32, name and price; 150 ms debounce; Up, Down, Enter, Escape; `/` or Control+K focuses the input; a last option "See all results for 'query'". States: loading shows three skeleton rows; empty shows "No matches. Press Enter to search everything."; error closes the panel silently (the form still works). Results list parameters: `Query*`, `Groups*`, `CurrentType`. Layout: query echo as `h1` ("Results for 'redline'"), Tabs by type, a DataTable (image, name, type, price, 7 days), Pagination. Empty: "No results for 'query'" plus three suggestion links (game hub, cases, tools).

### 4.6 Preference controls

The games menu is plain navigation and works without JavaScript. Currency and theme are applied on the client only, because public HTML is identical for every visitor and the server never reads these cookies (HOST-2; `docs/06-architecture.md` sections 3.6 and 3.7): without JavaScript the page follows the device theme and stays in United States dollars, and the two controls are hidden. There is no preferences endpoint and no POST form on public pages.

**GamesMenu** (view component `GamesMenu`, only in the header). A `<details class="games-menu">`. Closed: the name of the game of the page, without a picture. Open: a sheet below the bar over the full width with a picture for every released game, eight in a row, four on a phone, and beside them, on a phone below them, Home and every page that has no word in the bar: the pages of the game, the tools, the articles, the watchlist. A game leads to its own page of the kind the visitor is on (database to database), or else to its start page. A tile is a real picture of a well known item in the light of the game (`game-icon`), chosen in `Web.GamesMenu.json`; prefer an object without a background, and set `FillsTile` for one that has a grey of its own. Never a drawing of our own. The current game has `aria-current="true"`. `menu.js` (1 KB, shared by all `menu` components) closes it on Escape and on outside click.

**CurrencySelector** (`<vc:currency-selector>`). Parameters: `Currencies*` (code and name), `Current: string = "USD"`. A `details.menu` with a list of radio-styled buttons (`data-currency`). The HTML always contains United States dollars (URL-3); `currency.js` sets and reads the `display-currency` cookie, fetches `/data/exchange-rates.json` (European Central Bank daily rates, DATA-7; cached 3600 seconds), and rewrites every `[data-currency-amount]`; the dollar amount moves to `title`. When a converted currency is active the button shows its code and a caption under the first price on the page reads "Converted from US dollars at today's European Central Bank rate". To prevent shift, every converted element keeps `min-width` equal to its rendered dollar width.

**ThemeSwitch** (`<vc:theme-switch>`). Three buttons in a `details.menu`: Dark, Light, Match system (`data-theme-choice` values `dark`, `light`, `system`). Icon button in the footer shows a moon or sun. `theme-switch.js` (0.5 KB) applies the choice without a reload by setting `data-theme` and the cookie. `aria-pressed="true"` on the active choice. The colour-blind preference ("Blue and orange for change", a Toggle) is in the same menu.

### 4.7 Buttons and form controls

**Button** (tag helper: `<button button-variant="Primary">` or `<a button-variant="…">`). Parameters: `Variant: Primary|Secondary|Tertiary|Destructive = Secondary`, `Size: Small|Medium|Large = Medium`, `Icon: string? = null`, `Loading: bool = false`.

| Variant | Fill | Text | Border |
|---|---|---|---|
| Primary | `--color-action` | `--color-on-action` | none |
| Secondary | `--color-raised` | `--color-ink` | none |
| Tertiary | transparent | `--color-accent` | none |
| Destructive | `--color-loss` | `--color-on-loss` | none |

Every button is a pill (`--radius-full`, TECH-15).

| Size | Height | Horizontal padding | Text |
|---|---|---|---|
| Small | 32 px | 14 px | label |
| Medium | 40 px | 20 px | data, weight 500 |
| Large | 48 px | 24 px | body, weight 500 |

Class `button button--primary button--medium`. At most one Primary per view region. Hover: action-hover fill (Primary), overlay fill (Secondary). Loading: `aria-busy="true"`, `disabled`, a 16 px spinner replaces the icon, label unchanged, width unchanged. Icon-only buttons are 40 by 40 and need `aria-label`. On mobile, primary actions use Large (44 px minimum target).

**FormField** (`<vc:form-field>` wrapper). Parameters: `For*: ModelExpression`, `Label*`, `Help: string?`, `Type: Text|Email|Number|Url = Text`, `Suffix: string?` (unit such as "%").

```html
<div class="form-field" data-state="error">
  <label class="form-field__label" for="threshold">Price threshold</label>
  <input class="form-field__input numeric" id="threshold" name="Threshold" inputmode="decimal" aria-describedby="threshold-help threshold-error" aria-invalid="true">
  <p class="form-field__help" id="threshold-help">In US dollars.</p>
  <p class="form-field__error" id="threshold-error">Enter a price above 0.</p>
</div>
```

Input 40 px tall (48 px on mobile), 16 px text, `--color-raised` fill, 1 px `--color-border-strong`, radius small. Label always visible above; placeholder never replaces it. Required fields have `required`; optional fields say "(optional)" in the label. Error: border `--color-loss` 2 px, error text in `--color-loss` with an `alert-circle` icon. Validation runs on the server; the page re-renders with an error summary (`<div role="alert">` listing links to each field) and focus on the summary. `form-validation.js` (2 KB) adds the same messages on blur using the Constraint Validation interface; it never blocks submission that the server would accept.

**Select**: native `<select class="select">` inside FormField, same metrics, custom chevron as background image. **Checkbox**: native input, 20 by 20, radius small, accent fill when checked, label to the right, whole row is the target (minimum 24 px, 44 px on mobile). **Toggle** (`<vc:toggle>`): `<input type="checkbox" role="switch">` styled as a 36 by 20 track with a 16 px knob; the label states the on meaning; state is also shown by knob position, not colour alone. All three: disabled and focus as shared; error text as FormField.

### 4.8 Content layouts

**Tool layout** (`Pages/Tools/Shared/_ToolLayout.cshtml`, sections `Answer`, `Object`, optional `Results`, `Strip`; the page puts a `ToolFrame` in its view data). One screen in the colour of the item, and it opens with a real example, so nobody has to type or fold anything out:

- **Answer** (`_ToolAnswer`): one very large value with a short label, one sentence and at most a few numbers behind it. Only a value with a sign in front of it takes the gain or loss colour, and a value with an unknown part (such as an unconfirmed fee) stays neutral.
- **Object**: the picture of the item with what can be changed about it. Prices are a number on a slider (`_ToolPrice`), wear is a slider on the bar of exteriors (`_ToolWearSlider`), everything else is a choice control.
- **Results**: pictures (`_ToolResults`) or lines with a bar (`_ToolRows`).
- **Strip** (`_ToolStrip`): a row of pictures to choose from, with groups and a search field. On a phone it stays at the bottom of the screen and repeats the answer in one line once the large one has left it.

Every choice is a link and every slider is a field of a GET form, so the page works without JavaScript and its address is the shareable state. `calculator.js` (3.5 KB) follows links and sliders through `fetch`, replaces the elements marked `data-part`, announces the new answer in the `role="status"` line and updates the address with `history.replaceState`. How a tool works is explained in the articles, not on the tool. Below the tool: advertising (MON-4), related articles and the other tools as picture cards (`_ToolCards`), which the tools hub uses too.

**ArticleLayout** (`Pages/Shared/_ArticleLayout.cshtml`). Order: Stage (4.4) with the picture of the first related item, else our own drawing chosen in `Web.EditorialShowcase.json`, with breadcrumb, `h1` and one line; byline in one quiet row (author name linked to `/authors/{name}/`, "Published 3 Dec 2026", "Updated 14 Dec 2026" as `<time>`, reading time); on a phone a folded table of contents (`<nav aria-label="On this page">`) for articles from `Learn:ContentsMinimumWords` words; body `class="prose"`; one related tool as a button; sources folded away; item cards; three articles to read next as tiles. No takeaways box, no rail, no AuthorBox. Reading rules (`page-components/reading.css`, also for every other page of prose): one centred column of `--container-prose`, body 19/32 (18/30 on a phone); tables, graphs, item tiles and drawn figures (`{{figure:name}}`, `page-components/figures.css`) step out of the column to 60 rem; `h2` 36 px with 80 top margin; links in ink with an accent line. **AuthorBox** (`<vc:author-box>`): portrait 64 px, name, role, two-sentence biography, profile link; surface card.

**GlossaryTermLayout** (`_GlossaryTermLayout.cshtml`). Order: Stage with the term, its definition (the first 50 words define the term) and a picture; explanation; "Example" section; "Live example" section (one PriceDisplay, StatisticTile or small table from real data); "Related terms" as links with a picture; "Where you can see this" links to data pages and tools. Reading rules as above. The overviews `/learn/` and `/glossary/` have one section for each released game, every entry with a picture. Games with one or two articles share a row. `/about/`, `/contact/` and the methodology pages open with `Pages/EditorialSupport/_ReadingStage.cshtml`: the name beside our own drawing.

**Callout** (`<vc:callout>`) and **Notice** (`<vc:notice>`). Callout parameters: `Variant: Information|Warning|Takeaways = Information`, `Title: string?`, content. Tint background, 3 px left edge in the role colour, icon 20 px, padding 16, radius medium; used inside content. Notice parameters: `Variant: Information|Success|Warning|Error`, `Text*`, `ActionText`, `ActionUrl`, `Dismissible: bool = false`; full-width in-flow bar for page or component status; Error uses `role="alert"`, the others `role="status"`. Each variant has its own icon and a title word ("Warning", "Error"), so meaning does not depend on colour.

**PricingTable** (`<vc:pricing-table>`). Parameters: `Plans*` (Free, Plus, Pro per MON-1 and MON-2), `Billing: Monthly|Annual`, `Currency: Euro|UnitedStatesDollar`. Billing choice is Tabs (`?billing=annual`), not a script. Three plan cards in a row on desktop (stacked on mobile, Plus first after Free): plan name, price in display size with "per month" or "per year", one-line description, Primary button on Plus ("Get Plus"), Secondary on the others, list of five features with check icons. Plus carries a "Most popular" Badge only if that is true in billing data; otherwise no badge. Below: a feature comparison DataTable (rows features, columns plans; cells use a check icon with visually hidden "Included", or `—` with "Not included", or a value such as "50 alerts"), then questions and answers as `<details>` (no `FAQPage` markup, SEO-4). No advertising.

**UpgradePrompt** (`<vc:upgrade-prompt>`). Parameters: `Feature*: string`, `Variant: Inline|Panel = Inline`. Inline: one line "Full history is part of Plus." plus a Tertiary link "See plans". Panel: a bordered card at the size of the locked content (for a locked chart range: the chart frame height) with a lock icon, one sentence, one Primary button; no blurred copy of real data and no locked data in the HTML. Never a modal, never shown on arrival.

### 4.9 Overlays and account actions

**Tooltip** (`<vc:tooltip>`). Parameters: `Text*`, `Label*` (accessible name of the trigger). Structure: `<button type="button" class="tooltip__trigger" popovertarget="…" aria-describedby="…">?</button><span popover class="tooltip" role="tooltip">…</span>`. Uses the Popover interface (click or Enter to open, Escape to close) so it works on touch and without first-party script; CSS also shows it on hover and focus. Maximum width 280 px, overlay background, label size. Only for supplementary text; anything essential is printed on the page.

**SignInDialog** (`Pages/Shared/_SignInDialog.cshtml`). Native `<dialog class="dialog" aria-labelledby="sign-in-title">`, width `--container-form`, padding 24, radius medium, backdrop `rgb(0 0 0 / 0.6)`. Contents in order (TECH-11): title "Sign in"; Primary Large button "Sign in through Steam" with the caption "We receive only your public Steam identifier." and the divider "or", both rendered only once Steam sign-in ships with the features that use it (until then the email form is the only method and its button is Primary); email FormField with Secondary button "Email me a sign-in link" (the first method, phase 2); Google button when released; links to Terms and Privacy; close button (icon, `aria-label="Close"`) first in tab order after the title. Every "Sign in" trigger is a link to `/account/sign-in/?return={path}` showing the same partial as a page; `dialog.js` (1.5 KB) intercepts and calls `showModal()`, returns focus to the trigger on close. The page with the dialog open is fully mobile height below 640 px.

**Toast**. Markup created by `toast.js` (1 KB) inside `#toast-region` (`role="status"`, `aria-live="polite"`): `<div class="toast">text <button>Undo</button></div>`. Bottom centre on mobile (above the anchor slot), bottom right on desktop; overlay background; maximum one visible, 5 seconds, pauses on hover and focus; errors are never toasts (they are Notices). Without JavaScript the same message arrives as a Notice at the top of `main` after the redirect.

**WatchButton, as built without accounts (2026-12-22)** (`<vc:watch-button path="…">`). A button with a star and the word "Watch" or "Watching" on the stage of an item, a version or a case. `watch-button.js` (2 KB, on every page because the header counts the entries) adds a star to the corner of every item card that links to such a page; with a mouse it shows on hover and focus, by touch always. Pressing it writes to the browser only and answers with a toast. The description below applies once accounts exist (ACC-017).

**WatchButton** (`<vc:watch-button>`). Parameters: `ItemIdentifier*`, `Watching*: bool`, `Size = Medium`. `<form method="post" action="/account/watchlist/toggle/"><button class="button button--secondary watch-button" aria-pressed="false">…star icon… Watch</button></form>`. Pressed state: filled star, label "Watching", `aria-pressed="true"`. Public pages are identical for every visitor and carry no POST form and no anti-forgery token (HOST-2; `docs/06-architecture.md` section 3.1 rule 6), so on a public page the server renders the not-watching state as a link to a confirmation page under `/account/watchlist/` that holds this form; `account-state.js` marks watched items from `/account/state.json`. Signed out: the link leads to sign-in and completes the action afterwards. `watch-button.js` (1.5 KB) posts with `fetch` and the anti-forgery token from `/account/state.json`, flips the state optimistically, shows a Toast, and reverts with an inline error on failure. Label width is fixed to the longer label so the button does not resize.

**AlertForm** (`<vc:alert-form>`). Parameters: `Item*` (prefilled, read-only summary with image and current price), `Alert: AlertModel?` (edit). Fields in order: Condition (Select: "Price rises above", "Price falls below", "Price changes by more than"), Threshold (number with suffix "$" or "%"), Window (Select, shown for the percentage condition: 24 hours, 7 days), Channel (checkboxes: Email, Telegram, Discord, Browser notification; product specification section 6.3), then Primary "Create alert". Shows the quota line "2 of 50 alerts used" (MON-1); at the limit the button is replaced by UpgradePrompt Panel. `alert-form.js` (1.5 KB) shows or hides the Window field; without it the field is always shown and ignored for price conditions. Width `--container-form`.

**ConsentBanner container** (`Pages/Shared/_ConsentBannerContainer.cshtml`). `<div id="consent-banner">`, fixed to the bottom, full width, layer `--layer-consent`, maximum height 40 percent of the viewport, `--color-overlay` background. The consent platform (MON-6) renders inside it; its theme is configured to our tokens: "Accept all" and "Reject all" as two Secondary buttons of equal size, "Settings" as Tertiary. It overlays content (no layout shift), never covers the whole viewport, and must not be the largest painted element (its text is 14 px and it loads after first paint). Until a platform is installed the container is empty and zero height.

### 4.10 Status components

**EmptyState** (`<vc:empty-state>`). Parameters: `Title*`, `Text*` (why it is empty), `ActionText`, `ActionUrl`, `Icon = "inbox"`. Centred column: 32 px muted icon, heading-4 title, one muted sentence, one Secondary button; padding 32; fills the parent's reserved height.

**Error pages** (`Pages/Errors/NotFound.cshtml`, `ServerError.cshtml`). Full layout with header and footer, no advertising, `noindex`. 404: `h1` "Page not found", sentence "The address may be wrong, or the page may have moved.", the SearchBox, and links to home, the Counter-Strike 2 hub and tools. 500: `h1` "Something went wrong", sentence "The error is on our side and has been logged. Try again in a minute.", a "Reload page" button and the request identifier in caption text. The 500 page is static HTML with inlined CSS so it renders when the application cannot.

**Skeleton** (`<vc:skeleton>`). Parameters: `Shape: Text|Tile|Row|Chart|Image`, `Count = 1`. Blocks in `--color-raised` with the exact dimensions of the final content, radius small, opacity pulse 1 → 0.6 → 1 over 1.6 seconds (removed under reduced motion), `aria-hidden="true"`; the container holds `aria-busy="true"`. Skeletons appear only in regions filled by script (search suggestions, calculator recalculation, account widgets); server-rendered pages never ship skeletons for primary content.

### 4.11 Share card

Server-rendered PNG, 1200 by 630 px, always the dark theme, used as the `og:image` of item, case and index pages and for "Share" on inventory value. Rendered from an SVG template (`Components/ShareCard/`); the rasteriser is chosen by the architecture document. Safe margin 64 px. Layout:

| Region | Position (x, y, width, height) | Contents |
|---|---|---|
| Background | 0, 0, 1200, 630 | `#0d1117`; 1 px `#2b3442` inner border at 24 px |
| Brand | 64, 56 | Full logo, 40 px tall |
| Date | right edge 1136, 68 | "16 Dec 2026", 24 px, `#b1bac4`, right-aligned |
| Title | 64, 150, 760 wide | Subject name, 44 px weight 600, `#e6edf3`, maximum two lines, ellipsis |
| Value | 64, 290 | Main figure, 96 px weight 600, tabular figures |
| Change | 64, 410 | Arrow, signed percentage and window ("▲ +4.1% in 30 days"), 36 px, `#16c784` or `#ff5f70` |
| Chart | 64, 460, 1072, 110 | Line of the last 30 daily closes, stroke 4 px `#58a6ff`, area fill at 12 percent; no axes |
| Image (item and case cards) | 856, 130, 280, 210 | Left empty at launch: generated cards carry no item art until the question in `docs/08-data-sources-and-compliance.md` section 2.2 is settled; later the item render, contained |
| Footer | 64, 590 | "virtualeconomyindex.com" 22 px `#8b96a3`; right-aligned source note ("Lowest ask across 12 marketplaces") |

Inventory value card: title "My Counter-Strike 2 inventory", value is the total, change is 30 days, the image region shows "n items" in 36 px instead of a render; no account name and no Steam identifier appear. Index card: title is the index name, value in points with two decimal places.

## 5. Data formatting

All formatting happens on the server through one service (`IDisplayFormatter` in the Web project) so every page agrees. Locale for English is `en-US` separators (comma for thousands, point for decimals).

### 5.1 Prices

| Magnitude (absolute) | Decimals | Example |
|---|---|---|
| below 0.01 (game currency units) | up to 4 significant digits | $0.0004312 |
| 0.01 to 9,999.99 | 2 | $31.20, $1,204.50 |
| 10,000 and above | 0 | $18,450 |

- Symbol placement follows the currency: `$31.20`, `€31.20`, `£31.20`, `31.20 zł`, `kr 31.20`; currencies without a distinct symbol use the code after the amount (`31.20 CHF`). United States dollars are written `$` on pages and "US dollars" in sentences.
- Compact notation (K, M, B; one decimal place; the full value in `title`) is allowed only in StatisticTile, IndexCard, chart axes and the share card, from 100,000 upwards for prices (`$1.2M`). Table cells and the headline price are never compact.
- Negative amounts use the minus sign U+2212 before the symbol: `−$4.20`.
- A price range uses an en dash without spaces: `$28.90–$33.10`.

### 5.2 Percentages

One decimal place below 100 in absolute value, none from 100; always a sign for changes (`+4.1%`, `−12.3%`, `0.0%`); values above 999 show `>+999%`. No space before `%`. Shares and odds (not changes) have no sign; odds below 1 percent show two decimals (`0.26%`), and exactly zero shows `0%`.

### 5.3 Large numbers and units

- Counts (listings, volume in units): full with separators up to 999,999 in tables; compact from 1,000,000 in tables and from 10,000 in tiles (`12.4K`), full value in `title`.
- Market value figures: compact with two decimals from one billion (`$4.21B`), one decimal for millions.
- Index values: two decimal places (`1,042.37`; product specification section 2.2), no unit, the word "points" only in sentences.
- Float (wear) values: up to 6 decimals, trailing zeros trimmed to at least 2 (`0.15`, `0.070312`).
- Units are written out: "listings", "sold in 24 hours". No unit abbreviations other than K, M, B and currency symbols.

### 5.4 Dates and times

| Age or context | Display |
|---|---|
| under 60 seconds | "just now" |
| under 60 minutes | "4 minutes ago" |
| under 24 hours | "3 hours ago" |
| under 7 days | "2 days ago" |
| older, and all article and release dates | "16 Dec 2026" (month as three letters is the one permitted date shortening) |
| chart axis | "16 Dec"; year ranges "Dec 2026" |
| tooltips, data tables, `title` attributes | "16 Dec 2026, 14:05 UTC" |

Stored and rendered times are Coordinated Universal Time (TECH-3) and labelled "UTC". `relative-time.js` may replace the `title` with the visitor's local time followed by the zone name. Daily closes are labelled by their date in Coordinated Universal Time. Every date is a `<time datetime>` element in ISO 8601.

### 5.5 Missing values

A missing value is an em dash `—` in `--color-ink-muted` with `<span class="visually-hidden">No data</span>`. Never `0`, `N/A`, or an empty cell. A value that exists but rests on thin data shows the value plus a "Low confidence" Badge (warning variant) with a tooltip.

### 5.6 Colour and arrow rules for change

| Condition | Class modifier | Colour | Icon | Text |
|---|---|---|---|---|
| change rounds to above 0.0 | `--gain` | `--color-gain` | `arrow-up` (filled triangle ▲) | `+4.1%` |
| change rounds to below 0.0 | `--loss` | `--color-loss` | `arrow-down` (▼) | `−4.1%` |
| rounds to 0.0 | `--neutral` | `--color-neutral` | none | `0.0%` |
| missing | none | muted | none | `—` |

Only change values are coloured. Prices, totals and labels stay in ink colours. Profit and loss amounts follow the same rules with a signed amount. For screen readers the window is appended as hidden text ("in 24 hours").

## 6. Charts

### 6.1 Server-drawn SVG chart

| Aspect | Rule |
|---|---|
| Frame | Fixed height 320 px desktop, 240 px mobile; width 100 percent; a right gutter of 64 px for value labels and a bottom gutter of 24 px for time labels |
| Plot | `<svg viewBox="0 0 1000 300" preserveAspectRatio="none">` stretched over the plot area; every stroke has `vector-effect: non-scaling-stroke` |
| Value axis | Right side; 5 ticks at "nice" steps (1, 2, 2.5 or 5 times a power of ten); domain = data minimum and maximum padded by 8 percent; never forced to zero for prices; linear scale. Labels are SVG text in their own layer, caption size, muted, positioned by percentage so text never stretches; the label under the last-value marker is left out |
| Time axis | 5 labels (the second and fourth hidden on mobile), SVG text in a layer that never stretches, caption size, muted |
| Grid | Horizontal lines only, at the value ticks, 1 px `--color-border`; no vertical lines, no frame |
| Series | One `<path>` line, 2 px, `--color-accent`, round joins; the line is not coloured by direction |
| Area fill | A second `<path>` closed to the baseline, `--color-accent` at 10 percent opacity |
| Last-value marker | An 8 px dot (SVG circle, 2 px `--color-surface` ring) at the final point, and a pill in the value gutter with the last value (accent fill, on-accent text) |
| Points | Daily closes; at most 400 points, down-sampled on the server by largest-triangle-three-buckets for longer ranges |
| Gaps | Days with no observation carry the previous close forward and are listed as such in the data table |
| Text alternative | `role="img"` with `aria-label` = the summary sentence; the same sentence printed under the chart; a `<details>` data table (Date, Close, Source) of the same series, at most 90 rows with a link to the full export for Plus |

### 6.2 Sparkline rules

120 by 32, `viewBox="0 0 120 32"`, 2 units of padding on every side, one `<polyline>` with `fill="none"`, stroke 1.5 px, round joins. Colour by direction between first and last point: `--color-gain`, `--color-loss`, or `--color-ink-muted` when the change rounds to 0.0 percent. No fill, no axis, no dot, no title. Values scale to the series' own minimum and maximum; a flat series draws at mid-height.

### 6.3 Interactive chart (TECH-7)

- Library: TradingView Lightweight Charts 5 (Apache 2.0), vendored at `wwwroot/vendor/lightweight-charts/` with its `LICENSE` and `NOTICE`; budget 50 KB compressed (Verify the size and the module file name of the pinned version).
- Loading trigger: `price-chart.js` observes each `[data-enhance="price-chart"]` with `IntersectionObserver` (`rootMargin: "200px"`), then dynamically imports the library and fetches `data-series-url`. Nothing loads for charts never approached. No preload.
- Replacement: the chart is created inside `price-chart__frame` at the same fixed height; the SVG and HTML axes are removed only after the first successful render.
- Fallback: if the import, the fetch or chart creation fails or takes longer than 5 seconds, the script stops and the SVG stays. No error is shown.
- Options (Verify names against the pinned version):

| Option | Value |
|---|---|
| Series type | Area series; `lineColor` = accent, `lineWidth: 2`, `topColor` = accent at 20 percent, `bottomColor` = accent at 0 percent |
| `layout` | `background` transparent, `textColor` = `--color-ink-muted`, `fontFamily` = `--font-sans`, `fontSize: 12`, `attributionLogo: true` (kept; it is the licence attribution) |
| `grid` | `vertLines.visible: false`; `horzLines.color` = `--color-border` |
| `rightPriceScale`, `timeScale` | `borderVisible: false`; `timeScale.fixLeftEdge` and `fixRightEdge: true` |
| `crosshair` | Magnet mode; label background `--color-overlay` |
| `handleScroll` | `mouseWheel: false`, `pressedMouseMove: true`, `horzTouchDrag: true`, `vertTouchDrag: false` (the page keeps scrolling) |
| `handleScale` | `mouseWheel: false`, `pinch: true`, `axisPressedMouseMove: false` |
| `localization` | `priceFormatter` applying section 5; dates per section 5.4 |
| Animation | none |

- Tooltip: an HTML element pinned to the top left of the frame (not following the pointer) showing date, value and source; `aria-hidden`, because the data table is the accessible route.
- Added controls: three buttons "Zoom in", "Zoom out", "Reset" (Small, Tertiary, icon with label) so zoom never needs dragging; a "Logarithmic scale" Toggle only on the All range.
- Theme or currency change re-applies options through `applyOptions`.

### 6.4 Multi-series comparison

Maximum six series. Each marketplace has a fixed slot 1 to 6 stored with the marketplace record, stable across the site; colour follows the marketplace, never its rank. A seventh marketplace is not drawn: the visitor chooses up to six with a GET form of checkboxes (default: the six with the most listings). Lines 2 px, no area fill. A legend (`<ul class="chart-legend">`: 12 px swatch, name, last value in ink) is always shown above the plot. No dual axes; series of different scale are indexed to 100 at the range start. The data table gains one column per series.

### 6.5 Chart accessibility

- Summary sentence template: "{Subject}: {last value}, {up|down} {change} over {range}, range {low} to {high}. Source: {source}."
- Chart lines and markers meet 3:1 against every background layer (section 2.2).
- The range buttons, zoom buttons and data table are reachable by keyboard; the canvas itself is not a tab stop.
- No information exists only in hover.

## 7. Performance budgets and rules (TECH-6)

Targets at the 75th percentile on mobile: Largest Contentful Paint 1.8 seconds (limit 2.5), Interaction to Next Paint 150 ms (limit 200), Cumulative Layout Shift 0.05 (limit 0.1).

| Budget (compressed, first party) | Limit |
|---|---|
| HTML document | 60 KB (item page) |
| CSS | 30 KB: `site.css` on every page, and a small style sheet for each component that only a few pages use (`Styles/page-components/`), render-blocking in `<head>` |
| Script on every page | 12 KB total |
| Script per page including the chart library | 100 KB |
| Font | one file, 50 KB |
| Images in the first viewport | 60 KB total |

Scripts that may load before interaction: the inline theme script (section 9.5, under 400 bytes), `currency.js`, `relative-time.js`, `header-menu.js`, `menu.js`. Everything else loads on a trigger: `search-suggestions.js` on first focus; `price-chart.js` as an observer stub, the library near the viewport; `dialog.js`, `watch-button.js`, `toast.js`, `calculator.js`, `alert-form.js`, `form-validation.js` only on pages that contain their component. Consent and advertising scripts are outside the budget, `async`, after first paint and after consent.

Font loading: `<link rel="preload" as="font" type="font/woff2" crossorigin>` for the single Inter file; `font-display: swap`; the metric-matched fallback keeps line breaks stable.

Image rules: explicit `width` and `height` on every `<img>`; widths 64, 128, 256, 512; `loading="lazy" decoding="async"` everywhere except one priority image per page; item images are hot-linked from the Steam content delivery network at launch (section 4.4), while our own images (logos, portraits, share cards) are self-hosted as AVIF with WebP fallback, with hashed file names and a one-year immutable cache; icons from the sprite, never separate requests per icon.

Layout shift prevention rules:

1. Advertising slots have fixed width and height (section 3.5).
2. Chart frames, statistic tiles, cards and calculator results have fixed or minimum heights stated in section 4.
3. Script-filled regions reserve their final size (account region 104 px, converted prices keep `min-width`).
4. Nothing is inserted above existing content after load; banners overlay.
5. Fonts use the metric-matched fallback.
6. The header is 56 px at every width.

Per-page checklist (every page task ticks each line in its completion note):

- [ ] All content and numbers present with JavaScript disabled.
- [ ] CSS and script sizes within budget (measured from the built output).
- [ ] The largest painted element is text or the one priority image; it is not an advertising slot or a banner.
- [ ] No request to a third-party host before consent.
- [ ] Layout shift measured at 375 and 1280 px widths is 0.05 or less with every slot enabled, showing the house promotion, and with a simulated late fill.
- [ ] Every image has dimensions; exactly zero or one priority image.
- [ ] Only allowed spacing steps and tokens used.
- [ ] Accessibility checklist (section 8) passes; automated axe scan reports no violations.
- [ ] The page appears in the visual test list (section 10).

## 8. Accessibility checklist

Target: Web Content Accessibility Guidelines 2.2 level AA, from the first release.

| Area | Requirement |
|---|---|
| Tables | Real `<table>` with `<caption>`, `<th scope="col">` and `<th scope="row">`; `aria-sort` on the sorted header; sort controls are links inside headers; scroll wrappers are focusable regions with a name; no layout tables; totals in `<tfoot>` |
| Charts | `role="img"` and summary; printed summary; data table in `<details>`; zoom by buttons, not only drag or pinch (criterion 2.5.7); 3:1 for lines |
| Colour | Text 4.5:1 (3:1 at 24 px or 18.66 px bold and larger); interface component boundaries and chart marks 3:1; gain and loss always carry arrow and sign (criterion 1.4.1); rarity always carries its text label; both themes and the blue-orange palette tested |
| Focus | Visible 2 px ring with 2 px offset on every interactive element; focus is never hidden under the sticky header or the anchor slot (`scroll-padding-top: 72px`, `scroll-padding-bottom: 66px` when the anchor is present; criterion 2.4.11); focus returns to the trigger when a dialog or menu closes |
| Keyboard | Everything operable by keyboard in a logical order matching visual order; skip link first; Escape closes menus, tooltips and dialogs; no keyboard traps; single-key shortcut `/` is active only outside inputs and Control+K is the alternative |
| Forms | Visible labels; `aria-describedby` for help and errors; `aria-invalid`; server error summary with links; errors state the problem and the fix in text; `autocomplete` on email; sign-in needs no memory or puzzle test (criterion 3.3.8); no data re-entry within a flow (criterion 3.3.7) |
| Motion | Reduced-motion rule in section 2.5; no automatic movement lasting over 5 seconds; no flashing; prices refreshed by script use `aria-live="off"` except calculator results and toasts (`polite`) |
| Touch targets | Minimum 24 by 24 CSS px for every target (criterion 2.5.8); 44 by 44 for primary actions, header buttons, pagination and form controls on mobile; 8 px minimum gap between adjacent targets in tables |
| Reflow and zoom | No horizontal page scroll at 320 px width except inside table scroll wrappers; usable at 200 percent zoom; text spacing overrides do not clip content |
| Structure | One `h1`; headings do not skip levels; landmarks `header`, `nav` (each labelled), `main`, `aside`, `footer`; `lang` on `<html>`; page titles unique |
| Images and icons | Meaningful images have `alt`; decorative ones `alt=""`; icons `aria-hidden` with adjacent or visually hidden text |
| Statement | `/legal/accessibility/` states the target, known gaps and a contact address |

Utility class `visually-hidden` (clip pattern) is defined in `base/accessibility.css`.

## 9. CSS architecture

### 9.1 File layout

```
site/src/VirtualEconomyIndex.Web/Styles/
  site.css                      entry file: imports only, in the order below
  tokens/tokens.css             @theme block: every token, dark values
  tokens/theme-light.css        light overrides
  tokens/change-palette.css     blue-orange overrides
  tokens/rarity-cs2.css         Counter-Strike 2 rarity tokens (one file per game)
  base/reset.css  base/typography.css  base/accessibility.css  base/numeric.css  base/prose.css
  layout/page.css  layout/site-header.css  layout/site-footer.css  layout/advertising-slot.css
  components/{kebab-name}.css   exactly one file per component in section 4
  components/index.generated.css   generated, not committed
```

Build (FND workstream, TECH-5): an MSBuild target runs before the Tailwind standalone binary; it writes `components/index.generated.css` containing one `@import "./{file}.css" layer(components);` line per file in `components/`, sorted by name; then runs `tailwindcss --input Styles/site.css --output wwwroot/styles/site.css --minify`. `site.css` declares `@layer theme, base, layout, components, utilities;`, imports `tailwindcss`, declares `@source "../Pages"` and `@source "../Components"`, then imports tokens, base, layout and the generated index. The output file name is hashed for caching. The build fails if the compressed output exceeds 30 KB.

### 9.2 How utilities and component classes coexist

- Component markup (anything in `Components/` and `Pages/Shared/`) uses named component classes only. Their CSS is plain CSS using `var(--token)`; `@apply` is not used.
- Page templates (`Pages/<area>/`) use Tailwind utilities for layout only: display, grid, flex, gap, margin, padding, width, order, and responsive prefixes. Colour, typography, border, radius and shadow utilities are not written in page templates, with one exception: `text-ink-secondary` and `text-ink-muted` on plain paragraphs.
- Utilities sit in a later cascade layer, so a page may adjust a component's outer margin with a utility; it may not restyle its inside.
- Inline `style` attributes are never used: the content security policy (`style-src 'self'`) blocks them. A token is chosen with a class, and a server-computed position in a chart is an SVG attribute (`x="25%"`).

### 9.3 Naming

Block, element, modifier as in section 4.0; kebab case; full words. Custom properties scoped to a component start with the block name (`--price-chart-frame-height`). Script hooks use `data-enhance` and `data-*` attributes, never classes. Test hooks use `data-test`.

### 9.4 When to create a component class

Create a new component (view component, CSS file, style guide example, in one task) when any of these is true: the same markup would appear in two or more files; the element has states; the element has more than layout styling. Otherwise use layout utilities in the page. A page task that needs a new component stops and requests a DES task; it does not create styles under `Pages/`.

### 9.5 Theming

- `<html data-theme="dark|light|system">`; the server renders `dark` (Night, section on colours). Dark values are on `:root`. Light values apply to `[data-theme="light"]` and, inside `@media (prefers-color-scheme: light)`, to `[data-theme="system"]`. `theme-light.css` writes the light declarations once as a mixin-free block repeated under both selectors by the build target (the token file is the single source; the repeat is generated).
- `color-scheme: dark` on `:root`, `light` under the light selectors (including `system` on a light device), so native controls and scrollbars match.
- Cookie `theme` (values `dark`, `light`, `system`; one year; `SameSite=Lax`; not `HttpOnly`). No cookie means dark. The cookie is a preference cookie set only by the visitor's action.
- No flash: the server always renders `data-theme="system"`, because HTML is cached by the in-process output cache and is identical for every visitor (HOST-2). The first element in `<head>` is an inline script of under 400 bytes that reads the `theme` and `change-palette` cookies and sets both attributes before first paint. It is the only inline script and the only render-blocking script.
- Without JavaScript the visitor sees the theme of their device. The cache never varies on the `theme` cookie (HOST-2).
- Images and charts take colours from tokens; the share card is always dark.

### 9.6 Parallel work rules

1. One component is one task and touches only its own files: `Components/{Name}/`, `Styles/components/{kebab-name}.css`, `wwwroot/scripts/{kebab-name}.js`, `Pages/StyleGuide/Examples/_{Name}.cshtml`, and its tests. No shared file is edited: the CSS index is generated and the style guide discovers examples by file path.
2. Token files, `base/`, `layout/` and `site.css` are edited only by tasks marked `tokens: yes`, serialised like schema tasks (REPO-4).
3. A component may use another component only through its view component, never by copying its classes.
4. A new icon is added to the sprite by a serialised DES task; components reference icons by name.

## 10. Living style guide and visual tests

### 10.1 Style guide

- Route `/style-guide/` (index) and `/style-guide/{kebab-name}/` (one component). Enabled when configuration `StyleGuide:Enabled` is true: local development only (there is no staging environment, MIN-3, HOST-4); production returns 404. `noindex, nofollow`, excluded from sitemaps and `robots.txt` disallowed.
- The page handler lists every `Pages/StyleGuide/Examples/_{Name}.cshtml` partial by file path (REPO-3) and renders each one.
- Each example partial renders every state of its component, each wrapped as:

```html
<section class="style-guide-case" data-style-guide-case="price-display--large-gain">
  <h3>Large, gain</h3>
  <div class="style-guide-case__stage">…component…</div>
</section>
```

- Required cases per component: every variant and size; default; hover and focus (forced with `data-force-state`, which the style guide stylesheet maps to the same rules); active or selected; disabled; loading; empty; error; stale; longest realistic content (a 60-character item name, a seven-digit price); missing values; the no-JavaScript rendering.
- Fixture data is static and deterministic (fixed clock 16 Dec 2026, 14:05 UTC), from `Pages/StyleGuide/Fixtures/`.
- Foundation pages: `/style-guide/tokens/` (every colour with its value and contrast, type scale, spacing), `/style-guide/layout/` (page skeleton with every advertising slot in each mode).
- Acceptance rule: a component task is done when its style guide cases match this document and its baselines are committed.

### 10.2 Screenshot comparison with Playwright (TECH-8)

- Location: `site/tests/VirtualEconomyIndex.EndToEnd/Visual/`. One parameterised test enumerates every `data-style-guide-case` on every style guide page.
- Matrix: viewport widths 375 and 1280; themes dark and light; plus one run of the change components with the blue-orange palette. Reduced motion emulated; animations disabled; fonts loaded before capture (`document.fonts.ready`).
- Capture: `Locator.ScreenshotAsync` of the case's stage. Baselines: `Visual/Baselines/{case}.{theme}.{width}.png`, committed with the component task.
- Comparison: Playwright for .NET has no built-in screenshot assertion (Verify), so a helper compares pixels with an image library (a `packages: yes` task, REPO-5); a case fails when more than 0.1 percent of pixels differ by more than 3 percent per channel, and the test writes actual and difference images as build artefacts.
- Baselines are generated only inside the pinned Playwright container image so rendering is identical on every machine; a script `infrastructure/update-visual-baselines.sh` does it.
- Page-level tests: one full-page screenshot per template in section 11 at both widths and themes with fixture data, plus an axe accessibility scan and a layout shift assertion (0.05 or less).

## 11. Wireframes

`[AD: name]` is an advertising slot container. Desktop sketches are 1280 px wide with the rail; mobile sketches are 375 px.

### 11.1 Item page

```
DESKTOP
+--------------------------------------------------------------------------------+
| [mark] Virtual Economy Index  [Game v] Items Cases Marketplaces Indexes Tools  |
|                               Learn   [ Search............ ]  [$] [theme] [Sign in]
+--------------------------------------------------------------------------------+
|                         [AD: leaderboard 970x90]                               |
+------------------------------------------------------+-------------------------+
| Breadcrumb: Home / Counter-Strike 2 / Rifles / AK-47 / Redline                 |
| +----------+  h1 AK-47 | Redline          [RarityBadge]|  [AD: rail 300x600]   |
| | ItemImage|  PriceDisplay Large $31.20 ▲ +4.1% 24 hours|  (sticky)            |
| | 256      |  ▲ +7.9% 7 days   Lowest ask on Skinport  |                       |
| +----------+  FreshnessBadge: Updated 4 minutes ago    |                       |
|               [View on Skinport] Affiliate link        |                       |
|               [Watch] [Create alert]                   |                       |
| h2 Prices by exterior and quality                      |                       |
| VariantSelector (3 rows x 5 columns of price links)    |                       |
| h2 Compare marketplaces                                |                       |
| MarketplaceComparisonTable (7 columns)                 |  Related tools links  |
| h2 Price history        [7 days][30 days][90 days][1 year lock][All lock]      |
| PriceChart 320 px + summary + data table disclosure    |                       |
|            [AD: in-content 300x250]                    |                       |
| h2 Statistics   StatisticTile x8 (4 columns)           |                       |
| h2 Wear range   h2 Found in (cases, collection)        |                       |
| h2 Related items   ItemGrid (4 columns)                |                       |
| h2 About this item (prose)  Methodology link           |                       |
|            [AD: after-content 728x90]                  |                       |
+------------------------------------------------------+-------------------------+
| Footer: navigation columns / legal links / data line / disclaimer / operator   |
+--------------------------------------------------------------------------------+

MOBILE
+-----------------------------+
| [mark] [ Search....... ] [=]|
+-----------------------------+
|  [AD: leaderboard 320x100]  |
| Breadcrumb (one line)       |
| h1 AK-47 | Redline          |
| [RarityBadge]               |
| ItemImage 256 (centred)     |
| $31.20  ▲ +4.1% 24 hours    |
| Updated 4 minutes ago       |
| [View on Skinport  (Large)] |
|  Affiliate link             |
| [Watch] [Create alert]      |
| VariantSelector (stacked)   |
| Comparison table (3 columns)|
| Range buttons (scroll)      |
| PriceChart 240 px           |
|  [AD: in-content 300x250]   |
| StatisticTile x8 (2 columns)|
| Wear range / Found in       |
| ItemGrid (2 columns)        |
| About (prose)               |
|  [AD: after-content 300x250]|
| Footer (accordion)          |
+-----------------------------+
| [AD: anchor 320x50]      [x]|
+-----------------------------+
```

### 11.2 Home page

One question, "which game?". In this order:

1. A moving bar of prices (`PriceTape`; it can be stopped, and stands still for visitors who ask for less motion).
2. The stage: "Choose your game", the best known item of a game with its price and its price line across the whole window, in the light of that game, and every released game as an icon. With JavaScript the line draws itself once and the icons rise as it passes; pointing at an icon shows the item of that game, and the pointer on the line shows the price of that day. Without JavaScript everything stands there at once, and an icon is a link.
3. "What does $100 get you?": a slider, and what the money buys in different games.

The header holds only the name of the site, the search and the profile. Marketplaces, tools and articles are reached from a game and from the footer. A part without data is left out.

#### Start page of a game (`/cs2/`)

The same stage with one game: the prices of the game moving above it, its name, the search of its items, its best known item with price and price line, in the light of the game. Then, each left out when it has nothing to show:

1. Best known: eight items players know (`GameHub:KnownItemSlugs`, filled up with the most valuable), and a button to all items.
2. The categories as pictures.
3. Play: the games that ask about items of this game, as large panels.
4. Up and down this week, side by side.
5. What only this game has (sections of features), the price lists, articles, and where the prices come from.
6. "Choose another game": every released game as an icon, on the dark ground.

A game sold on several marketplaces also shows its four largest price gaps after the best known items.

#### Markets page of a game (`/cs2/markets/`)

For the games in `Markets:GameSlugs`. The largest gap opens the page with both prices, the difference and a link to the cheaper place. Then "Buy here, sell there" (only where the fee of the seller is confirmed, after that fee), "Do not pay too much" (plain differences) and "Who is cheapest?" (share of the items per marketplace). Order is the gap in money; an affiliate link never changes it. `Markets` in the configuration says which prices count: a gap above 50 percent is a wrong price and is never shown. The page names the fees we could not confirm.

#### Guide

`Components/Guide` and `guide.js`. The home page and the start page of a game ask "First time here? Show me around", on at most `Guide:OfferCount` pages, never again after a yes or a no. On a phone it stands at the foot of the window, never over the name of the game, and waits until the cookies have been answered. Seven stops on real pages (five in a game with one marketplace), each a ring and one card; Escape or "Skip" ends it, "Show me around" in the footer opens it again. Without JavaScript nothing shows.

Database (`/{game}/all-items/`, style `database`): a head in the dark of the game with "Database", the number of items and the search of this game, which replaces the one in the bar. Beside the list stand the choices as links with the number of items behind each: type (the nine largest, the others behind "More"), price (steps of ten of this game) and this week (went up, went down). On a phone they stand behind "Filter". A row has the picture, the name, its type, the price, the change this week and the star. Orders: highest price, lowest price, A to Z with a row of letters. There is no order by change: the largest changes belong to items that are hardly traded.

### 11.3 List page (`/cs2/rifles/ak-47/`)

```
DESKTOP
+--------------------------------------------------------------------------------+
| Header                                                                         |
|                         [AD: leaderboard 970x90]                               |
+------------------------------------------------------+-------------------------+
| Breadcrumb                                           |  [AD: rail 300x600]     |
| h1 AK-47 skin prices      two-sentence introduction  |   (sticky)              |
| Filter form: [Rarity v] [Exterior v] [Price from][to]|                         |
|   [ ] StatTrak  [Collection v]  [Apply filters] Clear|                         |
| "48 items" · Updated 4 minutes ago                   |                         |
| DataTable (sticky header): Item (image+name) | Rarity|  Sibling weapons links  |
|  | Price | 24 hours | 7 days | 30 days | Volume |    |                         |
|  Listings | Sparkline                                |                         |
| Pagination                                           |                         |
| h2 About AK-47 skins (prose)                         |                         |
|            [AD: after-content 728x90]                |                         |
+------------------------------------------------------+-------------------------+
| Footer                                                                         |
+--------------------------------------------------------------------------------+

MOBILE
+-----------------------------+
| Header                      |
|  [AD: leaderboard 320x100]  |
| Breadcrumb                  |
| h1 + introduction           |
| <details> Filters (form)    |
| "48 items" · Updated ...    |
| DataTable: Item | Price |   |
|  7 days | Sparkline         |
|  (first column sticky when  |
|   all columns are shown)    |
| Pagination: Previous        |
|  Page 1 of 3  Next          |
| About (prose)               |
|  [AD: after-content 300x250]|
| Footer                      |
+-----------------------------+
| [AD: anchor 320x50]      [x]|
+-----------------------------+
```

On mobile the filter form sits in a `<details class="filter-disclosure">` that is open when any filter is active.

### 11.4 Case page (`/cs2/cases/{case}/`)

```
DESKTOP
+--------------------------------------------------------------------------------+
| Header                                                                         |
|                         [AD: leaderboard 970x90]                               |
+------------------------------------------------------+-------------------------+
| Breadcrumb                                           |  [AD: rail 300x600]     |
| [ItemImage 256]  h1 Kilowatt Case                    |   (sticky)              |
|   PriceDisplay Large + changes + FreshnessBadge      |                         |
|   [View on marketplace] Affiliate link  [Watch][Alert]                         |
| h2 Compare marketplaces   MarketplaceComparisonTable |                         |
| h2 Price history          PriceChart 320 px          |                         |
| h2 Expected value                                    |                         |
|  StatisticTile x4: Case price + key price | Expected |  Related: return        |
|  value | Return | Chance of profit   Methodology link|  calculator link        |
|  [Open the return calculator] (Primary)              |                         |
| h2 Contents                                          |                         |
|  DataTable grouped by rarity tier (RarityBadge rows):|                         |
|  Item | Odds | Price range | Share of expected value |                         |
|            [AD: in-content 300x250]                  |                         |
| h2 Price versus expected value  PriceChart (2 series)|                         |
| h2 Similar cases   ItemGrid                          |                         |
|            [AD: after-content 728x90]                |                         |
+------------------------------------------------------+-------------------------+
| Footer                                                                         |
+--------------------------------------------------------------------------------+

MOBILE
+-----------------------------+
| Header                      |
|  [AD: leaderboard 320x100]  |
| Breadcrumb / h1             |
| ItemImage 256               |
| Price + changes + freshness |
| [View on marketplace]       |
| [Watch] [Create alert]      |
| Comparison table (3 columns)|
| PriceChart 240 px           |
| StatisticTile x4 (2 columns)|
| [Open the return calculator]|
| Contents table: Item | Odds |
|  | Price range              |
|  [AD: in-content 300x250]   |
| Price versus expected value |
| ItemGrid (2 columns)        |
|  [AD: after-content 300x250]|
| Footer                      |
+-----------------------------+
| [AD: anchor 320x50]      [x]|
+-----------------------------+
```

Case pages carry no gambling advertising or affiliate links of any kind (POS-5); the return calculator link is to our own tool.

## 12. Voice and microcopy

### 12.1 Tone

Plain, exact, neutral. State facts and their source. No hype, no advice to buy or sell, no exclamation marks, no slang, no second-guessing the visitor. Write as a reference work would.

| Rule | Do | Do not |
|---|---|---|
| Sentence case everywhere (headings, buttons, labels, table headers) | "Compare marketplaces" | "Compare Marketplaces" |
| Proper names keep their own capitals | "StatTrak", "Field-Tested", "Steam" | "stattrak" |
| Full words, no abbreviations (TECH-14) | "Updated 4 minutes ago", "24 hours", "7 days" | "4 min ago", "24h", "7d" |
| Numbers as digits, always | "5 alerts", "3 marketplaces" | "five alerts" |
| Say where a number comes from | "Lowest ask across 12 marketplaces" | "Best price" |
| No investment language | "Up 4.1% in 30 days" | "A great time to buy" |
| Name the index in full on first use per page | "VEI CS2 100" | "the index" |
| Money words | "price", "lowest ask", "highest bid", "after fees" | "deal", "steal", "profit guaranteed" |

Dates in sentences: "16 Dec 2026"; ranges "1 to 16 Dec 2026". Times: "14:05 UTC". Relative wording per section 5.4.

### 12.2 Buttons and links

- A button label is a verb plus an object, at most four words: "Create alert", "Import Steam inventory", "Apply filters", "Export CSV", "Get Plus".
- Outbound buttons name the destination: "View on Skinport". Never "Buy now", "Click here" or "Learn more".
- Links read sensibly out of context: "How we calculate liquidity", not "here".
- Destructive actions name the thing: "Delete alert"; the confirmation repeats it: "Delete the alert for AK-47 | Redline?"
- Toggle buttons state the action when off and the state when on: "Watch" / "Watching".

### 12.3 Messages

Error pattern: what happened, then what to do, in one or two sentences, no blame, no codes in the text.

| Situation | Text |
|---|---|
| Field error | "Enter a price above 0." |
| Email format | "Enter an email address, for example name@example.com." |
| Quota reached | "You have used 50 of 50 alerts. Delete one or get Plus for 500 alerts." |
| Source unavailable | "Prices from Skinport are delayed. Last update 3 hours ago." |
| Stale price | "Stale: last seen 2 days ago" |
| No history | "Not enough price history yet. This chart appears after 2 days of data." |
| Empty watchlist | "No items yet. Open any item and select Watch." |
| Private inventory | "This Steam inventory is private. Set it to public in Steam, then try again." |
| Success toast | "Alert created." / "Added to watchlist. Undo" |
| Sign-in link sent | "Check your email. The sign-in link works for 15 minutes." |
| Locked range | "Full history is part of Plus." |
| Affiliate label | "Affiliate link" |
| Advertising label | "Advertisement" |
| Conversion note | "Converted from US dollars at today's European Central Bank rate." |
| Low confidence | "Low confidence: fewer than 3 listings." |

Durations and thresholds in messages (15 minutes, 3 listings, 2 days) are read from configuration (TECH-13), never typed into resource strings as fixed numbers; resource strings use placeholders.

## Handover notes

Decisions made here that are not in `docs/01-decisions.md`:

1. Every reusable part is a view component invoked with `<vc:…>`; partials only for layout regions; three tag helpers (Button, RelativeTime, ItemImage).
2. Breakpoint, text and radius tokens use full-word names (`small`, `medium`, `large`, `wide`), replacing Tailwind's default abbreviations.
3. Theme has three values (dark, light, system); no cookie means dark; an inline head script guarantees no flash on cached HTML.
4. An enabled advertising slot shows a house promotion when no network fills it (MON-7); the desktop leaderboard is 90 px tall, not 250.
5. Icons are Lucide; the font is self-hosted Inter; chart line width is 2 px.
6. No bottom navigation bar and no htmx (TECH-6 excludes frameworks).
7. Freshness thresholds default to 15 minutes and 6 hours.
8. Visual tests need an image comparison package.

Suggested changes to the decisions file:

- Resolved since this document was written: HOST-2 now states that public HTML never varies by cookie and that theme, currency and signed-in state are applied on the client; MON-7 records the house promotion.
- Still open: the HTML cache lifetime must be shorter than the freshness "ageing" threshold. ("system" as a theme choice is now TECH-5, 2026-12-20.)
