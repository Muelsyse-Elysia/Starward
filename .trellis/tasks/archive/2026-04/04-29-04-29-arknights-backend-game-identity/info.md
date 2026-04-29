# Backend identity design for Arknights support

## Problem statement

Starward currently treats supported games as if every selected game can be losslessly converted from `GameBiz` to HoYoPlay `GameId`.

That assumption is embedded in:

- `src/Starward.Core/HoYoPlay/GameId.cs`
- `src/Starward/Frameworks/PageBase.cs`
- `src/Starward/Features/GameSelector/GameBizIcon.cs`
- downstream launcher and selector flows

Arknights must not be represented by a fake HoYoPlay `GameId`.

## Design goal

Support non-HoYoPlay games while preserving existing HoYoverse behavior and saved `GameBiz` values.

## Recommended design

Introduce a neutral game identity boundary and keep HoYoPlay IDs optional.

### Option A: preferred

Add a new model in core, for example:

- `GameIdentity`
  - `GameBiz GameBiz`
  - `string? HoYoPlayGameId`
  - `GamePlatform Platform` or equivalent source marker
  - `bool SupportsHoYoPlayMetadata`

Then provide helpers such as:

- `GameIdentity.FromGameBiz(GameBiz biz)`
- `bool TryGetHoYoPlayGameId(out GameId gameId)`

### Option B: smaller but less clean

Keep `GameBiz` as the primary cross-feature identifier, but remove unconditional `GameId.FromGameBiz(...)!` calls from selector/page code.

Only HoYoPlay-specific methods should require `GameId`.

## Minimum code changes implied

### Required

1. `PageBase.OnNavigatedTo`
   - allow navigation by `GameBiz` without forcing `CurrentGameId = GameId.FromGameBiz(biz)!` for non-HoYoPlay games.

2. `GameBizIcon`
   - stop forcing `GameId.FromGameBiz(gameBiz)!` in the `GameBiz` constructor.
   - allow `GameId?` or alternate identity storage.

3. Game selector event payloads
   - either carry neutral identity, or allow a `GameBiz`-only route for non-HoYoPlay titles.

4. HoYoPlay-only services
   - keep `GameId` inputs where they are truly HoYoPlay-specific.
   - guard callers before invoking them for Arknights.

### Optional but desirable

- Add `GameBiz.IsHoYoPlayGame()` or equivalent capability helper.
- Add `GameBiz.IsKnownOrSupportedByMvp()` split if needed.

## Proposed initial Arknights business identifier

- `arknights_cn`

Reason:

- matches existing string-backed `GameBiz` style;
- leaves room for future `arknights_bilibili` if verified;
- does not overload `cn/global` into HoYoPlay assumptions automatically.

## Compatibility rules

- Existing `GameBiz` constants and persisted string values remain unchanged.
- `GameId.FromGameBiz()` must continue returning the current values for existing HoYoverse games.
- For Arknights, `GameId.FromGameBiz()` should return `null`.
- New code must treat that `null` as expected, not exceptional.

## Test expectations

At minimum, add tests for:

1. Existing HoYoverse `GameBiz` values still parse and map to HoYoPlay `GameId`.
2. `arknights_cn` is recognized as a supported `GameBiz` for MVP.
3. `GameId.FromGameBiz("arknights_cn")` returns `null`.
4. UI/runtime helpers do not throw when a supported non-HoYoPlay `GameBiz` lacks `GameId`.

## Deferred items

- any generalized publisher taxonomy richer than needed for one non-HoYoPlay family;
- multi-platform catalog abstractions beyond current MVP;
- metadata caching for non-HoYoPlay titles.
