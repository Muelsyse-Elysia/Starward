# Hypergryph official patch incremental updates

## Goal

Use Hypergryph `get_latest` official `patch` metadata for Arknights incremental package updates before falling back to full packages.

## Requirements

- For Hypergryph update operations, pass the local `config.ini` `game_version` into `GetLatestGameAsync(..., version)`.
- Parse and validate `patch` metadata returned by the official endpoint.
- Prefer `patch.patches[]` over `pkg.packs[]` for `GameInstallOperation.Update` when a valid patch exists for the local version.
- Keep install/no-local-version flows on full `pkg.packs[]`.
- Do not invent binary diff logic or use non-official URLs; only use official endpoint-returned package URLs, sizes, and MD5 values.
- Make failures explicit when selected patch metadata is malformed; do not silently claim incremental support.

## Acceptance Criteria

- [ ] `version=73.0.0` response with valid `patch.patches[]` plans compressed-package update files from patch URLs.
- [ ] install or update with no local version still uses full `pkg.packs[]`.
- [ ] malformed patch URL/size/MD5 fails validation before download planning.
- [ ] Hypergryph package display remains based on full latest package metadata.
- [ ] Contract tests cover incremental patch planning and full-package fallback.
- [ ] `build.ps1` succeeds for final build validation.

## Notes

- Current observed CN Arknights `73.0.0 -> 74.0.0`: full pkg download about 18.48 GiB; patch download about 2.45 GiB.
- Bilibili should use the same mechanism through its channel/sub-channel identity when a local Bilibili install path/version is available.
