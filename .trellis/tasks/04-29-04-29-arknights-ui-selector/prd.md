# Expose Arknights in game selector UI

## Goal

Show Arknights-series entries in Starward's selector and settings UI once backend identity and launcher behavior are defined.

## Requirements

* Add Arknights display names, server/platform labels, icons/background placeholders, and localization entries as needed.
* Keep current game selector grouping and pinned/selected behavior stable.
* Hide or disable unsupported HoYoverse-only actions for Arknights.
* Ensure UI clearly communicates MVP limitations.

## Acceptance Criteria

* [ ] Arknights entries appear in selector only when backend identity supports them.
* [ ] Unsupported features are hidden, disabled, or explained rather than failing silently.
* [ ] Existing HoYoverse selector behavior remains unchanged.
* [ ] Localization/resource changes are included if new user-facing text is added.

## Out of Scope

* New visual redesign of the selector.
* Account/gacha/record pages for Arknights.

## Technical Notes

Likely areas include selector display models, localized game names, icon assets/resources, game launcher page state, and settings dialogs.
