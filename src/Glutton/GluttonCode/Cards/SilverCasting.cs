/**
 * SilverCasting（铸银）—— 设计稿 R133：1 费能力（罕见），在你的回合开始时，
 * 将一张带「保留」的银质餐刀加入手牌。升级：获得「固有」。
 *
 * 实现思路：
 * 1. 卡牌本体不造牌，只挂 SilverCastingPower（造牌逻辑留给能力，便于以后做成"每回合 2 张"的强化版）。
 * 2. 没有数值变量：效果固定为 1 张/回合，所以卡面没有占位符。
 * 3. 升级加「固有」，保证第一回合就能开始堆刀。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>铸银：每回合免费得到的、能留住的银质餐刀。</summary>
public class SilverCasting : GluttonCard
{
    public SilverCasting() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

        /// <summary>v0.5.3 反馈第 2 条：天生带「虚无」，升级只做移除。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>v0.2.1 关联卡牌：每回合产出的「银质餐刀」。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverKnife>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 挂上能力即可，层数固定为 1。
        await PowerCmd.Apply<SilverCastingPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>v0.5.3 反馈第 2 条：改为「虚无」，升级后去除虚无（保留 1 费）。</summary>
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Ethereal);
}
