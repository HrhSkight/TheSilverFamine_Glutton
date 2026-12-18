/**
 * SilverPlatingPower —— 「镀银」留下的标记：若干回合内该敌人受到的「银质」牌伤害提高。
 *
 * v0.5.4.10 反馈 1：反馈指出「重复叠加时，累加的应当是持续时间而非加成数值」，
 * 且「词条无法正常显示，会直接暴露 {Turns}」。原实现把 Amount 当百分比、回合数放在独立字段，
 * 于是每次 Apply 都会把百分比越叠越高，而 {Turns} 在 PowerModel 里没有任何注入口。
 *
 * 现在的口径（与设计稿「本回合与之后 N 个回合」一致）：
 * 1. **Amount = 剩余回合数**，`PowerStackType.Counter` 天然就是「再次施加 = 延长持续时间」，
 *    也符合原版持续型 debuff（虚弱/易伤）的惯例；到期用 `PowerCmd.TickDownDuration` 递减。
 * 2. 加成百分比放进 `SilverBonus`，重复施加只取较大值（升级版的 75% 能把旧的 50% 顶上去），
 *    但不会累加。
 * 3. 描述里的 `{SilverBonus}` 由 `Description` 覆写注入；`{Amount}` 由引擎自动注入。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>「镀银」标记：持有的生物受到银质牌伤害时按固定百分比放大。</summary>
public sealed class SilverPlatingPower : GluttonPower
{
    /// <summary>减益，说明它是对敌方的负面效果（银质渗透等"有负面效果"判定会数到它）。</summary>
    public override PowerType Type => PowerType.Debuff;

    /// <summary>可叠加：叠加的是剩余回合数（Amount）。</summary>
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>银质伤害加成百分比。重复施加取较大值，不累加。</summary>
    public int SilverBonus = 25;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SilverBonus", 25)];

    /// <summary>描述需要额外注入百分比；回合数由引擎按 Amount 注入。</summary>
    public override LocString Description
    {
        get
        {
            LocString description = new("powers", base.Id.Entry + ".description");
            description.Add("SilverBonus", SilverBonus);
            return description;
        }
    }

    /// <summary>伤害放大：只有"银质牌造成的伤害"才吃这个加成。</summary>
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        // 只影响自己身上。
        if (target != base.Owner) return 1m;

        // 来源不是银质牌就不放大。
        if (!GluttonTags.IsSilver(cardSource)) return 1m;

        // 50 = +50%，返回 1.5。
        return 1m + SilverBonus / 100m;
    }

    /// <summary>按剩余回合数过期（Amount 就是回合数，归零时引擎自动移除）。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        // 只在自己这一侧的回合结束时计数。
        if (side != CombatSide.Player) return;

        await PowerCmd.TickDownDuration(this);
    }
}
