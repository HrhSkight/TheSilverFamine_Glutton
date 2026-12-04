using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace Glutton.Relics;

/// <summary>餐铃：本场战斗你第一次吞食时，获得的饱食层数翻倍（每场一次）。</summary>
/// <remarks>
/// 翻倍逻辑在 <see cref="Mechanics.GluttonFeed.Eat"/> 里做（必须在 GainSated 之前改数值），
/// 遗物这边只负责"本场是否已触发"的状态位。
/// </remarks>
public class DinnerBell : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    /// <summary>本场战斗是否已经翻倍过。</summary>
    public bool ConsumedFirstEat { get; private set; }

    public override Task BeforeCombatStart()
    {
        ConsumedFirstEat = false;
        return Task.CompletedTask;
    }

    public void MarkFirstEatConsumed() => ConsumedFirstEat = true;
}
