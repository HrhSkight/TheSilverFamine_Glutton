/**
 * SilverOven（银质烤箱）—— 设计稿 R134：1 费能力（罕见），在你的回合开始时，将一张随机「佳肴」加入你的手牌。
 * 升级：加入的佳肴是升级过的。
 *
 * 实现思路：
 * 1. 卡牌本体只挂 SilverOvenPower，并把"是否要升级过的佳肴"用 Amount 传过去
 *    （Amount = 0 普通、1 升级版），这样 Power 不需要回头读卡牌状态。
 * 2. 随机取牌逻辑在 Power 里（CardFactory.GetDistinctForCombat + GourmetCard 池）。
 * 3. 这张牌是"佳肴补给"，与「吞食」轴和「银质」轴都能接上，所以两边的标签都要打。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银质烤箱：每回合白送一份佳肴。</summary>
public class SilverOven : GluttonCard
{
    public SilverOven() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 未升级时 Amount = 0（普通佳肴）；升级后由 OnUpgrade 记为 1。
        await PowerCmd.Apply<SilverOvenPower>(ctx, Owner.Creature, _upgraded ? 1 : 0, Owner.Creature, this);
    }

    /// <summary>是否给升级过的佳肴。</summary>
    private bool _upgraded;

    /// <summary>升级：加入的佳肴改为升级过的（设计稿 R134 升级项）。</summary>
    protected override void OnUpgrade() => _upgraded = true;
}
