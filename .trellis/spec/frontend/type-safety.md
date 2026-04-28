# Frontend Type Safety

> Starward frontend type safety is C# nullability plus WinUI/XAML lifecycle realities, not TypeScript/Zod validation.

## C# and XAML Reality

WinUI code often has fields and properties initialized by XAML, by generated code, or during page/window lifecycle. This means strict constructor-only initialization is not always practical.

The repository already relaxes some diagnostics in `.editorconfig` for this reality, including source-generator and nullability-related cases.

## MVVM Source Generators

CommunityToolkit.Mvvm source generators are used in the UI layer:

- `[INotifyPropertyChanged]`
- `[ObservableProperty]`
- `[RelayCommand]`

Generated members may not be visible in the source file. Do not duplicate generated properties or commands manually just to satisfy local readability.

## Nullability and `!`

Do not blanket-ban null-forgiving operators in Starward UI code.

Accepted cases include:

- XAML-initialized members where the generated `InitializeComponent()` path guarantees runtime initialization;
- `AppConfig.GetService<T>()!` and `AppConfig.GetLogger<T>()!` service locator helpers;
- unload/cleanup patterns that set fields to `null!` when the object is no longer meant to be used.

Use explicit nullable types and checks when a value can genuinely be absent during normal operation.

## Binding Types

For bindable control properties, use `DependencyProperty.Register` with the correct owner type, property type, and metadata. See `src/Starward/Controls/ColorfulTextBlock.xaml.cs` for the repository's reusable-control style.

For page properties bound from XAML, prefer observable properties or `SetProperty` patterns already used by `PageBase` and feature pages.

## Async Commands

When using `[RelayCommand]` on async methods, return `Task` rather than `async void` unless the method is a true event handler. This keeps command exceptions observable by the generated command infrastructure.

## Event Handlers

WinUI event handlers may be `void` and code-behind based. Keep the sender/event args types specific when practical.

## Anti-Patterns

- Do not add Zod or TypeScript schema rules.
- Do not redefine generated MVVM members manually.
- Do not convert all `!` into nullable sprawl; preserve established XAML lifecycle patterns.
- Do not use `dynamic` for ordinary UI data when a domain type or view model type exists.
