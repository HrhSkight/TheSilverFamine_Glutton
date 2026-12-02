using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 芒果千层：3 费 TOKEN 佳肴（技能）。主动消耗时获得 3 点能量（升级 5）。
/// 作为「佳肴」，它的价值在于被「吞食」，直接打出只是把 3 费换回 3 费。
/// </summary>
public class MangoThousandLayer : GourmetCard
{
    public MangoThousandLayer() : base(3, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar("Energy", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Energy"].UpgradeValueBy(2m);
}
