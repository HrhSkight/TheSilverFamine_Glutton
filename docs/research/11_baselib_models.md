# BaseLib 自定义模型（Custom Models）技术笔记

> 资料来源：BaseLib 官方 Wiki <https://alchyr.github.io/BaseLib-Wiki/docs/models/>
> 抓取时间：2026-12-01
> 说明：本文为网页资料摘录整理，代码示例均按原文保留（含原文中的笔误/不一致处，已在旁标注"原文如此"）。
> 页面未写明的内容统一标注 **⚠️ 页面未说明**，不做推测性补全；少量基于示例字面的推断会显式写明"推断"。

## 抓取记录

| # | 页面 | 状态 |
|---|---|---|
| 1 | /docs/models/ （索引） | 成功 |
| 2 | /docs/models/custom-card.html | 成功 |
| 3 | /docs/models/custom-character.html | 成功（内容为 Stub，信息很少） |
| 4 | /docs/models/custom-relic.html | 成功 |
| 5 | /docs/models/custom-orbs.html | 成功 |
| 6 | /docs/models/custom-singleton.html | 成功 |
| 7 | /docs/models/custom-temporary-power.html | 成功 |
| 8 | /docs/models/custom-event.html | 成功 |
| 9 | /docs/models/custom-encounter.html | 成功 |
| 10 | /docs/models/custom-act.html | 成功（Stub，仅一段注释+示例） |
| 11 | /docs/models/custom-ancient.html | 成功 |
| 12 | /docs/utilities/custom-calc-vars.html | 成功 |
| 附 A | /docs/scenes/creature-visuals.html | 成功（为补全角色立绘/Spine 部分而额外抓取） |
| 附 B | /docs/localization/simplified-loc.html | 成功（为补全描述文本格式化而额外抓取） |
| 附 C | raw.githubusercontent.com 上的 BaseLib 源码 | **失败**：`TypeError: fetch failed`（网络不可达），因此无法用源码补全 Wiki 的 Stub 页面 |

---

## 0. 总览：模型（Models）索引

**这个类型用来做什么**：BaseLib 提供一组抽象模型类，继承游戏本体的模型类，用来定义 Mod 内容（卡牌、角色、遗物、事件等）的"行为"部分。

要点原文归纳：

- 模型类定义游戏全部内容。模型与节点类一一对应：例如 `CardModel` 对应 `NCard`，由 Godot 节点负责视觉与输入交互，而模型负责该类的行为。
- BaseLib 提供的类带有一些便利设施：自定义资源路径、自动化部分定义流程。
- BaseLib 会**自动为任何自定义模型的 ID 加上其根命名空间前缀**，大幅降低多个 Mod 出现同 ID 模型的概率。不强制继承 `CustomModel` 类；可用 `ICustomModel` 接口标记自己的模型为 custom model 以获得前缀处理。
- 模型由游戏的 `ModelDb` 类追踪，游戏在启动时自动加载所有模型类。

Wiki 的模型清单（也是本笔记的分节顺序）：
`CustomActModel`、`CustomAncientModel`、`CustomCardModel`、`CustomCharacterModel`、`CustomEncounterModel`、`CustomEventModel`、`CustomOrbModel`、`CustomRelicModel`、`CustomSingletonModel`、`CustomTemporaryPowerModel`。

---

## 1. CustomCardModel（卡牌）

**这个类型用来做什么**：定义一个自定义卡牌的行为（费用、类型、稀有度、目标、动态数值、打出效果、升级效果），并把它挂进某个卡池。

### 1.1 卡池与 `[Pool]` 特性

- 卡牌**必须存在于某个卡池中**。使用 `CustomCardModel` 创建卡牌时，用 `[Pool]` 注解标注以决定加入哪个池；`[Pool]` 注解**可被继承**。
- 不强制使用 `CustomCardModel`：也可以直接用 `ICustomModel` 接口标记类。但若类不继承 `CustomCardModel`，就必须添加一个默认构造函数并在其中调用 `CustomContentDictionary.AddModel`，`[Pool]` 注解才会生效。

### 1.2 完整示例（原文）

```csharp
[Pool(typeof(IroncladCardPool))]
public class FancyStrike() : CustomCardModel(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(77, ValueProp.Move)];

    protected override async Task OnPlay(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Cards.CardPlay play)
    {
        //CommonActions is a utility class provided by BaseLib to shorten some common card/relic effects.
        await CommonActions.CardAttack(this, play.Target, vfx: "vfx/vfx_attack_slash").Execute(choiceContext);
        //The equivalent basegame code is the following.
        await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue)
                        .FromCard(this)
                        .Targeting(cardPlay.Target)
                        .WithHitFx("vfx/vfx_attack_slash")
                        .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(23m);
    }
}
```

### 1.3 构造函数参数

示例写法：`CustomCardModel(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)`

按示例字面可读出的四个位置参数（**推断**，页面未给出参数名与完整重载表）：

| 位置 | 示例值 | 含义（推断） |
|---|---|---|
| 1 | `1` | 卡牌费用（能量） |
| 2 | `CardType.Attack` | 卡牌类型 |
| 3 | `CardRarity.Basic` | 稀有度 |
| 4 | `TargetType.AnyEnemy` | 目标类型 |

- **⚠️ 页面未说明**：`CardType` 的完整枚举值清单、`CardRarity` 的完整枚举值清单、`TargetType` 的完整枚举值清单、构造函数是否还有其他参数重载。

### 1.4 动态数值（DynamicVar）

- 通过重写 `CanonicalVars` 返回 `IEnumerable<DynamicVar>` 来声明卡牌的数值变量。
- 示例中的伤害变量写法：`new DamageVar(77, ValueProp.Move)`（77 为基础伤害，`ValueProp.Move` 为数值属性）。
- 升级时读取并修改：`DynamicVars.Damage.UpgradeValueBy(23m)`（`23m` 为 decimal 字面量）。
- `CanonicalVars` 与 `CanonicalTags` 都使用 C# 集合表达式 `[...]`，且属性为只读表达式成员（`=>`）。
- **⚠️ 页面未说明**：除 `DamageVar` 外其他内置 Var 类型（如格挡）的类名与构造签名、`ValueProp` 的完整枚举值。

### 1.5 升级逻辑

- 重写 `protected override void OnUpgrade()`。
- 常见做法即示例中的 `DynamicVars.Damage.UpgradeValueBy(23m)`，对指定动态变量做增量升级。
- **⚠️ 页面未说明**：升级后的费用变化、升级描述文本的生成规则（另见附录 B 的 `-text-` / `+text+` 语法）。

### 1.6 打出效果（OnPlay）

方法签名（原文，注意命名空间为全限定写法）：

```csharp
protected override async Task OnPlay(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Cards.CardPlay play)
```

- 返回 `Task`，需 `await` 具体命令。
- 两个工具路径（原文注释）：
  - BaseLib 的 `CommonActions` 工具类用于缩短常见卡牌/遗物效果：`await CommonActions.CardAttack(this, play.Target, vfx: "vfx/vfx_attack_slash").Execute(choiceContext);`
  - 等价的本体写法：`DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).FromCard(this).Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);`（原文如此：示例里同时出现 `play` 与 `card` / `cardPlay` 两种变量名，属于原页笔误）
- 特效资源路径字符串原文：`"vfx/vfx_attack_slash"`。

### 1.7 古代（Orobas / Darv）相关

- `ITranscendenceCard` 应实现在被 Orobas 升级的**起始卡**上。
- 角色池中任何**非** transcendence 的古代卡都可以被 Darv 的 Dusty Tome（`Darv's Dusty Tome`）选中。详见 Ancient Upgrades 页（本次未抓取）。

### 1.8 视觉（Visuals）

卡牌外观通常由其卡池决定，`CustomCardModel` 允许单卡覆盖部分外观：

- `CustomFrame`：自定义边框。
- `CreateCustomFrameMaterial`：背景材质（background texture and material）。
- `CustomBannerMaterial` / `CustomBannerMaterialPath`：稀有度横幅（rarity banner）外观。

**⚠️ 页面未说明**：卡面画像/图标的资源目录约定（如 `images/cards/...` 的具体路径规则）、卡牌描述与标题的本地化 key 命名规则。原页 `CardModel Documentation` 一节正文只有一个词 `TODO`，即该部分尚未撰写。

### 1.9 ConstructedCardModel（另一种写法）

**这个类型用来做什么**：作为 `CustomCardModel` 的替代基类，把卡牌定义从"重写属性"改为"在构造函数里调用方法"，便于自动化（如使用 PowerVar/关键字时自动加 power tooltip），复杂卡定义更短。

页面原文说明：它与本体卡牌的设置方式差异显著，除非有信心把本体示例翻译成另一种格式，否则不建议使用。

```csharp
[Pool(typeof(IroncladCardPool))]
public class FancyStrike : CustomCardModel(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public FancyStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
        WithDamage(77, 23);
        WithTags(CardTag.Strike);
    }

    protected override async Task OnPlay(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Cards.CardPlay play)
    {
        //CommonActions is a utility class provided by BaseLib to shorten some common card/relic effects.
        await CommonActions.CardAttack(this, play.Target, vfx: "vfx/vfx_attack_slash").Execute(choiceContext);
        //The equivalent basegame code is the following.
        await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue)
                        .FromCard(this)
                        .Targeting(cardPlay.Target)
                        .WithHitFx("vfx/vfx_attack_slash")
                        .Execute(choiceContext);
    }
}
```

- 原文如此：示例类声明写的是 `: CustomCardModel(...)`，但正文说 `ConstructedCardModel` 可作基类；两个构造写法（主构造函数 + 显式 `: base(...)`）同时出现。
- `WithDamage(77, 23)`：基础值 77、升级增量 23（对照上一示例的 `UpgradeValueBy(23m)`）。
- `WithTags(CardTag.Strike)`：等价于 `CanonicalTags`。
- `WithTip` 注意点：power、card、potion、enchantment 的 tooltip 可直接传类型 —— `WithTip(typeof(StrikeIronclad))`；其他合法参数类型为 `CardKeyword` 与 `StaticHoverTip` 枚举值。

---

## 2. CustomCharacterModel（角色）

**这个类型用来做什么**：定义一个可玩角色，BaseLib 协助设置卡池/遗物池/药水池与角色视觉。

> ⚠️ 重要：该 Wiki 页面目前是 **Stub（占位）**，Pools 与 Visuals 两节都只列了标题，未给出成员清单或最小可运行角色示例。以下为页面实际写到的全部内容，缺失项集中列在 2.5。

### 2.1 占位角色

- BaseLib 提供 `PlaceholderCharacterModel`，它会复用由 `PlaceholderID` 方法决定的本体角色资源，**默认值为 `ironclad`**。

### 2.2 池（Pools，页面标记 Stub）

页面仅列出三个类型名，无示例、无签名：

- `CustomCardPoolModel`
- `CustomRelicPoolModel`
- `CustomPotionPoolModel`

### 2.3 视觉（Visuals，页面标记 Stub）

- 战斗内角色视觉：见 Creature Visuals 页（本文附录 A）。
- 篝火（Rest Site）视觉、商人（Merchant）视觉、能量计数器（Energy Counter）—— 均只列了标题，**无内容**。
- "Yummy Cookie"（角色选择界面的饼干图标）示例（原文）：

```csharp
    public override RelicIconData CustomYummyCookie => new(
        "relic.png".BigRelicImagePath(),
        "relic.png".RelicImagePath(), 
        "relic_outline.png".RelicImagePath());
```

说明：`BigRelicImagePath()` / `RelicImagePath()` 是字符串扩展方法，用于把文件名转成资源路径（与 `CustomRelicModel` 的图标路径约定同源，见第 3 节）。

### 2.4 其他开关（Extra）

- `HideFromVanillaCharacterSelect`：把角色从标准角色选择界面隐藏。
- `AllowInVanillaRandomCharacterSelect`：默认取 `HideFromVanillaCharacterSelect` 的反值；用于把角色从随机选择中移除。
- `SetupCustomAnimationStates`：**仅用于 Spine 动画**。

### 2.5 页面缺失项（全部 ⚠️ 页面未说明）

以下父任务关心的内容在该页**完全没有说明**，不可凭空补写：

- 起始牌组（starting deck）如何声明；
- 起始遗物（starting relic）如何声明；
- 卡池/遗物池/药水池的具体实现方式与注册方法（只有三个类名）；
- 能量图标（energy icon）路径与重写点；
- 角色选择界面的按钮/立绘/背景等界面元素；
- Spine 立绘的具体节点名、动画名、`.tres`/`.tscn` 约定（`SetupCustomAnimationStates` 只有一句"仅用于 Spine"）；
- 角色颜色（卡牌颜色/角色主题色）；
- 初始血量、金币、稀有度权重等数值；
- 最小可运行角色的完整写法。

> 由于 GitHub 源码拉取失败（`TypeError: fetch failed`），本次无法从 `CustomCharacterModel.cs` 补全上述内容。

---

## 3. CustomRelicModel（遗物）

**这个类型用来做什么**：定义遗物，并把它挂进某个遗物池。

- 遗物必须存在于某个遗物池中。用 `[Pool]` 注解标注目标池；`[Pool]` 可被继承。
- 若类不继承 `CustomRelicModel`，需在默认构造函数中调用 `CustomContentDictionary.AddModel`，`[Pool]` 才生效。

### 3.1 最小示例（原文）

```csharp
[Pool(typeof(IroncladRelicPool))]
public class DummyRelic : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Starter;
}
```

- 稀有度通过重写 `Rarity` 返回 `RelicRarity`（示例值 `RelicRarity.Starter`）。**⚠️ 页面未说明** `RelicRarity` 的完整枚举值。

### 3.2 起始遗物升级

- `CustomRelicModel` 提供可重写的 `GetUpgradeReplacement`，用于起始遗物的升级替换。

### 3.3 图标路径约定（原文要点）

| 成员 | 默认查找目录 | 默认文件类型 |
|---|---|---|
| `PackedIconPath` | `images/atlases/relic_atlas.sprites/` | 用 `IconBaseName` 方法找 `.tres` |
| `PackedIconOutlinePath` | `images/atlases/relic_outline_atlas.sprites/` | 用 `IconBaseName` 方法找 `.tres` |
| `BigIconPath` | `images/relics/` | `.png` |

- 三者均可重写以加载自定义文件路径；重写时**三个都可以返回 `.png`**。
- 具体实现细节页面标了 `TODO`（**⚠️ 页面未说明**）。

---

## 4. CustomOrbModel（充能球）

**这个类型用来做什么**：定义充能球（Defect 的核心机制，也可给任意角色用），提供自定义图标、精灵、音效，以及是否加入随机球池的开关。

### 4.1 图标与精灵

- 重写 `CustomIconPath`：tooltip 与球槽 UI 中使用的图标。
- 重写 `CustomSpritePath`：槽内视觉所用的 Godot 场景。该场景**必须**有一个名为 `SpineSkeleton` 的 `SpineSprite` 节点，并带 `idle_loop` 动画。
- 也可重写 `CreateCustomSprite()` 以编程方式构建球体视觉（例如把现有球场景叠色、缩放合成）。若 `CreateCustomSprite()` 返回非 null，其优先级高于 `CustomSpritePath`。

```csharp
public override Node2D? CreateCustomSprite()
{
    var container = new Node2D();
    string lightningPath = SceneHelper.GetScenePath("orbs/orb_visuals/lightning_orb");
    Node2D lightning = PreloadManager.Cache.GetScene(lightningPath)
        .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
    new MegaSprite(lightning.GetNode("SpineSkeleton"))
        .GetAnimationState().SetAnimation("idle_loop");
    // change the color and size
    lightning.Modulate = new Color(0.8f, 0.1f, 0.0f, 1.0f);
    lightning.Scale = new Vector2(1.1f, 1.1f);
    container.AddChild(lightning);
    return container;
}
```

### 4.2 音效

- 重写 `CustomPassiveSfx`、`CustomEvokeSfx`、`CustomChannelSfx` 提供音效路径。
- 游戏音频系统会把这些字符串交给内部 GDScript 音频代理。本体球体用的是 FMOD 事件路径（如 `"event:/sfx/characters/defect/defect_lightning_passive"`），但 **Mod 作者无法打包 FMOD bank**。
- 留 `null` 会走调试音频回退：自动查找
  - `res://debug_audio/{id_lowercase}_passive.mp3`
  - `res://debug_audio/{id_lowercase}_evoke.mp3`
  - `res://debug_audio/{id_lowercase}_channel.mp3`
- 实践中多数 Mod 复用本体球体音效，或留 `null` 并接受缺失资源警告。页面注明：完善的 Mod 音频支持正在 BaseLib 中开发。

### 4.3 随机球池

默认自定义球不会出现在 Chaos、Trash to Treasure 这类卡牌的随机池中。设为 `true` 才会与五种本体球等权重加入随机池：

```csharp
public override bool IncludeInRandomPool => true;
```

### 4.4 完整示例（原文）

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyMod;


public sealed class PoisonOrb : CustomOrbModel
{
    public override Color DarkenedColor => new Color("2d6e2d");
    public override string? CustomIconPath => "res://MyMod/images/orbs/poison_orb.png";
    public override bool IncludeInRandomPool => true;

    // Reuse Dark Orb sounds - practical use of overrides
    public override string? CustomPassiveSfx => "event:/sfx/characters/defect/defect_dark_passive";
    public override string? CustomEvokeSfx => "event:/sfx/characters/defect/defect_dark_evoke";
    public override string? CustomChannelSfx => "event:/sfx/characters/defect/defect_dark_channel";

    public override decimal PassiveVal => ModifyOrbValue(3m);
    public override decimal EvokeVal => ModifyOrbValue(6m);

    public override Node2D? CreateCustomSprite()
    {
        var container = new Node2D();
        // back layer: dark orb (green tint)
        string darkPath = SceneHelper.GetScenePath("orbs/orb_visuals/dark_orb");
        Node2D dark = PreloadManager.Cache.GetScene(darkPath)
            .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
        new MegaSprite(dark.GetNode("SpineSkeleton"))
            .GetAnimationState().SetAnimation("idle_loop");
        dark.Modulate = new Color(0.1f, 0.5f, 0.1f, 1.0f);
        dark.Scale = new Vector2(1.1f, 1.1f);
        container.AddChild(dark);
        // front layer: glass orb (bright green core)
        string glassPath = SceneHelper.GetScenePath("orbs/orb_visuals/glass_orb");
        Node2D glass = PreloadManager.Cache.GetScene(glassPath)
            .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
        new MegaSprite(glass.GetNode("SpineSkeleton"))
            .GetAnimationState().SetAnimation("idle_loop");
        glass.Modulate = new Color(0.3f, 0.9f, 0.3f, 1.0f);
        container.AddChild(glass);
        return container;
    }

    // Trigger passive at end of turn - standard pattern for all orbs
    public override async Task BeforeTurnEndOrbTrigger(PlayerChoiceContext choiceContext)
        => await Passive(choiceContext, null);
    
    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        Trigger(); // fires the orb pulse animation - always call this first
        var enemies = CombatState.GetOpponentsOf(Owner.Creature)
            .Where(e => e.IsHittable).ToList();
        if (enemies.Count == 0) return;
        Creature passiveTarget = target ?? Owner.RunState.Rng.CombatTargets.NextItem(enemies)!;
        await PowerCmd.Apply<PoisonPower>(passiveTarget, PassiveVal, Owner.Creature, null);
    }
    
    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        var enemies = CombatState.GetOpponentsOf(Owner.Creature)
            .Where(e => e.IsHittable).ToList();
        if (enemies.Count == 0) return enemies;
        Creature target = Owner.RunState.Rng.CombatTargets.NextItem(enemies)!;
        PlayEvokeSfx(); // call before dealing damage so sound plays with the hit
        await CreatureCmd.Damage(choiceContext, new[] { target }, EvokeVal, ValueProp.Unpowered, Owner.Creature);
        return enemies;
    }
}
```

### 4.5 来自 `OrbModel` 的重要信息

- **数值**：`PassiveVal` / `EvokeVal` 供 tooltip 显示当前伤害数字。基础值必须用 `ModifyOrbValue()` 包裹，以自动应用 Focus 缩放（与本体球一致）。

  ```csharp
  public override decimal PassiveVal => ModifyOrbValue(2m);
  public override decimal EvokeVal => ModifyOrbValue(4m);
  ```

- **被动触发时机**（两个钩子）：
  - `BeforeTurnEndOrbTrigger`：在你的回合结束时、flush 之前触发。**所有本体球都用这个**。
  - `AfterTurnStartOrbTrigger`：在你的回合开始时、抽牌之后触发。
  - 多数自定义球应使用前者并委托给 `Passive()`：

    ```csharp
    public override async Task BeforeTurnEndOrbTrigger(PlayerChoiceContext choiceContext)
        => await Passive(choiceContext, null);
    ```

- **触发动画**：`Passive()` 实现开头**必须**调用 `Trigger()`，否则球功能正常但被动触发时没有脉冲动画。

  ```csharp
  public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
  {
      Trigger(); // always call this first
      // ... your passive logic
  }
  ```

- **⚠️ 页面未说明**：球的 `DarkenedColor` 之外的配色成员、球体稀有度、球的升级/多球上限等机制。

---

## 5. CustomSingletonModel（单例钩子承载者）

**这个类型用来做什么**：单例类（全局仅一个实例），用于"被动接收钩子"；构造参数决定它接收战斗钩子、跑团（run）钩子还是两者，适合实现机制或追踪特定信息。

### 5.1 示例（原文）

```csharp
public class HealOnPlaySingleton() : CustomSingletonModel(HookType.Combat)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Heal(cardPlay.Card.Owner.Creature, 1);
    }
}
```

- 构造参数：`HookType`（示例 `HookType.Combat`；页面文字说明还有 run 钩子与"both"，**⚠️ 页面未说明**具体枚举值名称，如是否为 `HookType.Run` / 组合写法）。
- 钩子方法示例签名：`public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)`。

### 5.2 关于"挂到生物身上 / 图标 / 叠加规则"

页面对 `CustomSingletonModel` **只说它是单例、靠构造参数选择钩子域**：

- **⚠️ 页面未说明**：如何把 singleton "挂到生物身上"（该页无 `Apply` 相关 API 或示例）；
- **⚠️ 页面未说明**：图标路径（`CustomPackedIconPath` 等）——该页未提及；
- **⚠️ 页面未说明**：叠加（stack）规则。

> 关于"通常用于 power"：页面本身**没有**说它用于 power；页面的定位是"实现机制/追踪信息"的被动钩子单例。若要实现真正的 power，应看 `CustomTemporaryPowerModel`（第 6 节）与 Mechanics 页（本次未抓取）。
> 另：`HookType`、`AfterCardPlayed` 等钩子清单见 Wiki 的 Hooks and Mechanics 页（本次未抓取）。

---

## 6. CustomTemporaryPowerModel（临时能力）

**这个类型用来做什么**：为任意 power 创建"临时版本"（类似本体的临时力量/敏捷/集中），并附带额外功能。

- 本体只有 `Strength`、`Dexterity`、`Focus` 的 Temporary Power Model。若要做这三者的临时版，可继承对应本体类，也可用本模型；其他 power 必须用本模型。
- 即使某个 power 只是通过多种模型临时施加，**每个 Model 也应有自己的临时 power 版本**，才能正确显示 tooltip。

### 6.1 Wrapper（推荐）

`CustomTemporaryPowerModelWrapper` 为 `CustomTemporaryPowerModel` 提供封装，给出大多数成员的默认实现，仍可手动重写任意成员。

泛型两个类型参数：

- **TModel**：施加该 power 的模型；其信息会显示在 power tooltip 中。
- **TPower**：实际被施加的 power。

```csharp
public class FooPower : CustomTemporaryPowerModelWrapper<Anticipate, DexterityPower> {}
```

### 6.2 直接继承 `CustomTemporaryPowerModel`

以下属性必须重写（原文）：

```csharp
public class FooPower : CustomTemporaryPowerModel
{
    public override AbstractModel OriginModel => ModelDb.Card<Anticipate>();
    public override PowerModel InternallyAppliedPower => ModelDb.Power<StrengthPower>();
    protected override Func<PlayerChoiceContext, Creature, decimal, Creature?, CardModel?, bool, Task> ApplyPowerFunc => PowerCmd.Apply<StrengthPower>;
}
```

`ApplyPowerFunc` 的委托签名（原文，注意参数顺序与类型）：

```csharp
Func<PlayerChoiceContext, Creature, decimal, Creature?, CardModel?, bool, Task>
```

### 6.3 文档要点

| 成员 | 说明 | Wrapper 是否给默认实现 |
|---|---|---|
| `CustomBigBetaIconPath`、`CustomPackedIconPath`、`CustomBigIconPath` | 重写以加载自定义图标路径 | 是 |
| `Title`、`Description`、`SmartDescriptionLocKey` | 重写以指向本地化 key | 是 |
| `ExtraHoverTips` | 重写以显示该 power 与来源模型的信息 | 是 |
| `InvertInternalPowerAmount` | 反转"施加的 power 数值"与"施加的临时 power 数值" | 否（按需） |
| `CanonicalVars` | **不应重写**；若必须重写，请把基类实现内容复制进你的重写 | — |

额外功能：

- `LastForXExtraTurns`：让 power 持续多个回合（示例 `=> 1`，即额外 1 回合）。
- `UntilEndOfOtherSideTurn`：把移除时机从"该生物回合结束"改为"其敌人回合结束"。

本地化注意：

- `TemporaryPowerTitle` 是一个本地化变量，可把 `InternallyAppliedPower` 的标题插入本地化文本。若你自己重写了本地化，就不需要它（因为你已知会施加哪个 power，可直接写标题）。

### 6.4 示例（原文）

```csharp
public class FocusedStrikePower : CustomTemporaryPowerModelWrapper<FocusedStrike, FocusPower> {}
```

```csharp
public class SpeedPotionPower : CustomTemporaryPowerModelWrapper<SpeedPotion, DexterityPower> {}
```

```csharp
public class PiercingWailPower : CustomTemporaryPowerModelWrapper<PiercingWail, StrengthPower>
{
    protected override bool InvertInternalPowerAmount => true;
}
```

```csharp
public class MyTemporaryThornsPower : CustomTemporaryPowerModelWrapper<MyCustomModel, ThornsPower>
{
    protected override int LastForXExtraTurns => 1;
    protected override bool UntilEndOfOtherSideTurn => true;
}
```

### 6.5 关于"如何挂到生物身上 / 图标 / 叠加"

- **挂载**：页面通过 `PowerCmd.Apply<StrengthPower>`（`ApplyPowerFunc`）体现施加方式；直接调用示例见第 4 节球体代码 `await PowerCmd.Apply<PoisonPower>(passiveTarget, PassiveVal, Owner.Creature, null);`（4 个参数：目标、数值、施加者、额外参数）。
- **图标**：三个图标路径成员见 6.3 表；**⚠️ 页面未说明**各自对应的目录约定与尺寸（不同于遗物页，此页未给目录）。
- **叠加规则**：**⚠️ 页面未说明**。仅 `InvertInternalPowerAmount` 涉及数值反转，不是叠加规则。

---

## 7. CustomEventModel（事件）

**这个类型用来做什么**：定义随机事件（页面示例是对 `ThisOrThat` 事件的重实现）。

要点：

- 重写 `Acts` 可把事件只加入特定幕；否则加入共享事件池。
- 也可重写 `IsAllowed`，按当前 run 状态控制事件是否可出现。
- `IsShared` 为 `true` 表示所有玩家必须选择相同选项；**战斗事件必须如此**。
- `Option` 是定义 `EventOption` 的快捷方法。

### 7.1 完整示例（原文）

```csharp
public class TestEvent() : CustomEventModel()
{
    // Using in-code localization for the example; you do not need to use this.
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    { _ => new EventLoc("Test", 
        new EventPageLoc("INITIAL", "Initial page.",
            new EventOptionLoc("PLAIN", "This", "damage for gold"),
            new EventOptionLoc("ORNATE", "That", "Clumsy for relic")),
        new EventPageLoc("PLAIN", "You picked the boring option."),
        new EventPageLoc("ORNATE", "You picked the wrong option.")
        )
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option(Plain).ThatDoesDamage(DynamicVars.HpLoss.IntValue),
        Option(Ornate, HoverTipFactory.FromCardWithCardHoverTips<Clumsy>())
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(6),
        new GoldVar(0),
        new StringVar("Curse", ModelDb.Card<Clumsy>().Title)
    ];

    public override void CalculateVars()
    {
        DynamicVars.Gold.BaseValue = Rng.NextInt(41, 69);
    }
    
    public async Task Plain()
    {
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, DynamicVars.HpLoss.IntValue, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await PlayerCmd.GainGold(DynamicVars.Gold.IntValue, Owner);
        SetEventFinished(PageDescription("PLAIN"));
    }

    public async Task Ornate()
    {
        await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(Owner!, Rng).ToMutable(), Owner!);
        await CardPileCmd.AddCurseToDeck<Clumsy>(Owner!);
        SetEventFinished(PageDescription("ORNATE"));
    }

    public override string CustomInitialPortraitPath => ImageHelper.GetImagePath($"events/{ModelDb.Event<ThisOrThat>().Id.Entry.ToLowerInvariant()}.png");
    public override string CustomBackgroundScenePath => SceneHelper.GetScenePath("events/background_scenes/" + ModelDb.Event<ThisOrThat>().Id.Entry.ToLowerInvariant());
}
```

可提取的 API 形态：

- 本地化：`Localization => List<(string, string)>`，配合 `EventLoc(事件名, pages...)`、`EventPageLoc(pageId, 文本, options...)`、`EventOptionLoc(optionId, 标题, 描述)`。
- 选项：`GenerateInitialOptions()` 返回 `IReadOnlyList<EventOption>`；`Option(方法组)`、`Option(方法组, HoverTipFactory.FromCardWithCardHoverTips<T>())`；链式 `.ThatDoesDamage(...)`。
- 数值：`CanonicalVars` 中用 `HpLossVar(6)`、`GoldVar(0)`、`StringVar("Curse", 文本)`；`CalculateVars()` 里改 `DynamicVars.X.BaseValue`。
- 结算：`SetEventFinished(PageDescription("PAGE_ID"))`。
- 资源：`CustomInitialPortraitPath`（`ImageHelper.GetImagePath($"events/{id}.png")`）、`CustomBackgroundScenePath`（`SceneHelper.GetScenePath("events/background_scenes/" + id)`）。

**⚠️ 页面未说明**：事件在事件池中的注册方式、事件稀有度/权重、多页事件的跳转 API（如 `SetEventFinished` 之外的翻页方法）。

---

## 8. CustomEncounterModel（遭遇战）

**这个类型用来做什么**：定义一场战斗遭遇（敌人组合、出生点位、场景、背景、BGM、镜头、运行历史图标）。

要点：

- 从 `RoomType` 开始定义，它决定可生成的位置；若是 `Boss` 房，还必须提供专门的运行历史图标。
- 重写 `IsValidForAct` 决定可在哪一幕生成（建议按幕号过滤）。
- 若在做自定义幕，可经 `IsValidForAct` 加入，也可让 `IsValidForAct` 返回 `false` 并手动加进该幕的 `GenerateAllEncounters`。
- 遭遇有 `Slots`（槽位）列表，应与遭遇场景中的命名节点对应。
- 遭遇场景：1920x1080 的 `Control`，Full Rect 锚点，子节点为 `Marker2D`（敌人位置）。这些 marker 的名字（对应 Slots）可在 `CreatureCmd.Add` 中用于追加生成敌人。**未提供遭遇场景时，游戏会把敌人放在默认位置。**
- `AllPossibleMonsters`：该场战斗中出现的所有敌人的简单列表，不必重复。
- `GenerateMonsters`：生成实际怪物，必须对生成的怪物调用 `ToMutable`；每只怪物配一个可选的 string key（null 表示省略），用于指定出生 Slot。若敌人随机，应在此方法内用遭遇的 `Rng` 完成。
- `CustomEncounterBackground`：复用本体资源用 `BackgroundAssets`；自定义路径用新的 `CustomBackgroundAssets`。

### 8.1 完整示例（原文）

```csharp
public class HellEncounter : CustomEncounterModel
{
    public HellEncounter() : base(RoomType.Boss)
    {
    }

    public override IReadOnlyList<string> Slots =>
    [
        "queen",
        "amalgam",
        "doormaker",
        "test_subject"
    ];

    public override string? CustomScenePath => "res://mod/scenes/HellEncounter.tscn";

    //Visuals and camera position of combat scene; all optional
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, Rng rng)
    {
        return new BackgroundAssets(ModelDb.Encounter<QueenBoss>().Id.Entry.ToLowerInvariant(), Rng);
    }
    public override string CustomBgm => "event:/music/act3_boss_queen";
    public override float GetCameraScaling() => 0.85f;
    public override Vector2 GetCameraOffset() => Vector2.Down * 60f;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<TorchHeadAmalgam>().ToMutable(), "amalgam"),
        (ModelDb.Monster<Queen>().ToMutable(), "queen"),
        (ModelDb.Monster<Doormaker>().ToMutable(), "doormaker"),
        (ModelDb.Monster<TestSubject>().ToMutable(), "test_subject")
    ];

    public override IEnumerable<MonsterModel> AllPossibleMonsters => 
    [
        ModelDb.Monster<Queen>(),
        ModelDb.Monster<TorchHeadAmalgam>(),
        ModelDb.Monster<Doormaker>(),
        ModelDb.Monster<TestSubject>()
    ];

    //An image must be set if making a boss. Otherwise, it will attempt to load a boss-specific image using the encounter name from basegame resources and fail.
    public override string? CustomRunHistoryIconOutlinePath => ImageHelper.GetImagePath($"ui/run_history/{ModelDb.Encounter<QueenBoss>().Id.Entry.ToLowerInvariant()}.png");
    public override string? CustomRunHistoryIconPath => ImageHelper.GetImagePath($"ui/run_history/{ModelDb.Encounter<QueenBoss>().Id.Entry.ToLowerInvariant()}_outline.png");

    public override bool IsValidForAct(ActModel act)
    {
        return act.ActNumber() == 3;
    }
}
```

注意原文细节：

- `CustomScenePath` 示例为 `"res://mod/scenes/HellEncounter.tscn"`（全小写 `mod`，与其他页的 `res://MyMod/...` 风格不同，原文如此）。
- `GenerateMonsters` 返回类型为 `IReadOnlyList<(MonsterModel, string?)>`。
- Boss 的 run history 图标：原文注释说反了 —— 注释称"否则会按遭遇名从本体资源加载 boss 专用图并失败"，同时 `CustomRunHistoryIconOutlinePath` 取的是**无 `_outline` 后缀**的 png，`CustomRunHistoryIconPath` 取的是带 `_outline` 的 png（与命名直觉相反，原文如此，照抄）。
- `GetCameraScaling()` 返回 `0.85f`，`GetCameraOffset()` 返回 `Vector2.Down * 60f`。

**⚠️ 页面未说明**：`CustomBackgroundAssets` 的构造签名与目录约定、遭遇在其他幕的权重/出现概率配置。

---

## 9. CustomActModel（幕/章节）

**这个类型用来做什么**：定义自定义的"幕"（章节），包含其敌人遭遇、事件、地图贴图与篝火场景。

> 该页为 Stub，原文只有一句"Stub page; see comments"和下方示例。

### 9.1 示例（原文）

```csharp
//Minimal implementation of CustomActModel.
//An act 3 that mostly just mimics basegame act 3.
//Encounters, events, map textures, and rest site scene are required.
//All other overrides are optional for custom visuals/colors/music.
public class BareMinimumActWithTooManyRooms() : CustomActModel(3)
{
    public override IEnumerable<EncounterModel> GenerateAllEncounters() => ModelDb.Act<Glory>().GenerateAllEncounters();

    public override IEnumerable<EventModel> AllEvents => ModelDb.Act<Glory>().AllEvents;

    protected override string CustomMapTopBgPath => ModelDb.Act<Glory>().MapTopBgPath;
    protected override string CustomMapMidBgPath => ModelDb.Act<Glory>().MapMidBgPath;
    protected override string CustomMapBotBgPath => ModelDb.Act<Glory>().MapBotBgPath;
    protected override string CustomRestSiteBackgroundPath => ModelDb.Act<Glory>().RestSiteBackgroundPath;

    //This one is not required.
    protected override int BaseNumberOfRooms => 999;
}
```

关键结论（原文注释）：

- 构造参数 `(3)` 表示幕号（此处为第 3 幕）。
- **必需**：遭遇、事件、地图贴图（上/中/下三张背景）、篝火场景。
- 其余重写项（视觉/颜色/音乐）均为可选。
- `BaseNumberOfRooms` 非必需。

**⚠️ 页面未说明**：自定义幕如何注册进 run 流程、如何指定该幕的 Boss、幕的解锁条件、颜色与音乐的成员名。

---

## 10. CustomAncientModel（远古/古代事件）

**这个类型用来做什么**：定义"远古"（Ancient）事件及其提供的遗物选项池，页面称其辅助代码比其他自定义模型多，写法与本体 ancient 差异较大。

### 10.1 遗物池

- 可设置 1、2 或 3 个选项池。多数本体 ancient 会把选项分池，避免某些相似选项同时出现。
- 分池规则：
  - **3 池**：每个选项各自从自己的池中生成。
  - **2 池**：前两个选项用第一个池，第三个选项用第二个池。
  - **1 池**：所有选项都从该池取。
- 通过重写 `MakeOptionPools` 返回新的 `OptionPools` 对象；单池由 `CustomAncientModel` 中的 `MakePool` 与 `AncientOption` 方法创建。

```csharp
    protected override OptionPools MakeOptionPools => new(
        MakePool(
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>(),
            AncientOption<SeaGlass>(relicPrep: (glass) => //An example of a relic that requires setup.
            {
                if (Owner == null) return glass;
                var character = Owner.Character;
                var characterModel = Rng.NextItem(Owner.UnlockState.Characters.Where((Func<CharacterModel, bool>) (c => c.Id != character.Id))) ?? character;
                glass.CharacterId = characterModel.Id;
                return glass;
            })
        ),
        MakePool( //Options can be assigned weight to change their appearance rates. Clone is a bit rarer, for example.
            AncientOption<Astrolabe>(weight: 100),
            AncientOption<Astrolabe>(weight: 10),
            AncientOption<TheBoot>(weight: 1)
        ),
        MakePool(
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>()
        ));
```

- `AncientOption<T>()` 支持命名参数 `weight:`（整数权重）与 `relicPrep:`（`Func<T, T>` 形式的前置处理，示例参数名 `glass`，用于给遗物设置 `CharacterId`）。

### 10.2 生成条件

- 可在遗物构造函数中调用 `this.AddCustomAncientSpawnCondition` 添加出现条件。之所以不用本体遗物的 `IsAllowed`：`IsAllowed` 不接收上下文，且本体没有任何使用/实现（意图不明）。所有检查都应基于传给条件函数的 ancient 事件；需要检查玩家时检查该事件的 owner。

### 10.3 出现规则

- `CustomAncientModel` 一般**无法在第 1 幕**出现；唯一例外是重写 `ShouldForceSpawn`，当被选中的 ancient 是 Neow 时返回 true。
- 多数 ancient 用 `IsValidForAct` 控制，通常只能在第 2 幕或第 3 幕之一出现，Darv 是目前唯一例外。
- `CustomAncientModel` **默认在第 2 幕和第 3 幕都可出现**。若只想在特定幕号出现：`public override bool IsValidForAct(ActModel act) => act.ActNumber() == 2;`
- 若使用了 `ShouldForceSpawn`，`IsValidForAct` 大概应重写为返回 false。

### 10.4 本地化

- 若对话按本体 ancient 对话的相同格式组织，`CustomAncientModel` 会自动加载。详见 Ancient Dialogue 页（本次未抓取）。
- 除对话外，**必须有**三条：`title`、`epithet`、`talk.firstVisitEver.0-0.ancient`。
- 建议至少有一段 `ANY` 的可重复对话，避免交互时无可用对话。

### 10.5 资源（Assets）

该节标题下**无正文**（**⚠️ 页面未说明**），可用的路径成员见 10.6 示例中的三个 override。

### 10.6 示例（原文）

```csharp
public class Foo : CustomAncientModel {
    public override bool IsValidForAct(ActModel act) => act.ActNumber() == 2;

    protected override OptionPools MakeOptionPools => new(
        MakePool(
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>(),
            AncientOption<SeaGlass>(relicPrep: (glass) => //An example of a relic that requires setup.
            {
                if (Owner == null) return glass;
                var character = Owner.Character;
                var characterModel = Rng.NextItem(Owner.UnlockState.Characters.Where((Func<CharacterModel, bool>) (c => c.Id != character.Id))) ?? character;
                glass.CharacterId = characterModel.Id;
                return glass;
            })
        ),
        MakePool( //Options can be assigned weight to change their appearance rates. Clone is a bit rarer, for example.
            AncientOption<Astrolabe>(weight: 100),
            AncientOption<Astrolabe>(weight: 10),
            AncientOption<TheBoot>(weight: 1)
        ),
        MakePool(
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>(),
            AncientOption<Astrolabe>()
        ));

    public override string CustomScenePath => "res://MyMod/ancients/scenes/foo.tscn";
    public override string CustomMapIconPath => "res://MyMod/ancients/images/foo_map.png";
    public override string CustomMapIconOutlinePath => "res://MyMod/ancients/images/foo_map_outline.png";
}
```

- 资源路径约定（示例）：`res://MyMod/ancients/scenes/foo.tscn`、`res://MyMod/ancients/images/foo_map.png`、`res://MyMod/ancients/images/foo_map_outline.png`。

---

## 11. 计算型变量（Calculated Vars）

**这个类型用来做什么**：让卡牌/遗物/能力的数值基于另一个量动态计算（如"造成等同于你当前格挡的伤害"），BaseLib 提供快捷定义与可自定义名称的版本。

### 11.1 本体计算变量的局限（原文）

- 名称固定 → 可用集合有限；
- 全都查找同一个 base 值；
- 只能用于卡牌；
- 定义比必要的更复杂。

### 11.2 快速定义（Quick Define）

在卡牌中可调用 `MakeCalculatedVar` / `MakeCalculatedDamage` / `MakeCalculatedBlock` 一次性定义计算变量所需的三个变量。

```csharp
    //Defining Body Slam's calculated damage variable
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        ..MakeCalculatedDamage(0, (card, target) => card.Owner.Creature.Block)];
```

- `..`（集合展开）用于把多个元素加入集合。
- 这些方法有多个可选参数。
- 默认**乘数（multiplier）为 `1`**，即加成按原样应用。
- `MakeCalculatedVar` **必须**给 name 参数；`MakeCalculatedDamage` 与 `MakeCalculatedBlock` 的 name 可选。
- 一旦提供 name，就会改用 `CustomCalculatedVar` 类，而不再用本体类。

### 11.3 自定义计算变量类

三个类：`CustomCalculatedDamageVar`、`CustomCalculatedBlockVar`、`CustomCalculatedVar`。

- 行为与本体计算变量完全一致，但可用自定义名称。
- 若命名为 `"Variable"`，它们会去找名为 `"VariableExtra"` 与 `"VariableBase"` 的动态变量。
- 另外可用于**遗物与能力（powers）**；目前这两类模型**没有**提供快捷方法。

**⚠️ 页面未说明**：`MakeCalculatedDamage(0, ...)` 中第一个参数的确切含义（按"可选 name / 基础值"两种解释都可读，页面未明确）、`multiplier` 参数名与签名细节。

---

## 附录 A：生物视觉 NCreatureVisuals（角色战斗立绘相关，补充页）

**这个页面用来做什么**：说明所有生物视觉必须基于 `NCreatureVisuals`，以及角色/敌人视觉场景的必需节点结构与动画约定。`CustomCharacterModel` 的角色立绘即走这套机制（该页是第 2 节"视觉 Stub"指向的页面）。

### A.1 脚本挂载的四种办法

Godot 编辑器无法访问其他程序集的脚本，因此：

1. 用 `NodeFactory<NCreatureVisuals>.CreateFromScene` 把"脚本不是 `NCreatureVisuals`"的场景转换成 `NCreatureVisuals` 实例。**若给 `CustomCharacterModel` 的视觉场景不继承 `NCreatureVisuals`，它会默认这样做。**
2. 用 `NodeFactory<NCreatureVisuals>.CreateFromResource` 把 `.png` 或常见图片转换成 `NCreatureVisuals`。用于角色时，重写 `CreateCustomVisuals` 并返回它：

   ```csharp
     public override NCreatureVisuals CreateCustomVisuals()
     {
         return NodeFactory<NCreatureVisuals>.CreateFromResource("res://Mod/images/character/image.png");
     }
   ```

3. 定义继承 `NCreatureVisuals` 且标注 `[GlobalClass]` 的类，作为场景脚本（可附加自定义功能）。
4. 手工编辑 `.tscn` 文本，把脚本设为 `NCreatureVisuals`（之后无法在 Godot 编辑器中编辑该场景）。

### A.2 场景结构（若自己写 `[GlobalClass]` 子类则必须严格匹配）

根节点为 `Node2D`，子节点：

| 名称 | Unique Name | 说明 | 可选 |
|---|---|:---:|---:|
| Visuals | 是 | 任意 `Node2D`，承载所有视觉 | 否 |
| PhobiaModeVisuals | 是 | 任意 `Node2D`，恐惧症模式下的替代视觉 | 是 |
| Bounds | 是 | `Control`，受击框尺寸 | 否 |
| IntentPos | 是 | `Marker2D`，意图显示位置，通常位于 bounds 顶部附近 | 否 |
| CenterPos | 是 | `Marker2D`，vfx 生成位置，应大致位于角色视觉中心 | 否 |
| OrbPos | 是 | `Marker2D`，球体中心点，一般与意图位置相近；未提供则用 `IntentPos` | 是 |
| TalkPos | 是 | `Marker2D`，对话气泡原点；未提供则按 `Bounds` 估算 | 是 |

若场景被 `NodeFactory` 转换，要求略有不同：**只有 `Visuals` 节点必需**，但强烈建议也含 `Bounds`；其他位置节点缺失时会依据 `Bounds` 自动确定。

### A.3 从静态图片生成（原文）

```csharp
    public override NCreatureVisuals? CreateCustomVisuals()
    {
        return NodeFactory<NCreatureVisuals>.CreateFromResource("res://Path/To/Your/Image.png");
    }
```

流程：先创建含 `Visuals`（内含 `Texture2D`）与按图片尺寸生成 `Bounds` 的基础 `NCreatureVisuals`，再交给 "from scene" 工厂补齐其余必需节点。

### A.4 Godot 动画

- 支持 `AnimationPlayer`、`AnimationPlayer2D`，或连接到 `AnimationPlayer` 的 `AnimationTree` 中定义的动画。
- 会自动播放的动画名：`CreatureAnimator` 中定义的 const 动画名，或以下替代名：`"idle"`、`"attack"`、`"cast"`、`"hurt"`、`"die"`，或某个 `CreatureAnimator` const 值的小写形式。
- BaseLib 会把本体"播放动画"的信号转发给对应动画播放器。
- 想让动画播完自动回到 idle（`"die"` 除外）：在 `AnimationPlayer` 里编辑过渡，或用 `AnimationTree`。用 `AnimationTree` 时其 "Tree Root" 必须是 `AnimationNodeStateMachine`；在状态机里设置过渡时，通常需把每个过渡的 switch mode 设为 "At End"。

### A.5 Spine

该节标题下**无正文**（**⚠️ 页面未说明**）。结合第 2 节，`SetupCustomAnimationStates` 是"仅用于 Spine 动画"的钩子，但具体用法、骨骼节点名、动画名约定均未记载。

---

## 附录 B：简化本地化（SimpleLoc）文本格式化（补充页）

**这个页面用来做什么**：说明 Mod 本地化文本里的简写语法（动态变量、金色高亮、升级前后文本、能量图标等），写卡牌描述时会直接用到。

### B.1 全局设置

在 Mod 初始化器中调用 `DefaultLoc.Set`，指定当前语言缺失时使用的回退语言（本体默认回退到英文）：

```csharp
        DefaultLoc.Set(ModId, "zhs");
```

### B.2 启用方式

- 整个 Mod 的本地化全部启用：在初始化器调用 `SimpleLoc.EnableSimpleLoc(ModId);`（**页面明确不推荐**，会导致大量字符串被无谓处理）。
- 或让单条本地化条目以 `#` 开头即启用简化语法。
- 若描述本身要以 `#` 开头，写 `##`：会禁用 SimpleLoc 并只留一个 `#`。

### B.3 语法表（原文）

- `!Var!` → 替换为 `{Var:diff()}`
- `@Var@` → 替换为 `{Var:inverseDiff()}`
- 简写名（原文映射）：

```
        { "D", "Damage" },
        { "CD", "CalculatedDamage" },
        { "B", "Block" },
        { "CB", "CalculatedBlock" },
        { "C", "Cards" },
        { "E", "Energy" },
        { "H", "Heal" }
```

- `*Word` → `[gold]Word[/gold]`。高亮在空白或"单词"结尾（符号）处结束；可用 `*Wo*rd` → `[gold]Wo[/gold]rd` 精确控制高亮范围。
- `(plural)` → 当最近引用的变量为复数时显示。例：`Draw !C! card(s).` → `Draw {Cards:diff()} card{Cards:plural:|s}.`
- `-text-` → 卡牌升级时移除；`+text+` → 升级时添加；合用 `-old-+new+` 生成合并语句。
- `[EEE]` → 按 `E` 的数量替换成固定数量的能量图标；`[E?]` → 按 `Energy` 变量生成能量图标。

> 这些语法解决的是**描述文本内容**的写法；**⚠️ 页面未说明**卡牌标题/描述所对应的本地化 key 命名规则（即 key 是 `MODID-CARD-NAME.title` 之类的哪一种）。

---

## 12. 快速对照：父任务关心的三件事

### 12.1 卡牌实现路径（已核实部分）

1. 新建类继承 `CustomCardModel`，构造参数给出费用/类型/稀有度/目标（示例：`(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)`）。
2. 用 `[Pool(typeof(XxxCardPool))]` 指定卡池（可被继承；不继承 `CustomCardModel` 时需在默认构造函数调用 `CustomContentDictionary.AddModel`）。
3. 重写 `CanonicalTags`（标签）、`CanonicalVars`（数值，如 `new DamageVar(77, ValueProp.Move)`）。
4. 重写 `OnPlay(PlayerChoiceContext, CardPlay)` 写效果，用 `CommonActions.*` 或 `*Cmd.*` 链式命令 + `.Execute(choiceContext)`。
5. 重写 `OnUpgrade()` 改数值（`DynamicVars.Damage.UpgradeValueBy(23m)`）。
6. 视觉可按卡覆盖：`CustomFrame` / `CreateCustomFrameMaterial` / `CustomBannerMaterial(Path)`。
7. 计算型数值用 `MakeCalculatedDamage/MakeCalculatedBlock` + `..` 展开（第 11 节）。

### 12.2 角色实现路径（页面信息严重不足）

- 页面确认存在的设施：`PlaceholderCharacterModel`（`PlaceholderID` 默认 `ironclad`）、`CustomCardPoolModel`/`CustomRelicPoolModel`/`CustomPotionPoolModel`、`CustomYummyCookie`、`HideFromVanillaCharacterSelect`、`AllowInVanillaRandomCharacterSelect`、`SetupCustomAnimationStates`（Spine 专用）、以及通过 `CreateCustomVisuals` + `NodeFactory<NCreatureVisuals>` 提供立绘（附录 A）。
- 起始牌组/起始遗物/能量图标/血量/颜色/选择界面元素/最小可运行示例：**页面全部未说明**，需另查 Mechanics 页、Mod Setup 模板仓库或 BaseLib 源码（本次源码抓取失败）。

### 12.3 能力（power）实现路径

- 普通常驻 power 的基类与挂载 API：**本次抓取的页面均未直接说明**（`CustomSingletonModel` 页只讲钩子单例；第 6 节讲的是"临时 power"）。第 4 节球体示例给出挂载调用形态：`PowerCmd.Apply<PoisonPower>(target, amount, applier, null)`。
- 临时 power：优先用 `CustomTemporaryPowerModelWrapper<TModel, TPower>`，按需重写 `InvertInternalPowerAmount`、`LastForXExtraTurns`、`UntilEndOfOtherSideTurn`；不要重写 `CanonicalVars`。
- 图标：`CustomPackedIconPath` / `CustomBigIconPath` / `CustomBigBetaIconPath`（目录约定**未记载**）。
- 叠加规则：**未记载**。

---

## 13. 待补清单（页面缺口汇总）

| 主题 | 缺口 |
|---|---|
| 卡牌 | `CardType`/`CardRarity`/`TargetType` 枚举全集；卡面画像与图标目录约定；标题/描述本地化 key 规则；卡池注册细节；`CardModel Documentation` 整节为 `TODO` |
| 角色 | 起始牌组、起始遗物、三个池的实现与注册、能量图标、选择界面、颜色、血量、Spine 细节、最小可运行示例（整页 Stub） |
| 遗物 | 图标实现细节为 `TODO`；`RelicRarity` 枚举全集 |
| 球 | 除 `DarkenedColor` 外的配色成员、稀有度、升级机制 |
| 单例 | "挂到生物身上"的 API、图标、叠加规则；`HookType` 枚举全集 |
| 临时 power | 图标目录约定、叠加规则、普通 power 基类 |
| 事件 | 事件池注册、权重、翻页 API |
| 遭遇 | `CustomBackgroundAssets` 构造签名、出现概率配置 |
| 幕 | 注册进 run、Boss 指定、解锁条件、颜色/音乐成员名 |
| 远古 | Assets 一节无正文；对话格式细节在另一页 |
| 计算变量 | `MakeCalculatedDamage` 首参含义、`multiplier` 参数签名 |
| 通用 | 钩子全表在 Hooks and Mechanics 页；Mod 初始化/程序集设置在 Mod Setup Guide（均未抓取） |
