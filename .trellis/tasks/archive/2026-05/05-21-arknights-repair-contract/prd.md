# 明日方舟修复能力 contract 研究

## Goal

研究 Hypergryph 包体 manifest/hash 是否足以支持真实文件修复能力。

## Parent Task

- Parent: `05-20-arknights-hoyo-platform-differences`
- Priority: P3

## Requirements

- 复核 `api/game/get_latest` 返回的 file manifest、MD5 与本地安装布局关系。
- 设计 file-level 校验/下载/替换流程前必须证明 manifest contract。
- 保持 `HasVerifiedRepairContract=false`，直到修复 contract 被验证。

## Acceptance Criteria

- [x] 研究结论说明 repair 是否可行、依赖哪些 manifest 字段。
- [x] 不可行时记录阻塞证据；可行时拆独立实现任务。
- [x] 不把完整重下包装为 repair。

## Out of Scope

- 直接启用现有 HoYoPlay repair UI。
- 无 hash 验证的文件替换。

## Completion Note (2026-05-26)

研究报告已产出：`research/repair-contract.md`。

最终结论为 **No-Go**：`api/game/get_latest` 返回的 `pkg.file_path` / `pkg.game_files_md5` 是潜在文件 manifest 线索，但当前 `pkg.file_path` 直接 `GET` / `HEAD` 返回 `404 Not Found`，没有证明 manifest payload、schema、file-level hashes、changed-file selection rule 或 per-file download mapping。因此继续保持 `HasVerifiedRepairContract=false`，不新增 repair service，不复用 HoYoPlay/Sophon repair，不把完整重下包装成 repair。
