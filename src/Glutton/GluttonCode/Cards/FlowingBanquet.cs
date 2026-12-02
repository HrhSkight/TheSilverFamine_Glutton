using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/// <summary>
/// 流水席：1 费稀有能力。每回合开始时，消耗你手中最左侧的一张牌，然后抽 2 张牌。
/// 「吃得越多，桌上换得越快」——把「消耗」从代价变成引擎。
/// </summary>
public class FlowingBanquet : GluttonCard
{
    public FlowingBanquet() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<FlowingBanquetPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
