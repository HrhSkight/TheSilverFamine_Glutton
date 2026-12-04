using MegaCrit.Sts2.Core.Entities.Powers;

namespace Glutton.Powers;

/// <summary>
/// 画饼充饥：本回合不受「饥涸」影响（不扣力量）。
/// </summary>
public class EmptyPromisePower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;
}
