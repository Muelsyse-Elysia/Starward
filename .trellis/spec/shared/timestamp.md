# Date and Time Handling

> Starward reality: date/time values move through C# services, SQLite/Dapper persistence, WinUI display code, and external APIs. This is not a JavaScript timestamp or ORM guide.

## Core Rules

- Store persistent timestamps in a SQLite-compatible format that matches the existing table and migration pattern.
- Keep units explicit when a value is numeric: seconds, milliseconds, and ticks must never be interchangeable.
- Convert to user-facing strings only at the UI/logging boundary.
- Preserve API formats required by external services; normalize only after the boundary is understood.

## SQLite and Dapper

Starward database changes use ordered SQL migrations and `PRAGMA USER_VERSION` in `DatabaseService`.

When adding time-related columns:

- Check nearby tables first and follow their storage convention.
- Make SQL defaults explicit if a default is required.
- Avoid changing the meaning or unit of an existing column without a migration and caller review.
- Keep Dapper model property types aligned with stored values.

## C# Application Logic

Prefer named helpers or clearly named variables when converting time units.

Examples of good naming:

- `expiresAtUnixSeconds`
- `createdAtUnixMilliseconds`
- `lastModifiedUtc`
- `durationSeconds`

Avoid generic names such as `timestamp` when the unit or timezone matters.

## UI and Logs

- Format dates for display in the WinUI layer or the final view model property consumed by XAML.
- Logs may use human-readable timestamps because Serilog owns log formatting.
- Do not store localized display strings as canonical database values.

## Semantic Change Checklist

Before changing a timestamp field:

- [ ] Search all reads and writes of the field.
- [ ] Identify the stored unit and timezone.
- [ ] Check database migrations and existing rows.
- [ ] Check API contracts and serialization boundaries.
- [ ] Check UI formatting and sorting behavior.
- [ ] Add or adjust migration logic if persisted meaning changes.

## Common Failure Mode

A common class of bug is mixing seconds and milliseconds in the same flow. For example, a value returned by an API in Unix seconds may be sorted or displayed as if it were Unix milliseconds. The fix is not just a local conversion; every boundary must agree on the unit.

## Real Reference Files

- `src/Starward/Features/Database/DatabaseService.cs`
- `src/Starward/AppConfig.Configuration.cs`
