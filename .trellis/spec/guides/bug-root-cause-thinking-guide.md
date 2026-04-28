# Bug Root Cause Thinking Guide

> **Purpose**: Analyze Starward bugs systematically and capture preventable lessons.

## Why Analyze Root Causes?

Root-cause analysis helps you:

1. Fix the real cause, not only the symptom.
2. Decide whether similar code paths need review.
3. Improve specs and thinking guides after non-trivial bugs.

## Bug Classification Framework

### Category 1: Platform or Library Behavior

Characteristics:

- The code uses a Windows, WinUI, WebView2, SQLite, Dapper, gRPC, or external API behavior that differs from assumptions.
- Often discovered through runtime behavior rather than compile errors.

Prevention:

- Check existing Starward usage first.
- Add integration/manual checks for critical paths.
- Document durable behavior in specs after discovery.

### Category 2: Implicit Assumptions

Characteristics:

- A function or service was used for a purpose it does not guarantee.
- A lifecycle assumption was implicit: page still loaded, config source available, path writable, service registered, row exists.

Prevention:

- Make function responsibility explicit.
- Validate at layer boundaries.
- Use dedicated methods for different checks.

### Category 3: Missing Specification

Characteristics:

- No clear rule existed for path precedence, fallback behavior, timestamp unit, database migration, or UI state.
- Different code paths implemented different interpretations.

Prevention:

- Add the missing rule to the relevant spec.
- Update code to enforce the rule consistently.

### Category 4: Lifecycle or Timing Issue

Characteristics:

- Page unloads while async work is running.
- UI state updates after the view is no longer active.
- WebView2 or configuration paths are initialized too late.
- Multi-step writes emit/refresh UI before the transaction is complete.

Prevention:

- Use page lifecycle cleanup.
- Avoid blocking or continuing UI work after unload.
- Emit/refresh only after durable writes succeed.

## Decision Tree

```text
Bug discovered
|
|-- Did a platform/library behave differently than assumed?
|   |-- Yes -> Document behavior and add verification/workaround
|   +-- No -> Continue
|
|-- Did code assume a service/function/lifecycle guarantee it did not own?
|   |-- Yes -> Make responsibility explicit and add checks
|   +-- No -> Continue
|
|-- Was there a clear spec for this behavior?
|   |-- No -> Add/clarify spec, then fix code
|   +-- Yes -> Continue
|
|-- Did timing/lifecycle/transaction order matter?
|   |-- Yes -> Fix ordering, cleanup, or atomicity
|   +-- No -> Analyze deeper
```

## Quick Classification Checklist

| Question | If Yes |
| --- | --- |
| Did SQLite/Dapper/WinUI/WebView2/Windows API behavior surprise us? | Platform/library behavior |
| Did we use a method for more than its contract promised? | Implicit assumption |
| Did two layers disagree on the meaning of a value? | Missing specification or semantic drift |
| Did the page unload, service fail, or transaction roll back mid-flow? | Lifecycle/timing issue |
| Did old persisted data behave differently from new data? | Migration/semantic issue |

## Preventable Bug Patterns

### Function Responsibility Confusion

Symptom: using a method that answers one question to imply another.

Prevention:

- Name methods by the exact question they answer.
- Add a dedicated method when the caller needs a different guarantee.
- Document fallback/default behavior.

### Missing System Constraints

Symptom: data is accepted that Starward later cannot interpret.

Prevention:

- List constraints before implementation.
- Enforce constraints in services and persistence, not only the UI.

### Lifecycle Timing

Symptom: UI updates, async callbacks, or service calls run after the page/window state changed.

Prevention:

- Use `Loaded`/`Unloaded` and existing `PageBase` patterns.
- Cancel, ignore, or guard late async results.
- Clean up event subscriptions and timers.

### Data Format Assumption

Symptom: service, database, and UI disagree on units, nullability, or format.

Prevention:

- Normalize external data at boundaries.
- Name units explicitly.
- Verify old persisted data during semantic changes.

## Post-Bug Analysis Template

```markdown
## Bug: [Short Description]

**Category**: Platform/library / Implicit assumption / Missing spec / Lifecycle timing / Migration-semantic

**What happened**:
[Describe the symptom]

**Root cause**:
[Explain why it happened]

**Could it have been prevented?**

- [ ] Yes -> How?
- [ ] No -> Why not?

**Fix applied**:
[Describe the fix]

**Prevention for future**:
[What spec/check/test would prevent similar bugs?]
```

## Where to Add Lessons

| Bug Category | Add To |
| --- | --- |
| Reuse or duplicated logic | `code-reuse-thinking-guide.md` |
| Cross-layer format/ownership | `cross-layer-thinking-guide.md` |
| Database/migration issue | `db-schema-change-guide.md` |
| Semantic meaning drift | `semantic-change-checklist.md` |
| Transaction/write consistency | `transaction-consistency-guide.md` |
| Domain-specific rule | Relevant package spec |

## Core Principle

Most preventable bugs come from implicit assumptions. Make ownership, lifecycle, format, and fallback behavior explicit.
