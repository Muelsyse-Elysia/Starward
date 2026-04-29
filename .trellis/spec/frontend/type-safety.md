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

## Nullable GameId Bindings for Known Non-HoYoPlay Games

### 1. Scope / Trigger
- Trigger: XAML pages or reusable controls bind to `CurrentGameId` while the selected `GameBiz` may not have HoYoPlay metadata.
- This is a cross-layer UI contract: `GameBiz` drives selection and feature gating; `GameId?` is only for HoYoPlay-specific controls.

### 2. Signatures
```csharp
public GameBiz CurrentGameBiz { get; }
public GameId? CurrentGameId { get; }
public GameId? CurrentGameId { get; set; } // reusable controls that can be hidden for non-HoYoPlay games
```

### 3. Contracts
- Controls that call HoYoPlay services must accept `GameId?` or be hidden before they load when `CurrentGameId` is `null`.
- Pages that support non-HoYoPlay games must pass `CurrentGameBiz` into dialogs/services that can operate without HoYoPlay metadata.
- `x:Bind CurrentGameId` alone is not a safety guarantee; the receiving control must either handle `null` or be conditionally hidden/unloaded.

### 4. Validation & Error Matrix
| Condition | Behavior |
| --- | --- |
| `CurrentGameId` is non-null | HoYoPlay-backed controls may initialize normally |
| `CurrentGameId` is null and control is HoYoPlay-only | Hide or return before service calls |
| `CurrentGameId` is null but `CurrentGameBiz` is known | Keep page usable for supported non-HoYoPlay operations |
| Dialog needs install path/custom executable | Use `GameBiz` persistence APIs, not `GameId` APIs |

### 5. Good/Base/Bad Cases
- Good: `GameBannerAndPost`, auth-login, cloud-game, and daily-note controls guard `CurrentGameId is null` before HoYoPlay calls.
- Base: existing HoYoPlay pages keep non-null `GameId` behavior.
- Bad: `await _hoYoPlayService.GetGameContentAsync(CurrentGameId);` inside a control that can load for a known non-HoYoPlay game.

### 6. Tests Required
- Assert navigating to a known non-HoYoPlay launcher page does not crash XAML binding initialization.
- Assert HoYoPlay-only controls are hidden or no-op when `GameId` is absent.
- Assert settings dialogs can still edit install path and custom executable by `GameBiz`.

### 7. Wrong vs Correct
#### Wrong
```csharp
await new GameLauncherSettingDialog { CurrentGameId = CurrentGameId }.ShowAsync();
```

#### Correct
```csharp
await new GameLauncherSettingDialog
{
    CurrentGameBiz = CurrentGameBiz,
    CurrentGameId = CurrentGameId,
}.ShowAsync();
```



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
