/**
 * 【实现思路】
 * 设计稿「餐前准备」：1 费普通技能，消耗。
 * v0.2 改动（`v0.2预改动.txt` #9）：把「将 2(3) 张银质餐刀加入你的手牌」
 * 改成「将 1(2) 张银质餐刀和 1 张银质餐叉加入你的手牌」。
 *
 * 它是银质轴最直接的「起爆器」：一张牌同时铺出「输出向」的餐刀与「防御向」的餐叉，
 * 后面接「银质斩击」「银质涟漪」「银质餐具」都能立刻吃到成长。
 *
 * 实现要点：
 *   1) 餐刀张数走 IntVar("Knives", 1)，升级 +1 → 2，描述与代码同源；
 *   2) 餐叉固定 1 张（设计稿没给它升级位），走同一个造牌路径；
 *   3) 顺带作用在「银质餐具」上：两张牌都能被吞食，等于一次性喂两次饱食/格挡；
 *   4) 自身「消耗」，避免反复铺场把池子撑爆。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

public class PrepBeforeDinner : GluttonCard
{
    public PrepBeforeDinner() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>消耗：这张牌只用来起爆一次。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>餐刀张数：1（升级 2）。餐叉固定 1 张，所以不进变量。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Knives", 1)];

    /// <summary>v0.2.1 关联卡牌：本牌会铺出的两种 TOKEN。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverKnife>(),
        GluttonTips.CardPreview<SilverFork>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var state = Owner.Creature.CombatState;
        if (state == null)
            return;

        // v0.9.5：这张牌现在铺出的**所有**卡都是升级后的版本。
        // 升级必须在进堆前做（进堆后卡牌变为不可变，UpgradeInternal 会抛）。
        for (int i = 0; i < DynamicVars["Knives"].IntValue; i++)
        {
            var knife = CardGift.Create<SilverKnife>(Owner);
            knife.UpgradeInternal(silent: true);
            knife.FinalizeUpgradeInternal();
            await CardGift.Give(Owner, knife);
        }

        // 第二步：固定再给 1 张餐叉（同样升级）。
        var fork = CardGift.Create<SilverFork>(Owner);
        fork.UpgradeInternal(silent: true);
        fork.FinalizeUpgradeInternal();
        await CardGift.Give(Owner, fork);
    }

    /// <summary>升级：餐刀 1 张 → 2 张。</summary>
    protected override void OnUpgrade() => DynamicVars["Knives"].UpgradeValueBy(1m);
}
