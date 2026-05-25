# Hypergryph Arknights Predownload Contract Research

Date: 2026-05-26

## Conclusion

No-Go. Do not enable Hypergryph / Arknights predownload.

The public `get_latest` endpoint currently proves install/update metadata, and it can return a patch package when the request version is older than the current live version. It does not prove a future/staged package or a predownload contract. `HypergryphGameCapability.Predownload`, `HasVerifiedPredownloadContract`, and `CanPreDownloadGame(GameBiz.arknights_cn)` must remain false.

## Endpoint Sampled

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version={installedVersionOrEmpty}
    &appcode=GzD1CpaWgmSq1wew
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

The request used an empty `device_id` and no account token, Cookie, device secret, private signature, or launcher-local credential.

## Observed Samples

| Requested version | action | version | request_version | state | launcher_action | patch | pre_patch | pkg.packs | Interpretation |
| --- | ---: | --- | --- | ---: | ---: | --- | --- | ---: | --- |
| empty | 1 | 73.0.0 | empty | 0 | 0 | null | null | 19 | Current full package metadata for fresh/unknown install. |
| 73.0.0 | 0 | 73.0.0 | 73.0.0 | 0 | 0 | null | null | 0 | Current install is up to date. |
| 72.0.0 | 1 | 73.0.0 | 72.0.0 | 0 | 0 | object | null | 19 | Live update from old installed version to current live version. |
| 74.0.0 | 0 | 73.0.0 | 74.0.0 | 1 | 0 | null | null | 0 | Request version ahead of live version is not treated as staged predownload. |

For the `72.0.0` sample, `patch` contained one patch package plus a nested `patches[]` list with URL, MD5, package size, total size, and empty `v2_patch_info_url`. Those fields identify an old-version update to the current live version, not future predownload bytes.

## Required Evidence Before Future Support

Predownload can only be reconsidered if a future sample proves all of the following:

- An explicit future/staged version distinct from the current live `version`.
- Download metadata for that future/staged version, including package URLs, sizes, and MD5.
- A rule that distinguishes predownload packages from normal current full packages and old-version update patches.
- A merge/apply rule for the staged bytes after the version becomes live.
- Capability gates in UI, app service, and RPC that do not use HoYoPlay predownload branch/package APIs.

## Implementation Decision

No implementation task should be split now. Keep current code behavior:

- `HypergryphGameRegistry` does not set `Predownload = true` for `arknights_cn`.
- `HypergryphGameId.HasVerifiedPredownloadContract` remains a registry capability adapter and returns false.
- `GameLauncherService.CanPreDownloadGame(GameBiz.arknights_cn)` remains false.
- Existing HoYoPlay/Sophon predownload UI and RPC paths must not be reused for Arknights.
