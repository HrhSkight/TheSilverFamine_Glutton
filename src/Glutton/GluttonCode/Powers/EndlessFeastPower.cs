using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>饱食终日：每回合开始（抽牌之前）获得 Amount 层饱食。</summary>
public class EndlessFeastPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;
        await GluttonFeed.GainSated(choiceContext, player, Amount, null);
    }
}
