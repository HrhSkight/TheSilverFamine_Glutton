using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「终盘」（R24）：1 费稀有能力，立即结算一次饱食；
 * 在本场战斗中，你获得的饱食将变为饥涸（升级为「保留」）。
 * 它是「饱食 → 饥涸」的开关：把"攒饱食等回血"的玩法强行切到"我要开始付代价了"，
 * 因此它结算之后的所有产饱食效果都会反噬，玩家必须在合适的回合按下这个开关。
 * 实现要点：
 *   1) 结算交给 GluttonFeed.SettleSated：负责"按饱食层数回/掉血并清零"；
 *   2) 转化由可见能力 FinalCoursePower 承载，"获得饱食"会被 GluttonFeed 改写成"获得等量饥涸"；
 *   3) 能力在战斗结束后随战斗状态清理，不需要手动清理；
 *   3) 这张牌没有数值，所以 CanonicalVars 不需要任何变量，升级只加关键词「保留」。
 */
public class FinalCourse : GluttonCard
{
    public FinalCourse() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：立刻结算一次饱食 —— 正数回血、负数掉血，**层数保持原样不消耗**。
        // 用户口径（m02853）：终盘只是把层数折现成血量，不是把层数花掉。
        await GluttonFeed.SettleSated(ctx, Owner);

        // 第二步：挂上可见能力——本场战斗后续获得的饱食全部变成饥涸。
        await PowerCmd.Apply<FinalCoursePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：获得「保留」，让这张关键开关能跨回合留着。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
