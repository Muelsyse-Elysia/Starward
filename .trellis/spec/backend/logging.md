# Logging Guidelines

> Starward uses Serilog for process-level logging and `Microsoft.Extensions.Logging.ILogger<T>` for typed loggers. It does not use `electron-log`.

## Logger Setup

The main logging setup lives in `src/Starward/AppConfig.ServiceProvider.cs`.

The project configures `Log.Logger` with a file sink and an output template that includes:

- timestamp;
- level;
- executable/process id;
- source context;
- message;
- exception.

The same file registers logging into the DI container:

```csharp
sc.AddLogging(c => c.AddSerilog(Log.Logger));
```

## Getting a Logger

Existing code commonly uses:

```csharp
private readonly ILogger<MyType> _logger = AppConfig.GetLogger<MyType>();
```

or retrieves services from the same static provider pattern:

```csharp
var service = AppConfig.GetService<MyService>();
```

`AppConfig.GetLogger<T>()` currently returns `_serviceProvider.GetService<ILogger<T>>()!`. This is an established repository pattern and should not be flagged as a generic non-null assertion violation.

## Log Levels

| Level | Use Case |
| --- | --- |
| `Log.Error` / `logger.LogError` | Startup guard failures, unexpected exceptions, operation failures requiring diagnosis |
| `Log.Warning` / `logger.LogWarning` | Recoverable abnormal situations, duplicate instance, skipped optional work |
| `Log.Information` / `logger.LogInformation` | Important lifecycle events and user-relevant operations |
| `Log.Debug` / `logger.LogDebug` | Development/troubleshooting details where already used |

## Process-Level Logging

`src/Starward.RPC/Program.cs` uses Serilog directly during sidecar startup. Examples include:

- warning and exit when another RPC instance is running;
- error and exit when the process is not administrator;
- startup configuration around named pipes and gRPC.

Use process-level Serilog when DI may not be ready yet or when code is in top-level startup.

## Typed Logger Usage

Use `ILogger<T>` in services, page code-behind, and feature classes where DI/static retrieval is available. Prefer typed loggers over `Console.WriteLine`.

When logging exceptions, include the exception object when using `ILogger<T>` methods so stack traces are preserved.

## Crash Logging

`src/Starward/App.xaml.cs` has app-level unhandled exception handling that writes a crash log. Keep this behavior intact when modifying startup, activation, or main window code.

## Anti-Patterns

- Do not introduce `electron-log`, `console.log`, or JavaScript structured logging conventions.
- Do not create a second independent logging framework for a feature.
- Do not remove source context from the file output template without a repository-wide logging decision.
- Do not treat all quiet fallback paths as missing logging; first check whether the existing code intentionally avoids noisy logs.
