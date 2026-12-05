/**
 * SilverCastingPower（铸银）—— 设计稿 R133 对应的能力：在你的回合开始时，将一张带「保留」的银质餐刀加入手牌。
 *
 * 实现思路：
 * 1. 触发点用 BeforeHandDraw（抽牌之前）：先造牌再抽牌，避免手牌满时新牌被吞掉。
 * 2. 造的牌用 CombatState.CreateCard<T>(Player)，拿到后立刻 AddKeyword(CardKeyword.Retain) ——
 *    此时牌还没进堆（可变状态），所以不会被 AssertMutable 拦住。
 * 3. 每回合只造一张，不叠加（StackType.Single），所以重复打出「铸银」只是刷新层数。
 * 4. 没有数值变量：这是固定效果的引擎式能力，卡面不需要数字。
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

/// <summary>铸银：每回合白送一张能留住的银质餐刀。</summary>
public class SilverCastingPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        // 只在自己的回合生效（BeforeHandDraw 对每个玩家都会广播）。
        if (player != Owner.Player)
            return;

        var combatStateOfOwner = Owner.CombatState;
        if (combatStateOfOwner == null)
            return;

        // 造一张银质餐刀，并给它挂上「保留」。
        var knife = combatStateOfOwner.CreateCard<Cards.SilverKnife>(player);
        knife.AddKeyword(CardKeyword.Retain);

        // 直接进手牌（AddGeneratedCardToCombat 会处理"生成"相关的钩子与视觉）。
        await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, player);
    }

    /// <summary>描述里点名了「银质餐刀」，悬停时要能把那张卡面拿给玩家看。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips => [GluttonTips.CardPreview<Cards.SilverKnife>()];
}
