using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Relics;

/// <summary>银质泪滴：你的所有「银质」卡牌造成的伤害增加 2。</summary>
/// <remarks>
/// 用 <see cref="AbstractModel.ModifyDamageAdditive"/> 加算，只在伤害来源是我们自己的
/// 银质牌时生效，<see cref="ValueProp.Unpowered"/> 这类"不受任何修正"的伤害不碰。
/// </remarks>
public class SilverTear : GluttonRelic
{
    private const decimal Bonus = 2m;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Owner.Creature is null || dealer != Owner.Creature) return amount;
        if (cardSource is null || !GluttonTags.IsSilver(cardSource)) return amount;

        return amount + Bonus;
    }
}
