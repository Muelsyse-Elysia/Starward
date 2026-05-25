# 明日方舟预下载 contract 研究

## Goal

研究 Hypergryph 是否存在 future/staged package 或 patch 预下载 contract。

## Parent Task

- Parent: `05-20-arknights-hoyo-platform-differences`
- Priority: P3

## Requirements

- 观察官方启动器和公开接口在版本更新前后的 package/patch 字段。
- 明确 `patch`、version、launcher_action 等字段是否能安全表达预下载。
- 未验证前保持 `HasVerifiedPredownloadContract=false` / `CanPreDownloadGame=false`。

## Acceptance Criteria

- [x] 研究记录包含至少一次可复核的接口样本或说明暂无样本。
- [x] 明确是否能拆实现任务，以及不做项。

## Research Result - 2026-05-26

- 研究记录：`research/predownload-contract.md`。
- 结论：No-Go。当前公开 `get_latest` 样本没有证明 future/staged package 或 predownload contract。
- `version=` 空值返回当前 live 版本完整包；`version=73.0.0` 返回 up-to-date 且无 packs；`version=72.0.0` 返回旧版本到当前 live 版本的 `patch`；`version=74.0.0` 不返回未来包。
- `pre_patch` 在样本中均为 `null`，`launcher_action=0`，不能作为预下载信号。
- 不拆实现任务；继续保持 `HasVerifiedPredownloadContract=false` / `CanPreDownloadGame=false`。

## Out of Scope

- 推测预下载 URL。
- 复用 HoYoPlay predownload branch/package API。
- 将旧版本更新 `patch` 或当前完整包 `pkg.packs[]` 当作预下载。
