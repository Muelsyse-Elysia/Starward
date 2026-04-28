# Frontend Development Guidelines Index

> **Actual stack**: WinUI 3 + XAML + C# code-behind, with CommunityToolkit.Mvvm helpers.

Frontend in Starward means Windows desktop UI under `src/Starward`, not React, DOM, CSS, browser APIs, or Electron renderer code.

## Active Documentation Files

| File | Description | When to Read |
| --- | --- | --- |
| [directory-structure.md](./directory-structure.md) | Where pages, controls, windows, and feature UI live | Starting a UI feature |
| [components.md](./components.md) | `Page`, `UserControl`, `Window`, dependency properties, lifecycle | Building or modifying XAML UI |
| [state-management.md](./state-management.md) | Observable properties, commands, messenger, page/service state | Managing UI state |
| [type-safety.md](./type-safety.md) | C# nullability, XAML binding, generated MVVM code | Type-related UI decisions |
| [css-design.md](./css-design.md) | WinUI/XAML styling and resources | Changing layout or visual style |
| [quality.md](./quality.md) | UI quality and verification | Before finishing UI work |

## Retired Template Leaves

| File | Status | Reason |
| --- | --- | --- |
| [hooks.md](./hooks.md) | Retired | Starward does not use React hooks or React Query |
| [electron-browser-api-restrictions.md](./electron-browser-api-restrictions.md) | Retired | Starward does not have an Electron renderer or browser API boundary |

Retired files are not active implementation guidance.

## Quick Navigation by Task

| Task | Read |
| --- | --- |
| Add a page under a feature | [directory-structure.md](./directory-structure.md), [components.md](./components.md) |
| Add a reusable XAML control | [components.md](./components.md), [type-safety.md](./type-safety.md) |
| Add observable UI state or commands | [state-management.md](./state-management.md) |
| Change layout, styles, or resources | [css-design.md](./css-design.md), [components.md](./components.md) |
| Use cross-feature messages | [state-management.md](./state-management.md) |
| Handle page load/unload cleanup | [components.md](./components.md), [type-safety.md](./type-safety.md) |

## Core Rules Summary

| Rule | Reference |
| --- | --- |
| Prefer existing `Features/<Domain>/` organization for feature UI | [directory-structure.md](./directory-structure.md) |
| Pages commonly inherit `PageBase` and use `OnLoaded()` / `OnUnloaded()` | [components.md](./components.md) |
| Use CommunityToolkit.Mvvm source generators where existing code does | [state-management.md](./state-management.md) |
| Use `DependencyProperty.Register` for reusable control properties | [components.md](./components.md) |
| `null!` is acceptable for established XAML lifecycle/unload patterns when intentional | [type-safety.md](./type-safety.md) |

## Real Reference Files

| Concern | Example Files |
| --- | --- |
| Page base lifecycle | `src/Starward/Frameworks/PageBase.cs` |
| Main shell/navigation | `src/Starward/Features/ViewHost/MainView.xaml.cs`, `src/Starward/Features/ViewHost/MainWindow.xaml.cs` |
| Feature page | `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs` |
| Settings UI | `src/Starward/Features/Setting/AdvancedSetting.xaml.cs` |
| Reusable control | `src/Starward/Controls/ColorfulTextBlock.xaml.cs` |
