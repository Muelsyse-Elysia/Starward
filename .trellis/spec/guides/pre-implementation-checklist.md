# Pre-Implementation Checklist

> **Purpose**: Ask the right questions before writing Starward code or specs.

## Why This Checklist?

Most quality issues are designed in before implementation starts:

| Problem | Root Cause | Cost |
| --- | --- | --- |
| Same setting duplicated across files | Did not search for existing configuration | Refactor and retest |
| Logic placed in page code-behind instead of a service | Did not identify ownership | Coupled UI and service behavior |
| Database meaning changed without migration | Did not check persistence semantics | Data inconsistency |
| XAML binding breaks after rename | Did not consider generated/bound references | Runtime UI failure |

## 1. Constants and Configuration

Before adding a constant, setting, resource key, path, or config value:

- [ ] Will this value be used by more than one page/service/project?
- [ ] Does an equivalent value already exist in `AppConfig`, settings services, resources, or feature constants?
- [ ] Is this value user-configurable, persisted, or derived from install/portable mode?
- [ ] Is a hard-coded value acceptable, or should it be named with a comment explaining why?

## 2. Logic and Ownership

Before implementing logic:

- [ ] Search for similar behavior in `src/Starward`, `src/Starward.Core`, and `src/Starward.RPC`.
- [ ] Decide whether the logic belongs in UI code-behind, a control, a feature service, database code, or configuration startup.
- [ ] If the same logic will be needed in multiple places, extract or reuse an existing helper/service.
- [ ] Keep business rules out of XAML event handlers when a service already owns the domain.

Example search targets:

```text
- Similar service method names.
- Existing settings keys or config paths.
- Existing XAML resource keys.
- Existing database migrations or SQL column names.
- Existing messenger messages or commands.
```

## 3. Types and Models

Before defining a type/model:

- [ ] Does a domain model already exist in a feature folder or `src/Starward.Core`?
- [ ] Does the type map to SQLite columns or an external API contract?
- [ ] Is nullability accurate for both persisted data and UI lifecycle?
- [ ] Could the member be referenced by XAML binding or source-generated MVVM code?

## 4. UI Components

Before creating or modifying UI:

- [ ] Is there an existing page/control/resource pattern to follow?
- [ ] Should this be a reusable `UserControl` or stay page-specific?
- [ ] Does it need dependency properties for binding?
- [ ] Does it handle loading, disabled, empty, and error states?
- [ ] Will it behave correctly on page load/unload and theme changes?

## 5. Database and Persistence

Before changing persistence:

- [ ] Does this require an ordered SQL migration and `PRAGMA USER_VERSION` update?
- [ ] Are existing rows compatible with the new schema/meaning?
- [ ] Are all reads and writes updated together?
- [ ] Is a transaction required for multi-step writes?

## 6. Error Handling and Logging

Before adding failure handling:

- [ ] Should the error be logged, surfaced to UI, converted to fallback, or thrown?
- [ ] Does existing code intentionally ignore this class of non-critical failure?
- [ ] Would changing fallback behavior affect startup or compatibility?

## Quick Decision Tree

```text
Adding a value?
|-- Existing AppConfig/setting/resource? -> Reuse it
|-- Used in multiple places? -> Shared feature/service/resource location
+-- Single local detail? -> Local named constant is acceptable

Adding behavior?
|-- Similar Starward pattern exists? -> Reuse or extend it
|-- Domain/business rule? -> Service or model layer
|-- View-only behavior? -> Page/control code-behind or XAML
+-- Persistence meaning changes? -> Migration + semantic checklist
```

## Anti-Patterns to Avoid

- Copying a page/service pattern without checking its lifecycle assumptions.
- Adding new config paths without checking portable/removable mode.
- Adding database columns without migration and data review.
- Treating generated MVVM or XAML-bound members as unused.
- Introducing obsolete web or JavaScript patterns into WinUI/.NET code.

## When to Use This Checklist

| Trigger | Action |
| --- | --- |
| Add a setting/config/resource | Run sections 1 and 6 |
| Implement feature logic | Run sections 2 and 3 |
| Create or modify UI | Run sections 3 and 4 |
| Change persistence | Run section 5 and the DB schema guide |
| Similar code exists | Stop and search before writing |

## Core Principle

Five minutes of Starward-specific checklist thinking saves much more time than refactoring a misplaced cross-layer change.
