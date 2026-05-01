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

## GameBiz-Only Selector Display Models

### 1. Scope / Trigger
- Trigger: selector or game-switching UI displays a known game whose metadata does not come from HoYoPlay `GameInfo`.

### 2. Signatures
```csharp
public sealed class GameBizIcon
{
    public GameBiz GameBiz { get; set; }
    public GameId? GameId { get; set; }
}

public sealed class GameBizDisplay
{
    public GameBiz GameBiz { get; set; }
    public GameInfo? GameInfo { get; set; }
    public string ThumbnailUrl { get; }
    public string LogoUrl { get; }
    public string IconUrl { get; }
    public string GameName { get; }
}
```

### 3. Contracts
- `GameBiz` is the durable selector identity and is required for every selector entry.
- `GameId?` and `GameInfo?` are HoYoPlay metadata bridges and may be `null` for known non-HoYoPlay games.
- XAML data templates must bind through safe display properties instead of directly dereferencing `GameInfo.Display.*`.
- Placeholder images may be used only as non-authoritative image sources when no verified artwork exists; the selector card must still render a visible text fallback from `GameName`.

### 4. Validation & Error Matrix
| Condition | Behavior |
| --- | --- |
| HoYoPlay `GameInfo` exists | Use remote thumbnail, logo, icon, and localized display name |
| Known non-HoYoPlay `GameBiz` has no `GameInfo` | Display fallback name visibly and use placeholder images only as non-authoritative sources without throwing |
| User selects a GameBiz-only entry | Persist and emit `GameBiz` with `GameId` set to `null` |
| HoYoPlay selector entry | Preserve existing `GameId` emission and pinned behavior |

### 5. Good/Base/Bad Cases
- Good: Arknights selector display stores `GameBiz.arknights_cn`, exposes `GameId = null`, binds `ThumbnailUrl` / `LogoUrl` / `IconUrl`, and overlays `GameName` when image metadata is missing.
- Base: HoYoPlay entries still hydrate from `GameInfo.Display.*` through the display model.
- Bad: `Source="{x:Bind GameInfo.Display.Icon.Url}"` in a template that can receive a GameBiz-only display item.

### 6. Tests Required
- Assert Arknights appears in the selector when `GameBiz.arknights_cn` is known.
- Assert selecting Arknights emits/persists `GameBiz.arknights_cn` and does not require `GameId`.
- Assert HoYoPlay selector entries keep existing grouping, pinned state, and display metadata.
- Assert selector XAML initialization does not crash when `GameInfo` is absent.

### 7. Wrong vs Correct
#### Wrong
```xml
<sc:CachedImage Source="{x:Bind GameInfo.Display.Icon.Url}" />
```

#### Correct
```xml
<sc:CachedImage Source="{x:Bind IconUrl}" />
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
