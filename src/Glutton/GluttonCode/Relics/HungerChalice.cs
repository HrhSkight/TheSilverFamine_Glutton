using MegaCrit.Sts2.Core.Rooms;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace Glutton.Relics;

/// <summary>饥饿圣杯：若战斗结束时你的饱食层数不少于 15，获得 2 点最大生命。</summary>
/// <remarks>长战斗奖励 —— 「溢出转上限」被否决（v0.2 讨论 D6）后的替代出口。</remarks>
public class HungerChalice : GluttonRelic
{
    private const int Threshold = 15;
    private const int Bonus = 2;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner.Creature is null) return;
        if (GluttonFeed.Sated(Owner) < Threshold) return;

        await CreatureCmd.GainMaxHp(Owner.Creature, Bonus);
        MainFile.Logger.Info($"[Glutton] HungerChalice granted +{Bonus} max HP (sated >= {Threshold}).");
    }
}
