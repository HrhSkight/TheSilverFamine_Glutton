using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 报菜名：1 费罕见技能。抽 3 张牌（升级 4），每抽到一张「佳肴」就失去 1 层饥涸。
/// </summary>
public class MenuCall : GluttonCard
{
    public MenuCall() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(3),
        new PowerVar<FamishedPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var drawn = await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);
        int gourmet = drawn.Count(c => c is GourmetCard);
        if (gourmet > 0)
            await GluttonFeed.LoseFamished(ctx, Owner, gourmet * DynamicVars["FamishedPower"].IntValue, this);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
