using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 流水席：1 费稀有能力。在你的回合开始时，消耗你手牌最左侧的牌，然后抽 2 张牌。
/// 升级为「固有」。
/// </summary>
public class FlowingBanquet : GluttonCard
{
    public FlowingBanquet() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<FlowingBanquetPower>(ctx, Owner.Creature,
            DynamicVars.Cards.IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
