# Add Arknights series game support

## Goal

Extend Starward from a HoYoverse-only launcher into a structure that can support the Arknights series, starting with a clearly scoped MVP and separating research, core identity modeling, launcher behavior, and UI exposure.

## What I already know

* The current product README describes Starward as a third-party launcher for HoYoverse PC games.
* Current supported games are represented by `GameBiz` values such as `bh3`, `hk4e`, `hkrpg`, and `nap`.
* Existing game metadata lookup is tied to HoYoPlay `GameId` values.
* Adding Arknights is not just adding enum-like constants; it likely requires non-HoYoPlay metadata, install detection, launch behavior, and UI grouping decisions.
* This parent task is decomposed into research, backend identity, launcher flows, and UI selector subtasks.

## Assumptions (temporary)

* MVP should prioritize safe local launcher support over full official-launcher replacement.
* Arknights support should not break existing HoYoverse behavior or saved `GameBiz` values.
* External Arknights metadata, install registry keys, executable names, update endpoints, and package formats require research before implementation.

## Requirements

* Define the supported Arknights-series scope for the first iteration.
* Research required game metadata and launcher/install behavior before writing implementation code.
* Design a game identity model that can distinguish publisher/platform concerns from current HoYoPlay-specific identifiers.
* Add launcher flow support only after metadata and install detection behavior are confirmed.
* Expose Arknights entries in the game selector without regressing existing HoYoverse game selection.
* Keep implementation context in Trellis `implement.jsonl` and `check.jsonl` files.

## Acceptance Criteria

* [ ] Parent task has subtasks for research, backend identity, launcher flows, and UI selector work.
* [ ] `implement.jsonl` and `check.jsonl` contain real spec entries, not only the seed example.
* [ ] Research subtask captures required Arknights metadata sources and local detection inputs.
* [ ] Backend subtask defines how Arknights game identities fit without misusing HoYoPlay `GameId`.
* [ ] Launcher subtask defines MVP launch/install behavior and explicit non-MVP behavior.
* [ ] UI subtask defines how Arknights appears in selector and settings flows.

## Definition of Done

* Tests added/updated where implementation changes behavior.
* Closest practical .NET build/check command passes.
* Existing HoYoverse games still parse, display, and launch as before.
* Trellis JSONL context files validate.
* New limitations and non-MVP features are documented in task notes or PRD.

## Technical Approach

Use a staged approach:

1. Research Arknights launcher metadata, installation detection, executable/process names, update/download APIs, and legal/product boundaries.
2. Refactor or extend game identity so Arknights can be represented without pretending it is a HoYoPlay game.
3. Add minimal launcher support: manual path and/or reliable installed-game detection, process launch, basic settings, and safe fallback errors.
4. Add UI selector exposure and localization/icons only after identity and launch behavior are stable.

## Decision (ADR-lite)

**Context**: Current code uses HoYoverse-specific `GameBiz` and HoYoPlay `GameId` concepts. Arknights belongs to a different publisher/platform ecosystem.

**Decision**: Split the work into subtasks and treat Arknights as a cross-cutting product/platform extension, not a simple `GameBiz` append.

**Consequences**: More upfront research and design are required, but this avoids hard-coding incompatible metadata and reduces regression risk for existing games.

## Subtasks

* `.trellis/tasks/04-29-04-29-arknights-research` — discover Arknights metadata, executable, registry/config, package/update, and process behavior.
* `.trellis/tasks/04-29-04-29-arknights-backend-game-identity` — generalize or extend identity/domain modeling.
* `.trellis/tasks/04-29-04-29-arknights-launcher-flows` — implement or specify launch/install/update boundaries.
* `.trellis/tasks/04-29-04-29-arknights-ui-selector` — expose entries in selector/settings/localization.

## Out of Scope (initial MVP unless later approved)

* Full game download/update/repair parity with official launcher.
* Account login, gacha/account record, or online service integrations.
* Mobile/emulator support unless explicitly scoped.
* Any bypass, anti-cheat interference, or unsupported runtime modification.

## Technical Notes

* Relevant current files discovered: `src/Starward.Core/GameBiz.cs`, `src/Starward.Core/HoYoPlay/GameId.cs`, `src/Starward/Features/GameSelector/GameBizDisplay.cs`.
* Trellis JSONL format: one object per line, `{"file":"<path>","reason":"<why>"}`; spec/research files only, no code paths.
* Spec packages available in this repo: backend, big-question, frontend, shared.
