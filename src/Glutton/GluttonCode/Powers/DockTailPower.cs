using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 断尾：每当你损失生命值时，优先消耗饱食层数抵扣，而不是扣生命。
/// </summary>
/// <remarks>
/// 引擎的扣血链路是 `ModifyHpLostBeforeOsty`（同步、可改数值）→ 实际扣血 →
/// `AfterModifyingHpLostBeforeOsty`（async、无参）。所以这里分两步：
/// 同步钩子算出"要吃掉多少层饱食"并记账，紧接着的 async 钩子再真正扣层数。
/// </remarks>
public class DockTailPower : GluttonPower
{
    private decimal _pendingSated;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyHpLostBeforeOsty(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner) return amount;
        if (Owner?.Player is not { } player) return amount;
        if (amount <= 0m) return amount;

        int sated = GluttonFeed.Sated(player);
        if (sated <= 0) return amount;

        // 同一次扣血窗口里若本钩子被派发多次（多人下探伤回执：异步钩子被同步扣血路径咨询两遍），
        // 已经记账的部分不能再二次消费同一层饱食。
        decimal available = sated - _pendingSated;
        if (available <= 0m) return amount;

        decimal consume = Math.Min(available, amount);
        // 伤害预览（timing != None）会反复调用本钩子，只有真正结算时才记账，
        // 否则预览一次就多扣一次饱食。
        if (timing == DamagePreviewTiming.None)
        {
            _pendingSated += consume;
        }

        return amount - consume;
    }

    public override async Task AfterModifyingHpLostBeforeOsty()
    {
        if (_pendingSated <= 0m) return;
        if (Owner?.Player is not { } player) return;

        decimal consume = _pendingSated;
        _pendingSated = 0m;

        // 探伤 2026-12-16：多人下同一个钩子可能被派发两遍，_pendingSated 会累加到超过当前饱食层数，
        // 直接 Apply -consume 会把饱食打成负数。结算前按实际拥有量封顶。
        decimal affordable = Math.Max(0, GluttonFeed.Sated(player));
        consume = Math.Min(consume, affordable);
        if (consume <= 0m) return;

        await PowerCmd.Apply<SatedPower>(
            new BlockingPlayerChoiceContext(), Owner, -consume, Owner, null);

        // 同样要通知「吸收」（v0.9.2 反馈 2）。
        await GluttonFeed.NotifySatedChanged(new BlockingPlayerChoiceContext(), player, -(int)consume);
    }
}
