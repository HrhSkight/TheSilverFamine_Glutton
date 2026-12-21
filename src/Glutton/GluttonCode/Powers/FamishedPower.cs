using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 饥涸：Counter 型 Debuff。每层战斗内 -1 力量；战斗结束时每层 -1 最大生命（不致死）。
/// </summary>
public class FamishedPower : GluttonPower
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>等价于 StrengthPower 的负值实现：不额外挂 StrengthPower，避免图标/叠层互相打架。</summary>
    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (Owner != dealer) return 0m;
        if (!props.IsPoweredAttack()) return 0m;

        // 「画饼充饥」：本回合饥涸的减力量无效。
        if (Owner.Player is { } ownerPlayer && Mechanics.GluttonFeed.IsFamishedSuppressed(ownerPlayer)) return 0m;

        return -Amount;
    }

    /// <summary>敌人每次造成未被格挡的攻击伤害，失去 1 层饥涸（视为被吞食一层）。</summary>
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || Owner.Player is not { } player || Amount <= 0) return;
        if (result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return;
        if (dealer == null || dealer == Owner || Owner.Side != CombatSide.Player || dealer.Side != CombatSide.Enemy) return;

        await Mechanics.GluttonFeed.ConsumeFamishedLayer(choiceContext, player, null);
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        Creature? creature = Owner;
        int amount = Amount;
        if (creature == null || amount <= 0) return;

        // 只有玩家会失去最大生命；敌人身上的饥涸只体现为力量下降（回答4 · A3：「敌方也没法减血上限」）。
        if (!creature.IsPlayer) return;

        // 「节制」：把"掉上限"改写成"掉血"。规则集中在这一处，TemperancePower 本身是纯标记。
        if (creature.Powers.OfType<TemperancePower>().Any())
        {
            // Unpowered 让"无实体"之类的减伤不参与；不 Unblockable，所以格挡照常吃掉这一下。
            await CreatureCmd.Damage(
                new BlockingPlayerChoiceContext(), creature, amount, ValueProp.Unpowered, null, null);
            MainFile.Logger.Info(
                $"[Glutton] Famished settled as damage: -{amount} HP -> {creature.CurrentHp}/{creature.MaxHp}");
            return;
        }

        // 「保温盖」：饥涸造成的**生命上限**损失减半（向下取整，v0.5.6 遗物）。
        // 只作用于 LoseMaxHp 这一支 —— 「节制」把结算改成掉血时那是伤害、不是上限损失，不吃减半。
        // AfterCombatEnd 拿不到战斗中的 PlayerChoiceContext，用无操作上下文；
        // LoseMaxHp 内部已有 SetMaxHp(Math.Max(1, newMaxHp)) 保底，因此不会致死。
        await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), creature, amount, null);

        MainFile.Logger.Info($"[Glutton] Famished settled at combat end: -{amount} max HP -> {creature.MaxHp}");
    }
}
