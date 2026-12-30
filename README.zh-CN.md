# 图章戒指回调（Signet Ring Revert）

简体中文 | [English](README.md)

《杀戮尖塔 2》独立 Mod，将先古之民诺奴佩普的先古遗物「图章戒指」（`SIGNET_RING`）在 v0.110.0 被削弱的金币效果回调。

| 版本 | 拾起时获得 |
| --- | --- |
| 原版（v0.110.0 起） | **888** 金币 |
| 安装本 Mod 后 | **999** 金币 |

原版全部 **17 种语言**的描述都使用 `{Gold}` 动态变量占位符，因此将 `GoldVar` 恢复为 999 后，实际获得的金币数与悬停描述会同步更新，无需附带任何本地化文件或 `.pck` 资源包。

无框架依赖（不需要 BaseLib / RitsuLib），仅引用游戏自带的 `sts2.dll`、`0Harmony.dll` 与 `GodotSharp.dll`。

## 安装

1. 构建（或下载 Release）获得以下两个文件：
   - `SignetRingRevert.dll`
   - `SignetRingRevert.json`
2. 放入 `<Slay the Spire 2>/mods/SignetRingRevert/` 目录。
3. 在游戏内 **Settings → Mod Settings** 启用 **Signet Ring Revert (图章戒指回调)**，按提示重启游戏。

## 从源码构建

环境要求：
- **Slay the Spire 2**（已在 **v0.115.0** 验证），包含 `data_sts2_windows_x86_64/sts2.dll`、`0Harmony.dll`、`GodotSharp.dll`
- **.NET 9 SDK**

```bash
dotnet build SignetRingRevert.csproj -c Release
```

生成的 `SignetRingRevert.dll` 位于 `bin/Release/net9.0/`。若游戏未安装在默认 Steam 路径，可显式指定游戏安装目录：

```bash
dotnet build SignetRingRevert.csproj -c Release -p:Sts2Path="/path/to/Slay the Spire 2"
```

## 实现说明

原版 `MegaCrit.Sts2.Core.Models.Relics.SignetRing` 通过 `CanonicalVars => [new GoldVar(888)]` 定义金币数量，`AfterObtained()` 发放 `DynamicVars.Gold.BaseValue` 金币。本 Mod 通过三层独立防护将数值固定为 **999**：

1. **CanonicalVars** — Harmony Postfix 拦截 `SignetRing.CanonicalVars` getter，将 `Gold` 动态变量设为 999。
2. **DynamicVarsGuard** — Harmony Postfix 拦截 `RelicModel.DynamicVars` getter，若其他 Mod 改动了 SignetRing 的 `Gold` 变量则自愈。
3. **AfterObtainedGuard** — Harmony Prefix 拦截 `SignetRing.AfterObtained`，在发钱前做最后一道校验。

目标类型与方法均通过反射定位，各层独立安装；所有日志均带 `[SignetRingRevert]` 前缀，便于排查问题。

## 文件说明

| 文件 | 用途 |
| --- | --- |
| `ModEntry.cs` | Mod 入口、三层 Harmony 防护、运行时校验与日志 |
| `SignetRingRevert.json` | 游戏 Mod 清单 |
| `SignetRingRevert.csproj` | .NET 9 MSBuild 工程文件 |
| `.gitignore` | 忽略构建产物（`bin/`、`obj/`） |

## 备注

非官方粉丝 Mod，与 MegaCrit Games 无关。联机时所有玩家的游戏版本与 Mod 列表必须一致；若后续游戏更新改动内部 API，日志会提示哪些防护层安装失败。
