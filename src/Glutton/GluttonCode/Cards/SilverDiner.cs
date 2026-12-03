/**
 * SilverDiner（银之食客）—— 设计稿 R128：1 费能力（稀有），在你的回合开始时，
 * 将一张银质餐叉和一张银质餐刀加入手牌。升级：获得「固有」。
 *
 * 实现思路：
 * 1. 卡牌本体只挂 SilverDinerPower，造牌逻辑在能力里（便于后续做升级版/多人版）。
 * 2. 没有数值变量：固定 2 张/回合。
 * 3. 稀有度是稀有：它等于每回合「1 次吞食机会 + 1 次群体伤害」，是银质轴的长期发动机。
 * 4. 升级加「固有」（设计稿 R128 升级项）。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银之食客：把银质 TOKEN 当日常口粮发。</summary>
public class SilverDiner : GluttonCard
{
    public SilverDiner() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>v0.2.1 关联卡牌：每回合产出的餐叉与餐刀。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverFork>(),
        GluttonTips.CardPreview<SilverKnife>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 层数固定 1：能力内部按"每回合两张"实现，不靠层数叠加。
        await PowerCmd.Apply<SilverDinerPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：获得「固有」（设计稿 R128）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
