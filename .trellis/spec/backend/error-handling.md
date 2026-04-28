# Backend Error Handling Guidelines

> Starward error handling is mixed by design: some paths throw, some log and continue, and some return defaults. Document and follow the local pattern instead of applying a blanket rule.

## Decision Model

| Situation | Preferred behavior |
| --- | --- |
| Startup/config fallback | Return default or continue when existing code does so |
| Optional cleanup/unload | `catch { }` may be acceptable if failure is non-critical |
| User-visible operation failure | Log and surface an appropriate message/result |
| Database migration/schema failure | Do not silently ignore; fail or log clearly |
| RPC sidecar startup violation | Log and exit early |
| Unexpected service failure | Log with `ILogger<T>` or Serilog before fallback/throw |

## Real Fallback Patterns

`src/Starward/Features/Database/DatabaseService.cs` contains setting read paths that catch exceptions and return a supplied default value:

```csharp
catch
{
    return defaultValue;
}
```

This is acceptable when:

- the value is non-critical app preference/configuration;
- the caller supplied a meaningful default;
- failure should not prevent app startup or basic UI rendering.

Do not convert these paths to unconditional throw-only behavior unless the product behavior intentionally changes.

## Real Silent Catch Patterns

The repository contains selected empty catch blocks such as cleanup or best-effort compatibility paths. These are not automatically violations.

Acceptable silent catches are usually:

- best-effort cleanup;
- optional environment probing;
- compatibility paths where logging would be noisy;
- UI unload/lifecycle cleanup where the object is already going away.

When adding a new silent catch, keep it narrow and local. If the operation affects persisted data, user-visible state, network calls, or migrations, log or propagate instead.

## Logging Before Exit

`src/Starward.RPC/Program.cs` demonstrates hard-stop startup checks:

- if another instance owns the mutex, log a warning and return;
- if not running as administrator, log an error and return.

This is the expected pattern for process-level guard failures: log the reason and exit cleanly.

## App-Level Crash Handling

`src/Starward/App.xaml.cs` handles unhandled WinUI exceptions by writing crash information to disk. Do not remove this safety net when changing startup or window activation code.

## Throw vs Return vs Log

Use this local rule of thumb:

1. **Can the app safely continue with a known default?** Return the default if the surrounding code already follows that pattern.
2. **Is the failure expected and user-actionable?** Return or display a controlled message.
3. **Is this a programming error or data integrity issue?** Throw or fail fast.
4. **Will ignoring the exception hide data loss/corruption?** Log and do not silently continue.
5. **Is this best-effort cleanup?** A narrow `catch { }` can match existing code style.

## Anti-Patterns

- Do not rewrite all fallback code into throw-only code.
- Do not add broad silent catches around database writes, migrations, downloads, RPC calls, or authentication-like flows.
- Do not expose raw exception stacks directly in user-facing UI unless an existing diagnostic surface expects it.
- Do not use JavaScript-style `{ success: false }` response objects as a new convention in C# service code.
