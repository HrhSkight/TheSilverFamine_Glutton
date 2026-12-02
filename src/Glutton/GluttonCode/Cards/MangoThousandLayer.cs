using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/// <summary>芒果千层：0 费 TOKEN 佳肴（技能）。主动消耗时获得 3 点能量，自身消耗。</summary>
public class MangoThousandLayer : GourmetCard
{
    public MangoThousandLayer() : base(0, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(3, Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
