# Thinking Guides for Starward

> **Purpose**: Systematic thinking guides for Starward's WinUI/.NET/services/database codebase.
>
> **Core philosophy**: A short design check before editing prevents cross-layer regressions.

## Actual Scope

These guides apply to Starward's real layers:

```
WinUI/XAML pages and controls
        |
        v
C# page code-behind / MVVM generated state
        |
        v
Application services through AppConfig/DI
        |
        v
SQLite/Dapper persistence and configuration paths
        |
        v
RPC sidecar / Windows integration / external APIs
```

They are not Electron, React, IPC, or JavaScript template guides.

## Available Thinking Guides

| Guide | Purpose | When to Use |
| --- | --- | --- |
| [Cross-Layer Thinking](./cross-layer-thinking-guide.md) | Think through data flow across UI, services, database, config, and RPC boundaries | Before implementing features that span multiple Starward layers |
| [Pre-Implementation Checklist](./pre-implementation-checklist.md) | Verify readiness before editing | Before starting feature or bug-fix implementation |
| [Bug Root Cause Analysis](./bug-root-cause-thinking-guide.md) | Analyze bugs to understand preventability | After fixing any non-trivial bug |
| [Code Reuse Thinking](./code-reuse-thinking-guide.md) | Identify existing helpers, services, controls, and patterns | When repeated code or new helpers appear |
| [DB Schema Change](./db-schema-change-guide.md) | Ensure SQLite/Dapper schema changes are fully deployed | When modifying database schema or persisted meaning |
| [Semantic Change Checklist](./semantic-change-checklist.md) | Ensure all consumers are updated when changing field meaning | When changing units, defaults, enum meaning, or config semantics |
| [Transaction Consistency](./transaction-consistency-guide.md) | Ensure write paths stay consistent | When implementing multi-step database/service writes |

## Quick Reference: When to Use Which Guide

### Cross-Layer Issues

Use [Cross-Layer Thinking Guide](./cross-layer-thinking-guide.md) when:

- [ ] A feature touches WinUI, services, persistence, and/or RPC.
- [ ] Data format changes between UI display, service models, SQLite storage, and external APIs.
- [ ] Multiple pages or services consume the same value.
- [ ] You are not sure whether logic belongs in a page, service, model, or database migration.

### Before Writing Code

Use [Pre-Implementation Checklist](./pre-implementation-checklist.md) when:

- [ ] About to add a setting, service, page, control, model, or migration.
- [ ] About to define a new helper or shared constant.
- [ ] Similar Starward code likely already exists.

### Database Changes

Use [DB Schema Change Guide](./db-schema-change-guide.md) when:

- [ ] Adding/removing/changing SQLite columns or tables.
- [ ] Updating `PRAGMA USER_VERSION` migrations.
- [ ] Changing the meaning of persisted data.

### Semantic Changes

Use [Semantic Change Checklist](./semantic-change-checklist.md) when:

- [ ] Changing timestamp units or timezone assumptions.
- [ ] Changing enum or option meaning.
- [ ] Changing how null/default/fallback is interpreted.
- [ ] Changing config path or portable-mode semantics.

## Pre-Modification Rule

Before changing a value, type, setting, SQL column, resource key, or public behavior, search for existing usage and nearby patterns. Use semantic search or exact search depending on what you know.

This prevents partial updates across XAML bindings, generated MVVM properties, services, SQL migrations, and configuration code.

## Core Principles

1. **Search before writing**: find the existing Starward pattern first.
2. **Think before code**: identify affected layers and callers.
3. **Document assumptions**: make unit, path, fallback, and lifecycle assumptions explicit.
4. **Verify all layers**: UI, service, database, config, and RPC changes often travel together.
5. **Learn from bugs**: add durable lessons to these guides when a non-trivial issue is fixed.
