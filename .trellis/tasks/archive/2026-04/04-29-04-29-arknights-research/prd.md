# Research Arknights launcher metadata and install detection

## Goal

Collect enough verified information to decide what Arknights-series launcher support can safely implement in Starward.

## Requirements

* Identify candidate Arknights-series PC titles and launchers for the first Starward iteration.
* Record executable names, process names, install directories, registry/config locations, and launcher metadata sources where available.
* Compare official launcher behavior with what Starward can support safely.
* Persist findings under this task before backend or launcher implementation starts.

## Acceptance Criteria

* [ ] Research notes identify which Arknights-series title(s) are in MVP scope.
* [ ] Research notes include install detection inputs and confidence level.
* [ ] Research notes include launch command/executable behavior and constraints.
* [ ] Research notes call out unknowns and risky/non-MVP areas.

## Out of Scope

* Implementing code changes.
* Reverse engineering protected protocols or bypassing anti-cheat/security controls.

## Technical Notes

Research results should be written to `research/*.md` and referenced from `implement.jsonl` later if implementation needs them.
