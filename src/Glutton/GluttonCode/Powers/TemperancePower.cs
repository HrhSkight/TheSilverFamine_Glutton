/**
 * TemperancePower（节制）—— 纯标记能力。
 *
 * 真正改写规则的地方在 `FamishedPower.AfterCombatEnd`：看到这个 Power 就改用"扣血"
 * 代替"扣最大生命"。这里刻意不写任何钩子，保证规则只有一个出处。
 *
 * StackType 用 Single：它是开关型能力，叠两张不该有额外收益。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>节制：饥涸结算时扣血而不是扣生命上限。</summary>
public class TemperancePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>
    /// v0.5.4.3 反馈 30：「饥涸不再使你的力量减少」。
    /// FamishedPower 用 ModifyDamageAdditive 扣 -Amount，这里原样加回来抵消。
    /// </summary>
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack()) return 0m;
        if (Owner.Player is not { } player) return 0m;
        if (Mechanics.GluttonFeed.IsFamishedSuppressed(player)) return 0m;
        return Mechanics.GluttonFeed.Famished(player);
    }
}
