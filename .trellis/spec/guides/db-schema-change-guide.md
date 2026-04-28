# Database Schema Change Thinking Guide

> **Purpose**: Ensure Starward SQLite/Dapper schema changes are fully deployed with migration and data cleanup.
>
> **Core principle**: Schema change = SQL migration + C# model/service update + data verification.

## Why This Guide?

Starward uses SQLite through `Microsoft.Data.Sqlite` and Dapper. Database initialization and migrations are managed by ordered SQL statements and `PRAGMA USER_VERSION` in `DatabaseService`.

If a schema change is incomplete:

- C# models may not match stored rows.
- Old rows may have incompatible values.
- New service logic may fail after upgrade.
- UI may display defaults or stale data because persistence semantics changed.

## Schema Change Checklist

### 1. Understand Existing Schema

- [ ] Inspect current table definition and migration sequence.
- [ ] Search all reads and writes of the table/column.
- [ ] Identify nullable/default behavior.
- [ ] Identify whether existing rows require conversion.

### 2. Update Migration SQL

- [ ] Add SQL to the existing ordered migration list.
- [ ] Keep `PRAGMA USER_VERSION` expectations consistent.
- [ ] Use explicit SQLite storage types.
- [ ] Rebuild tables when SQLite cannot alter the column directly.
- [ ] Recreate indexes/triggers needed by the old table.

### 3. Update C# Code

- [ ] Update Dapper model properties and nullability.
- [ ] Update service reads/writes.
- [ ] Update UI state and display formatting if semantics changed.
- [ ] Update configuration or import/export code if it stores related data.

### 4. Clean Up Existing Data

- [ ] Convert old values when needed.
- [ ] Fill defaults before enforcing non-null semantics.
- [ ] Check embedded JSON/text blobs if they carry the same field meaning.
- [ ] Preserve user data whenever practical.

### 5. Verify

Useful SQL checks:

```sql
PRAGMA table_info(table_name);
SELECT typeof(column_name), COUNT(*) FROM table_name GROUP BY typeof(column_name);
SELECT * FROM table_name WHERE column_name IS NULL LIMIT 10;
```

Also verify:

- [ ] App starts with an existing database.
- [ ] New writes use the new schema.
- [ ] Old rows remain readable or are migrated.
- [ ] UI and services interpret the values consistently.

## Timestamp or Unit Changes

Time/unit changes are semantic changes, not just schema changes.

Check:

- [ ] Stored unit: seconds, milliseconds, ticks, text, or API-defined value.
- [ ] C# model type and property naming.
- [ ] External API normalization.
- [ ] UI display formatting and sorting.
- [ ] Existing rows and any JSON fields containing the same timestamp.

## SQLite Patterns

### Add Nullable Column Then Backfill

```sql
ALTER TABLE Example ADD COLUMN NewValue TEXT;
UPDATE Example SET NewValue = 'default' WHERE NewValue IS NULL;
```

If a true `NOT NULL` constraint is required, rebuild the table after backfilling.

### Rebuild Table for Type/Constraint Changes

```sql
CREATE TABLE Example_New (
    Id TEXT PRIMARY KEY,
    NewValue INTEGER NOT NULL
);

INSERT INTO Example_New (Id, NewValue)
SELECT Id, CAST(OldValue AS INTEGER)
FROM Example;

DROP TABLE Example;
ALTER TABLE Example_New RENAME TO Example;
```

Adapt names, indexes, and constraints to the real table.

### JSON Field Migration

When a JSON/text column contains nested values with changed meaning:

```sql
SELECT json_extract(Data, '$.fieldName') FROM Example LIMIT 5;

UPDATE Example
SET Data = json_set(Data, '$.fieldName', 'newValue')
WHERE json_extract(Data, '$.fieldName') = 'oldValue';
```

## Common Pitfalls

| Pitfall | Prevention |
| --- | --- |
| Code changed without migration | Add ordered SQL and verify upgrade path |
| Migration added but C# model unchanged | Update Dapper model and service code |
| Old rows not converted | Add data migration and verify distribution |
| Nullable semantics changed silently | Search all readers and UI display paths |
| Multi-table write not atomic | Use a transaction for coupled writes |

## Quick Reference

```text
Before schema change:
1. Search all usages.
2. Understand existing rows and migration version.
3. Plan SQL + C# + UI/service updates.

During schema change:
4. Add ordered SQL migration.
5. Update Dapper models and services.
6. Add data cleanup if needed.

After schema change:
7. Verify schema and data.
8. Verify app startup and affected flows.
9. Re-search old field/meaning if semantics changed.
```

## Core Principle

A Starward database change is complete only when migration, C# model mapping, existing data, and UI/service interpretation all agree.
