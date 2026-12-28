# 1.0.1 · SPT 5.0.x

版本范围改为 `~5.0.0`，覆盖 5.0.0 和 5.0.1。自动测试同时检查不接受 4.1.7 和 5.1.0。下方保留 1.0.0 的测试记录供参考。

The compatibility tests accept SPT 5.0.0 and 5.0.1 and reject 4.1.7 and 5.1.0. The original 1.0.0 test notes follow.

# v1.0.0 · 验证范围 / Test coverage

## 已完成

- 在 Windows 的隔离服务端副本上用 SPT 5.0.0 启动，分别检查无 Fika 和 Fika Server 3.0.0 环境。默认日志为 21 个战局条目、40 组 Boss 设置、3 种奖励。
- 离线测试读取 26 份地图配置，筛出 21 份战局配置。检查普通、联机、PvE、显示时长，确认 21 个战局条目的 BotStop 均为 5400 秒，并保留人数和非战局地图原值。覆盖 77 分钟、240 分钟、null、关闭 Boss 概率调整、禁用模组和无效配置。检查地图级倍率、重复应用、原概率、0%、小数、100%、无效值及 62 条匹配的基础和随机波次记录。
- 以固定随机种子做 10000 轮奖励规则测试，检查数量、堆叠拆分及无空间时的处理。概率测试只检查算法。
- 使用临时测试角色和服务端生成器创建海关、森林、终点站及白天工厂的战局数据。确认四图默认战局时长均为 180 分钟且 BotStop 为 5400 秒。核对已有波次及时间，另用自定义配置核对海关 85 分钟、两种物资倍率 2×，BotStop 仍为 5400 秒。生成 bossBully、bossKilla、bossTagilla、bossKojaniy、followerBully 和 assault 样本。四类 Boss 样本均有额外钱币，随从及普通 Scav 对照样本未出现这三种物品。
- 单独验证 Enabled 为 false、概率为 101 时拒绝激活，以及同时加载 Suantou.SpecialServer 1.4.0 时本插件主动跳过。测试辅助插件和任何存档均不随包分发。

## 游戏内待测

1. 备份后使用测试档，单人和 Fika 双人各验证一次。队员与服主核对地图显示、倒计时及撤离结算。在默认三小时战局中观察第 90 分钟前后的普通 AI 新增情况，区分已在场 AI 与新刷出的 AI。
2. 对同一张地图分别设置 0、100 和 null。记录 Boss 开关、事件、时间及触发条件。区分选中波次与实际出场，不根据一局推算概率。
3. 对比多个战局的散落物资与容器。检查 Boss、随从及 Scav 的背包、弹挂、口袋，并实际带出、重启后核对结果。
4. 停服移除插件，核对后续战局恢复基准配置。反馈时提供版本、地图、角色、两个 JSON 设置和脱敏日志，勿附真实档案或密钥。

## English

Passed isolated SPT 5.0.0 startup with and without Fika Server 3.0.0. Offline tests cover 26 location files, 21 raid entries, 40 map/role settings, 62 matching base and rolled wave records, 10000 seeded reward rolls, invalid settings, inheritance, role filtering, stack splitting and simulated space limits. Verified BotStop at 5400 seconds on all 21 playable entries with default, short, long and null timers. Non-raid entries were unchanged. Checked the disabled state and the SpecialServer 1.4.0 coexistence guard.

A separate disposable server probe generated Customs, Woods, Terminal and daytime Factory data and inspected four boss roles, one follower and a Scav. All four generated locations reported 180 minutes and BotStop=5400. Customs retained BotStop=5400 with an 85-minute override. This checks server generation only. The probe is excluded from releases. In-game clocks, spawning around the 90-minute cutoff, actual encounters, searchable inventories, extraction, persistence and Fika multiplayer synchronization still need player tests. Use a backed-up test profile and sanitized logs.

