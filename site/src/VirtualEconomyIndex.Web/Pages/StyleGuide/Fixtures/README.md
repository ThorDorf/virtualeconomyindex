# Style guide fixtures

One file per component: `{Name}Fixtures.cs`, a `public static class {Name}Fixtures` with the static sample data of `Examples/_{Name}.cshtml` (convention C5 of `docs/tasks/DES-design-system.md`).
The data is fixed and deterministic: no random values, no database, no real marketplace.
Times are relative to the fixed style guide clock, 16 Dec 2026, 14:05 UTC.
Include the longest realistic content (a 60-character item name, a seven-digit price) and missing values.
An example reads only from its own fixtures class.
