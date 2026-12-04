/**
 * MindCollapsePower（理智坍塌）—— 每层饥涸给你 `Amount` 点力量。
 *
 * 实现要点：
 * 1. 只结算**增量**：`delta * Amount`。饥涸 +2 就 +4 力量；被吞食抵扣一层就 -2 力量。
 *    这样它不会覆盖遗物/药水/其他牌给的力量。
 * 2. 负 delta 用同一个 `PowerCmd.Apply` 走（传负数即扣减），不需要单独的 `Remove` 分支，
 *    原版 `StrengthPower` 本身支持负数叠层。
 * 3. `Amount` 是"每层饥涸折多少力量"（基础 2，升级后 3），由卡牌打出时传入。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/// <summary>理智坍塌：饥涸换力量。</summary>
public class MindCollapsePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task OnFamishedChanged(PlayerChoiceContext ctx, int delta)
    {
        if (delta == 0 || Owner is not { } owner)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(ctx, owner, delta * Amount, owner, null);
    }
}
