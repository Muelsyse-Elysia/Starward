# Frontend State Management

> Starward uses C# properties, CommunityToolkit.Mvvm source generators, page fields, services, and `WeakReferenceMessenger`. It does not use React Context, Redux, Zustand, or hooks.

## Observable Properties

CommunityToolkit.Mvvm is an established pattern in Starward.

Real base example:

- `src/Starward/Frameworks/PageBase.cs` uses `[INotifyPropertyChanged]` and `SetProperty`.

Common patterns:

```csharp
[ObservableProperty]
private bool _isLoading;

[RelayCommand]
private async Task RefreshAsync()
{
    // load data and update observable properties
}
```

Use observable properties when state is bound from XAML or needs to raise property change notifications.

## Page-Level State

It is normal for `.xaml.cs` files to own page-level state directly when the state is tightly coupled to UI lifecycle.

Examples to check before adding a new pattern:

- `src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs`
- `src/Starward/Features/Setting/AdvancedSetting.xaml.cs`
- `src/Starward/Features/ViewHost/MainView.xaml.cs`

Use page fields for:

- selected UI state;
- loaded data used only by that page;
- timers/dispatcher objects;
- cancellation/lifecycle state;
- UI element coordination.

## Service State

State shared across features should usually live in an existing app service registered in `AppConfig.ServiceProvider.cs`, or in an existing feature service. Retrieve services through existing patterns such as `AppConfig.GetService<T>()` where nearby code does so.

Do not create a global static state holder if a service already owns the concern.

## Messenger Pattern

Starward uses CommunityToolkit's `WeakReferenceMessenger` for decoupled notifications between pages/features.

Use messenger when:

- the sender should not know the receiver;
- navigation/shell or feature refresh needs to react to a cross-cutting event;
- direct service dependency would create an awkward cycle.

When using messenger:

- register/unregister in lifecycle-aware locations;
- prefer unregistering in unload/dispose paths if the recipient lifetime is shorter than the app;
- keep message payload types explicit.

## Game Identity Navigation Contract

### 1. Scope / Trigger
- Trigger: selector, shell, or page navigation needs to represent a supported game that may not have HoYoPlay metadata.
- `GameBiz` is the cross-feature business identity. `GameId?` is an optional HoYoPlay bridge, not the definition of a supported game.

### 2. Signatures
```csharp
public event EventHandler<(GameBiz GameBiz, GameId? GameId, bool DoubleTapped)>? CurrentGameChanged;
public GameBiz CurrentGameBiz { get; private set; }
public GameId? CurrentGameId { get; private set; }
public static GameFeatureConfig FromGameBiz(GameBiz gameBiz);
```

### 3. Contracts
- `GameBiz`: required for selector state, persisted selection, shell navigation, and feature gating.
- `GameId?`: present only when the selected game is backed by HoYoPlay metadata.
- Navigation payloads may be `GameId` for HoYoPlay pages or `GameBiz` for supported non-HoYoPlay games.
- Feature gating must use `GameFeatureConfig.FromGameBiz(...)` when a selection can lack `GameId`.

### 4. Validation & Error Matrix
| Condition | Behavior |
| --- | --- |
| Known HoYoPlay `GameBiz` with `GameId` | Preserve existing HoYoPlay page/navigation behavior |
| Known non-HoYoPlay `GameBiz` with `GameId == null` | Keep selection valid; do not call HoYoPlay-only APIs |
| Unknown `GameBiz` | Fall back to blank/no feature state |
| HoYoPlay service call requested with `GameId == null` | Guard before call; skip or show unsupported state |

### 5. Good/Base/Bad Cases
- Good: selector emits `(gameBiz, nullableGameId, doubleTapped)` and shell stores both `CurrentGameBiz` and `CurrentGameId`.
- Base: existing HoYoverse games continue to navigate with non-null `GameId`.
- Bad: deriving support from `GameId.FromGameBiz(biz)!` or `_cn` suffixes.

### 6. Tests Required
- Assert existing HoYoverse selections still produce non-null `GameId` and the same feature pages.
- Assert a supported non-HoYoPlay `GameBiz` can be selected with `GameId == null` without invoking HoYoPlay services.
- Assert feature gating for a supported non-HoYoPlay game returns no HoYoPlay-only pages until launcher support is explicitly implemented.

### 7. Wrong vs Correct
#### Wrong
```csharp
CurrentGameChanged?.Invoke(this, (GameId.FromGameBiz(gameBiz)!, false));
```

#### Correct
```csharp
CurrentGameChanged?.Invoke(this, (gameBiz, GameId.FromGameBiz(gameBiz), false));
```

## Commands

Use `[RelayCommand]` where existing code uses toolkit-generated commands. This keeps command state and async command wiring consistent with the rest of the app.

Do not introduce React-like `useCallback` or command wrapper abstractions.

## Dispatcher and Timers

WinUI UI state that changes over time may use dispatcher-aware mechanisms such as `DispatcherQueueTimer`. Keep timers owned by the page/control that starts them and stop them during unload when the UI lifetime ends.

## Persistence Boundary

| State Type | Typical Owner |
| --- | --- |
| Page-only visual state | Page/control fields or observable properties |
| XAML-bound state | `[ObservableProperty]` / `SetProperty` |
| Cross-feature event | `WeakReferenceMessenger` |
| App service data/cache | Registered service from `AppConfig.ServiceProvider.cs` |
| Persisted settings | Database/config service patterns, not ad-hoc UI globals |

## Anti-Patterns

- Do not add React Context/hook terminology.
- Do not create a new state management library for ordinary UI state.
- Do not store persistent settings only in page fields.
- Do not leave timers or messenger subscriptions alive past the relevant UI lifetime.
