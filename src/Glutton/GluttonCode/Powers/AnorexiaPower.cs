using MegaCrit.Sts2.Core.Entities.Powers;

namespace Glutton.Powers;

/// <summary>
/// 厌食症：本回合无法获得「饱食」；本回合每获得 1 层「饥涸」，获得 Amount 点力量。
/// </summary>
/// <remarks>
/// 层数（Amount）= 每层饥涸换多少力量，由卡牌本身决定（默认 2，升级后 3）。
/// 注意口径：是"每获得 **一层**"，所以 <see cref="Mechanics.GluttonFeed.GainFamished"/>
/// 里要用 <c>Amount * 本次获得层数</c>，而不是每次调用只给一次（v0.3.2 反馈 8）。
/// </remarks>
public class AnorexiaPower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;
}
