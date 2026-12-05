using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/// <summary>
/// 吸收：每当饱食层数发生变化（获得或失去），本回合获得 Amount × 变化量 点敏捷，回合结束扣回。
/// </summary>
/// <remarks>
/// 「本回合获得」的敏捷同样不能用抽象类 `TemporaryDexterityPower` 表达，
/// 这里自己记账（`_grantedThisTurn`），回合结束时反向施加一次清干净。
/// 与 <see cref="AnorexiaPower"/> 的区别：那是「获得饥涸」触发、只在当回合有效；
/// 这张是常驻能力，每回合都能重新触发。
/// </remarks>
public class AbsorbPower : GluttonPower
{
    private int _grantedThisTurn;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player) _grantedThisTurn = 0;
        return Task.CompletedTask;
    }

    public override async Task OnSatedChanged(PlayerChoiceContext ctx, int delta)
    {
        if (delta == 0 || Amount <= 0) return;
        if (Owner is null) return;

        int gain = Math.Abs(delta) * Amount;
        _grantedThisTurn += gain;
        await PowerCmd.Apply<DexterityPower>(ctx, Owner, gain, Owner, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner is not null && participants.Contains(Owner) && _grantedThisTurn > 0)
        {
            await PowerCmd.Apply<DexterityPower>(ctx, Owner, -_grantedThisTurn, Owner, null);
            _grantedThisTurn = 0;
        }
    }
}
