using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 灾涸伴身：本回合你受到的所有伤害减少 Amount 点（Apply 时按当时的饥涸层数定值）。
/// </summary>
/// <remarks>
/// 用 `ModifyDamageAdditive` 返回负值来减伤，是引擎给「临时减伤」留的正规口子
/// （原版 `IntangiblePower` 走的是另一条 `ModifyDamageMultiplicative` 乘 1 的路子，
/// 这里要的是「减固定值」而不是「减到 1」，所以用加法口）。
/// 层数不再变化：这张卡是一次性买一整回合的减伤，跟着 `TemporaryPower` 在己方回合结束移除。
/// </remarks>
public class DisasterCompanionPower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Owner is null || target != Owner) return 0m;
        if (amount <= 0m || Amount <= 0) return 0m;

        return -Math.Min((decimal)Amount, amount);
    }
}
