/**
 * SilverCastingPower（铸银）—— 在你的回合开始时，将 Amount 张带「保留」的银质餐刀加入手牌。
 *
 * 实现思路：
 * 1. 触发点用 BeforeHandDraw（抽牌之前）：先造牌再抽牌，避免手牌满时新牌被吞掉。
 * 2. 造的牌交给 CardGift.GiveToHand（它负责造实例 + CardCmd.ApplyKeyword 挂「保留」+ 进手牌）——
 *    此时牌还没进堆（可变状态），所以不会被 AssertMutable 拦住。
 * 3. StackType.Counter：每层对应每回合多造 1 张餐刀，重复打出叠加层数。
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

/// <summary>铸银：每回合白送 Amount 张能留住的银质餐刀。</summary>
public class SilverCastingPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        // 只在自己的回合生效（BeforeHandDraw 对每个玩家都会广播）。
        if (player != Owner.Player)
            return;

        // 不在战斗里就跳过（CardGift 拿不到 CombatState 会抛，这里先挡掉）。
        if (Owner.CombatState == null)
            return;

        // 层数（Amount）= 每回合造出的银质餐刀张数。
        // 「保留」用 CardGift 加：它走 CardCmd.ApplyKeyword（= AddKeyword + 刷新桌面上的牌），
        // 老写法 `knife.AddKeyword` 只改数据，手牌上的徽章要等重绘才出现。
        for (int i = 0; i < Amount; i++)
        {
            await CardGift.GiveToHand<Cards.SilverKnife>(player, CardKeyword.Retain);
        }
    }

    /// <summary>描述里点名了「银质餐刀」，悬停时要能把那张卡面拿给玩家看。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips => [GluttonTips.CardPreview<Cards.SilverKnife>()];
}
