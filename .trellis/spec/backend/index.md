# Backend Development Guidelines Index

> **Actual stack**: C#/.NET services, Dapper + Microsoft.Data.Sqlite, Serilog, ASP.NET Core gRPC sidecar over Windows named pipes.

Backend in Starward means non-XAML application services, persistence, configuration, logging, RPC sidecar code, and Windows integration. It is not an Electron main process, Node service layer, or JavaScript API host.

## Active Documentation Files

| File | Description | When to Read |
| --- | --- | --- |
| [directory-structure.md](./directory-structure.md) | Multi-project and feature/service layout | Starting or moving backend/service code |
| [database.md](./database.md) | SQLite, Dapper, migrations, type handlers | Database operations |
| [error-handling.md](./error-handling.md) | Real exception, fallback, and logging patterns | Handling failures |
| [logging.md](./logging.md) | Serilog and `ILogger<T>` conventions | Adding diagnostics |
| [environment.md](./environment.md) | Portable/removable/local config, registry, WebView2 | Startup/config changes |
| [type-safety.md](./type-safety.md) | C# nullability and source-generator realities | Type-related decisions |
| [quality.md](./quality.md) | Build and review checks | Before finishing work |

## Quick Navigation

| Task | Read |
| --- | --- |
| Add a database table or migration | [database.md](./database.md) |
| Use app services | [directory-structure.md](./directory-structure.md), [logging.md](./logging.md) |
| Change config paths/startup behavior | [environment.md](./environment.md) |
| Touch RPC sidecar behavior | [directory-structure.md](./directory-structure.md), [logging.md](./logging.md) |
| Decide whether to throw, log, or fallback | [error-handling.md](./error-handling.md) |

## Core Rules Summary

| Rule | Reference |
| --- | --- |
| Use existing `AppConfig` service registration and retrieval patterns | [directory-structure.md](./directory-structure.md) |
| Use Dapper through `DatabaseService.CreateConnection()` for app DB access | [database.md](./database.md) |
| Keep migrations in the existing `PRAGMA USER_VERSION` sequence | [database.md](./database.md) |
| Use Serilog at process setup and `ILogger<T>` in services/classes | [logging.md](./logging.md) |
| Preserve intentional fallback/default behavior where existing code uses it | [error-handling.md](./error-handling.md) |
| Do not replace named-pipe gRPC sidecar with HTTP or obsolete desktop-template IPC patterns | [directory-structure.md](./directory-structure.md) |

## Real Reference Files

| Concern | Example Files |
| --- | --- |
| Service registration/logging | `src/Starward/AppConfig.ServiceProvider.cs` |
| Environment/config paths | `src/Starward/AppConfig.Configuration.cs` |
| Database setup/migration | `src/Starward/Features/Database/DatabaseService.cs` |
| RPC sidecar | `src/Starward.RPC/Program.cs` |
| App activation/lifecycle | `src/Starward/App.xaml.cs` |
