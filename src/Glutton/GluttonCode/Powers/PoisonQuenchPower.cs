using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 饮鸩止渴：本回合把「饥涸」当作「饱食」使用。
/// </summary>
/// <remarks>
/// 它既是"解读层"的开关也是"数值层"的开关：
/// 1) <see cref="Mechanics.GluttonFeed.Sated"/> 会把饥涸层数加到饱食上；
/// 2) <see cref="FamishedPower.ModifyDamageAdditive"/> 在本能力存在时不再扣力量 ——
///    否则玩家会觉得"我把饥涸当饱食了，怎么力量还在掉"（v0.3.2 反馈 2 的原话）。
/// </remarks>
public class PoisonQuenchPower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;

    /// <summary>
    /// v0.5.4.3 反馈 24：「饥涸视为敏捷」——获得格挡时按当前饥涸层数额外加成。
    /// </summary>
    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner) return 0m;
        return Mechanics.GluttonFeed.Famished(Owner.Player!);
    }
}
