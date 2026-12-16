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
        // 注意：ModifyDamageAdditive 返回的是「增量」，不是修改后的总量（原版契约返回 0m）。
        // 之前这里返回 amount，引擎会 num += amount，导致持有本遗物时所有伤害（含敌方与能力伤害）
        // 都被翻倍——v0.5.5.0 反馈第 4 条的根因（多人下更明显）。
        if (Owner.Creature is null || dealer != Owner.Creature) return 0m;
        if (cardSource is null || !GluttonTags.IsSilver(cardSource)) return 0m;

        return Bonus;
    }
}
