# 原版 API 实现速查（目标选择器 / 命令 / 变量 / 钩子）

> 用途：写「贪食」的卡牌与能力时，**先查这篇再写代码**，避免自己造轮子或猜签名。
> 所有签名与行号均来自本仓库内的反编译源码 `_reference/sts2_decompiled/`（游戏 v0.114.0）。
> 完整命令签名清单另见 `docs/design/refs/引擎命令与钩子速查.txt`（21KB 原始 dump），本篇是**按用途重组 + 加了原版范例锚点**的版本。

---

## 0. 一页速查

| 我要做的事 | 用这个 |
|---|---|
| 打伤害（单体/全体/随机/多段） | `DamageCmd.Attack(...)` 构建器 → 见 §2 |
| 给格挡 / 回血 / 掉最大生命 | `CreatureCmd.GainBlock` / `Heal` / `LoseMaxHp` → §3 |
| 上/改/去一个能力 | `PowerCmd.Apply<T>` / `ModifyAmount` / `Remove` → §4 |
| 抽牌 / 进弃牌堆 / 消耗 / 变化 | `CardPileCmd.Draw` / `CardCmd.Exhaust` / `CardCmd.Transform` → §5 |
| 让玩家从手牌里选牌 | `CardSelectCmd.FromHand` + `CardSelectorPrefs` → §5.4 |
| 加能量 / 改费用 | `PlayerCombatState.GainEnergy` / `CardEnergyCost.AddThisTurn` → §6 |
| 一个数值 + 自动升级 + 卡面自动显示 | `DynamicVar` 家族 → §7 |
| 让一张牌"打不出去" | `CardKeyword.Unplayable` / `IsPlayable` / `ShouldPlay` → §8 |

---

## 1. 目标选择器（TargetType）

### 1.1 枚举全表

`MegaCrit.Sts2.Core.Entities.Cards/TargetType.cs` 共 **10 个值**：

| 值 | 含义 | 原版代表卡 |
|---|---|---|
| `None` | 无目标（大部分技能/能力/诅咒/状态） | Defend、Bash 之外的多数 |
| `Self` | 以自己为目标（能力牌、自 buff） | Abrasive、Infernal Blade |
| `AnyEnemy` | 玩家手动选一个敌人 | Strike、Bash |
| `AllEnemies` | 全体敌人 | Cleave、Whirlwind |
| `RandomEnemy` | **随机**选敌人，不做瞄准 | SwordBoomerang、Ricochet、Volley、FlakCannon |
| `AnyPlayer` | 选一个玩家（多人） | — |
| `AnyAlly` | 选一个友方（多人/宠物） | — |
| `AllAllies` | 全体友方（含宠物） | — |
| `TargetedNoCreature` | 需要"指向"但不绑定生物（如指向牌堆/格子） | — |
| `Osty` | 指向奥斯提（亡灵契约师的召唤物） | HighFive |

⚠️ **坑（真踩过）**：`RandomEnemy` 的 XML 注释写的是 `"Targets all enemies. No target selection."`，这句是**错的/易误读**——它的实际行为是"随机一个敌人、不需要玩家瞄准"，由 `AttackCommand.TargetingRandomOpponents` 实现（见 §2.2）。原版 10 张随机卡都用它，别被注释骗去做 `AllEnemies`。

### 1.2 目标解析不是由 TargetType 单独决定的

三层：

1. **UI 层**：`TargetType` 决定鼠标能不能画瞄准箭头（`NTargetingArrow` / `NRemoteTargetingIndicator`），以及 `CardModel.CanPlayTargeting(Creature? target)`（`:1858`）能否通过。
2. **命令层**：真正决定"打到谁身上"的是 `AttackCommand` 的 `Targeting*` 三件套（§2.2）。**同一张卡可以 TargetType 是 `AllEnemies`，却用 `Targeting(Creature)` 逐个打**。
3. **Hook 层**：`Hook.ShouldPlay`（§8.3）可以在出牌瞬间否决。

### 1.3 多敌遍历的正确姿势

没有 `GetTargets()` 这种辅助方法（全库 grep 无定义）。要用全体时：

```csharp
var enemies = base.CombatState.HittableEnemies;          // IReadOnlyList<Creature>
foreach (var e in enemies) { await CreatureCmd.Damage(choiceContext, e, 6m, ValueProp.Move, base.Owner.Creature, this, cardPlay); }
```

或者直接用构建器（推荐）：

```csharp
await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
    .TargetingAllOpponents(base.CombatState)   // ← 一次打完所有敌人，自动处理 vfx/音效
    .WithHitFx("vfx/vfx_attack_slash")
    .Execute(choiceContext);
```

---

## 2. 伤害：`DamageCmd` + `AttackCommand`

定义位置：`MegaCrit.Sts2.Core.Commands/DamageCmd.cs`（只有 2 个入口）+ `MegaCrit.Sts2.Core.Commands.Builders/AttackCommand.cs`（构建器本体）。

### 2.1 入口

```csharp
DamageCmd.Attack(decimal damagePerHit)                       // :14
DamageCmd.Attack(CalculatedDamageVar calculatedDamageVar)    // :26  ← 伤害要动态算时用
```

### 2.2 构建器方法全表（`AttackCommand.cs`）

| 方法 | 行号 | 说明 |
|---|---|---|
| `FromCard(CardModel card, CardPlay? cardPlay)` | 214 | 声明"这伤害来自这张牌"（触发卡的增伤、卡面预览） |
| `FromOsty(Creature osty, CardModel card, CardPlay? cardPlay)` | 238 | 来自召唤物 |
| `FromMonster(MonsterModel monster)` | 257 | 怪物攻击 |
| `Targeting(Creature target)` | 273 | 单个目标 |
| `TargetingAllOpponents(ICombatState combatState)` | 294 | 全体敌人 |
| `TargetingRandomOpponents(ICombatState combatState, bool allowDuplicates = true)` | 322 | **随机分敌**；`allowDuplicates:true` 表示同一敌人可被多次命中 |
| `WithHitCount(int hitCount)` | 494 | 多段（每段都走一次伤害结算与减伤） |
| `WithHitFx(string? vfx, string? sfx, string? tmpSfx)` | 445 | 命中特效 |
| `WithAttackerAnim(string? animName, float delay, Creature? visualAttacker)` | 372 | 攻击者动画 |
| `WithNoAttackerAnim()` | 384 | 跳过攻击动画 |
| `WithWaitBeforeHit(float fast, float standard)` | 430 | 命中前停顿 |
| `BeforeDamage(Func<Task> beforeDamage)` | 505 | 命中前的额外逻辑（例如先扣能量） |
| `Unpowered()` | 349 | 无视力量加成（真实伤害） |
| `FromArrow()` | 355 | 愚者的箭矢系统 |
| `Execute(PlayerChoiceContext? choiceContext)` | 532 | **必须调用**，否则什么都不发生 |

暴露的属性可用于"打完之后判断"：`Results`（`IEnumerable<List<DamageResult>>`，每段一组）、`IsSingleTargeted`、`IsMultiTargeted`、`IsRandomlyTargeted`。

### 2.3 三个可直接照抄的范式

**单体（Strike 类）**
```csharp
await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(play.Target!).Execute(choiceContext);
```

**多段随机（SwordBoomerang，= 相食骨架）**
```csharp
protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
{
    new DamageVar(3m, ValueProp.Move),
    new HitCountVar(3)
};
public SwordBoomerang() : base(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy) { }

protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
{
    await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
        .WithHitCount(base.DynamicVars.HitCount.IntValue)
        .FromCard(this, cardPlay)
        .TargetingRandomOpponents(base.CombatState)
        .WithHitFx("vfx/vfx_attack_slash")
        .Execute(choiceContext);
}
```

**全体多段（Cleave / Whirlwind 类）**
```csharp
await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(n)
    .TargetingAllOpponents(base.CombatState).Execute(choiceContext);
```

### 2.4 数值要"动态算"时

`CalculatedDamageVar` + `DamageCmd.Attack(calculatedDamageVar)`：

```csharp
// 范例见 MegaCrit.Sts2.Core.Models.Cards/HeavyBlade.cs、PerfectedStrike.cs
new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, target) => ...)
```

BaseLib 的便捷写法（`docs/research/11_baselib_models.md` 有原文）：`DynamicVars.Damage.MakeCalculatedDamage(0, (card, target) => ...)`。

---

## 3. 格挡 / 治疗 / 生命上限：`CreatureCmd`

`MegaCrit.Sts2.Core.Commands/CreatureCmd.cs`：

| 签名 | 行号 | 备注 |
|---|---|---|
| `Task<decimal> GainBlock(Creature c, BlockVar blockVar, CardPlay? cardPlay, bool fast = false)` | 854 | 传 `BlockVar` 会自动走力量/敏捷修正与卡面预览 |
| `Task<decimal> GainBlock(Creature c, decimal amount, ValueProp props, CardPlay? cardPlay, bool fast = false)` | 872 | |
| `Task LoseBlock(PlayerChoiceContext, Creature, decimal, Creature? remover)` | 917 | |
| `Task Heal(Creature c, decimal amount, bool playAnim = true)` | 942 | **内部 `Math.Min(amount, MaxHp - CurrentHp)`，溢出被血条吃掉**（`:949`） |
| `Task SetCurrentHp(Creature, decimal)` | 1021 | |
| `Task GainMaxHp(Creature, decimal)` | 1045 | |
| `Task LoseMaxHp(PlayerChoiceContext, Creature, decimal, CardModel? cardSource)` | 1069 | `amount` 必须非负；若新上限 < 当前血，先吃一次 `Unblockable\|Unpowered` 伤害；最终 `SetMaxHp(Math.Max(1.0m, newMaxHp))` → **保底 1 血** |
| `Task<decimal> SetMaxHp(Creature, decimal)` | 1097 | |
| `Task SetMaxAndCurrentHp(Creature, decimal)` | 1114 | |
| `Task Kill(Creature, CardModel?, bool force = false)` | 633 | |
| `Task Stun(Creature, string? nextMoveId = null)` | 1128 | |

原版同款参考：`BrightestFlame`、`LeafyPoultice`、`TabletOfTruth` 都在用 `LoseMaxHp`（饥涸的落地点就是它）。

---

## 4. 能力：`PowerCmd` + `PowerModel`

### 4.1 命令

`MegaCrit.Sts2.Core.Commands/PowerCmd.cs`：

```csharp
Task<IReadOnlyList<T>> Apply<T>(PlayerChoiceContext, IEnumerable<Creature>? targets, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false)   // :36
Task<T?> Apply<T>(PlayerChoiceContext, Creature target, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false)                                // :71
Task Apply(PlayerChoiceContext, PowerModel power, Creature target, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false)                     // :105  ← 已实例化的 power
Task<int> ModifyAmount(PlayerChoiceContext, PowerModel power, decimal offset, Creature? applier, CardModel? cardSource, bool silent = false)                          // :219
Task Decrement(PowerModel power)          // :184  层数 -1（到 0 自动移除）
Task TickDownDuration(PowerModel power)   // :194
Task Remove<T>(Creature creature)         // :282
Task Remove(PowerModel? power)            // :291
```

### 4.2 自定义 Power 的覆写点（`MegaCrit.Sts2.Core.Models/PowerModel.cs`）

必须实现：

```csharp
public abstract PowerType Type { get; }        // :141  PowerType.None / Buff / Debuff
public abstract PowerStackType StackType { get; } // :235
```

常用可选覆写：

| 成员 | 行号 | 用途 |
|---|---|---|
| `virtual int DisplayAmount => Amount` | 217 | 图标上显示的数字（与 `Amount` 解耦） |
| `virtual Color AmountLabelColor` | 223 | 数字颜色（默认 buff 米白 / debuff 红） |
| `virtual bool AllowNegative => false` | 237 | 允许负层数（饱食要不要允许负数就靠它） |
| `virtual PowerInstanceType InstanceType => None` | 143 | 每个生物一个实例 / 全局共享 |
| `virtual bool ShouldScaleInMultiplayer => false` | 341 | |
| `CanonicalVars` | 343 | `DynamicVar` 声明（描述里的 `{Amount}` 等占位） |
| `ExtraHoverTips` | 347 | 额外悬浮提示 |
| `Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)` | 613 | **改层数/否决施加**的钩子（饥涸"吞食时失去一层"可从这走） |
| `Task AfterApplied(Creature? applier, CardModel? cardSource)` | 624 | |
| `Task AfterRemoved(Creature oldOwner)` | 633 | |
| `virtual bool ShouldPowerBeRemovedAfterOwnerDeath()` | 642 | |
| `virtual bool ShouldOwnerDeathTriggerFatal()` | 651 | |
| `SetAmount(int amount, bool silent = false)` | 547 | 直接改层数（不走 Hook，慎用） |

枚举值（`PowerStackType.cs`）：`None` / `Counter`（数字可见，需手动增减 → **层数型都用它**）/ `Single`（隐藏、恒为 1）。
`PowerType.cs`：`None` / `Buff` / `Debuff`。

### 4.3 相关的现成 Power（别自己造）

`MegaCrit.Sts2.Core.Models.Powers/` 下有：`EnergyNextTurnPower`、`BlockNextTurnPower`、`DrawCardsNextTurnPower`、`StarNextTurnPower`、`SummonNextTurnPower`、`ExtraTurnPower`、`NoEnergyGainPower`。

→ 「大快朵颐」的"下回合获得 N 能量"直接用 `PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, base.Owner.Creature, count, base.Owner.Creature, this)`。

---

## 5. 卡牌流转

### 5.1 `CardPileCmd`（`MegaCrit.Sts2.Core.Commands/CardPileCmd.cs`）

| 签名 | 行号 |
|---|---|
| `Task<CardModel?> Draw(PlayerChoiceContext, Player)` | 973 |
| `Task<IEnumerable<CardModel>> Draw(PlayerChoiceContext, decimal count, Player, bool fromHandDraw = false)` | 986 |
| `Task DrawWithoutBlockingOnOtherPlayers(PlayerChoiceContext, decimal count, Player, CardModel source, bool fromHandDraw = false)` | 1004 |
| `Task Shuffle(PlayerChoiceContext, Player)` | 1077 |
| `Task<CardPileAddResult> AddGeneratedCardToCombat(CardModel card, PileType newPileType, Player? creator, CardPilePosition position = Bottom)` | 266 |
| `Task<IReadOnlyList<CardPileAddResult>> AddGeneratedCardsToCombat(IEnumerable<CardModel>, PileType, Player?, CardPilePosition)` | 280 |
| `Task<CardPileAddResult> Add(CardModel, PileType, CardPilePosition, AbstractModel? clonedBy, bool skipVisuals)` | 323 |
| `Task RemoveFromCombat(CardModel, bool skipVisuals = false)` | 97 |
| `Task<CardModel?> AddCurseToDeck<T>(Player owner)` | 1263 |
| `Task AutoPlayFromDrawPile(PlayerChoiceContext, Player, int count, CardPilePosition, bool forceExhaust)` | 1139 |

枚举：`PileType` = `None/Draw/Hand/Discard/Exhaust/Play/Deck`（`PileType.cs`）；`CardPilePosition` = `None/Bottom/Top/Random`（`CardPilePosition.cs`）。

### 5.2 `CardCmd`（`MegaCrit.Sts2.Core.Commands/CardCmd.cs`）

| 签名 | 行号 | 用途 |
|---|---|---|
| `Task<CardPileAddResult?> Exhaust(PlayerChoiceContext, CardModel, bool causedByEthereal = false, bool skipVisuals = false)` | 255 | **吞食的落地点**：`causedByEthereal:false` + 自己判断是否"主动" |
| `Task Discard(PlayerChoiceContext, CardModel)` / `(…, IEnumerable<CardModel>)` | 146 / 156 | |
| `Task DiscardAndDraw(PlayerChoiceContext, IEnumerable<CardModel>, int)` | 171 | |
| `Task<CardPileAddResult?> TransformToRandom(CardModel original, Rng rng, CardPreviewStyle style)` | 347 | 变化成随机牌 |
| `Task<CardPileAddResult?> TransformTo<T>(CardModel original, CardPreviewStyle)` | 359 | 变化成指定类型 |
| `Task<CardPileAddResult?> Transform(CardModel original, CardModel replacement, CardPreviewStyle)` | 372 | |
| `Task AutoPlay(PlayerChoiceContext, CardModel, Creature? target, AutoPlayType type, bool skipXCapture, bool skipCardPileVisuals)` | 51 | |
| `void ApplySingleTurnRetain(CardModel)` | 755 | 「忍耐」的"获得保留" |
| `void ApplySingleTurnSly(CardModel)` | 745 | |
| `void ApplyKeyword(CardModel, params CardKeyword[])` / `RemoveKeyword` | 723 / 732 | |
| `void Upgrade(CardModel, CardPreviewStyle)` / `Downgrade` | 278 / 230 | |
| `T? Enchant<T>(CardModel, decimal)` | 565 | |
| `Task<T?> Afflict<T>(CardModel, decimal)` | 660 | 侵蚀 |
| `void PreviewCardPileAdd(CardPileAddResult, float time = 1.2f, CardPreviewStyle)` | 792 | 让玩家"看见"牌飞进某个堆（塞灾荒时加它体验更好） |
| `TaskCompletionSource? Preview(CardModel, float time, CardPreviewStyle)` | 768 | |

### 5.3 卡牌实例化

```csharp
base.CombatState.CreateCard<T>(base.Owner)          // CombatState.cs:437  泛型
base.CombatState.CreateCard(canonicalCard, owner)   // CombatState.cs:445  从原型卡克隆
CardModel.CreateClone() / CreateCloneForPlayer / CreateDupe()
```

### 5.4 让玩家选牌：`CardSelectCmd` + `CardSelectorPrefs`

`CardSelectorPrefs` 在 **`MegaCrit.Sts2.Core.CardSelection/CardSelectorPrefs.cs`**（不是在 Entities.Cards 下）：

```csharp
public CardSelectorPrefs(LocString prompt, int selectCount)              // :64
public CardSelectorPrefs(LocString prompt, int minCount, int maxCount)   // :70
public LocString Prompt { get; }
public int MinSelect { get; }
public int MaxSelect { get; }
public bool RequireManualConfirmation { get; init; }   // 必须手动点确认
public bool Cancelable { get; init; }
public Comparison<CardModel>? Comparison { get; init; }
public bool UnpoweredPreviews { get; init; }
public bool PretendCardsCanBePlayed { get; init; }
public Func<CardModel, bool>? ShouldGlowGold { get; set; }   // 高亮提示"该选哪张"
// 现成 prompt：
CardSelectorPrefs.TransformSelectionPrompt / ExhaustSelectionPrompt / RemoveSelectionPrompt
/ EnchantSelectionPrompt / DiscardSelectionPrompt / UpgradeSelectionPrompt / AbsorbSelectionPrompt
```

选择入口（`CardSelectCmd.cs`）：

```csharp
Task<IEnumerable<CardModel>> FromHand(PlayerChoiceContext, Player, CardSelectorPrefs, Func<CardModel,bool>? filter, AbstractModel source)   // :653  ←「前菜」「大宴会!」「忍耐」都走这个
Task<IEnumerable<CardModel>> FromHandForDiscard(PlayerChoiceContext, Player, CardSelectorPrefs, Func<CardModel,bool>? filter, AbstractModel source) // :721
Task<IEnumerable<CardModel>> FromCombatPile(PlayerChoiceContext, CardPile, Player, CardSelectorPrefs, Func<CardModel,bool>? filter)         // :271
Task<IEnumerable<CardModel>> FromSimpleGrid(PlayerChoiceContext, IReadOnlyList<CardModel>, Player, CardSelectorPrefs)                      // :208
Task<IEnumerable<CardModel>> FromDeckForRemoval(Player, CardSelectorPrefs, Func<CardModel,bool>? filter)                                    // :573
Task<CardModel?> FromHandForUpgrade(PlayerChoiceContext, Player, AbstractModel source)                                                     // :746
```

**「前菜」= 0~3 张的方案**（注意"至多"要用 `minCount:0` 版本）：

```csharp
var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, 3) { Cancelable = true };
var picked = await CardSelectCmd.FromHand(choiceContext, base.Owner, prefs, c => c != this, this);
```

---

## 6. 能量与费用

```csharp
// 当前玩家（PlayerCombatState.cs）
int  Energy                                   // :87
int  MaxEnergy => (int)Hook.ModifyMaxEnergy(...)   // :104
void GainEnergy(decimal amount)               // :201
void LoseEnergy(decimal amount)               // :192
void ResetEnergy()                            // :176
void AddMaxEnergyToCurrent()                  // :187
bool HasEnoughResourcesFor(CardModel card, out UnplayableReason reason)  // :210

// 卡牌费用（CardEnergyCost.cs）
int  Canonical { get; }                        // :31  原始费用
bool CostsX { get; }                           // :38
void SetThisTurn(int cost, bool reduceOnly = false)      // :219
void SetThisCombat(int cost, bool reduceOnly = false)    // :238
void SetUntilPlayed(int cost, bool reduceOnly = false)   // :175
void AddThisTurn(int amount, bool reduceOnly = false)    // :302
void AddThisCombat(int amount, bool reduceOnly = false)  // :321
void AddUntilPlayed(int amount, bool reduceOnly = false) // :258
void UpgradeBy(int addend)                     // :353
```

「忍耐」的"费用 +1（本场战斗？只在手牌里？）"要显式选：在手牌里生效用 `AddUntilPlayed(1)`（出牌后失效），永久用 `AddThisCombat(1)`。**设计稿没写清，这一条已列入待确认。**

---

## 7. 数值变量 `DynamicVar` 家族

`MegaCrit.Sts2.Core.Localization.DynamicVars/` 下共 24 个类：

| 类 | 干什么 | 卡面效果 |
|---|---|---|
| `DamageVar` | 伤害 | 自动显示数字 + 受力量/虚弱影响 |
| `BlockVar` | 格挡 | 受敏捷影响 |
| `HitCountVar` | 段数 | 显示 `×N` |
| `PowerVar<T>` | 某个能力的层数（`PowerVar<PoisonPower>`） | 自动提升该 power 的数值 |
| `HealVar` / `HpLossVar` / `MaxHpVar` | 回血/失血/上限 | |
| `EnergyVar` / `StarsVar` / `GoldVar` / `CardsVar` | 资源数 | |
| `SummonVar` / `ForgeVar` / `OstyDamageVar` | 职业专用 | |
| `IntVar` / `BoolVar` / `StringVar` | 通用 | |
| `RepeatVar` | 重复次数（"重复 X 次"） | |
| `CalculatedVar` / `CalculatedDamageVar` / `CalculatedBlockVar` / `CalculatedHitCountVar` | 公式型 | 需配合 `CalculationBaseVar` / `CalculationExtraVar` |
| `IfUpgradedVar` | 升级前后不同文案 | |
| `ExtraDamageVar` | 附加伤害显示 | |

用法：

```csharp
protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
{
    new DamageVar(4m, ValueProp.Move),
    new HitCountVar(8),
    new PowerVar<SatietyPower>(1m)
};

protected override void OnUpgrade()
{
    DynamicVars.Damage.UpgradeValueBy(2m);
    DynamicVars["SatietyPower"].UpgradeValueBy(1m);   // 按名字取
}
```

---

## 8. 让一张牌"打不出去"的三个闸门

`CardModel.CanPlay(out UnplayableReason reason, out AbstractModel? preventer)`（`CardModel.cs:1887`）依次检查：

1. **`CanPlayTargeting`**（`:1858`）→ `CanPlay()`
2. **`Hook.ShouldPlay(...)`**（`:1908`）→ 任何模型（含 Power/Relic/Curse 自己）可否决；否决时 `reason |= UnplayableReason.BlockedByHook`（UI 变灰并给原因）
3. **`IsPlayable`**（`:1912`，`protected virtual bool IsPlayable => true`，`:904`）

### 8.1 三种原版范式（按需选）

| 需求 | 写法 | 原版范例 |
|---|---|---|
| **永远不能打出**（诅咒/状态/血羹） | 加关键词 `CardKeyword.Unplayable` | `AscendersBane.cs:24-29`（`CardKeyword.Eternal + Unplayable + Ethereal`，构造 `base(-1, CardType.Curse, CardRarity.Curse, TargetType.None)`，`MaxUpgradeLevel => 0`、`CanBeGeneratedByModifiers => false`） |
| **条件不满足时不能打出**（鉴赏：饱食 ≥6） | 覆写 `protected override bool IsPlayable => 条件;` | `Clash.cs:20`（手牌全攻击才可打）、`GrandFinale.cs:20`（抽牌堆空才可打）、`HighFive.cs:18`（没有奥斯提时不可打） |
| **只要这张牌在手，别的牌都不能打**（相食 = 执迷） | 覆写 `public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)` | `Enthralled.cs:21`、`Normality.cs:40`、`VelvetChoker.cs:63`、`ChainsOfBindingPower.cs:76`、`SlothPower.cs:22`、`RingingPower.cs:64`、`EncorePower.cs:61` |

### 8.2 「相食」的完整实现（Enthralled 同款）

```csharp
public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Eternal };
public override int MaxUpgradeLevel => 0;
public override bool CanBeGeneratedByModifiers => false;
protected override bool ShouldGlowRedInternal => true;   // Enthralled 的红光

public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
{
    if (card.Owner != base.Owner) return true;
    if (base.Pile is null || base.Pile.Type != PileType.Hand) return true;
    if (card is Cannibalism) return true;     // 自己永远可打
    if (autoPlayType != AutoPlayType.None) return true;
    return false;
}
```

**不需要 Harmony patch**：`Hook.ShouldPlay` 已经由上面那两处调用。

### 8.3 `Hook.ShouldPlay` 的签名

```csharp
bool ShouldPlay(ICombatState combatState, CardModel card, out AbstractModel? preventer, AutoPlayType autoPlayType)
```

（来源 `docs/design/refs/引擎命令与钩子速查.txt` 的 Hook 全表，共 153 个钩子。）

---

## 9. 本项目会用到的钩子

全部 153 个见 `docs/design/refs/引擎命令与钩子速查.txt`。贪食用得到的：

| 钩子签名 | 用途 |
|---|---|
| `AfterCardExhausted(ICombatState, PlayerChoiceContext, CardModel card, bool causedByEthereal)` | 判断"主动消耗"（`causedByEthereal == false` + 是本人回合）→ 触发佳肴效果；也是「消化酶」「尽兴」的挂点 |
| `AfterCardDrawn(ICombatState, PlayerChoiceContext, CardModel card, bool fromHandDraw)` | 「灾荒」抽到时上饥涸；「流水宴」不需要它 |
| `AfterPlayerTurnStart(ICombatState, PlayerChoiceContext, Player)` | 「流水宴」回合开始吞食；「分子寿司」「土豆饼」的延时回合效果 |
| `AfterEnergyReset(ICombatState, Player)` | 同上（顺序与能量重置相关时要看它） |
| `BeforeHandDraw(ICombatState, Player, PlayerChoiceContext)` | 「代谢加速」改抽牌数 |
| `ModifyHandDraw(ICombatState, Player, decimal originalCardCount, out IEnumerable<AbstractModel> modifiers)` | 同上，改数字 |
| `ModifyMaxEnergy(ICombatState, Player, decimal amount)` | |
| `ShouldTakeExtraTurn(ICombatState, Player, out AbstractModel? source)` | 「血羹」的额外回合；`AfterTakingExtraTurn` 收尾 |
| `ShouldClearBlock(ICombatState, Creature, out AbstractModel? preventer)` | 「蜂蜜松饼」本回合不清除格挡；`BarricadePower`/`BlurPower`/`SturdyClamp` 同款 |
| `AfterCombatEnd(IRunState, ICombatState?, CombatRoom)` | 饱食回血、饥涸扣上限的结算点 |
| `BeforeCombatStart(IRunState, ICombatState?)` | 遗物"战斗开始加前菜到手中" |
| `ModifyEnergyCostInCombat(ICombatState, CardModel, decimal originalCost)` | 费用类效果 |
| `AfterDamageGiven(...)` / `AfterDamageReceived(...)` | 「现取现用」的"未被格挡"判断建议直接用 `DamageResult`（`BlockedDamage == 0`）而不是钩子 |

订阅方式（BaseLib）：`ModHelper.SubscribeForCombatHooks(id, del)` / `SubscribeForRunStateHooks(id, del)`；或者直接在 `PowerModel` 里覆写对应虚方法（`PowerModel.ShouldReceiveCombatHooks => true`，`PowerModel.cs:421`）。

---

## 10. 设计稿 28 张卡 → API 映射

> 「→」后面是要调的 API。所有"我方可直接复用"的都已核对过原版存在。

| 卡 | 关键实现 |
|---|---|
| **相食** 攻击/稀有/1c/随机4×8 | `TargetType.RandomEnemy` + `DamageVar(4m,Move)` + `HitCountVar(8)` + `AttackCommand.TargetingRandomOpponents(CombatState)`；手锁 = `ShouldPlay`（§8.2）；塞灾荒 = `CreateCard<Famine>(Owner)` + `CardPileCmd.AddGeneratedCardToCombat(..., PileType.Discard, ...)` + `CardCmd.PreviewCardPileAdd` |
| **鉴赏** 攻击/稀有/0c | `IsPlayable => SatietyAmount >= 6`；`DamageCmd.Attack(6m).WithHitCount(饱食层数).TargetingAllOpponents(CombatState)`；失去全部饱食 = `PowerCmd.Remove<SatietyPower>(Owner.Creature)`（或 `SetAmount(0)`） |
| **大快朵颐** 技能/稀有/3c | `CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, cardPlay)`；消耗手中所有佳肴 = 遍历 `PileType.Hand` 过滤 `is DelicacyCard` → `CardCmd.Exhaust(..., causedByEthereal: false)`；下回合能量 = `PowerCmd.Apply<EnergyNextTurnPower>(..., count, ...)` |
| **大宴会!** 技能/稀有/2c **消耗** | `CardSelectCmd.FromHand(..., new CardSelectorPrefs(TransformSelectionPrompt, 0, 手牌数), filter, this)` → 每张 `CardCmd.Transform(牌, 随机佳肴实例)`；随机佳肴 = `rng.WeightedNextItem(Delicacies, ...)`（`Rng.cs:319`）+ `CombatState.CreateCard(...)`；关键词 `CardKeyword.Exhaust` |
| **终盘** 能力/稀有/1c | 立即可结算饱食（= 调一次 `ResolveSatietyHeal()`）；"之后获得的饱食变饥涸"= 内部 flag（一个 `GluttonyInversionPower` 或 Power 的 `InitInternalData`），把"获得饱食"收口到一个 `FeedHelper.GainSatiety(player, n)`，内部按 flag 分流 |
| **流水宴** 能力/稀有/1c(升级固有) | `AfterPlayerTurnStart` → 取 `Hand` 最左 → 走统一 `FeedHelper.Consume(card)` → `CardPileCmd.Draw(ctx, 1, player)`；升级加 `CardKeyword.Innate`（`CanonicalKeywords` 里读 `IsUpgraded`） |
| **小菜** 攻击/罕见/0c | `AttackCommand.Targeting(play.Target)` + `GainSatiety(1)` + 本回合是否已获得饱食（记在自己身上或用一个 `SatietyThisTurnTrackerPower`）→ `CardPileCmd.Draw(ctx,1,player)` |
| **现取现用** 攻击/罕见/1c | `AttackCommand.Execute` 后用 `Results` 判断 `BlockedDamage == 0` → `CardPileCmd.AddGeneratedCardToCombat(随机佳肴, PileType.Hand, Owner)` |
| **忍耐** 技能/罕见/0c **消耗** | `CardSelectCmd.FromHand(..., new CardSelectorPrefs(某prompt, 2, 2), null, this)` → `CardCmd.ApplySingleTurnRetain(card)` + `card.EnergyCost.AddUntilPlayed(1)`（或 `AddThisCombat`，待定） |
| **上菜** 技能/罕见/1c | `CardPileCmd.Draw(ctx, 3, Owner)` → 抽到的牌里数佳肴张数 → `PowerCmd.ModifyAmount(ctx, 饥涸实例, -n, ...)` |
| **饮鸩止渴** 技能/罕见/1c(升级保留) | `PowerCmd.Apply<HungerPower>(..., 1, ...)`；"本回合把饥涸当饱食"= 一个 `SatietySubstitutePower`，让读取"饱食层数"的统一入口在该 power 存在时返回饥涸层数 |
| **尽兴** 能力/罕见/2c(升级1c) | `AfterCardExhausted` → 若 `card is DelicacyCard` → `CardPileCmd.Draw(ctx,1,player)`；费用用 `IfUpgradedVar` 或直接 `base(IsUpgraded?1:2,...)`（费用不能靠 DynamicVar，需在构造里按升级态给——实际用 `CanonicalCost`/`SetCustomBaseCost`） |
| **充饥** 攻击/普通/1c | 伤害 + 若 `HungerPower.Amount > 0` → `CardPileCmd.Draw`? 不：是"吞食手中随机一张" → 从 `Hand` 随机取一张 → `FeedHelper.Consume` |
| **夺食** 攻击/普通/2c | `DamageCmd.Attack(8m).WithHitCount(3).Targeting(play.Target)` + `PowerCmd.Apply<HungerPower>(...,2,...)` |
| **厌烦** 攻击/普通/1c | 伤害随"本场获得饥涸层数"增长 → 用 `CalculatedDamageVar` + 一个本场计数器（存 run/combat 内数据，`AbstractModel` 的 `InitInternalData` 序列化） |
| **祈愿** 技能/普通/0c **消耗** | 一个 `HungerImmunityPower`（本回合 `ModifyAmount` 拦截负向力量）；`CardKeyword.Exhaust` |
| **试作** 技能/普通/1c | `GainBlock` + 生成佳肴入手 + `CardCmd.ApplyKeyword(card, CardKeyword.Ethereal)` |
| **等待** 技能/普通/0c（升级加消耗） | `AfterCardExhausted` 钩子在自己被消耗时触发 → 但更稳的是**在 `OnExhaust`/钩子里判断 `card == this`**；`CardKeyword.Exhaust` 只在升级后加 |
| **芒果千层/肉排/桂花糕/分子寿司/蜂蜜松饼/火山芝士/土豆饼/线面** | 全部走 `AfterCardExhausted` + `causedByEthereal == false` + 本人回合；具体效果对应 `GainEnergy` / `CreatureCmd.Heal` / `CardPileCmd.Draw` / 延时 power / `ShouldClearBlock` / `TargetingAllOpponents` / `PowerCmd.Apply<StretchPower>` / `CreateClone` |
| **血羹** 技能/特殊 | `CardKeyword.Unplayable`（§8.1）；效果 = `PowerCmd.Apply<ExtraTurnPower>(ctx, Owner.Creature, 1m, Owner.Creature, null)`。**原版先例 `TheHangedMan.cs:26`（塔罗牌「倒吊人」，0 费 Token 消耗 + 自伤 6）**，说明额外回合在 Token 稀有度是被允许的 |
| **灾荒** 状态/特殊 | `CardKeyword.Unplayable` + `CurseCardPool` 注册 + `AfterCardDrawn` 判断 `card == this` → `PowerCmd.Apply<HungerPower>(2)` |
| **前菜** 技能/0c **消耗** | `CardSelectCmd.FromHand(prefs(0,3))` → 逐个 `FeedHelper.Consume`；`CardKeyword.Exhaust` |
| **品尝** 攻击/初始/1c | `AttackCommand.Targeting` + 若 `SatietyPower.Amount > 0` → `PowerCmd.ModifyAmount(-1)` + `PowerCmd.Apply<StrengthPower>(2)` |

**统一收口建议（D14）**：所有"吞食 / 获得饱食 / 获得饥涸 / 结算饱食"四件事都走 `FeedHelper` 静态类，一张卡一行调用。这样「终盘」的翻转、「饮鸩止渴」的替换、「消化酶」的触发只需改一个地方。

---

## 11. 坑清单（写码前读一遍）

1. `RandomEnemy` 的枚举注释是错的（§1.1）。
2. `CardSelectorPrefs` 在 `MegaCrit.Sts2.Core.CardSelection` 命名空间，不在 `Entities.Cards`。
3. `AttackCommand.Execute()` 忘了调 = 静默无效果（不报错）。
4. `CreatureCmd.Heal` 会被血条封顶，"饱食 20 回 20 血"实际只回缺口（这是设计上有意为之，不是 bug）。
5. `LoseMaxHp` 的 `amount` 传负数会抛；要"加上限"用 `GainMaxHp`。
6. `PowerCmd.Apply<T>` 的 `cardSource` 别传 null——传 `this`，否则卡面数值预览不对。
7. `PowerStackType.Counter` 才是"层数型"；用 `Single` 会让 `Amount` 恒为 1，饱食/饥涸必须是 `Counter`。
8. `PowerModel.AllowNegative` 默认 `false`：饱食若要能变负，必须显式覆写，且要想清楚 UI 显示。
9. 卡的费用**不能**用 `DynamicVar` 表达升级差异，要在构造函数里写 `base(IsUpgraded ? 1 : 2, ...)` 或改 `CardEnergyCost`。
10. 生成卡进手牌用 `CardPileCmd.AddGeneratedCardToCombat(..., PileType.Hand, Owner)`，**不要**用 `Add`（`Add` 是"已经存在于某处"的牌搬堆）。
11. `CardCmd.Exhaust` 的 `causedByEthereal:false` 才是"主动消耗"；虚无消耗要传 `true`，否则「消化酶」「尽兴」会误触发。

---

## 附：本篇引用的源文件

- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Entities.Cards/TargetType.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Commands/DamageCmd.cs`、`CardCmd.cs`、`CardPileCmd.cs`、`CardSelectCmd.cs`、`PowerCmd.cs`、`CreatureCmd.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Commands.Builders/AttackCommand.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.CardSelection/CardSelectorPrefs.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Entities.Cards/CardEnergyCost.cs`、`PileType.cs`、`CardPilePosition.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Entities.Players/PlayerCombatState.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Models/PowerModel.cs`、`CardModel.cs`
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Models.Powers/`（`EnergyNextTurnPower`、`ExtraTurnPower`、`StretchPower` 等）
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Models.Cards/`（`SwordBoomerang`、`Enthralled`、`AscendersBane`、`Clash`、`GrandFinale`、`HighFive`）
- `_reference/sts2_decompiled/MegaCrit.Sts2.Core.Random/Rng.cs:319`（`WeightedNextItem`）
