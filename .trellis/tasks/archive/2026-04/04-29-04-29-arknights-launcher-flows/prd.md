# Add Arknights launch and install flows

## Goal

Provide the minimum safe launcher behavior for Arknights-series games after identity and metadata research are complete.

## Requirements

* Support a clear MVP path, preferably manual install path plus verified local launch.
* Add install detection only when registry/config/executable evidence is reliable.
* Avoid invoking HoYoPlay package/update APIs for Arknights.
* Keep failure behavior explicit when update, repair, or package metadata is unsupported.
* Preserve current launch behavior for all existing games.

## Acceptance Criteria

* [ ] Arknights launch flow uses verified executable/path rules.
* [ ] Missing install path or unsupported operation produces a clear user-facing error/fallback.
* [ ] Existing launcher flows for HoYoverse games remain unchanged.
* [ ] Tests or targeted validation cover launch-state decisions.

## Out of Scope

* Full official launcher replacement.
* Download/update/repair unless research confirms a safe and maintainable source.
* Account/session management.

## Technical Notes

Likely areas include game install path settings, launcher service logic, running-game detection, process start arguments, and install package services.
