using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/// <summary>
/// 终盘：1 费稀有能力。立即结算一次饱食（正数回血 / 负数掉血，然后清零）；
/// 本场战斗内之后获得的饱食改为获得等量饥涸。升级为「保留」。
/// </summary>
public class FinalCourse : GluttonCard
{
    public FinalCourse() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await GluttonFeed.SettleSated(ctx, Owner);
        GluttonFeed.BeginConverting(Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
