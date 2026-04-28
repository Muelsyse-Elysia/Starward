# Frontend Directory Structure

> Starward frontend code is WinUI 3/XAML under `src/Starward`, organized by features, controls, frameworks, and app shell files.

## Main UI Locations

```text
src/Starward/
├── App.xaml / App.xaml.cs                 # WinUI application object and startup/activation handling
├── Frameworks/
│   └── PageBase.cs                        # Shared base class for many pages
├── Controls/                              # Reusable cross-feature XAML controls
│   ├── ColorRectChart.xaml.cs
│   └── ColorfulTextBlock.xaml.cs
└── Features/
    ├── ViewHost/                          # MainWindow, MainView, tray/welcome/blank host UI
    ├── GameLauncher/                      # Launcher page and related controls/dialogs
    ├── Setting/                           # Settings pages and setting-specific controls
    ├── GameRecord/                        # Record pages, WebView bridge, game-specific record views
    ├── Gacha/                             # Gacha log pages/windows/cards
    ├── Screenshot/                        # Screenshot pages/windows/dialogs
    └── ...
```

Do not add React-style `components/`, `hooks/`, `context/`, or `modules/` directories.

## Feature Folders

Feature UI belongs in `src/Starward/Features/<FeatureName>/`.

Examples:

| Folder | Real Examples |
| --- | --- |
| `Features/ViewHost/` | `MainView.xaml.cs`, `MainWindow.xaml.cs`, `SystemTrayWindow.xaml.cs` |
| `Features/GameLauncher/` | `GameLauncherPage.xaml.cs`, `StartGameButton.xaml.cs`, `GameLauncherSettingDialog.xaml.cs` |
| `Features/Setting/` | `AdvancedSetting.xaml.cs`, `GeneralSetting.xaml.cs`, `HotkeyInput.xaml.cs` |
| `Features/GameRecord/` | `GameRecordPage.xaml.cs`, `BBSWebBridge.xaml.cs`, game-specific record pages |
| `Features/Screenshot/` | `ScreenshotPage.xaml.cs`, image view windows, folder management dialog |

When adding a new UI file, place it next to the feature that owns the behavior even if the file is a small control or dialog. Move to `Controls/` only when it is clearly reusable across unrelated features.

## Pages, Controls, Dialogs, and Windows

Use existing naming patterns:

| UI Type | Naming | Examples |
| --- | --- | --- |
| Page | `*Page.xaml` / `*Page.xaml.cs` | `GameLauncherPage`, `SettingPage`, `ScreenshotPage` |
| User control/button | descriptive XAML control name | `StartGameButton`, `PreDownloadButton`, `HotkeyInput` |
| Dialog | `*Dialog.xaml` / `*Dialog.xaml.cs` | `InstallGameDialog`, `MainWindowCloseDialog` |
| Window | `*Window.xaml` / `*Window.xaml.cs` | `MainWindow`, `SystemTrayWindow`, `UpdateWindow` |
| Reusable control | under `Controls/` | `ColorfulTextBlock`, `ColorRectChart` |

## Frameworks

`src/Starward/Frameworks/PageBase.cs` defines a common base for pages. If a page needs shared game context or load/unload lifecycle hooks, prefer following existing `PageBase` usage instead of inventing a new base class.

## App Shell

`src/Starward/Features/ViewHost/` owns shell-level UI:

- main window;
- main view/navigation host;
- tray window;
- welcome/blank pages;
- close dialog.

Changes to navigation or top-level window behavior should start there and be checked against `src/Starward/App.xaml.cs` activation rules.

## Anti-Patterns

- Do not create Electron renderer folders.
- Do not introduce React hooks or context providers.
- Do not put feature-owned dialogs into `Controls/` just because they are XAML controls.
- Do not duplicate shell/navigation state in a new unrelated service without checking `Features/ViewHost` first.
