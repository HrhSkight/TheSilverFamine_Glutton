using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Potions;

/// <summary>银溶液：将 3 张「银质餐刀」加入你的手牌。</summary>
/// <remarks>银质构筑的点火器：让「银枪列队 / 银质涟漪」开局就有素材。设计稿 v5 药水 2。</remarks>
public class SilverSolution : GluttonPotion
{
    private const int Count = 3;

    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (Owner.Creature?.CombatState is not { } combatState) return;

        for (int i = 0; i < Count; i++)
        {
            var knife = combatState.CreateCard<SilverKnife>(Owner);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, Owner);
        }
    }
}
