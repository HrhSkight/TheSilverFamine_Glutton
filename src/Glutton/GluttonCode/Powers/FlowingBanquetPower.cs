using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 流水席：每回合开始（抽牌之前）消耗手中最左侧一张牌，然后抽 2 张。
/// 用 BeforeHandDraw 而不是 AfterPlayerTurnStart，是为了「先腾出手位再抽」，避免手牌上限挤掉抽牌。
/// </summary>
public class FlowingBanquetPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        var left = player.PlayerCombatState?.Hand.Cards.FirstOrDefault();
        if (left != null)
            await CardCmd.Exhaust(choiceContext, left);

        await CardPileCmd.Draw(choiceContext, 2 * Amount, player);
    }
}
