# Cross-Layer Thinking Guide

> **Purpose**: Pre-implementation checklist for Starward features that span multiple layers.
>
> **Core principle**: Verify the whole data path before editing one layer.

## When to Use This Guide

Use this guide when a feature touches several of these layers:

- WinUI/XAML pages, controls, windows, or dialogs.
- C# code-behind, observable properties, commands, or generated MVVM members.
- Application services resolved through `AppConfig`/DI.
- SQLite/Dapper persistence and migrations.
- App configuration, registry, portable/removable storage paths, or WebView2 data folders.
- RPC sidecar, Windows integration, file system, or external APIs.

## Layer Identification

Before writing code, mark every affected layer:

- [ ] UI: XAML, page/window/control layout, binding, resources.
- [ ] UI state: observable properties, commands, messenger, page lifecycle.
- [ ] Services: feature services, `AppConfig`, logging, background work.
- [ ] Persistence: SQLite SQL, Dapper models, migrations, transactions.
- [ ] Configuration: `config.ini`, registry, cache/data paths, startup environment.
- [ ] RPC/Windows/external: named-pipe gRPC, OS APIs, files, network/API contracts.

## Data Flow Direction

Describe the read and write flows in Starward terms.

```text
Read flow: SQLite/API/config -> service -> page/view model state -> XAML display
Write flow: user action -> command/event handler -> service -> database/config/API -> UI refresh
```

Questions:

- [ ] Is the flow read-only, write-only, bidirectional, or event-driven?
- [ ] Which layer owns validation?
- [ ] Which layer owns display formatting?
- [ ] Which layer logs failures?
- [ ] Which layer refreshes UI state after a write?

## Data Format at Each Boundary

| Boundary | Questions |
| --- | --- |
| SQLite <-> C# model | Are column types, nullability, and Dapper mapping aligned? |
| Service <-> UI state | Are nullable/default/error states explicit? |
| External API <-> service | Are units, time zones, IDs, and error models normalized? |
| Config source <-> AppConfig | Are fallback and precedence rules preserved? |
| RPC sidecar <-> caller | Is the contract explicit and compatible? |

## Timestamp and Unit Checks

When time or duration values move across layers:

- [ ] Identify unit: seconds, milliseconds, ticks, `DateTimeOffset`, or formatted string.
- [ ] Identify timezone: UTC, local, API-defined, or display-only.
- [ ] Avoid changing stored meaning without migration and caller review.
- [ ] Format for display only at the UI boundary.

## Edge Cases

- [ ] Empty, missing, or invalid data.
- [ ] Database operation failure.
- [ ] Service unavailable or external API failure.
- [ ] Page unloads while async work is running.
- [ ] Portable/removable path is read-only or unavailable.
- [ ] Existing configuration is malformed.
- [ ] Migration sees old data shape.

## Common Starward Patterns

### Pattern A: Data Read Flow

```text
1. Page loads or command executes.
2. Code-behind/service requests data.
3. Service opens DB connection through DatabaseService/AppConfig pattern.
4. Dapper maps rows to C# models.
5. Page state updates observable properties.
6. XAML binding displays formatted values.
```

Common issues:

- UI expects non-null data before load completes.
- Stored timestamp unit differs from display assumptions.
- Service failure is swallowed without a user-visible fallback or log.

### Pattern B: Data Write Flow

```text
1. User action invokes command/event handler.
2. UI validates for user experience.
3. Service validates authoritative rules.
4. Database/config/API write occurs.
5. Service logs or propagates failures.
6. UI state refreshes after success.
```

Common issues:

- UI-only validation misses service constraints.
- Multi-step writes lack transaction boundaries.
- UI is not refreshed after successful write.

### Pattern C: Configuration Flow

```text
1. Startup resolves install/portable/removable mode.
2. AppConfig loads config file and/or registry values.
3. Cache/data/WebView2 paths are resolved.
4. Services use resolved paths.
```

Common issues:

- Changing path logic without checking portable mode.
- Breaking fallback behavior that keeps startup resilient.
- Setting WebView2 data path too late.

## Review Questions

Before finishing a cross-layer change:

1. Have all data outlets been checked: DB, service return, UI state, logs, files, RPC/API?
2. Does existing code now match the intended system behavior, not just the local diff?
3. Are migration, fallback, and cleanup paths covered?
4. Did you verify both success and failure paths?

## Checklist Template

```markdown
## Feature: [Name]

### Layers Involved

- [ ] UI/XAML
- [ ] UI state/MVVM
- [ ] Services
- [ ] Database
- [ ] Configuration
- [ ] RPC/Windows/external API

### Data Flow

[Describe read/write flow]

### Boundary Formats

| Boundary | Format/Contract |
| --- | --- |
| ... | ... |

### Edge Cases Considered

- [ ] Empty/null data
- [ ] Invalid format
- [ ] Operation failure
- [ ] User cancellation/page unload
- [ ] Portable/config fallback
```

## Core Principle

Cross-layer review validates that the system is correct now, not merely that the latest edit is locally consistent.
