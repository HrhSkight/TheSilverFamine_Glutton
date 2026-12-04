using MegaCrit.Sts2.Core.Entities.Cards;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Potions;

/// <summary>饕餮药剂：获得 1 层饥涸，抽 3 张牌，获得 2 点能量。</summary>
/// <remarks>
/// 饥涸的「主动付账」版：拿生命上限换 tempo，配合 理智坍塌 / 厌食症 可转为收益。
/// 设计稿 v5 药水 3。
/// </remarks>
public class GluttonyElixir : GluttonPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await GluttonFeed.GainFamished(choiceContext, Owner, 1, null);
        await CardPileCmd.Draw(choiceContext, 3, Owner);
        await PlayerCmd.GainEnergy(2, Owner);
    }
}
