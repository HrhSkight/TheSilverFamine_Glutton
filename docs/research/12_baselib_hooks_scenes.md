# BaseLib 官方 Wiki 技术笔记：钩子 / 机制 / 场景 / 工具类

> 来源：BaseLib 官方 Wiki（`https://alchyr.github.io/BaseLib-Wiki/`），共抓取 11 个页面，全部 HTTP 200 成功。
> 抓取日期：2026-12-01。
> 说明：本文为外部资料摘录整理，所有 C# 代码片段、类名、方法签名、特性名、资源路径字符串均保留原文。凡原页面未涉及的内容一律标注 `⚠️ 页面未说明`，不作推测。
> **重要前提**：这 11 个页面是 BaseLib **增量功能**的说明，不是 StS2 基础 Mod API 的完整文档。基础游戏（MegaCrit 本体）的卡牌/遗物/能力钩子并未在这些页面里列出，见 §1.7。

---

## 1. Hooks and Mechanics（钩子与机制）

来源：`/docs/mechanics.html`

**这解决什么问题**：告诉你 BaseLib 在原版之外额外补了哪几个可挂钩子的接口、哪些关键字/动态变量是可以直接加到卡牌上的、以及多目标卡牌该用什么目标类型和命令。

### 1.1 Hooks（页面列出的全部内容，共 3 个）

原页面在 "Hooks" 一节的完整内容为：

- `IHealAmountModifier`：`ModifyHealAdditive` 和 `ModifyHealMultiplicative`
- `IMaxHandSizeModifier`：`ModifyMaxHandSize` 和 `ModifyMaxHandSizeLate`
- `IHealthBarForecastSource`：能力（powers）直接支持；其他实现必须用 `HealthBarForecastRegistry` 注册

| 钩子接口 | 方法 | 作用方向 |
| --- | --- | --- |
| `IHealAmountModifier` | `ModifyHealAdditive` / `ModifyHealMultiplicative` | 加算 / 乘算修改治疗量 |
| `IMaxHandSizeModifier` | `ModifyMaxHandSize` / `ModifyMaxHandSizeLate` | 修改最大手牌数（普通阶段 / 末阶段） |
| `IHealthBarForecastSource` | 由能力直接实现 | 血条预测显示（如中毒/易伤预示） |

- `IHealthBarForecastSource` 的触发时机、返回值语义：`⚠️ 页面未说明`。
- 三个钩子的方法签名（参数、返回类型）：`⚠️ 页面未说明`。

### 1.2 Keywords（关键字）

把关键字加进卡牌的 `CanonicalKeywords` 才会生效。

| 名称 | 描述（原文意译） |
| --- | --- |
| `BaseLibKeywords.Purge` | 带此关键字的卡牌被打出后从你的牌组中移除。 |

### 1.3 Dynamic Variables（动态变量）

需要同时加到卡牌的 `CanonicalVariables` 和卡牌文本里。

| 名称 | 卡牌文本写法 | 描述 |
| --- | --- | --- |
| Persist | `\[gold\]Persist\[/gold\] {Persist:diff()}.` | 每回合打出一定次数后，卡牌返回手牌。 |
| Exhaustive | `\[gold\]Exhaustive\[/gold\] {Exhaustive:diff()}.` | 每场战斗使用一定次数后，卡牌消耗（Exhaust）。 |
| Refund | `\[gold\]Refund\[/gold\] {Refund:diff()}.` | 打出后返还部分能量费用；返还量不会超过实际消耗的能量。 |

> 注：上表卡牌文本中的 `\[` `\]` 是本文为在表格内转义而加的，实际写法为 `[gold]Persist[/gold] {Persist:diff()}.` 这种形式（原文用方括号 BBCode 风格标记）。

### 1.4 Targeting（目标类型）

可作为卡牌目标类型的替代值，全部定义在 `CustomTargetType` 中。

```
Everyone, Anyone, AllAttackingEnemies, AnyAttackingEnemy, AllBlockingEnemies, AnyBlockingEnemy, AllNonBlockingEnemies, AnyNonBlockingEnemy, AllHighestHpEnemies, AllLowestHpEnemies, AnyFullLifeEnemy, AllFullLifeEnemies
```

- 单目标类型会把目标传给卡牌打出的 target。
- 要拿到多目标类型的目标集合，用扩展方法 `this.GetTargets()`。
- 攻击命令用 `TargetingFiltered`，或直接用 `CommonActions.CardAttack`（它会替你处理）。

代码原文：

```csharp
await CommonActions.CardAttack(this, play).Execute(choiceContext);
await new AttackCommand(DynamicVars.Damage.BaseValue)
    .TargetingFiltered(this.GetTargets())
    ...
    .Execute(choiceContext);
```

### 1.5 命令式 API 名称（本页出现的全部）

| 名称 | 类型 | 出现位置 |
| --- | --- | --- |
| `CommonActions.CardAttack(this, play)` | 静态辅助方法，返回可 `.Execute(choiceContext)` 的命令 | Targeting 示例 |
| `AttackCommand` | 攻击命令类，构造参数为伤害数值（`DynamicVars.Damage.BaseValue`） | Targeting 示例 |
| `.TargetingFiltered(...)` | 命令上的目标过滤链式方法 | Targeting 示例 |
| `.Execute(choiceContext)` | 命令执行入口 | 两处示例 |

- **格挡（Block）的命令式 API 名称**：`⚠️ 页面未说明`（本页只出现 `AttackCommand`，未出现任何 Block/GainBlock 命令名）。
- `choiceContext` 的来源与构造方式：`⚠️ 页面未说明`。

### 1.6 "每一次打出 / 每回合开始 / 受伤"如何实现

`⚠️ 页面未说明`。mechanics 页只讲 BaseLib 新增的 3 个钩子接口、关键字、动态变量和目标类型，**没有**给出：
- 卡牌"打出时"钩子的接口名/重写方法名；
- 遗物"每回合开始"钩子的接口名；
- 能力"受到伤害时"钩子的接口名；
- 上述钩子的触发顺序与返回值约定。

这些属于 StS2 本体（MegaCrit）的模型 API，需查 `CustomCardModel` / `CustomRelicModel` / `CustomTemporaryPowerModel` 等页面（本任务未包含）。**不要**把本页的 3 个 `I*Modifier` 接口误当作通用的 on-play / on-turn-start / on-damage 钩子——它们只分别管治疗量、最大手牌数、血条预测。

### 1.7 小结

BaseLib 的 mechanics 页本质是一份"增量补丁清单"，篇幅很短；真正的战斗流程钩子在原版 API 里。写卡牌逻辑时应以 `CommonActions.CardAttack(...).Execute(choiceContext)` 为样板理解命令式（Command）模式：**构造命令 → 链式修饰（目标/数值）→ Execute**。

---

## 2. Adding Nodes to Scenes（向场景插入自定义节点）

来源：`/docs/scenes/add-nodes.html`

**这解决什么问题**：不改原版场景文件，就能给任意已有节点（如每张卡牌 `NCard`）挂上自己新建的 UI 子节点，并且自动跟随该节点的生命周期。

### 2.1 核心机制

`AddedNode` 是 `SpireField` 的一个变体，专门用于"给已有场景加一个新节点"。

声明方式与 `SpireField` 类似：接收一个 TargetType 和一个 FieldType，但两个类型都必须以 `Node` 为基类型。

```csharp
public static readonly AddedNode<TargetNode, NodeType> NewNodeInScene = new((targetNode)=>default value);
```

关键行为：
- 默认值会在目标节点的 `_Ready` 方法被调用时添加进去。
- 也可以自己在默认值函数里往节点上加东西，以确保它按你想要的方式初始化。
- 如果返回值已经是子节点，就不会被再次添加。
- 之后可以像普通 `SpireField` 一样，用被修改节点的实例取回该节点。
- 初始生成之后不应再对该值赋值。

### 2.2 直接构造节点（完整示例原文）

```csharp
// A basic example of adding an image+label to all cards.
// For actual implementation you would be recommended to use a predefined scene instead.
public partial class CardExtraCostDisplay : Control
{
    public static AddedNode<NCard, CardExtraCostDisplay> Node = new((card) =>
    {
        //Would suggest loading a scene rather than this manual node setup
        var control = new CardExtraCostDisplay();
        
        var tex = ResourceLoader.Load<Texture2D>("res://Mod/images/image.png");
        
        var size = tex.GetSize();
        var texRect = new TextureRect();
        texRect.Name = tex.ResourcePath;
        texRect.Size = new(50, 50);
        texRect.Texture = tex;
        texRect.PivotOffset = size / 2f;
        texRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        texRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        texRect.MouseFilter = MouseFilterEnum.Ignore;
        
        control.Size = new(50, 50);
        control.Position = new(-126, -231);
        control.AddChild(texRect);
        
        var label = new Label { Text = "1" };
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        control.AddChild(label);

        //For cards specifically, this is necessary to use the CardContainer instead of the NCard parent node, 
        //which does not receive all the transforms.
        var cardContainer = card.GetChild(0)!;
        cardContainer.AddChild(control);

        //Changing position to before the star icon node.
        cardContainer.MoveChild(control, cardContainer.GetNode("%StarIcon").GetIndex());

        return control;
    });
}
```

要点：
- 卡牌（`NCard`）必须挂到 `card.GetChild(0)`（CardContainer）而不是 `NCard` 本身，否则收不到全部变换。
- 用 `MoveChild(control, ...GetIndex())` 调整层级顺序，示例是插到 `%StarIcon` 之前。

### 2.3 用打包场景（.tscn）路径（完整示例原文）

可以改为提供一个打包场景（`.tscn`）资源的文件路径，它会被实例化并作为子节点添加。若想控制"如何作为子节点添加"，可再传一个函数，该函数会在添加前收到父节点和已实例化的场景。

```csharp
public class AddedNodes
{
    public static AddedNode<NCard, CardExtraCostDisplay> NodeFromSceneFile = new(
        "res://Mod/scenes/ExtraCostDisplay.tscn",
        (card, display) =>
        {
            //If additional setup is required, that can also be done here.
            
            var cardContainer = card.GetChild(0)!;
            cardContainer.AddChild(display);

            //Changing position to before the star icon node.
            cardContainer.MoveChild(display, cardContainer.GetNode("%StarIcon").GetIndex());
        }
    );
}
```

### 2.4 未说明项

- `AddedNode` 是否支持移除/动态替换：`⚠️ 页面未说明`。
- 角色选择界面、战斗 UI、能量计数三处的**具体插入点（节点路径）**：`⚠️ 页面未说明`（本页只以 `NCard` 为例）。
- 多个 Mod 同时给同一节点加子节点时的顺序保证：`⚠️ 页面未说明`。

---

## 3. Creature Visuals（生物外观）

来源：`/docs/scenes/creature-visuals.html`

**这解决什么问题**：自定义角色/敌人的战斗立绘必须是一个 `NCreatureVisuals`，但 Godot 编辑器里引用不到其他程序集的脚本；本页给出 4 种绕过办法并规定必需的节点结构。

### 3.1 四种让场景成为 `NCreatureVisuals` 的办法

`NCreatureVisuals` 是所有生物外观必须使用的脚本（实际上是基类型）。用 Godot 编辑器建场景时，其他程序集的脚本无法访问，可用以下方式绕过：

- 用 `NodeFactory<NCreatureVisuals>.CreateFromScene`，把"脚本不是 `NCreatureVisuals`"的场景转换成 `NCreatureVisuals` 实例。若 `CustomCharacterModel` 拿到外观场景路径不是继承自 `NCreatureVisuals`，默认就会走这条路。
- 用 `NodeFactory<NCreatureVisuals>.CreateFromResource`，把 `.png` 或其他常见图片格式转换成 `NCreatureVisuals` 实例。若用于角色，重写 `CreateCustomVisuals` 并返回它。

```csharp
  public override NCreatureVisuals CreateCustomVisuals()
  {
      return NodeFactory<NCreatureVisuals>.CreateFromResource("res://Mod/images/character/image.png");
  }
```

- 定义一个继承 `NCreatureVisuals` 的类，加上 `[GlobalClass]` 特性，用它作为场景脚本；也可以在这个类里加额外功能。
- 直接以文本方式手写 `.tscn` 文件，这样就能把脚本设为 `NCreatureVisuals`；但此场景将无法再在 Godot 编辑器里编辑。

### 3.2 Scene Setup（必需节点结构）

根节点应为 `Node2D`，包含以下子节点。

| Name | Unique Name | Details | Optional |
| --- | :---: | --- | :---: |
| Visuals | Yes | 任意 Node2D。应包含所有视觉内容。 | No |
| PhobiaModeVisuals | Yes | 任意 Node2D。开启恐惧症模式（phobia mode）时使用的替代外观。 | Yes |
| Bounds | Yes | Control。受击框大小。 | No |
| IntentPos | Yes | Marker2D。意图（intent）位置，通常在 bounds 顶部附近。 | No |
| CenterPos | Yes | Marker2D。用作 vfx 生成位置，应大致位于角色视觉中心。 | No |
| OrbPos | Yes | Marker2D。充能球（orbs）的中心点，一般与意图位置相近。若未提供，则使用 `IntentPos`。 | Yes |
| TalkPos | Yes | Marker2D。气泡对话的起点。若未提供，会基于 `Bounds` 选一个近似位置。 | Yes |

若场景由 `NodeFactory` 转换，要求略有不同：只有 `Visuals` 节点是必需的，但强烈建议同时包含 `Bounds` 节点；其余位置若未提供，会基于 `Bounds` 自动确定。

### 3.3 From Static Image（从静态图片生成）（原文）

```csharp
    public override NCreatureVisuals? CreateCustomVisuals()
    {
        return NodeFactory<NCreatureVisuals>.CreateFromResource("res://Path/To/Your/Image.png");
    }
```

这会先创建一个基础 `NCreatureVisuals` 节点，其中含一个 `Visuals` 节点（把提供的资源作为 `Texture2D`）和一个使用图片尺寸的 `Bounds` 节点；随后会把它交给"from scene"工厂去补齐其他必需节点。

### 3.4 Godot Animation（Godot 动画）

BaseLib 支持自动使用 `AnimationPlayer`、`AnimationPlayer2D`，或连接到 `AnimationPlayer` 节点的 `AnimationTree` 所定义的动画。

会自动播放的动画名：`CreatureAnimator` 中定义的常量动画名，或以下替代名列表：`"idle"`、`"attack"`、`"cast"`、`"hurt"`、`"die"`，或 `CreatureAnimator` 常量值的小写形式。

BaseLib 会把基础游戏"尝试播放动画"的信号转发给对应的 animation player。若希望动画播放完（`"die"` 除外）自动回到 idle，可以编辑 `AnimationPlayer` 的动画过渡，或在 `AnimationTree` 节点里设置。若使用 `AnimationTree`，其 "Tree Root" 必须是 `AnimationNodeStateMachine`；在 `AnimationNodeStateMachine` 里设置过渡时，通常需要把每条过渡的 switch mode 设为 "At End"。

### 3.5 Spine

`⚠️ 页面未说明`——原页面该节只有标题 "Spine"，正文为空，没有任何 Spine 骨骼动画的接入说明。

---

## 4. Energy Counter（能量计数器）

来源：`/docs/scenes/energy-counter.html`

**这解决什么问题**：自定义角色的能量球 UI 必须是 `NEnergyCounter`，本页给出脚本接入方式、必需节点树、以及在 Godot 里逐步搭建/转换的具体参数（尺寸、锚点、字体外观）。

### 4.1 三种接入方式

`NEnergyCounter` 是所有能量计数器必须使用的脚本（实质是基类型）。Godot 编辑器访问不到其他程序集脚本时：

- 用 `NodeFactory<NEnergyCounter>.CreateFromScene`，把脚本不是 `NEnergyCounter` 的场景转换过来。`CustomCharacterModel` 在能量计数器场景路径不是继承自 `NEnergyCounter` 时，默认会这么做。
- 定义继承 `NEnergyCounter` 的类并加 `[GlobalClass]` 特性，用作场景脚本；可在此类里加额外功能。
- 直接文本编辑 `.tscn` 把脚本设为 `NEnergyCounter`；此场景将无法在 Godot 编辑器里编辑。

### 4.2 Scene Setup（必需节点结构）

根节点应为 `Control`，尺寸预期为 128x128，pivot offset 为 (64, 64)。应包含以下子节点。

| Name | Unique Name | Details | Optional |
| --- | :---: | --- | :---: |
| EnergyVfxBack | Yes | Node2D。本身应是 `GpuParticles2D`，或包含 `GpuParticles2D` 子节点。 | No |
| Layers | Yes | Control。能量计数器的静态图像，如背景与覆盖层。 | No |
| RotationLayers | Yes | Control。`Layers` 的子节点。会旋转的图像，通常夹在 `Layers` 的贴图之间。 | No |
| EnergyVfxFront | Yes | Node2D。本身应是 `GpuParticles2D`，或包含 `GpuParticles2D` 子节点。 | No |
| Label | No | `MegaLabel`。若为转换场景，用普通 `Label` 即可。显示当前能量。 | No |

若场景由 `NodeFactory` 转换，要求略有不同：`EnergyVfxBack`、`EnergyVfxFront`、`RotationLayers`、`Label` 都是可选的；会生成一个默认 label，其余留空。无需手动把节点设为 unique name，只要名字正确即可。

### 4.3 Setup in Godot For Conversion（在 Godot 中为转换做准备）

1. 新建以 `Control` 为根节点的场景，建议重命名。右侧面板 Layout -> Transform 里把 size 设为 128x128，pivot anchor 设为 (64, 64)。然后按 `ctrl+L` 或点顶栏的锁按钮锁定该节点，防止误编辑。
2. 加一个 `Node2D` 作为根节点子节点，命名 `EnergyVfxBack`，位置设为 (64, 64)。
3. 加一个 `Control` 作为根节点子节点，命名 `Layers`。Layout Mode 设为 `Anchors`，Anchors Preset 设为 `Full Rect`。在 `Mouse` 下把 Filter 设为 `Ignore`。再加一个 `Control` 作为 `Layers` 的子节点，命名 `RotationLayers`，按同样方式设置。
4. 加一个 `Node2D` 作为根节点子节点，命名 `EnergyVfxFront`，位置设为 (64, 64)。
5. 加一个 `Label` 作为根节点子节点。Layout Mode 设为 `Anchors`，Anchors Preset 设为 `Full Rect`；文字的水平与垂直对齐都设为 `Center`。

此后步骤不必严格照做，可按想要的外观任意搭建：

- 在 `Layers` 和 `RotationLayers` 下加 `TextureRect` 作为子节点做视觉。一般希望 Expand Mode 为 `Ignore Size`、Stretch Mode 为 `Keep Aspect`，Layout Mode 为 `Anchors`、preset 为 `Full Rect`。旋转层应把 `Pivot Offset` 设为中心，即 (64, 64)。
- 通过 Theme Overrides 调整文字外观。若字体保留默认，运行时会使用基础游戏字体。要模仿基础游戏能量计数器字体外观：Theme Overrides -> Constants -> Shadow Offset X 设 3、Shadow Offset Y 设 2、Outline Size 设 16、Shadow Outline Size 设 16。
- 由于 `NEnergyCounter` 会根据当前能量调整文字颜色，**无法**在 Godot 里自定义字体颜色；只能通过玩家类里的 `EnergyLabelOutlineColor` 方法重写来设置字体描边颜色。

### 4.4 未说明项

- `EnergyLabelOutlineColor` 的完整签名与返回值类型：`⚠️ 页面未说明`。
- 能量数值变化的动画/事件钩子：`⚠️ 页面未说明`。

---

## 5. Merchant Character Visuals（商人对面的角色外观）

来源：`/docs/scenes/merchant-character.html`

**这解决什么问题**：角色在商店（merchant）场景里需要一套不同的立绘/动画（通常是放松待机），本页说明怎么指过去、需要哪些动画名。

### 5.1 基本说明

- `NMerchantCharacter` 是角色在商人处时的外观脚本。此场景几乎没有硬性要求。
- 场景路径通过在角色类里重写 `CustomMerchantAnimPath` 来指定。若该场景不是 `NMerchantCharacter`，BaseLib 会把它转换成 `NMerchantCharacter`。
- 动画类型支持与普通生物外观相同：`AnimationTree`/`AnimationPlayer` 或 `AnimationPlayer2D`。
- 游戏会尝试播放 `relaxed_loop` 动画（Godot 动画允许的替代名：`idle`、`Idle`）。可以做一个同名动画，或干脆让 idle 动画作为默认动画。
- 另一个可能被调用的动画只有 `die`。

### 5.2 Spine

第一个子节点必须是 Spine 节点。

（除这一句外无更多说明；Spine 骨骼的具体配置：`⚠️ 页面未说明`。）

---

## 6. SpireField（给既有类"加字段"）

来源：`/docs/utilities/spirefield.html`

**这解决什么问题**：不修改原版类源码，就给 `CardModel`、`Player` 等既有类型挂载自定义数据；`SavedSpireField` 还能把这份数据存进存档。

### 6.1 基本用法

`SpireField` 是 mod 给游戏中既有类"有效添加一个新字段"的简单办法。

```csharp
public static readonly SpireField<TargetType, FieldType> MyField = new(()=>default value);
```

- 该字段可放在任意类里；建议放在与字段用途相关的位置。
- 示例（原文）：

```csharp
public class SpecialNumberThing {
    public static readonly SpireField<CardModel, int> SpecialNumber = new(() => 0); //Default value of 0
}

...
CardModel model = ModelDb.Card<Bash>();
int val = SpecialNumberThing.SpecialNumber.Get(model);

SpecialNumberThing.SpecialNumber.Set(model, 5);
```

也可以用索引器读写：

```csharp
CardModel model = ModelDb.Card<Bash>();
int val = SpecialNumberThing.SpecialNumber[model];

SpecialNumberThing.SpecialNumber[model] = 5;
```

### 6.2 Common Cases（选型建议，很重要）

- 存"每玩家、每场战斗"的数据（如 Defect 的充能球）：建议用 `SpireField<PlayerCombatState, ?>`。理由：`CharacterModel` 在多个使用同一角色的玩家之间不唯一；`Player` 虽在角色间唯一，但用 `PlayerCombatState` 可以免去战斗之间手动重置数据。
- 存"持久的、每玩家"的数据：建议用 `SavedSpireField<Player, ?>`。

### 6.3 SavedSpireField

`SavedSpireField` 继承自 `SpireField`，额外提供在其挂载的模型上保存/读取数值的能力。注意这只对基础游戏会保存的类型有效。目前支持继承自 `CardModel`、`RelicModel`、`PotionModel`、`EnchantmentModel`、`Player`、`Reward`、`IRunState` 的类。

用法与普通 `SpireField` 几乎一样，唯一区别是必须提供一个用于存档数据的名字。尽量保证这个名字对你的 mod 唯一，避免冲突。

可以保存任意类型的值，但若不属于以下类型：

- `int`
- `bool`
- `string`
- `int[]`
- `ModelId`
- `SerializableCard`
- `SerializableCard[]`
- `List<SerializableCard>`

则需要在 mod 初始化器里调用 `ExtendedSaveTypes.RegisterAdditionalSaveType` 手动注册该类型。有便利方法可处理其中很大一部分。保存 List 或 Dictionary 时用 `ExtendedSaveTypes.RegisterListSaveType` / `RegisterDictionarySaveType.RegisterDictionarySaveType`。其他类调用 `ExtendedSaveTypes.RegisterObjectSaveType`。需要通过把 `ExtendedSaveTypes.PropertyFunc` / `ExtendedSaveTypes.FieldFunc` 传给该方法，来注册对象中每个需要保存的属性/字段。

完整示例（原文）：

```csharp
//Example save type
public class BlahCard : CustomCardModel
{
    //int saved type will work without special registration.
    public static readonly SavedSpireField<BlahCard, int> SpecialValue = new(() => 100, "my_mod_special_value");

    //custom saved type will require registration.
    public static readonly SavedSpireField<BlahCard, TestSaveType> TestBlah = new(() => new()
    {
        Value = "Default Value"
    }, "TestBlahSaveName");

    //If the saved type is not IPacketSerializable, the Serializer and Deserializer properties of the SavedSpireField must be set.
    public class TestSaveType() : IPacketSerializable
    {
        public string Value { get; set; } = "Test";

        public void Serialize(PacketWriter writer)
        {
            writer.WriteString(Value);
        }

        public void Deserialize(PacketReader reader)
        {
            Value = reader.ReadString();
        }
    }

//In mod initializer
ExtendedSaveTypes.RegisterObjectSaveType<BlahCard.TestSaveType>(
    ExtendedSaveTypes.PropertyFunc<BlahCard.TestSaveType, string>(nameof(BlahCard.TestSaveType.Value)));
```

要点：
- 非 `IPacketSerializable` 的存档类型，必须设置 `SavedSpireField` 的 `Serializer` 和 `Deserializer` 属性。
- 联机/同步场景下 `IPacketSerializable` 的 `PacketWriter` / `PacketReader` 用法即上面示例。

### 6.4 Technical（实现原理）

`SpireField` 通过包装一个 `ConditionalWeakTable` 工作。直接使用 `ConditionalWeakTable` 也能达到类似效果，但 `SpireField` 提供了让使用更简单的工具，例如带默认值。

---

## 7. Node Pooling（节点池）

来源：`/docs/utilities/pooling.html`

**这解决什么问题**：像卡牌 `NCard` 这种高频复用节点，反复实例化很贵；本页说明用哪个池类、以及从池里取出的节点必须怎么回收。

### 7.1 说明

- StS2 用它的 `NodePool` 类来池化那些常用复用模型的实例化，例如 `NCard`。
- 虽然也可以往它注册其他类型的节点，但它们必须直接从场景实例化。
- 如果你想池化由代码创建的节点，可以改用 `GeneratedNodePool` 类里的方法。这仍会加到原来的 `NodePool` 类中。

### 7.2 使用注意（回收规则）

使用池时，务必在不再使用时释放你的类实例。一般来说，如果你的节点实现了 `IPoolable`，你总是用 `NodePool.Get<NodeType>()` 获取新实例，并且你的节点总是通过 MegaCrit 定义在 `GodotTreeExtensions` 里的扩展方法（如 `FreeSafely`）从场景树移除，那就足够了。这些扩展方法会把任何从场景树移除的 `IPoolable` 归还到池中。

### 7.3 未说明项

- 该页原文结尾自带 "Stub; requires details."（占位，需补充细节）。
- `NodePool.Get<NodeType>()` 的返回类型/重置回调：`⚠️ 页面未说明`。
- `GeneratedNodePool` 的注册 API 名：`⚠️ 页面未说明`（只给了类名）。
- `IPoolable` 的成员（如 `OnGet`/`OnFree`）：`⚠️ 页面未说明`。

---

## 8. Mod Interop（Mod 互操作）

来源：`/docs/utilities/mod-interop.html`

**这解决什么问题**：想调用别的 Mod 的代码，但不想把它设成硬依赖（对方没装就崩）；或者想访问另一个 Mod 的私有字段/属性/类。

### 8.1 说明

- `ModInterop` 让 mod 能使用其他 mod 的代码，而不必把它们作为硬依赖。
- 注意它本质上是反射的封装，最适合用在某些边缘场景：需要对另一个 mod 里的类做较复杂的使用（同时避免硬依赖）。
- 它也可以用来访问私有字段/属性/类。

### 8.2 用法

首先，定义一个带 `[ModInterop]` 注解的类。

```csharp
[ModInterop("OtherModId")]
public static class Interop {
    //Being static is optional, but this class in general should never be instantiated.

}
```

ModInterop 有三个主要功能：

- 调用方法
- 读写字段/属性
- 模仿类

方法、字段、属性都需要"定义它们的类型名"和"成员名"。类型名可以直接写在 ModInterop 特性里，也可以逐个成员单独指定。成员名可以直接用已定义的方法/属性名，或用 `[InteropTarget]` 特性指定。字段和属性都通过定义属性（property）来访问。直接定义在 interop 类里的方法和属性必须是 static。

ModInterop 的生成发生在所有 mod 初始化之后、`ModelDb` 初始化之前。

### 8.3 完整示例（原文）

```csharp
[ModInterop("OtherModId", "OtherMod.Namespace.Here")]
public static class Interop {
    public static void Test(int num)
    {
        //Will mimic method OtherMod.Namespace.Here.Test
    }

    [InteropTarget("MethodName")]
    public static void Annotated(object obj)
    {
        //Will mimic OtherMod.Namespace.Here.MethodName
        //object parameters will be treated as wildcards in case a method uses a parameter of a type you don't have access to.
    }

    public static int Number { get; set; } //Access property or field OtherMod.Namespace.Here.Number

    [InteropTarget("OtherMod.OtherNamespace", "SecretId")]
    public static string Id { get; set; } //OtherMod.OtherNamespace.SecretId

    [InteropTarget("OtherMod.OtherNamespace.SomeClass")]
    public class SomeClass : InteropClassWrapper {
        public class SomeClass(string id, int val) {
            //Can be used to construct a new instance of OtherMod.OtherNamespace.SomeClass if it has a matching constructor
        }

        //You don't need to define all properties/methods in SomeClass, only the ones you want to access.
        public int SpecialValue() {
            return 0;
        }

        //Can be used similarly to reflection to generate a static getter method given an instance.
        public static int SpecialValue(object instance) {
            return 0;
        }

        //The constructed instance of the actual class can be accessed with this.Value, but it is stored as an object.
    }
}
```

要点：
- `object` 参数会被当作通配符，用于对方方法使用了你无法访问的类型做参数的情况。
- 模仿类时继承 `InteropClassWrapper`，`this.Value` 取到真实实例（以 `object` 存储）。
- 不需要定义目标类的全部成员，只定义你想访问的。

### 8.4 未说明项

- 调用失败/目标 mod 缺失时的行为：`⚠️ 页面未说明`。
- 支持泛型方法、重载消歧规则：`⚠️ 页面未说明`。

---

## 9. Audio（音频）

来源：`/docs/utilities/mod-audio.html`

**这解决什么问题**：StS2 音频走 FMOD，mod 想播自己的 `.ogg` 需要注册路径；本页给出三种做法（手动定义、自动扫描、直接按路径播放）。

### 9.1 Manual（手动定义）

```csharp
//Define:
public static class ModSounds
{
    public static readonly ModSound Sound = new("res://Mod/audio/sound.ogg");
}

//Play:
ModSounds.Sound.Play(); //See optional params of play methods.
```

### 9.2 AutoModAudio（按目录自动收集）

```csharp
//Define:
public class MainFile
{
    public const string ModId = "Mod";
    
    public static readonly AutoModAudio Audio = new AutoModAudio($"res://{ModId}/audio");


//Play:
MainFile.Audio.PlaySfx("sound.ogg");
```

### 9.3 交给基础游戏 FMOD 事件播放器

BaseLib 也会在把资源路径提供给基础游戏的 FMOD 事件播放器时播放声音。

```csharp
    //In a character
    public override string CharacterTransitionSfx => "res://Mod/audio/sound.ogg";
    public override string CharacterSelectSfx => "res://Mod/audio/sound.ogg";
```

### 9.4 不定义直接播放

```csharp
ModAudio.PlaySound("res://Mod/audio/sound.ogg");
```

### 9.5 未说明项

- `ModSound.Play()` 的完整可选参数列表：`⚠️ 页面未说明`（原文只说 "See optional params of play methods."）。
- `AutoModAudio` 是否递归扫描子目录、支持哪些格式：`⚠️ 页面未说明`。
- 音量/BGM 通道控制、淡入淡出：`⚠️ 页面未说明`。

---

## 10. Ancient Upgrades（远古/进阶升级）

来源：`/docs/utilities/ancient-upgrades.html`

**这解决什么问题**：角色"超越（Transcendence）"机制会把初始遗物/初始卡牌升级成更强的版本；本页说明这两个替换点和"Darv's Dusty Tome"的取卡规则。

### 10.1 初始遗物升级

在你的初始遗物类里重写 `GetUpgradeReplacement`。

```csharp
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<BetterStarter>();
```

### 10.2 初始卡牌升级

在要被升级的初始卡牌上实现 `ITranscendenceCard`。

```csharp
public class StarterCard : MyModCard, ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<UpgradedStarterCard>();


```

### 10.3 Darv's Dusty Tome

- `Darv's Dusty Tome` 遗物默认会给出你角色卡池中一张随机的 ancient 稀有度卡牌，且该卡不是 Transcendence 的升级产物。
- 若想改变这一行为（比如把 additional ancient rarity 卡牌用于其他用途、给非 ancient 稀有度的卡、或给其他卡池的卡），在想要被 Tome 给出的卡上实现 `ITomeCard`。Dusty Tome 生成时会从中随机选一张。

```csharp
    /*
    If using the character mod template, including the Character namespace will likely be necessary
    due to overlapping naming.
    */
    CharacterModel TomeCharacter => ModelDb.Character<Character.YourCharacter>();
```

> 注：上面这段代码在原页面中是作为"命名空间冲突提示 + `ITomeCard` 里指定角色池的写法"给出的片段，页面未给出 `ITomeCard` 接口的完整成员定义。

### 10.4 未说明项

- `ITranscendenceCard` / `ITomeCard` 的完整接口成员与调用时机：`⚠️ 页面未说明`。
- `GetUpgradeReplacement` 返回 `null` 时的行为：`⚠️ 页面未说明`。

---

## 11. Extras（其他）

来源：`/docs/extras/`

**这解决什么问题**：原页面标题为 "Extras"，但在抓取到的 HTML 中**只有导航栏与页脚，没有任何正文内容**（无标题、无段落、无代码块）。

`⚠️ 页面未说明`——该页当前为空页/占位页。所有"其他零散功能"需回到左侧导航中的具体页面查阅（如 `Features List`、`Calculated Vars`、`Custom Enums (+Keywords)`、`Mod Configuration`、`Localization` 系列）。

---

## 12. 交叉结论与使用顺序建议

1. **数据挂载优先用 `SpireField`**；跨战斗保留用 `SpireField<PlayerCombatState, ?>`，进存档用 `SavedSpireField<Player, ?>`（且必须给唯一存档名）。
2. **UI 注入优先用 `AddedNode`**：给 `AddedNode<TargetNode, NodeType>` 一个默认值工厂，或直接给 `.tscn` 路径 + 后处理回调；节点在目标 `_Ready` 时自动挂上。
3. **三个视觉基类各有硬性节点结构**：`NCreatureVisuals`（Node2D 根 + `Visuals`/`Bounds`/`IntentPos`/`CenterPos` 必填）、`NEnergyCounter`（Control 根 128x128 + `EnergyVfxBack`/`Layers`/`RotationLayers`/`EnergyVfxFront`/`Label`）、`NMerchantCharacter`（几乎无要求，首子节点须为 Spine 节点）。三者都可用 `[GlobalClass]` 继承类或 `NodeFactory<...>.CreateFromScene` 转换。
4. **命令式战斗 API 的范式**：`new AttackCommand(...).TargetingFiltered(targets).Execute(choiceContext)`，或 `CommonActions.CardAttack(this, play).Execute(choiceContext)`；多目标集合由 `this.GetTargets()` 取得。
5. **本批页面的最大空白**：基础游戏的 on-play / on-turn-start / on-damage 钩子、格挡命令 API、Spine 接入、`Extras` 全部内容均未在这 11 页中说明，需要另查 `CustomCardModel` / `CustomRelicModel` / `CustomTemporaryPowerModel` 等模型页与 `Features List`。

---

## 附：抓取结果清单

| # | 页面 | URL | 状态 |
| --- | --- | --- | --- |
| 1 | Hooks and Mechanics | `/docs/mechanics.html` | ✅ 200 |
| 2 | Adding Nodes to Scenes | `/docs/scenes/add-nodes.html` | ✅ 200 |
| 3 | Creature Visuals | `/docs/scenes/creature-visuals.html` | ✅ 200（Spine 节为空） |
| 4 | Energy Counter | `/docs/scenes/energy-counter.html` | ✅ 200 |
| 5 | Merchant Character Visuals | `/docs/scenes/merchant-character.html` | ✅ 200 |
| 6 | SpireField | `/docs/utilities/spirefield.html` | ✅ 200 |
| 7 | Node Pooling | `/docs/utilities/pooling.html` | ✅ 200（页面自称 Stub） |
| 8 | Mod Interop | `/docs/utilities/mod-interop.html` | ✅ 200 |
| 9 | Audio | `/docs/utilities/mod-audio.html` | ✅ 200 |
| 10 | Ancient Upgrades | `/docs/utilities/ancient-upgrades.html` | ✅ 200 |
| 11 | Extras | `/docs/extras/` | ✅ 200（正文为空） |

失败页面：**无**（11/11 全部 HTTP 200）。
