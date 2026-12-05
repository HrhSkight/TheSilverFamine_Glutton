using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Relics;

/// <summary>
/// 灾之庭（v5 新增，稀有）：战斗开始时把一张「灾荒」放进弃牌堆；
/// 每当你抽到「灾荒」，获得 1 层无实体。
/// </summary>
/// <remarks>
/// 这是把"灾荒"从纯惩罚变成资源的一件遗物：灾荒越多，无实体越多，
/// 正好和「噬灾」（消耗手牌里的灾荒换饱食）形成两条应对路线。
/// 抽到才触发，所以弃牌堆里的那张必须在战斗中被真正抽上来。
/// </remarks>
public class CourtOfCalamity : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    public override async Task BeforeCombatStart()
    {
        if (Owner.Creature?.CombatState is not { } combatState) return;

        var card = combatState.CreateCard<Famine>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Discard, Owner);
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (card is not Famine) return;
        if (card.Owner != Owner) return;
        if (Owner.Creature is null) return;

        await PowerCmd.Apply<IntangiblePower>(ctx, Owner.Creature, 1, Owner.Creature, null);
    }
}
