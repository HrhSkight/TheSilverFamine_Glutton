using Glutton.Api;
using Glutton.Cards;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Relics;

/// <summary>银质汤匙：每当你消耗一张「佳肴」，获得 1 层饱食。</summary>
/// <remarks>
/// 喂「消耗堆」这条轴，与 须尽欢 / 万宝之宴 / 保温盖 形成小循环。
/// 吞食本身也算主动消耗，所以吞佳肴时这张遗物会额外再给 1 层（设计稿原意即"每消耗一张"）。
/// </remarks>
public class SilverSpoon : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card,
        bool causedByEthereal)
    {
        if (card is not GourmetCard) return;
        if (card.Owner is { } owner && owner != Owner) return;
        if (Owner.Creature is null) return;

        await GluttonFeed.GainSated(choiceContext, Owner, 1, null);
    }
}
