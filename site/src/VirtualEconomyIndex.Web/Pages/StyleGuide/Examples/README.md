# Style guide examples

One file per component: `_{Name}.cshtml`, found by file path; never edit a style guide page (convention C5 of `docs/tasks/DES-design-system.md`).
Wrap every case as `<section class="style-guide-case" data-style-guide-case="{kebab-name}--{case-name}">` with an `<h3>` and a `<div class="style-guide-case__stage">`.
Cover each variant, size, default, hover, focus, selected, disabled, loading, empty, error, stale, longest content and missing values that apply.
Take all data from `Fixtures/{Name}Fixtures.cs`; the clock is fixed at 16 Dec 2026, 14:05 UTC; add `data-style-guide-palette="change"` to gain and loss cases.
Force a state with `data-force-state="hover"` or `"focus"` on the stage: the focus ring is generic, and each component's CSS adds `[data-force-state="hover"] .{block}` beside its own `:hover` selector.
