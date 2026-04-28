# Backend Quality Guidelines

> Starward backend quality means reliable C#/.NET services, database migrations, logging, configuration behavior, and RPC sidecar code that follow the current repository patterns.

## Validation Commands

Use the closest practical .NET validation path for the changed scope. For documentation-only tasks, validate Trellis context files and links.

Appropriate checks may include:

- Building the affected solution or project with the repository's existing build tooling.
- Running relevant tests when present for the touched project.
- Running Trellis task validation for spec/context changes.

Do not use npm, pnpm, Vite, TypeScript, or JavaScript lint commands as Starward backend quality gates.

## Service Quality

- Use existing DI registration and retrieval patterns in `AppConfig`.
- Prefer `ILogger<T>` for class/service diagnostics.
- Keep service methods cohesive; extract helpers only when they match existing feature organization.
- Avoid moving UI concerns into backend services.
- Preserve cancellation, async, and error behavior where existing callers rely on it.

## Database Review

For database changes:

- Use `DatabaseService.CreateConnection()` for app database access.
- Add migrations to the existing ordered SQL sequence.
- Keep `PRAGMA USER_VERSION` expectations consistent.
- Review all reads/writes for schema or semantic changes.
- Use transactions for multi-step writes that must succeed or fail together.

## Error Handling and Logging

- Log unexpected failures with enough context to diagnose.
- Preserve intentional silent fallback/default behavior documented in existing code and specs.
- Do not replace all fallback paths with thrown exceptions.
- Do not introduce console-style logging as a substitute for Serilog/`ILogger<T>`.

## Configuration and Startup Review

When touching startup/configuration code:

- Test installed, portable, and removable-storage assumptions where relevant.
- Preserve `config.ini` and registry loading semantics unless intentionally changing them.
- Ensure WebView2 user data folder setup still happens before it is needed.

## Quick Reference

| Concern | Starward Check |
| --- | --- |
| Build | .NET build path, not JavaScript tooling |
| Logging | Serilog + `ILogger<T>` |
| Database | Dapper + SQLite + ordered migrations |
| Config | `AppConfig`, registry, `config.ini`, WebView2 data |
| RPC | ASP.NET Core gRPC over named pipes |

## Real Reference Files

- `src/Starward/AppConfig.ServiceProvider.cs`
- `src/Starward/AppConfig.Configuration.cs`
- `src/Starward/Features/Database/DatabaseService.cs`
- `src/Starward.RPC/Program.cs`
