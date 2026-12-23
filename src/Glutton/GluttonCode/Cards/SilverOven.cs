/**
 * SilverOven（银质烤箱）—— 设计稿 R134：1 费能力（罕见），在你的回合开始时，
 * 将一张随机「佳肴」加入你的手牌。升级：加入的是升级过的佳肴。
 *
 * 实现思路：
 * 1. 每次打出的卡牌把（+1 层，是否升级）记到 SilverOvenPower 的分层列表中；
 *    普通与升级烤箱各自生成对应版本的佳肴，未升级版本不会被升级版本的效果替代。
 *    —— 这里踩过一个坑：v0.1.3 曾把升级态当成 Amount 传（0 = 普通、1 = 升级），
 *       但 PowerCmd.Apply 在 amount <= 0 时**根本不会把能力挂上去**，于是未升级的
 *       烤箱打出后毫无效果（用户反馈 #2）。所以 Amount 只用来计数，升级态走列表。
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
        // 挂能力并记录这一层的升级态。Amount 固定 +1 —— 传 0 的话 PowerCmd.Apply 会直接跳过。
        var oven = await PowerCmd.Apply<SilverOvenPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
        oven?.AddLayer(_upgraded);
    }

    /// <summary>是否给升级过的佳肴。</summary>
    private bool _upgraded;

    /// <summary>升级：加入的佳肴改为升级过的（设计稿 R134 升级项）。</summary>
    protected override void OnUpgrade() => _upgraded = true;
}
