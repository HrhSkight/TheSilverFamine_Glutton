/**
 * SilverPlatingPower —— 「镀银」留下的标记：本回合该敌人受到的「银质」牌伤害提高。
 *
 * 实现思路：
 * 1. 只改"银质牌造成的伤害"，判定依据是伤害来源卡牌带不带 CardTag.Silver。
 * 2. 用 ModifyDamageMultiplicative 做百分比放大，返回值 = 1 + Amount/100。
 *    这样层数就是"百分比"，升级时让卡牌把 50 变成 75 即可，不用改 Power。
 * 3. 回合结束时自己消失（设计稿写的是"本回合"），所以在 AfterSideTurnEnd 里移除。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>「镀银」标记：持有的生物受到银质牌伤害时按百分比放大。</summary>
public sealed class SilverPlatingPower : GluttonPower
{
    /// <summary>减益，说明它是对敌方的负面效果（银质渗透等"有负面效果"判定会数到它）。</summary>
    public override PowerType Type => PowerType.Debuff;

    /// <summary>可叠加：多次镀银会叠加百分比。</summary>
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>
    /// 伤害放大：只有"银质牌造成的伤害"才吃这个加成。
    /// </summary>
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        // 只影响自己身上。
        if (target != base.Owner) return 1m;

        // 来源不是银质牌就不放大。
        if (!GluttonTags.IsSilver(cardSource)) return 1m;

        // 50 层 = +50%，返回 1.5。
        return 1m + base.Amount / 100m;
    }

    /// <summary>剩余回合数（含本回合）。由「镀银」在施加后写入。</summary>
    public int RemainingTurns = 1;

    /// <summary>v0.5.4.3 反馈 25：按剩余回合数过期，而不是固定一回合。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        // 只在自己这一侧的回合结束时计数。
        if (side != CombatSide.Player) return;

        RemainingTurns--;
        if (RemainingTurns > 0) return;

        await PowerCmd.Remove(this);
    }
}
