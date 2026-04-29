# Generalize game identity for Arknights

## Goal

Adapt Starward's game identity model so Arknights-series games can coexist with current HoYoverse games without misusing HoYoPlay-only concepts.

## Requirements

* Preserve existing `GameBiz` parsing and persisted values for HoYoverse games.
* Decide whether Arknights needs new `GameBiz` values, a publisher/platform abstraction, or a separate metadata layer.
* Keep HoYoPlay `GameId` logic isolated from non-HoYoPlay games.
* Add tests for parsing, known-game checks, and server/platform display behavior where appropriate.

## Acceptance Criteria

* [ ] Existing HoYoverse game identities behave unchanged.
* [ ] Arknights identities can be represented without returning fake HoYoPlay IDs.
* [ ] Unsupported metadata paths fail safely with clear fallback behavior.
* [ ] Tests cover both existing and new identity cases.

## Out of Scope

* UI rendering changes beyond model compatibility.
* Full launcher/download implementation.

## Technical Notes

Current high-risk areas include `GameBiz`, `GameId.FromGameBiz`, persisted selected-game settings, registry key mapping, and display/localization helpers.
