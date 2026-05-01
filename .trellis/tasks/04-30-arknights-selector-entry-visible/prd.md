# Make Arknights selector entry visible

## Goal

Ensure the Arknights selector entry is visibly discoverable in the game selection panel even when no dedicated Arknights artwork is available.

## Problem

Arknights is added as a `GameBiz`-only selector display item, but its fallback thumbnail/logo/icon currently use transparent placeholder images. This can render as an apparently blank card, so users cannot recognize the entry.

## Requirements

- Show a visible Arknights label on the selector card when image metadata/artwork is unavailable.
- Preserve existing HoYoPlay selector card behavior and artwork display.
- Keep using `GameBiz` as the durable identity and `GameId?` as optional HoYoPlay metadata.
- Avoid adding unverified Arknights artwork or fake HoYoPlay metadata.
- Keep the fix minimal and aligned with existing WinUI/XAML patterns.

## Acceptance Criteria

- Arknights is visibly identifiable in the full game selector panel.
- HoYoPlay game cards still display their existing thumbnail/logo/icon metadata.
- Selecting Arknights still emits/persists `GameBiz.arknights_cn` with nullable `GameId` behavior.
- `dotnet build "D:/github/Starward/src/Starward/Starward.csproj" -p:Platform=x64 --no-restore` passes.
