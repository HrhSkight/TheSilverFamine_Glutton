using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Potions;

/// <summary>饕餮溶剂：获得 2 层饥涸，获得 2 点能量，抽 3 张牌。</summary>
/// <remarks>
/// 设计稿 v5「角色设定」药水第 3 条（v4 草案是 1 层饥涸、名叫「饕餮药剂」，v5 已改）。
/// 饥涸的「主动付账」版：拿生命上限换 tempo。
/// </remarks>
public class GluttonySolvent : GluttonPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await GluttonFeed.GainFamished(choiceContext, Owner, 2, null);
        await PlayerCmd.GainEnergy(2, Owner);
        await CardPileCmd.Draw(choiceContext, 3, Owner);
    }
}
