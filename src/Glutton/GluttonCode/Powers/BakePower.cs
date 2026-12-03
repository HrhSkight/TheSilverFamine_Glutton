using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 「烘焙」的延迟结算载体：下个回合开始（抽牌之前）把 Amount 张随机佳肴塞进手牌，然后自毁。
/// 与 SilverReloadPower 同一套写法。
/// </summary>
public class BakePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        await GourmetKit.AddRandomToHand(choiceContext, player, Amount);
        await PowerCmd.Remove(this);
    }
}
