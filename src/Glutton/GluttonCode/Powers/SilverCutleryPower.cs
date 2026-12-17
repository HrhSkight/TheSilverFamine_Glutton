/**
 * SilverCutleryPower（银质餐具）—— 设计稿 R131 对应的能力：每当你**吞食**一张牌，获得 4 点格挡（升级 6）。
 *
 * 实现思路：
 * 1. 触发点用自建的 OnEat 钩子（GluttonPower 虚方法），而不是原版的 AfterCardExhausted ——
 *    因为后者无法区分"吞食"与"被狼吞虎咽 / 虚无消耗"，会多给格挡。
 * 2. 每张牌给一次格挡：GluttonFeed.Eat 是逐张循环调 OnEat 的，所以一次吞 3 张就给 3 次。
 * 3. 格挡数量存在 Amount 里（由卡牌的 IntVar 传入），调平衡只改卡面数字。
 * 4. 用 ValueProp.Unpowered：这份格挡来自能力而非卡牌出牌，不该再吃"格挡加成"类的修正。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>银质餐具：把"吞食"这种资源行为换成防御。</summary>
public class SilverCutleryPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    /// <summary>每吞食一张牌结算一次格挡。</summary>
    public override async Task OnEat(PlayerChoiceContext ctx, CardModel card)
    {
        // 只对自己的主人生效（能力挂在玩家身上时 Owner 是玩家生物）。
        if (Owner.Player is null)
            return;

        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}
