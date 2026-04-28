# WinUI Component Guidelines

> Starward UI is built with WinUI 3 XAML, pages, windows, dialogs, user controls, and C# code-behind.

## PageBase Lifecycle

Many pages should follow `src/Starward/Frameworks/PageBase.cs`.

`PageBase`:

- inherits `Microsoft.UI.Xaml.Controls.Page`;
- uses CommunityToolkit's `[INotifyPropertyChanged]`;
- exposes `CurrentGameId` and `CurrentGameBiz` with `SetProperty`;
- wires `Loaded` and `Unloaded` events in the constructor;
- provides virtual `OnLoaded()` and `OnUnloaded()` hooks.

Use `OnLoaded()` for page initialization that depends on UI being loaded. Use `OnUnloaded()` for cleanup, event unsubscription, timers, and releasing references.

## XAML Code-Behind Is Normal

Starward uses substantial `.xaml.cs` code-behind. Do not force a pure view-model architecture when nearby feature files use code-behind.

Real examples:

- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
- `src/Starward/Features/Setting/AdvancedSetting.xaml.cs`
- `src/Starward/Features/ViewHost/MainView.xaml.cs`

Code-behind may contain:

- UI event handlers;
- calls to app services;
- observable properties;
- relay commands;
- timers and dispatcher logic;
- page lifecycle cleanup.

## Reusable Controls

Reusable cross-feature controls live under `src/Starward/Controls/`.

`src/Starward/Controls/ColorfulTextBlock.xaml.cs` is the key example for custom dependency properties. Follow the WinUI pattern:

```csharp
public static readonly DependencyProperty SomeProperty =
    DependencyProperty.Register(
        nameof(Some),
        typeof(string),
        typeof(MyControl),
        new PropertyMetadata(default(string), OnSomeChanged));
```

Use dependency properties for values that need XAML binding, styling, or property change callbacks.

## Feature-Specific Controls

Small controls that belong to one feature should stay in that feature folder. Examples include:

- `Features/GameLauncher/StartGameButton.xaml.cs`
- `Features/GameInstall/PreDownloadButton.xaml.cs`
- `Features/Setting/HotkeyInput.xaml.cs`
- `Features/PlayTime/PlayTimeButton.xaml.cs`

Only promote a control to `Controls/` after it is genuinely shared.

## Windows and Dialogs

Use existing `*Window` and `*Dialog` naming. Keep modal or feature-specific UI close to its feature folder.

Examples:

- `Features/ViewHost/MainWindow.xaml.cs`
- `Features/ViewHost/SystemTrayWindow.xaml.cs`
- `Features/GameInstall/InstallGameDialog.xaml.cs`
- `Features/ViewHost/MainWindowCloseDialog.xaml.cs`

## Cleanup and `null!`

Some WinUI lifecycle code uses `null!` during unload/cleanup to release references that are initialized by XAML or lifecycle code. This is acceptable when:

- the field is not used after unload;
- the assignment is part of cleanup;
- nearby code follows the same pattern.

Do not mechanically replace these with nullable fields if it makes XAML or lifecycle code noisier without improving safety.

## Anti-Patterns

- Do not introduce HTML accessibility rules or DOM event patterns into WinUI docs.
- Do not add React component/hook patterns.
- Do not bypass dependency properties for bindable reusable-control state.
- Do not add new base classes when `PageBase` or existing window/control patterns already cover the case.
