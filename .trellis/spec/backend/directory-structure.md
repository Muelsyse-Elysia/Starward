# Backend Directory Structure

> Starward uses a multi-project .NET layout with WinUI application code, shared core libraries, setup projects, and a separate RPC sidecar.

## Repository Projects

Starward is organized around C# project files rather than Electron `main/preload/renderer` folders.

| Project | Purpose |
| --- | --- |
| `src/Starward/Starward.csproj` | Main WinUI desktop app, UI features, app configuration, local database feature code |
| `src/Starward.Core/Starward.Core.csproj` | Shared domain/core logic used outside the UI shell |
| `src/Starward.RPC/Starward.RPC.csproj` | Elevated sidecar process exposing gRPC over Windows named pipes |
| `src/Starward.Language/Starward.Language.csproj` | Localization/language resources |
| `src/Starward.Setup.Core/Starward.Setup.Core.csproj` | Setup-related shared logic |
| `src/Starward.Setup.Build/Starward.Setup.Build.csproj` | Setup/build support |

Do not create Electron-style `src/main`, `src/preload`, or `src/renderer` directories.

## Main App Layout

The main app keeps most feature code under `src/Starward`:

```text
src/Starward/
├── App.xaml.cs                         # App startup, single-instance activation, crash handling
├── AppConfig.Configuration.cs          # Config path, portable/removable mode, registry, WebView2 folder
├── AppConfig.ServiceProvider.cs        # DI container, Serilog, service locator helpers
├── Frameworks/
│   └── PageBase.cs                     # Shared WinUI page lifecycle base class
├── Controls/                           # Reusable XAML controls
│   └── ColorfulTextBlock.xaml.cs
└── Features/                           # Feature-oriented UI and services
    ├── Database/
    │   └── DatabaseService.cs          # SQLite/Dapper setup and migrations
    ├── GameLauncher/
    │   └── GameLauncherPage.xaml.cs
    ├── Setting/
    │   └── AdvancedSetting.xaml.cs
    └── ViewHost/
        ├── MainView.xaml.cs
        ├── MainWindow.xaml.cs
        └── SystemTrayWindow.xaml.cs
```

## Feature Organization

Use existing feature folders under `src/Starward/Features/<FeatureName>/` for feature-specific pages, controls, dialogs, and services.

Examples:

| Feature Folder | Typical Contents |
| --- | --- |
| `Features/GameLauncher/` | Launcher page, start button, notices, settings dialogs |
| `Features/Setting/` | Settings pages and reusable settings input controls |
| `Features/GameRecord/` | Record pages and WebView bridge logic |
| `Features/ViewHost/` | Main window, shell view, tray window, welcome/blank pages |
| `Features/Database/` | Local SQLite service and migration logic |

Prefer adding files near the feature that owns the behavior. Only move code to `Controls/`, `Frameworks/`, or `Starward.Core` when it is already reusable across multiple features.

## Services and Dependency Access

Starward uses `Microsoft.Extensions.DependencyInjection` but exposes services through static helpers in `AppConfig.ServiceProvider.cs`:

- Services are registered in `BuildServiceProvider()` using `ServiceCollection`.
- Call sites commonly use `AppConfig.GetService<T>()` and `AppConfig.GetLogger<T>()`.
- These helpers currently return `_serviceProvider.GetService<T>()!`; this is repository reality and not a blanket violation.

When adding a service:

1. Register it in `AppConfig.ServiceProvider.cs` with the lifetime already used by nearby services.
2. Consume it using constructor injection where the existing type supports it, or `AppConfig.GetService<T>()` in UI/code-behind patterns that already use the service locator.
3. Use `AppConfig.GetLogger<T>()` or an injected `ILogger<T>` for logging.

## RPC Sidecar Layout

`src/Starward.RPC/Program.cs` hosts the elevated sidecar process:

- Creates an ASP.NET Core `WebApplication`.
- Uses a `Mutex` keyed by `AppConfig.MutexAndPipeName` to enforce one RPC process.
- Exits if not running as administrator.
- Configures Kestrel to `ListenNamedPipe(...)` with HTTP/2.
- Registers gRPC services with `builder.Services.AddGrpc(...)`.
- Uses named pipes, not HTTP ports or Electron IPC.

Do not replace this with REST endpoints or browser/Electron IPC unless a separate product decision explicitly changes the architecture.

## Startup and Activation Layout

`src/Starward/App.xaml.cs` owns app-level lifecycle:

- `AppInstance.FindOrRegisterForKey("main")` enforces a single main instance.
- Secondary activation is redirected through `RedirectActivationToAsync(...)`.
- `--hide` starts the system tray window instead of the main window.
- Unhandled WinUI exceptions are written to a crash log file.

Changes to activation, tray behavior, or startup flow should be checked against this file first.
