# 07 范例解剖：LittleWizard 小巫师 mod

> 来源：`https://github.com/wsl114514/LittleWizard`（v1.2.7，本机也装了它的创意工坊版本）。
> 完整逐文件笔记在 `docs/research/15_littlewizard_example.md`（1949 行，含全部代码原文与行号）。本文是**给实现阶段看的结论版**：哪些照抄、哪些别学、为什么。
>
> 为什么是它：它是目前唯一**完整、可运行、开源**的"新角色 + 卡池 + 遗物 + 自定义机制"mod，规模与我们目标一致（195 个 .cs，100+ 张卡，9 个遗物，3 个元素体系）。BaseLib 官方模板只给骨架，LittleWizard 给的是"骨架长满肉之后的样子"。

---

## 1. 规模与结构

```
LittleWizard/                     ← 资源根（与 ModId 同名，pck 内 res://LittleWizard/）
  images/  scenes/  localization/{eng,zhs,jpn,kor}/  ...
LittleWizardCode/                 ← 代码根
  MainFile.cs                     ← [ModInitializer(nameof(Initialize))]
  Character/                      ← 角色 + 3 个池 + 选人
  Api/                            ← 自建基础设施（41 个文件，8 类）
    Cards/ Powers/ Relics/ DynamicVars/ Tags/ Nodes/ Animation/ Audios/ Actions/ Extensions/
  Cards/{Basic,Uncommon,Rare,Special,Token}/   ← 100+ 张卡按稀有度分目录
  Powers/{Elements,Reacts,...}/   ← 元素与反应
  Relics/
scenes/                           ← 顶层场景（实际被加载的那一套，见 §6.6）
LittleWizard.csproj / .json / project.godot / export_presets.cfg
```

**层级启发**：`Api/` = "我自己的 BaseLib"。凡是"多个卡/能力都要用的东西"，先沉到 `Api/`，再让内容层只写声明。本项目照搬这个分层。

---

## 2. 构建链路（比模板多 3 个 Target）

模板只有 `CopyToModsFolderOnBuild`。LittleWizard 加了三个：

| Target | 作用 | 值得学吗 |
|---|---|---|
| `GetGitVersion` | 从 `git describe` 取版本号 | ★☆☆ 可选 |
| `GenerateVersionedManifest` | 把版本写进 `LittleWizard.json` | ★☆☆ 可选 |
| `CopyToModsFolderOnBuild` | `dotnet build` 即部署到 mods | ★★☆ 但**本项目禁用**（`docs/06` D8） |
| `GodotPublish` | `--export-pack` 生成 pck | ★☆☆ 我们用 PckPacker 替代 |

**关键技巧：`IsInnerGodotExport` 重入锁**

`godot --export-pack` 会触发 `dotnet build` → `Publish` → `GodotPublish` → 无限递归。解法：

```xml
<Exec ... Condition="'$(GodotPath)' != '' and Exists('$(GodotPath)') and '$(IsInnerGodotExport)' != 'true'"
      EnvironmentVariables="IsInnerGodotExport=true;MSBUILDDISABLENODEREUSE=1" />
```

- 环境变量当重入锁；
- `MSBUILDDISABLENODEREUSE=1` 防止长驻 MSBuild 节点持有文件锁。

> 本项目用 PckPacker，不调 Godot，**不需要这个锁**；但万一将来上 MegaDot，这段直接抄。

---

## 3. 角色是怎么搭起来的

### 3.1 三层 Spine 接入（本项目不做，但要知道代价）

Spine 角色需要三件套逐层引用：

```
xxx.tres (SpineSkeletonDataResource)
  └─ xxx.tscn (角色场景，挂 MegaSprite + 4 个契约节点)
       └─ xxx.atlas + xxx.png 图集
```

`CustomVisualPath` 指 `.tscn`，`.tscn` 里挂 `MegaSprite`，`MegaSprite` 再指 `.tres`。
**结论**：只要涉及 Spine，就必须有 Godot（或手写 tscn 并用真 Godot 导出），没有例外。

### 3.2 选人界面

- `CustomCharacterModel` 的一组 `Custom*IconPath` 提供按钮图/锁定图/地图图标；
- 更细的需求（多角色合一、自定义布局）走 `CustomCharacterSelectEntry` + 自定义场景；
- LittleWizard 用的是**基础路线**（模板给的默认选人流程），没有自绘界面 → 我们也能走同样的路。

### 3.3 三个池

`LittleWizardCardPool` / `LittleWizardRelicPool` / `LittleWizardPotionPool`，都继承 BaseLib 的 `Custom*PoolModel`，只需给标题、能量图标、颜色、H/S/V。
**注意**：遗物池/药水池存在，但**药水一个都没做**（`LittleWizardPotionPool.cs` 是空池）—— 说明"池可以先建着，内容后补"，不会崩。

---

## 4. 卡牌与能力的写法（最值得抄的部分）

### 4.1 `[Pool]` 打在**抽象基类**上

```csharp
[Pool(typeof(LittleWizardCardPool))]
public abstract class LittleWizardCard(int baseCost, CardType type, CardRarity rarity, TargetType target,
    bool showInCardLibrary = true, bool autoAdd = true)
    : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary, autoAdd)
{
    public override string? CustomPortraitPath =>
        $"res://{MainFile.ModId}/images/card_portraits/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
}
```

出处 `LittleWizardCode\Api\Cards\LittleWizardCard.cs:9-21`。**100 张卡一个 `[Pool]` 都不用写**；遗物同理（`Api\Relics\LittleWizardRelics.cs:9`）。

### 4.2 `PowerVar<T>`：卡面数字 / 图标 / 施加层数三处同源

```csharp
protected override IEnumerable<DynamicVar> CanonicalVars =>
    [new DamageVar(6, ValueProp.Move), new PowerVar<FireElement>(1)];

await CommonActions.Apply<FireElement>(choiceContext, this, play);   // 层数自动从 var 取
```

出处 `Cards\Basic\StrikeFireLittleWizard.cs:20-21,31`。**改数值只改一处**，卡面 `{FireElement:diff()}`、图标、实际施加量同步。

### 4.3 自定义 DynamicVar 只要 8 行

```csharp
public class ThresholdVar(decimal baseValue) : DynamicVar(DefaultName, baseValue)
{
    public const string DefaultName = "Threshold";
}
```

出处 `Api\DynamicVars\ThresholdVar.cs:5-8`；配套强类型访问器 `Api\Extensions\DynamicVarSetExtension.cs:8-21`。

### 4.4 `CustomCalculatedVar`：显示值 = 实际值

```csharp
new(FireDamage + "Base", 0),
new(FireDamage + "Extra", 1),
new CustomCalculatedVar(FireDamage).WithMultiplier((power, _) => GetDamage(power)),
```

出处 `Powers\Elements\FireElement.cs:21-26`。血条预测、卡面数字、实际伤害共用 `GetDamage()`。

### 4.5 模板方法 + `is` 模式匹配做"事件族"

```csharp
public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
{
    if (power.Owner != Owner) return;
    if (power is FireWaterReactor or FireEarthReactor or WaterEarthReactor)
        await AfterElementReact(ctx, Owner, amount, applier, cardSource);
    await base.AfterPowerAmountChanged(ctx, power, amount, applier, cardSource);
}
protected abstract Task AfterElementReact(...);
```

出处 `Api\Powers\AfterElementReactPower.cs:10-31`。9 个反应能力/遗物各只写一个方法。

### 4.6 运行时动态文案：`override LocString Description`

```csharp
public override LocString Description
{
    get { var d = base.Description; d.Add(ElementThreshold, ElementHelper.GetElementThreshold()); return d; }
}
```

出处 `Powers\Elements\EarthElement.cs:21-29`。用于"文案里要显示运行时算出来的数"。

---

## 5. 本地化组织

- 4 语言 × 20 个 json；`eng`/`zhs` 各 7 个（全表），`jpn` 3 个、`kor` 4 个（**不全** → 缺的语言静默回落英文）。
- key 命名与我们 `docs/05` 的规则一致：`LITTLEWIZARD-<UPPER_SNAKE>.title`。
- **跨 mod 覆盖原版 key**：支持用 `∴` 分隔符写别的 mod 的 key（`docs/research/15` §6.3）。
- 构建期靠 `ModAnalyzers` 校验 → 缺 key 直接编译失败。

> **教训**：语言数量别贪多。先 `eng` + `zhs` 两个全量，比 4 个半吊子好。

---

## 6. 它踩过的坑（我们直接避开）

### 6.1 双资源根，同名文件两份（最浪费时间）

仓库里同时有 `LittleWizard/scenes/X.tscn` 与顶层 `scenes/LittleWizard/X.tscn`，**代码实际加载顶层那套**（`res://scenes/LittleWizard/...`），前者是过期副本。改错了会"改了没效果"。

→ **本项目规则：资源只有一个根 = `<ModId>/`，不设第二个根。**

### 6.2 三套命名规则（已实测更正）

| 用途 | 规则 | 例（类 `StrikeFireLittleWizard`） |
|---|---|---|
| 本地化 key | 大写 snake | `LITTLEWIZARD-STRIKE_FIRE_LITTLE_WIZARD.title` |
| 图片文件名 | 同一串转小写，**下划线保留** | `strike_fire_little_wizard.png` |
| 代码取文件名 | `Id.Entry.RemovePrefix().ToLowerInvariant()` | 同上 |

> 曾误以为图片名"无下划线连写"，实测 `LittleWizard.pck` 内为 `images/card_portraits/big/colorful_balls.png`、`images/relics/tres/elemental_ore.tres` —— **下划线保留**。已同步更正 `docs/05` 与 `research/15`。

### 6.3 Godot 版本必须 4.5.1

csproj 里作者留了注释："Megadot is version 4.5.1, and the game won't load your .pck if the Godot version used is newer." → pck 头里写了引擎版本，高了不加载。

### 6.4 构建期递归导出

见 §2 的 `IsInnerGodotExport`。

### 6.5 其它遗留问题（不值得学）

`MapDarwColor` 拼写错误、路径里 `combat//text_` 双斜杠、`AudioHelper.PlayOnAttack` 是空实现死代码、`SNSpineAutoPlayer` 同名类重复定义、拖尾做完没启用、`.template.config` 里残留占位符。

→ **这说明"能跑"和"干净"是两件事**；我们每步都要过一遍"死代码/拼写/双斜杠"检查。

---

## 7. 可直接照抄的 10 条（按投入产出比）

| # | 模式 | 收益 |
|---|---|---|
| 1 | `[Pool]` 打在抽象基类 | 100 张卡零 `[Pool]` 样板 |
| 2 | `PowerVar<T>` 替代自定义 DynamicVar | 数值/图标/施加三处同源 |
| 3 | 路径统一 `MainFile.ModId` 常量 + StringExtensions | 改 id 只改 1 处 |
| 4 | 自定义 DynamicVar 的 8 行成本 | 新变量几乎零成本 |
| 5 | 模板方法 + `is` 模式匹配做事件族 | N 个反应只写 1 个方法 |
| 6 | 卡牌 4 个 override 覆盖 95% | 新卡 = 20 行 |
| 7 | `CustomCalculatedVar` 统一显示/实际 | 不用写两套公式 |
| 8 | `override LocString Description` 加运行时值 | 动态文案不用 hack |
| 9 | `CardFactory.GetDistinctForCombat` 从池抽牌 | 联机安全 |
| 10 | 自定义 `GameAction` 做同步动作 | 多人模式不脱同步 |

---

## 8. 本项目对它的取舍

| 它的做法 | 我们的做法 | 原因 |
|---|---|---|
| Spine 三层接入 | **不做**（静态立绘 + 原版骨架） | 无 Godot，`docs/09` 硬限制 |
| 双资源根 | 单根 `<ModId>/` | 曾害它"改了没效果" |
| 4 语言 | 先 `eng` + `zhs` 全量 | 半吊子多语言不如两个完整 |
| csproj 里 `GodotPublish` | PckPacker | 不装 Godot |
| 自动部署进游戏 mods | **禁止**，部署到 `_deploy/` | 已两次误写游戏目录 |
| git 版本注入 Manifest | 可选，先手写版本号 | 简化首版 |
| `Api/` 层 | **照搬**（叫 `Content/` + `Util/`） | 分层是对的 |

---

## 9. 一句话总结

**LittleWizard 证明了"一个人能做出完整角色 mod"，也证明了"能跑 ≠ 干净"。**
照抄它的**结构**（Api 分层、基类挂 `[Pool]`、PowerVar 同源、事件族模板方法），避开它的**环境依赖**（Godot/Spine/双资源根/自动部署）。

---

*本文档为学习阶段产物，细节见 `docs/research/15_littlewizard_example.md`。*
