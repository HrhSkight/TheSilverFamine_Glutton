using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Potions;

/// <summary>饱和药水：获得 5 层饱食。</summary>
/// <remarks>设计稿 v5「角色设定」药水第 1 条（v4 草案里叫「消化药水」，以 v5 为准）。</remarks>
public class SaturationPotion : GluttonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await GluttonFeed.GainSated(choiceContext, Owner, 5, null);
    }
}
