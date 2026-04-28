# Transaction Consistency Guide

> **Purpose**: Ensure Starward write paths stay consistent when data flows through services, SQLite, UI refresh, configuration, or RPC boundaries.

## Why This Guide?

A write can succeed in one path but fail to update another:

```text
User action -> service validation -> database/config write -> UI state refresh -> log/RPC/event side effect
```

If these paths disagree, users may see stale data, defaults, wrong dates, or partially applied changes.

## When to Use This Guide

### Trigger Symptoms

- [ ] Data is written but UI does not show it.
- [ ] UI shows default or stale values after a successful operation.
- [ ] Same record appears differently in different pages.
- [ ] Database has data but service returns a fallback.
- [ ] A config change works only after restart or only in one install mode.

### Trigger Patterns

- [ ] Multi-table database writes.
- [ ] Database write followed by UI refresh or message.
- [ ] Config write followed by service reload.
- [ ] External API/RPC operation plus local persistence.
- [ ] Timestamp, ID, or null/default semantic changes.

## Multi-Path Write Trap

A single operation may have several independent effects:

```text
                    +----------------------+
                    |      Service         |
                    +----------+-----------+
                               |
          +--------------------+--------------------+
          |                    |                    |
          v                    v                    v
   SQLite transaction    UI state refresh      log/RPC/config side effect
```

Problem: one path may use old data, uncommitted data, different units, or fallback defaults.

## Debugging Methodology

### Step 1: Identify the Bad Path

| Symptom | Likely Path |
| --- | --- |
| Database row is correct but UI is stale | UI refresh/state path |
| Database row is wrong | Service validation or DB write path |
| Config file is correct but app still uses old value | Reload/cache/startup path |
| RPC response differs from local UI | Contract/normalization path |
| Logs show fallback despite stored value | Error handling/default path |

### Step 2: Inspect Boundary Values

Check actual values at each boundary:

- Service input.
- SQL parameters and rows after write.
- Service return value.
- Observable/UI state after refresh.
- Config file/registry value after write.
- Logs or RPC response.

### Step 3: Compare Semantics

For each value, confirm:

- Unit and timezone if time-related.
- Null/default/missing meaning.
- ID generation and sort assumptions.
- Whether data is committed before refresh/side effect.

## Prevention Checklist

When implementing multi-step writes:

- [ ] Use a transaction when multiple database writes must succeed together.
- [ ] Emit messages, refresh UI, or call side effects only after durable success.
- [ ] Use the same normalized value for all paths.
- [ ] Name variables with units/meaning when ambiguity is possible.
- [ ] Log unexpected failure with enough context.
- [ ] Preserve intentional fallback behavior only when it is still correct.

## Starward Transaction Patterns

### Atomic Database Write

Use the existing SQLite/Dapper connection pattern and wrap coupled writes in a transaction.

```csharp
using var con = DatabaseService.CreateConnection();
using var trans = con.BeginTransaction();

try
{
    // Execute related writes with the same connection and transaction.
    trans.Commit();
}
catch
{
    trans.Rollback();
    throw;
}
```

Adapt to the existing local style of the file you are editing.

### Write Then Refresh UI

```text
1. Command/event handler calls service.
2. Service validates and writes data.
3. Service returns normalized result or success signal.
4. UI reloads affected observable state.
5. UI surfaces/logs failures according to existing pattern.
```

Do not update UI as if a write succeeded before the durable operation succeeds unless there is an explicit rollback strategy.

### Config Change Consistency

```text
1. Write config/registry value.
2. Update in-memory config if the app expects immediate effect.
3. Reinitialize dependent service if necessary.
4. Preserve portable/removable path semantics.
```

## Common Root Causes

| Cause | Fix |
| --- | --- |
| DB write and UI refresh use different models | Normalize in service return or reload from source of truth |
| Transaction not used for coupled writes | Use transaction and commit only after all writes succeed |
| Side effect emitted before commit | Move side effect after durable success |
| Timestamp/ID format differs between paths | Use one normalized value and explicit naming |
| Config write does not update cached runtime state | Refresh or document restart requirement |

## Lessons Learned Template

```markdown
## Consistency Lesson: [Scenario]

**Symptoms**:
[What user saw]

**Paths checked**:
- Database/config
- Service return
- UI state
- Logs/RPC/side effects

**Root cause**:
[Which path diverged]

**Fix**:
[How consistency was restored]
```

## Quick Reference

```text
1. Check source of truth: database/config/API.
2. Check service return and normalization.
3. Check UI state refresh.
4. Check logs/RPC/side effects.
5. Verify all paths share the same committed value and meaning.
```

## Core Principle

Multiple data paths must use one committed source of truth and one explicit meaning for each value.
