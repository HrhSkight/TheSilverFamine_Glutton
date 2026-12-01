# 08 开发流程与 git 规范

> 目的：把"从零到能玩的 mod"拆成**可验证的小步**，每步都有明确的完成标准，且每步都可以独立回滚。
> 这份流程是给实现阶段用的；学习阶段（当前）只用到 §1 的准备工作。

---

## 0. 总览

```
准备 → 骨架 → 能启动（空 mod） → 第一个卡牌 → 能力 → 遗物/药水
     → 角色与池 → 美术资源 → 本地化补全 → 平衡/打磨 → 发布
```

每个箭头之间都是一个**可提交、可回滚**的检查点。任何一步"做完但没验证"的，都不许进入下一步。

---

## 1. 准备（学习阶段已完成的部分）

| 步骤 | 动作 | 完成标准 |
|---|---|---|
| 1.1 | 确认本体版本、`data_sts2_windows_x86_64\` 路径 | `release_info.json` 能读，`sts2.dll` 存在 |
| 1.2 | 确认依赖可用 | NuGet 能还原 `Alchyr.Sts2.BaseLib 3.4.9` |
| 1.3 | 确认打包可用 | `dotnet build` 日志出现 `PCK packed:` |
| 1.4 | 产出学习文档 | `docs/00`~`docs/10` 齐备，用户确认 |
| 1.5 | 拿到设计稿 | `设计稿\` 非空，需求可枚举 |

---

## 2. 骨架：一个"能启动、什么都不做"的 mod

**目标**：游戏启动、mod 列表里能看到、日志里有你的 mod 名字。

```xml
<!-- <ModId>.csproj -->
<Project Sdk="Godot.NET.Sdk/4.5.1">
  <Import Project=".\Sts2PathDiscovery.props" />
  <!-- ↓ 必须写在 Import 之后，才能覆盖 ModsPath -->
  <PropertyGroup>
    <ModsPath>$(MSBuildProjectDirectory)\_deploy\</ModsPath>
    ...
  </PropertyGroup>
</Project>
```

```csharp
[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "PROJ";              // ← 与 manifest.id / csproj 名 / 资源根一致
    public static readonly Logger Logger = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        Logger.Info($"{ModId} loaded");
    }
}
```

**完成标准**
- [ ] `dotnet build` 0 error
- [ ] 产物 `<ModId>.dll` + `<ModId>.json`（manifest）
- [ ] 手动拷进 `mods/<dir>/` 后启动游戏，主菜单 logs 里有 `PROJ loaded`
- [ ] **没有**任何文件被自动写进游戏目录

**提交**：`feat: 项目骨架与最小可加载 mod`

---

## 3. 第一个卡牌（贯穿全链路的"hello world"）

挑一张最简单的攻击牌，把**注册 → 池 → 图片 → 本地化 → 战斗可用 → 卡牌库可见**整条链走通。

**完成标准**
- [ ] 卡出现在角色卡池（`ModelDb.CardPool<T>().AllCards` 包含它）
- [ ] 战斗中打出，伤害数值正确
- [ ] 升级后数值/描述正确
- [ ] 卡图显示（不是占位图）
- [ ] 中英文标题/描述都正确
- [ ] `docs/05` §11 自检清单全绿

**提交**：`feat(card): 新增 XX 卡`

---

## 4. 能力（Power）

**完成标准**
- [ ] 打出卡后能力出现在状态栏，图标正确
- [ ] 层数累加语义符合预期（`Counter`/`Single`）
- [ ] 回合结束时按预期触发
- [ ] 悬停显示 `smartDescription`（若配置）

**提交**：`feat(power): 新增 XX 能力`

---

## 5. 遗物 / 药水 / 球

三者的验证模式相同：**获得 → 显示 → 触发效果 → 存档后仍在**。

**完成标准**
- [ ] 遗物：宝箱/精英可掉，图标与悬停正确，效果触发
- [ ] 药水：可从战斗奖励获得，可投掷，耗能/弃置正常
- [ ] 球（如做）：`Passive()` 每回合触发、`Evoke()` 正确、数量上限 3
- [ ] 三者都能被 `ModelDb` 查到（`AllRelics`/`AllPotions`/`AllOrbs`）

**提交**：`feat(relic|potion|orb): 新增 XX`

---

## 6. 角色与池（风险最高的一步）

**顺序**：先三个池 → 再 `CustomCharacterModel` → 再选人界面 → 最后视觉。

**完成标准**
- [ ] 选人界面出现角色卡（至少锁图标正确）
- [ ] 起始牌组/遗物/血量正确
- [ ] 进入游戏后卡池/遗物池/药水池都只含预期内容
- [ ] 战斗内能量球/角色站位不崩
- [ ] 死亡/胜利流程不崩
- [ ] `characters.json` 7 条 + `ancients.json` 4 条本地化齐全（analyzer 0 报错）

**提交**：`feat(character): 新增 XX 角色骨架`（视觉另起一次提交）

---

## 7. 美术资源

**完成标准**
- [ ] 所有 png 文件名 = `entry` 小写，尺寸符合 `docs/05` §8.1
- [ ] pck 里 `GST2` 数量 = png 数量（抽查日志/字节数）
- [ ] 游戏内无占位图

**提交**：`art: 新增 XX 美术资源`

---

## 8. 本地化补全

**完成标准**
- [ ] `eng` 全键齐全；`zhs` 全键齐全（或有意省略，靠兜底）
- [ ] 切语言不出现键名裸文本
- [ ] 所有描述里的 `{Var}` 都能解析

**提交**：`i18n: 补全 en/zh 本地化`

---

## 9. 发布前

- [ ] 全新存档跑通一局（无读档残留）
- [ ] 与已装 mod 共存测试（至少 BaseLib + LittleWizard + DamageMeter）
- [ ] manifest 版本号、`min_game_version`、作者、描述
- [ ] README：安装步骤、依赖、已知问题
- [ ] tag `v0.1.0`，附 zip（`<id>.dll` + `<id>.pck` + `<id>.json`）

---

## 10. git 规范细则

### 10.1 分支

| 分支 | 用途 |
|---|---|
| `main` | 始终可构建、可玩 |
| `feat/<topic>` | 单个功能/单个卡牌集 |
| `fix/<topic>` | 修 bug |

小改动可直接提交 main；跨多个文件的改动走分支。

### 10.2 提交信息

```
<type>(<scope>): <简述>

<为什么这么做，而不是做了什么——做了什么都看得到>

Refs: #<issue 或文档章节>
```

- `type`：`feat` `fix` `docs` `refactor` `test` `chore` `art` `i18n`
- `scope`：`card` `power` `relic` `character` `pool` `build` `loc`
- **一次提交一件事**；文档与代码分开。

### 10.3 不该进库的东西

```gitignore
bin/
obj/
.godot/
.vs/
.idea/
_deploy/
_reference/
_build_test_temp/
*_temp/
*.user
```

- `_reference/`：第三方源码与反编译产物，体积大、版权敏感、可重新生成。
- `_deploy/`：构建产物，由 `dotnet build` 生成。

### 10.4 版本与 tag

- `v0.1.0` 首个可玩版本；语义化版本。
- tag 必须对应"能从零构建成功"的提交。

---

## 11. 每步都要做的三件事

1. **构建**：`dotnet build` 0 error 0 warning（警告也要看，STS001 之外可能有 API 弃用）。
2. **日志**：看游戏日志有无 `ERROR` / `Exception`（`%APPDATA%\SlayTheSpire2\logs\godot.log`）。
3. **提交**：验证通过后立刻提交，写清"为什么"。

---

## 12. 危险动作清单（实施前必须上报用户、先备份）

| 动作 | 风险 | 处置 |
|---|---|---|
| 写任何文件到游戏目录 | 污染本体、难回滚 | 先列出将写入的文件、备份 mods 目录、事后删除 |
| 改 `data_sts2_windows_x86_64\` 下任何文件 | 破坏本体 | **禁止** |
| 大范围 Harmony patch 本体方法 | 与其它 mod 冲突 | 先写冲突分析，用 `Prefix`+`return false` 最小化 |
| 覆盖已安装 mod 的目录 | 破坏他人 mod | **禁止**，只用新目录 |
| 删除 git 历史/强推 | 不可恢复 | 先备份 tag |

---

*本文档为学习阶段产物，实现阶段按此执行。*
