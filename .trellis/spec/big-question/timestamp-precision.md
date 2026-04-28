# Timestamp Precision and Units

> **Severity**: P1 - Data sync, sorting, display, or validation can fail when time units are mixed.

## Problem

A value may look like a valid timestamp but be interpreted with the wrong unit or timezone.

Typical symptoms:

- Dates display as 1970 or far in the future.
- Sorting by time is wrong.
- API validation fails because a timestamp is outside the expected range.
- Existing database rows behave differently from new rows.

## Root Cause

Starward moves time values across several boundaries:

```text
External API/config/file -> C# service -> SQLite/Dapper -> UI state -> XAML display/logs
```

Each boundary may use a different representation unless the unit and timezone are explicit.

Common representations:

| Representation | Risk |
| --- | --- |
| Unix seconds | Mistaken for milliseconds |
| Unix milliseconds | Mistaken for seconds or ticks |
| .NET ticks | Mistaken for Unix-based values |
| `DateTime`/`DateTimeOffset` | Timezone/Kind ambiguity |
| Formatted string | Useful for display/logs, risky for storage |

## Starward Guidance

- Keep units explicit in variable/property names when numeric.
- Normalize external API values at the service boundary.
- Store values in SQLite according to existing table conventions.
- Do not change persisted unit/meaning without a migration and caller review.
- Format for users only at the UI/display boundary.

## Detection Checklist

When a time bug appears:

- [ ] Inspect raw value and count digits/format.
- [ ] Identify whether the source returns seconds, milliseconds, ticks, local time, or UTC.
- [ ] Check SQLite stored type with `typeof(column_name)`.
- [ ] Check Dapper model property type and nullability.
- [ ] Check UI formatting and sorting code.
- [ ] Check old rows as well as newly written rows.

Useful SQL:

```sql
SELECT typeof(column_name), COUNT(*) FROM table_name GROUP BY typeof(column_name);
SELECT column_name FROM table_name ORDER BY column_name DESC LIMIT 10;
```

## Migration Guidance

If a persisted time unit changes:

1. Add an ordered SQL migration in the existing `PRAGMA USER_VERSION` sequence.
2. Convert only rows that still use the old format.
3. Update all C# readers and writers.
4. Verify old and new rows after upgrade.

Use clear predicates. For example, Unix seconds and milliseconds can often be distinguished by magnitude, but only after confirming the actual data range.

## Prevention

- [ ] Name numeric units explicitly, e.g. `expiresAtUnixSeconds` or `createdAtUnixMilliseconds`.
- [ ] Keep API normalization in one service path.
- [ ] Avoid storing localized display strings as canonical values.
- [ ] Add migration verification SQL for any time-unit change.
- [ ] Review UI sorting and display after changing time semantics.

## Related Specs

- `../shared/timestamp.md`
- `../guides/semantic-change-checklist.md`
- `../guides/db-schema-change-guide.md`
