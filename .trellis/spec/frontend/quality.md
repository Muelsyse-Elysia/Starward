# WinUI UI Quality Guidelines

> Starward frontend quality means maintainable WinUI 3/XAML/C# UI that follows existing page, control, and MVVM patterns.

## Before Finishing UI Work

For documentation-only changes, validate Trellis context files. For UI code changes, run the closest practical .NET build/test command and manually exercise the changed view when possible.

Suggested checks depend on the scope:

- Build the affected solution/project when practical.
- Verify XAML compiles and bindings resolve.
- Manually open the changed page/window if the change is visual.
- Check logs for startup or navigation errors.

Do not use JavaScript package-manager checks as Starward UI quality gates.

## UI Code Quality

- Keep page code-behind focused on lifecycle, event handling, binding setup, and view-specific glue.
- Put reusable business logic in services or feature classes, not XAML event handlers.
- Follow existing `PageBase` lifecycle methods when a page already uses that convention.
- Clean up subscriptions, timers, and long-running work in unload/disposal paths.
- Prefer generated MVVM properties and commands where nearby code uses CommunityToolkit.Mvvm.

## XAML Quality

- Prefer binding to named properties over manipulating many controls imperatively.
- Keep layout readable: split complex UI into controls when it becomes hard to reason about.
- Avoid hard-coded colors and dimensions unless they match existing local practice.
- Preserve localization, text wrapping, keyboard behavior, and theme compatibility.

## Async and Responsiveness

- Do not block the UI thread with network, file, database, or process work.
- Use async service methods where existing code supports them.
- Surface loading, disabled, and error states in the UI when an operation can take time.
- Log unexpected failures through existing logging patterns rather than silent UI failure.

## Accepted Project Realities

Do not mechanically flag these as violations when they match existing patterns:

- `null!` for XAML lifecycle fields or unload cleanup.
- `GetService<T>()!`/`GetLogger<T>()!` retrieved through `AppConfig`.
- Selected fallback behavior documented in backend error-handling guidance.

## Quick Reference

| Concern | Starward Check |
| --- | --- |
| Build quality | .NET build/test path, not pnpm/npm |
| UI state | Observable properties, commands, bindings |
| Lifecycle | `Loaded`/`Unloaded`, `PageBase.OnLoaded()`/`OnUnloaded()` |
| Long work | Async service calls, no UI thread blocking |
| Visual consistency | Existing XAML resources and controls |

## Real Reference Files

- `src/Starward/Frameworks/PageBase.cs`
- `src/Starward/Features/ViewHost/MainView.xaml.cs`
- `src/Starward/Features/ViewHost/MainWindow.xaml.cs`
- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
