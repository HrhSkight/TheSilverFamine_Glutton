using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 画饼充饥：在接下来的 Amount 回合内，把「饥涸」当作「饱食」使用。
/// 重复打出叠加 Amount（每层延长一回合），回合结束由本类重写的 AfterSideTurnEnd 倒计时。
/// </summary>
public class EmptyPromisePower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner == null || !participants.Contains(Owner))
            return;

        if (Amount > 1)
            await PowerCmd.Decrement(this);
        else
            await PowerCmd.Remove(this);
    }
}
