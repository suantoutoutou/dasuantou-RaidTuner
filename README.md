# 蒜头战局调整器 · Raid Tuner 1.0.1

**1.0.1** 支持 SPT 5.0.0 和 5.0.1。只调整版本兼容范围，玩法和默认设置不变。请关闭服务端后替换旧 DLL，保留自定义配置。

**[下载玩家包 v1.0.1](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1.zip)** · [发布说明](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/tag/v1.0.1) · [SHA-256](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/SHA256.txt)

[English](README.en.md) · [对应源码包](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1-Source.zip) · [编译与打包](BUILD.md) · [许可](LICENSE.md) · [第三方声明](THIRD_PARTY_NOTICES.md)

这是 SPT 5.0.x 的独立服务端模组。想在海关慢慢搜，又想让工厂保持快节奏，可以给它们分别设定时间和物资倍率。Boss 出现概率和额外携带物品也可分开调整。

## 开箱设置

| 项目 | 默认值 | 作用范围 |
| --- | --- | --- |
| 对局时长 | 180 分钟 | 21 个地图条目，含昼夜、活动及变体。同步普通、联机、PvE 时限和地图显示时长 |
| 普通 AI 停刷参数 `BotStop` | 固定 5400 秒（90 分钟） | 所有战局地图，独立于战局时长 |
| 地面散落物资 / 固定容器物资 | 1× / 1× | 分别乘以每张图已有的倍率，默认保持原值 |
| Boss 刷新 | 40 组地图与角色配置均为 100% | 只调整当局已有的匹配波次 |
| TarCoin | 100% 抽取 100 枚 | 仅受支持的 Boss 本体 |
| GP 币 | 100% 抽取 10–30 枚 | 数量包含上下限 |
| 传奇奖章（Lega Medal） | 50% 抽取 1 枚 | 独立判定 |

100% 表示命中对应判定。活动、时间、任务、地点、触发器、是否允许 Boss 以及随机波次选择仍会影响出场。额外物品优先尝试放入背包、弹挂和口袋，受合法空间和堆叠上限约束，放不下的部分会跳过。原本就有的掉落可能增加总数。随从、普通 Scav、玩家 Scav 和 PMC 不参与额外判定。

## 安装与卸载

1. 关闭游戏和服务器，先备份 SPT_Runtime/user/profiles 及已有配置，建议使用独立测试档。
2. 下载玩家包 dasuantou-RaidTuner-1.0.1.zip，在含有 SPT_Runtime 的游戏根目录解压。检查 SPT_Runtime/user/mods/Suantou.RaidTuner/ 下有 Suantou.RaidTuner.dll、config.json 和 boss-spawns.json。不要把源码包装进游戏。
3. 启动服务器，默认配置的成功日志是 `[Suantou.RaidTuner] Active. Maps=21, boss rules=40, rewards=3.`。自定义开关或概率后计数可以不同。
4. 卸载时停服，移走整个 Suantou.RaidTuner 文件夹，再启动。已经带出并保存的物品会留在存档中。

无需 Fika。Fika 联机由 SPT 服主安装，队友和无头端无需安装。不要与 Suantou.SpecialServer 同时加载，检测到其程序集时本插件会跳过，即使旧版总开关已关闭。现有私服可继续使用旧插件，单独测试本插件时建议另用干净服务端。其他会重写生成波次、战局时限、机器人背包或地图物资的模组可能冲突。

## 服主配置

停服后备份同目录的两份 JSON，编辑并保存为 UTF-8，重启生效。保留字段大小写，数字不用引号。在配置无效时，检查日志中的 Not activated 和具体原因。

### config.json

- Enabled 为总开关。RaidTimeMinutes 取 1–1440 的整数。全局设为 null 可保留游戏原时长。
- 启用模组即写入 `BotStop=5400`，无需添加 JSON 字段。战局时长设为 null 或按地图调整时也保持这个值。30 分钟的战局会先结束，180 分钟的战局到第 90 分钟才达到停刷阈值。
- LooseLootFactor 管地面物资，StaticLootFactor 管固定容器。范围 0–5，允许小数。游戏会按自身规则生成物资，2× 不保证每个容器正好多一倍，也不会单独提高某件稀有物品的权重。
- MapOverrides 可逐图替换以上三项。省略的项继承全局。下例只需替换原文件里的空对象 `{}`，让海关改为 90 分钟、散落物资 1.5×，白天工厂改为 30 分钟、容器 2×。

~~~json
{
  "bigmap": { "RaidTimeMinutes": 90, "LooseLootFactor": 1.5 },
  "factory4_day": { "RaidTimeMinutes": 30, "StaticLootFactor": 2 }
}
~~~

- BossLoot.Enabled 控制全部额外掉落。TarCoin、GPCoin、LegaMedal 各有 Enabled、Chance、MinCount 和 MaxCount。概率为 0–100，数量是 1–10000 的整数，最小值不能大于最大值。建议结合堆叠上限和可用格数填写。
- EnableBossSpawnOverrides 控制是否读取 boss-spawns.json。希望保留原版 Boss 和物资设置时，关闭此项和 BossLoot.Enabled，保留两项物资倍率为 1。

### boss-spawns.json

文件列出了支持的地图键及其可调角色。将 bigmap 下的 bossBully 改为 35，海关的对应波次就采用 35%。填 0 将对应概率设为零，填 null 保留原概率。没有列出角色的地图可保持空对象。不要把角色复制到没有对应波次的地图。

`BotStop` 只设置停刷阈值，不保证前 90 分钟持续刷怪，也不会清除已在场的 AI。Boss 的触发条件和波次另行判定。本插件不更改撤离条件、组队人数、保险、任务或初始存档。[测试范围](TESTING.md)

## 署名与许可

作者 suantoutoutou（蒜头）。原创部分采用 [Suantou.RaidTuner License 1.0](LICENSE.md)，中文为准。允许免费自用和相识朋友间私下免费分享修改版，无需公开源码。公开修改版时须同步以同一许可免费公开完整对应源码，保留无需注册或审核的链接、署名、许可和第三方声明。禁止收费获取、付费整合、付费更新、抢先体验或解锁。以许可全文为准。

