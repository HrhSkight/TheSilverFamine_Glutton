using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Potions;

/// <summary>饱和药水：获得 5 层饱食，并获得 1 点能量。</summary>
/// <remarks>设计稿 v5「角色设定」药水第 1 条。</remarks>
public class SaturationPotion : GluttonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await GluttonFeed.GainSated(choiceContext, Owner, 5, null);
        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, Owner);
    }
}
