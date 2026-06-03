# 终末地抽卡接口设计

## Goal

按照明日方舟抽卡接口设计完成终末地国服/B服寻访记录接口、短期凭据、分页同步、持久化和页面入口。

## Requirements

- 支持范围为 `GameBiz.endfield_cn` 与 `GameBiz.endfield_bilibili` 的终末地在线寻访记录同步。
- `GameBiz.endfield_global` 本轮暂缓，不显示或启用终末地在线同步入口；保留已有本地导入/导出/统计能力。
- 复用明日方舟抽卡页和 `ArknightsGachaRecord` 源记录表的隔离思路，但终末地接口字段要显式建模，不把终末地数据伪装成明日方舟 Account Center 字段。
- 终末地凭据只允许作为当前同步的短期输入：`loginToken`、OAuth token、U8 token、WebView cookie/request token 不得写入数据库、配置、日志、导出文件或 UI 持久状态；只允许保存 UID 与抽卡记录。
- 终末地同步应覆盖角色寻访和武器寻访：
  - 角色记录按终末地角色池 `pool_type` 分页请求。
  - 武器记录先读取武器池列表，再按 `pool_id` 分页请求。
  - 分页游标使用 `seq_id` / `seqId`；增量同步应在已保存的最新 `SeqId` 处停止，全量同步不使用停止游标。
- 数据库存储必须保留 `GameBiz` 隔离，并为终末地补充可去重和展示所需的源字段：`GachaPoolId`、`ItemId`、`ItemType`、`SeqId`。
- 明日方舟现有在线同步、导入/导出、统计、保底显示和数据库升级路径不能回退。
- 终末地显示统计应使用终末地分类名称，不刷新明日方舟干员/卡池元数据，不显示明日方舟首次十连保底文案。
- 同步失败必须清晰暴露给用户并记录诊断；日志不得包含 token、Cookie 或完整敏感 URL。

## Acceptance Criteria

- [ ] Trellis 任务具备 `prd.md`、`design.md`、`implement.md`，任务状态进入 `in_progress` 后再实施代码。
- [ ] `ArknightsGachaClient` 暴露终末地国服/B服的短期凭据换取、服务器确认、角色信息、角色寻访记录、武器池列表、武器寻访记录方法；不为 global 启用在线同步。
- [ ] 终末地 DTO、JSON source-generation context、响应解析和错误处理覆盖当前接口形态，空 body / 非成功 code / HTTP failure 都不会静默成功。
- [ ] `ArknightsGachaService` 能按终末地类型分页拉取、规范化、去重、合并并写入 `ArknightsGachaRecord`，且明日方舟旧记录仍按原唯一键处理。
- [ ] 数据库迁移追加新列和终末地 `SeqId` 唯一约束；新旧数据库均能启动并读取现有明日方舟数据。
- [ ] `GachaLogPage` 与凭据窗口对终末地国服/B服显示在线同步入口并调用终末地同步路径；global 不启用在线同步。
- [ ] 运行目标验证：Trellis context 校验、合同测试或等效源码边界检查、C# 快速编译检查；无法运行的真实账号同步需记录为剩余手工验证。

## Notes

- `task20260601.md` 明确要求先暂缓国际服，本任务遵守该范围。
- 当前本地 `xunfang_Data` 只有明日方舟导入/导出样例，未发现可直接作为终末地真实响应证明的样本；终末地真实接口同步仍需手工账号验证。
