# Engineering rules by area

Apply the relevant sections alongside [AGENTS.md](../AGENTS.md).

## C# and .NET

- Use constructor injection, focused methods and immutable data where practical. Centralize meaningful constants and business identifiers. Comment non-obvious reasons.
- Await I/O end to end. Avoid .Result, .Wait() and unobserved tasks. Propagate CancellationToken where useful. Avoid repeated LINQ enumeration and queries.
- Respect nullable annotations. Validate early instead of masking missing checks with !. Never swallow exceptions. Use structured ILogger<T> logs without sensitive data.

## Blazor

- Keep Razor focused on presentation. Extract business logic, use code-behind for complex UI logic and isolated CSS where useful. Reuse controls, styles, dialogs, validation and notifications.
- Prefer EventCallback<T>. Avoid redundant StateHasChanged, database queries during rendering and shared mutable user state. Handle loading, empty and error states. Prevent duplicate submissions. Preserve accessibility, keyboard use, responsive layouts and visual consistency.

## Financial logic and dates

- Centralize formulas and formatting. Use decimal for new money calculations, preserve precision and define rounding explicitly. Check negatives, zero, large amounts and consistency between UI, storage and exports. Verify compatibility before changing existing representations.
- Centralize recurrences. Define time zones and boundaries explicitly. Keep clocks replaceable in deterministic logic. Check leap years, 28–31 day months and year transitions. See [manual scenarios](MAINTENANCE.md).

## MongoDB and identity

- Authorize reads and writes using authenticated ownership. Reject missing identities. Never trust owner IDs from the UI. Verify isolation across users and tenants.
- Avoid redundant queries. Use projections where sufficient. Review indexes for frequent queries, concurrency, atomicity and data integrity. Assess schema changes and migration impact before modifying stored data. Preserve existing documents.
