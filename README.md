# Signet Ring Revert

[简体中文](README.zh-CN.md) | English

A standalone mod for **Slay the Spire 2** that reverts the v0.110.0 nerf to Nonupeipe's Ancient relic **Signet Ring** (`SIGNET_RING`).

| Version | Gold on pickup |
| --- | --- |
| Vanilla (v0.110.0+) | **888** Gold |
| With this mod | **999** Gold |

Vanilla descriptions in all **17 game languages** use the `{Gold}` dynamic-variable placeholder, so restoring the `GoldVar` to 999 updates both the granted gold and the displayed description automatically — no localization files or `.pck` bundle are needed.

No framework dependency (no BaseLib/RitsuLib required) — only `sts2.dll`, `0Harmony.dll`, and `GodotSharp.dll` shipped with the game.

## Installation

1. Build (or download a release) to obtain these two files:
   - `SignetRingRevert.dll`
   - `SignetRingRevert.json`
2. Place them in `<Slay the Spire 2>/mods/SignetRingRevert/`.
3. Enable **Signet Ring Revert (图章戒指回调)** in **Settings → Mod Settings** and restart if prompted.

## Building from source

Requirements:
- **Slay the Spire 2** (verified against **v0.115.0**), with `data_sts2_windows_x86_64/sts2.dll`, `0Harmony.dll`, and `GodotSharp.dll`
- **.NET 9 SDK**

```bash
dotnet build SignetRingRevert.csproj -c Release
```

The built `SignetRingRevert.dll` is in `bin/Release/net9.0/`. If your game is not installed at the default Steam path, pass the install directory explicitly:

```bash
dotnet build SignetRingRevert.csproj -c Release -p:Sts2Path="/path/to/Slay the Spire 2"
```

## How it works

The vanilla `MegaCrit.Sts2.Core.Models.Relics.SignetRing` defines `CanonicalVars => [new GoldVar(888)]`, and `AfterObtained()` grants `DynamicVars.Gold.BaseValue` gold. Three independent guard layers keep the value at **999**:

1. **CanonicalVars** — Harmony Postfix on `SignetRing.CanonicalVars` getter sets the `Gold` dynamic variable to 999.
2. **DynamicVarsGuard** — Harmony Postfix on `RelicModel.DynamicVars` getter self-heals `SignetRing`'s `Gold` variable if another mod mutates it.
3. **AfterObtainedGuard** — Harmony Prefix on `SignetRing.AfterObtained` performs a last-chance check right before gold is granted.

Target types and methods are resolved via reflection, and each layer is installed independently; all log lines use the `[SignetRingRevert]` prefix for troubleshooting.

## Files

| File | Purpose |
| --- | --- |
| `ModEntry.cs` | Mod entry point, three Harmony guard layers, runtime checks and logging |
| `SignetRingRevert.json` | Game mod manifest |
| `SignetRingRevert.csproj` | .NET 9 MSBuild project file |
| `.gitignore` | Excludes build output (`bin/`, `obj/`) |

## Notes

Unofficial fan mod; not affiliated with MegaCrit Games. Multiplayer lobbies require all players to run the same game version and mod list. If a future game update changes the internal API, the mod logs which guard layers failed to install.
