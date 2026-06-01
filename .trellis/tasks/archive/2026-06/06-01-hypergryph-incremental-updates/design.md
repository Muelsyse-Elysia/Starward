# Design: Hypergryph official patch incremental updates

## Root Cause

`HypergryphClient.GetLatestGameAsync` supports a `version` query parameter, but RPC Hypergryph update planning calls it without the local version. The official endpoint therefore returns only executable full-package planning even though it also returns `patch` metadata when the local version is supplied.

## Impacted Files

- `src/Starward.Core/Hypergryph/HypergryphGamePackage.cs`
- `src/Starward.Core/Hypergryph/HypergryphClient.cs`
- `src/Starward.RPC/GameInstall/GamePackageService.cs`
- `src/Starward.RPC/GameInstall/GameInstallFile.cs` if helper shaping is needed
- `src/Starward.ContractTests/Program.cs`
- `.trellis/spec/backend/external-package-providers.md`

## Approach

- Add a typed `HypergryphGamePatchPackage` model instead of `JsonElement?` for `patch`.
- Validate full `pkg` metadata for install/default package paths and validate `patch` only when present/needed.
- Add converter methods that can produce a `GamePackageResource` from either full package or patch package.
- In RPC Hypergryph planning:
  - read local version for `Update`;
  - call `GetLatestGameAsync(gameId, localVersion)`;
  - when valid patch metadata exists and `latest.Version > localVersion`, use patch packages as the compressed package task;
  - otherwise use full packages.
- Keep checksum and official URL validation boundaries unchanged.

## Verification

- Contract tests for parsing/planning.
- `dotnet run --project src/Starward.ContractTests/Starward.ContractTests.csproj -c Debug`.
- Final `build.ps1` build per project rule.
