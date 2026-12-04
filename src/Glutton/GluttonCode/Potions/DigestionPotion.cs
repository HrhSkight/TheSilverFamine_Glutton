using MegaCrit.Sts2.Core.Entities.Cards;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Potions;

/// <summary>消化药水：获得 5 层饱食。</summary>
/// <remarks>把「饱食」当一次性资源用：应急回血 + 喂饱食联动牌。游戏设计稿 v5 药水 1。</remarks>
public class DigestionPotion : GluttonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await GluttonFeed.GainSated(choiceContext, Owner, 5, null);
    }
}
