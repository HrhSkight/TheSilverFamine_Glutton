using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace Glutton.Relics;

/// <summary>
/// 保温盖：战斗结束时，饥涸造成的生命上限损失减半（向下取整）。
/// </summary>
/// <remarks>
/// 判定与减半逻辑在 <see cref="Powers.FamishedPower.AfterCombatEnd"/> 里
/// （那里才是真正扣上限的地方），遗物本身只是标记。
/// </remarks>
public class InsulatedLid : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}
