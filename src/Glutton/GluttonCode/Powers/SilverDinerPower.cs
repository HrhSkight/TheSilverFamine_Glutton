/**
 * SilverDinerPower（银之食客）—— 设计稿 R128 对应的能力：在你的回合开始时，
 * 将一张银质餐叉和一张银质餐刀加入手牌。
 *
 * 实现思路：
 * 1. 触发点 BeforeHandDraw（抽牌之前），理由同「铸银」：先造再抽，不吃手牌上限。
 * 2. 两张牌各自 CreateCard + AddGeneratedCardToCombat，保证都会走"生成卡牌"的钩子
 *    （例如「试吃」那类"生成时附加虚无"的效果不会误伤，这里是白板生成）。
 * 3. 每层对应每回合一套「餐叉 + 餐刀」（StackType.Counter）。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>银之食客：每回合免费铺 Amount 套银质 TOKEN。</summary>
public class SilverDinerPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;

        var ownerCombat = Owner.CombatState;
        if (ownerCombat == null)
            return;

        // 层数（Amount）= 每回合的「餐叉 + 餐刀」套数（重复打出同一张能力牌会叠加）。
        for (int i = 0; i < Amount; i++)
        {
            // 第一张：银质餐叉（能吞食手牌）。
            var fork = ownerCombat.CreateCard<Cards.SilverFork>(player);
            await CardPileCmd.AddGeneratedCardToCombat(fork, PileType.Hand, player);

            // 第二张：银质餐刀（群体小伤害 + 抽一张）。
            var knife = ownerCombat.CreateCard<Cards.SilverKnife>(player);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, player);
        }
    }

    /// <summary>描述里点名了「银质餐叉」「银质餐刀」，两张都要能预览。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<Cards.SilverFork>(),
        GluttonTips.CardPreview<Cards.SilverKnife>(),
    ];
}
