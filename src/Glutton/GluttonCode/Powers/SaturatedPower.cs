using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 饱和：你每回合首次吞食时，获得 Amount 点能量。
/// </summary>
/// <remarks>
/// 「每回合首次」用 `_lastTurn` 记回合号，而不是在回合开始重置布尔值 ——
/// 少一个钩子，也不会因为回合开始事件顺序问题漏判（与「枯树枝」同一套写法）。
/// 触发点用自建的 `OnEat`（`GluttonPower` 虚方法）而不是原版 `AfterCardExhausted`：
/// 后者无法区分「吞食」与「被虚无消耗」，会多给能量。
/// </remarks>
public class SaturatedPower : GluttonPower
{
    private int _lastTurn = -1;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task BeforeCombatStart()
    {
        _lastTurn = -1;
        return Task.CompletedTask;
    }

    public override async Task OnEat(PlayerChoiceContext ctx, CardModel card)
    {
        if (Owner?.Player is not { } player) return;
        if (player.PlayerCombatState is not { } state) return;
        if (Amount <= 0) return;

        if (_lastTurn == state.TurnNumber) return;
        _lastTurn = state.TurnNumber;

        await PlayerCmd.GainEnergy(Amount, player);
    }
}
