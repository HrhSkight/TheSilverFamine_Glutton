# 银之灾荒-贪食 / The Silver Famine-Glutton

《杀戮尖塔 2》(Slay the Spire 2) 的自制**角色 Mod**：优雅的品尝家 —— 本体是传说中的饕餮。
他用「吞食」把卡牌吃成**饱食**（战斗结束回血），也要为这份贪欲付出**饥涸**的代价
（每层 -1 力量、战斗结束 -1 生命上限）；另有一条「银质」卡牌标签构成的第四轴。

当前版本：**v0.0.2**（17 张卡 · 1 件遗物 · 三个核心机制）

---

## 一、安装

1. 需要游戏本体 **Slay the Spire 2**（Steam，appid `2868840`），并已安装依赖 **BaseLib**。
2. 把构建产物目录 `Glutton/`（含 `Glutton.dll`、`Glutton.json`、`Glutton.pck`）整个复制到：

   ```
   <Steam 库>/steamapps/common/Slay the Spire 2/mods/Glutton/
   ```

3. **必须从 Steam 启动游戏**（直接运行 exe 会因 `Steamworks initialization failed: No appID found` 无法进入）。
4. 选人界面出现「银之灾荒-贪食」即安装成功；日志见 `%APPDATA%\SlayTheSpire2\logs\godot.log`。

## 二、从源码构建

前置：.NET SDK 9.0、可访问 NuGet（依赖 `Alchyr.Sts2.BaseLib`、`BSchneppe.StS2.PckPacker`、`Godot.NET.Sdk`）。

```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug
```

构建后会自动做两件事：
- 编译 + 打包 `Glutton.pck`（由 PckPacker 在构建期完成，**不需要安装 Godot 编辑器**）；
- 把 `dll/json/pck` 同步到 `_deploy/Glutton/` 与游戏 `mods/Glutton/`。

游戏正在运行时 `Glutton.dll` 会被占用，可加开关跳过投递：

```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug -p:GluttonDeployToGame=false
```

## 三、自检脚本（`tools/`）

| 脚本 | 作用 |
|---|---|
| `check_glutton_pool.py` | 卡池档位检查：每类型可用（普通/罕见/稀有）数量是否够商店取牌，不足会 `exit 1` |
| `check_glutton_card_vars.py` | 卡面描述占位符与 `DynamicVar` 双向比对，防止「描述里的数字和代码里的数值不同源」 |
| `check_glutton_assets.py` | 卡图/图标资源与卡类 slug 一致性检查 |
| `gen_glutton_art.py` | 生成占位图（正式美术接入前的占位） |

## 四、仓库结构

```
src/Glutton/        Mod 源码（C#）、本地化 JSON、占位美术、csproj 与 manifest
tools/              构建期/提交前的自检与生成脚本
docs/更新日志.md     每个版本的变更、根因与已知未完成项
docs/仓库结构说明.md  工作成果仓库与私有交流资料仓库的分离规则
```

## 五、已知未完成

- 卡池：设计稿共 91 张，当前实装 17 张（其余按版本逐步补）。
- 遗物：实装 1 件（设计稿 4 件 + 新增草案 6 件）。
- 美术：全部为纯色占位图；角色为 `PlaceholderCharacterModel`，无 Spine 动画。
- 「主动消耗」尚未与「被吞食造成的消耗」区分；「试吃」的三选一仍是随机一张。
