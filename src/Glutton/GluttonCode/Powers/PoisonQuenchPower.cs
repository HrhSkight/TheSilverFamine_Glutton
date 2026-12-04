using MegaCrit.Sts2.Core.Entities.Powers;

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
}
