# Arknights selector visibility fix

## Context

The prior Arknights selector work added a `GameBizDisplay` item for `GameBiz.arknights_cn` without HoYoPlay `GameInfo`. The display model falls back to `ms-appx:///Assets/Image/Transparent.png` for thumbnail/logo/icon when no HoYoPlay metadata is present.

## Required UI behavior

The selector card must remain visible and recognizable without verified artwork. A text fallback using `GameBizDisplay.GameName` is acceptable and preferred for MVP.

## Likely files

- `src/Starward/Features/GameSelector/GameSelector.xaml`
- `src/Starward/Features/GameSelector/GameBizDisplay.cs`

## Constraints

- Do not add guessed Arknights image assets.
- Do not fake `GameId` or `GameInfo`.
- Do not redesign the selector.
