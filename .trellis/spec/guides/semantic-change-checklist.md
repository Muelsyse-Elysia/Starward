# Semantic Change Checklist

> **Purpose**: When changing how Starward interprets data, ensure all dependent code and persisted values are updated consistently.

## What is a Semantic Change?

A semantic change modifies what existing data means, not just how code is organized.

| Change Type | Example | Semantic? |
| --- | --- | --- |
| Add new field | Add a new optional UI setting | Usually no |
| Change field meaning | Existing value now means a different state | Yes |
| Change timestamp unit | Seconds to milliseconds | Yes |
| Change null/default meaning | `null` now means disabled instead of inherited | Yes |
| Add enum value | Add a new launch mode | Sometimes |
| Remove enum value | Remove a supported mode | Yes |
| Change config path precedence | Registry now overrides config file | Yes |

Key indicator: if existing code or existing rows would behave differently after the change, it is semantic.

## Phase 1: Before Implementation

### 1. Identify Dependencies

Search for:

- Field/property names.
- SQL column names.
- Setting keys and config file names.
- Resource keys and XAML bindings.
- Enum values and string constants.
- Service methods that read or write the value.

Document affected locations:

| File | Current Logic | Needs Update? |
| --- | --- | --- |
| `src/...` | Reads old meaning | Yes/No |

### 2. Identify Cross-Layer Impact

- [ ] SQLite schema and existing rows.
- [ ] Dapper models and service methods.
- [ ] UI bindings, observable properties, commands, and display formatting.
- [ ] Configuration loading, registry, `config.ini`, and fallback defaults.
- [ ] RPC/API/file import-export contracts.
- [ ] Logs, diagnostics, and user-facing messages.

### 3. Plan Migration

| Step | Question |
| --- | --- |
| Add new representation | Can old and new meanings coexist temporarily? |
| Update writers | Which code creates or modifies the value? |
| Update readers | Which code interprets the value? |
| Migrate existing data | Do old rows/configs need conversion? |
| Remove old support | Is backward compatibility still needed? |

## Phase 2: During Implementation

### Update Writers

- [ ] Database inserts/updates.
- [ ] Config writes.
- [ ] Service methods that create values.
- [ ] Import/API normalization.
- [ ] UI commands that submit values.

### Update Readers

- [ ] Database queries and filters.
- [ ] UI display and sorting.
- [ ] Service branching logic.
- [ ] Config fallback interpretation.
- [ ] RPC/API responses.

### Update Documentation and Comments

- [ ] Inline comments describing old behavior.
- [ ] Spec files or design notes.
- [ ] User-visible text if behavior changed.

## Phase 3: After Implementation

### Re-Search

Repeat the searches from Phase 1 and confirm old meanings are gone or explicitly retained for compatibility.

### Verify Complete Flow

1. Create data with new semantics.
2. Read back and verify interpretation.
3. Modify and verify again.
4. Restart app if configuration/persistence is involved.
5. Verify old data/config upgrade behavior if applicable.

## Common Semantic Changes

### Timestamp Unit Changes

Gotchas:

- Date math can be off by 1000x.
- Sorting and filtering can silently break.
- Display may look valid but be wrong.

Pattern:

- Make units explicit in names and docs.
- Normalize at external boundaries.
- Verify persisted rows and UI formatting.

### Null vs Missing vs Default

Gotchas:

- C# nullable types, SQLite `NULL`, and config fallback defaults may not mean the same thing.
- Replacing fallback behavior with exceptions can break startup resilience.

Pattern:

- Define what `null`, empty, missing, and default each mean.
- Keep C# nullability aligned with storage and UI behavior.

### Config Path or Source Precedence

Gotchas:

- Portable mode and installed mode may read different sources.
- Registry and `config.ini` fallback behavior may be intentional.
- WebView2 data folder setup timing matters.

Pattern:

- Test precedence explicitly.
- Preserve compatibility unless intentionally changed.

## Anti-Patterns

- Updating only writers and forgetting readers.
- Migrating database columns but not nested JSON/text payloads.
- Treating UI display strings as canonical values.
- Changing default/fallback behavior without checking startup paths.
- Leaving comments that describe the old meaning.

## Quick Reference

```text
Before changing semantics:
1. Search all usages.
2. Identify affected layers.
3. Plan compatibility/migration.

During change:
4. Update writers.
5. Update readers.
6. Update docs/comments.

After change:
7. Re-search old meaning.
8. Verify complete flow.
9. Verify old data/config behavior.
```

## Core Principle

Semantic changes are high risk because code can still compile while meaning changes. Make the meaning explicit at every boundary.
