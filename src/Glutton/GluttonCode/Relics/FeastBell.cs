using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Relics;

/// <summary>盛宴之钟：如果你在一回合内吞食了五次，获得一个额外回合（每场战斗一次）。</summary>
/// <remarks>
/// 设计稿 v5「角色设定」特殊遗物第 7 条——**按单回合计数**（v4 草案是"每场第 5 次"，v5 已改）。
/// 额外回合是完整回合（重置 3 能量 + 抽 5 张），用原版 <see cref="ExtraTurnPower"/> 实现。
/// </remarks>
public class FeastBell : GluttonRelic, IGluttonEatListener
{
    private const int Threshold = 5;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override bool IsUsedUp => _granted;

    public override bool ShowCounter => !_granted;

    public override int DisplayAmount => _countThisTurn;

    private int _lastTurn = -1;
    private int _countThisTurn;
    private bool _granted;

    public override Task BeforeCombatStart()
    {
        _lastTurn = -1;
        _countThisTurn = 0;
        _granted = false;
        Status = RelicStatus.Normal;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    /// <summary>新回合开始：把「本回合已吞食次数」清零并刷新显示。</summary>
    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _granted) return Task.CompletedTask;

        _lastTurn = Owner.PlayerCombatState?.TurnNumber ?? -1;
        _countThisTurn = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public async Task OnGluttonEat(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> eaten,
        int satedValue)
    {
        if (player != Owner || _granted) return;
        if (Owner.PlayerCombatState is not { } combatState) return;

        int turn = combatState.TurnNumber;
        if (turn != _lastTurn)
        {
            _lastTurn = turn;
            _countThisTurn = 0;
        }

        _countThisTurn++;
        InvokeDisplayAmountChanged();
        if (_countThisTurn < Threshold) return;

        _granted = true;
        Status = RelicStatus.Disabled;
        InvokeDisplayAmountChanged();
        await PowerCmd.Apply<ExtraTurnPower>(ctx, Owner.Creature, 1, Owner.Creature, null);
    }
}
