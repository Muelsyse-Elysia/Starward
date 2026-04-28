# Code Reuse Thinking Guide

> **Purpose**: Identify existing Starward patterns and reduce duplication before it becomes technical debt.

## Why Think About Reuse?

Duplicated code usually appears because implementation starts before searching:

- A service method already exists but is reimplemented in a page.
- A setting key or resource value is duplicated.
- A Dapper query pattern is copied with small differences.
- A reusable XAML control already solves the visual need.

## Pre-Modification Rule

Before modifying any value, behavior, SQL, setting, resource, or helper, search first.

Search targets include:

- Feature/service names.
- Setting keys and config paths.
- SQL table/column names.
- XAML resource keys and control names.
- Existing helper method names.
- Existing messages/commands.

Checklist:

- [ ] How many files define or interpret this value?
- [ ] Is there an existing helper/service/control/resource?
- [ ] If 2+ places need the same logic, should it be shared before changing behavior?
- [ ] After modification, did all callers update consistently?

## Pre-Coding Checklist

### 1. Does This Pattern Already Exist?

- [ ] Search for similar method names.
- [ ] Check existing feature services.
- [ ] Check `src/Starward/Controls` for reusable controls.
- [ ] Check database service/migration patterns.
- [ ] Check `AppConfig` and settings/config classes.

If existing code is close, reuse, extend, or extract it. Do not create a duplicate just because the old code is in another feature.

### 2. Am I Defining a Type That Exists?

- [ ] Check feature models and `src/Starward.Core`.
- [ ] Check Dapper result models near existing queries.
- [ ] Check API/RPC contracts if crossing process boundaries.
- [ ] Check XAML-bound properties and generated MVVM members.

### 3. Is This a Repeated Pattern?

| Count | Action |
| --- | --- |
| 1 | Local implementation is fine if ownership is clear |
| 2 | Consider extraction if semantics are identical |
| 3+ | Extract or document why implementations must stay separate |

### 4. Where Should Shared Code Live?

| Code Type | Likely Location |
| --- | --- |
| Feature business logic | Feature service/folder under `src/Starward/Features/<Domain>` |
| Cross-feature app service | Registered service via existing `AppConfig` pattern |
| Reusable UI | `src/Starward/Controls` or an existing feature control location |
| UI state pattern | Existing page/MVVM pattern in the feature |
| Database access | Database feature/service using Dapper connection pattern |
| Startup/config behavior | `AppConfig` partial classes or existing configuration services |
| RPC contract/host behavior | `src/Starward.RPC` |

## Common Reuse Patterns

### Service Helper Reuse

Use a service/helper when the same domain rule is needed by multiple callers. Keep UI-specific formatting out of service helpers unless the helper is explicitly UI-only.

### XAML Control Reuse

Extract a control when:

- The same visual block appears in multiple pages.
- It needs bindable properties.
- It owns a small, reusable interaction pattern.

Use dependency properties for public bindable values.

### Database Query Reuse

Share query helpers when:

- The filter and return shape are generic.
- Multiple services need the same lookup.
- The helper does not hide domain-specific side effects.

Keep separate when:

- The query encodes feature-specific business rules.
- The return shape exists only for one workflow.

### Configuration Reuse

Do not duplicate config path or fallback logic. Reuse existing `AppConfig` behavior unless the task explicitly changes configuration semantics.

## Red Flags

| Red Flag | What It Means |
| --- | --- |
| Copy-pasting a method | Search for extraction point |
| Same SQL fragment repeated | Consider helper/query method |
| Same XAML visual block repeated | Consider reusable control |
| Same setting key in multiple places | Centralize or use existing config pattern |
| Same error handling repeated | Consider shared service/logging pattern |
| Same conversion repeated | Name and centralize conversion |

## Refactoring Decision Guide

```text
Is it duplicated 3+ times?
|-- Yes -> Extract or centralize
+-- No -> Is it likely to be reused soon?
    |-- Yes -> Extract now if semantics are identical
    +-- No -> Keep local but make ownership clear
```

## Lessons Learned Template

When a duplicate or missed reuse is found:

```markdown
## Reuse Lesson: [Pattern]

**What was duplicated**:
[Describe]

**Where it should live**:
[Service/control/helper/resource]

**Why**:
[Shared semantics]

**When not to reuse**:
[Boundary cases]
```

## Batch Modification Checklist

After applying a repeated fix:

1. Search for the old pattern again.
2. Search for similar but not identical variants.
3. Verify all callers still match the shared semantics.
4. Document why any remaining variants stay separate.

## Core Principle

If you are about to copy-paste in Starward, stop and search for the existing service, control, resource, query, or configuration pattern first.
