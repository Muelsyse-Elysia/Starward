# UI selector design for Arknights MVP

## Goal

Expose Arknights in selector/settings only after backend identity no longer requires every supported game to have a HoYoPlay `GameId`.

## Current UI coupling points

- `GameSelector` stores and emits `CurrentGameId`.
- `GameBizIcon(GameBiz)` creates `GameId.FromGameBiz(gameBiz)!`.
- `PageBase.OnNavigatedTo` also assumes `GameBiz -> GameId` always succeeds.
- Selector auto-search and installed-game display rely on `GameId` in several places.

## Required UI behavior for MVP

### Selector entry

- Arknights should appear as a selectable game entry once identity support exists.
- Its entry can be pinned/selected using persisted `GameBiz` just like current games.
- It does not need HoYoPlay-cached `GameInfo` metadata.

### Settings / launcher page

- Show manual install-path controls.
- Hide or disable HoYoPlay-only actions like update, predownload, repair, and package-driven install.
- If unsupported controls remain visible, they must explain why the action is unavailable.

### Localization/resources

Need at least:

- game display name;
- server/platform label if shown;
- unsupported feature message(s).

## Recommended implementation shape

### Identity-safe selector model

Adjust selector/view state so it can represent:

- HoYoPlay-backed games with `GameId`;
- non-HoYoPlay games with `GameBiz` only.

Possible approaches:

1. `GameBizIcon.GameId` becomes nullable.
2. Add a separate `GameBizIcon.GameBiz`-first selection path and derive `GameId` only where available.
3. Update selection events/navigation payloads to accept neutral identity or `GameBiz`.

### Visual assets

For MVP, placeholders are acceptable if they match existing app style:

- icon asset;
- optional background/logo later.

Do not redesign the selector.

## Acceptance boundary

This subtask is complete when:

- selector can display and persist Arknights selection;
- launcher/settings surface manual path management;
- unsupported HoYoPlay-only actions do not crash and are clearly unavailable;
- existing HoYoverse selector behavior is unchanged.

## Likely files later

- `src/Starward/Features/GameSelector/GameSelector.xaml.cs`
- `src/Starward/Features/GameSelector/GameBizIcon.cs`
- `src/Starward/Features/GameSelector/GameBizDisplay.cs`
- `src/Starward/Frameworks/PageBase.cs`
- launcher/settings XAML and code-behind files
