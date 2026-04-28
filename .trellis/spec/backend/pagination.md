# Pagination and Large List Guidance

> Starward reality: list performance depends on C# service queries, SQLite indexes, Dapper mapping, and WinUI display behavior.

## When This Matters

Use this note when adding or changing large user-facing lists, history views, search results, or database-backed collections.

## Guidance

- Prefer indexed queries for large SQLite tables.
- Avoid loading unbounded result sets into UI state.
- Use `LIMIT` and stable ordering when querying large tables.
- Include a deterministic tie-breaker in ordering when timestamps can collide.
- Keep UI loading and incremental-loading behavior responsive.
- Verify Dapper models match selected columns.

## Cursor vs Offset

| Approach | Use When | Caveat |
| --- | --- | --- |
| Cursor/keyset | Large user-facing lists, infinite load, history feeds | Requires stable ordering key |
| Offset | Small lists or admin-like page navigation | Degrades for deep pages |

## SQLite Query Review

- [ ] Is there an index that supports the filter and ordering?
- [ ] Is the ordering deterministic?
- [ ] Is `LIMIT` applied?
- [ ] Are nullable values handled in ordering/filtering?
- [ ] Does the UI avoid blocking on large loads?

## Related Specs

- `./database.md`
- `./quality.md`
- `../frontend/quality.md`
