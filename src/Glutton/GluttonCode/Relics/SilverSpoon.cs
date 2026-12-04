using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Relics;

/// <summary>银质汤勺：每当你消耗一张「佳肴」，获得 2 点格挡。</summary>
/// <remarks>
/// 设计稿 v5「角色设定」特殊遗物第 2 条。喂「消耗堆」这条轴：
/// 须尽欢 / 熔炉 / 线面 都在消耗佳肴，格挡正好补贪食最缺的生存。
/// </remarks>
public class SilverSpoon : GluttonRelic
{
    private const decimal Block = 2m;

    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card,
        bool causedByEthereal)
    {
        if (card is not GourmetCard) return;
        if (card.Owner is { } owner && owner != Owner) return;
        if (Owner.Creature is null) return;

        await CreatureCmd.GainBlock(Owner.Creature, Block, ValueProp.Move, null);
    }
}
