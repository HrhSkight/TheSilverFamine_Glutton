using Glutton.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace Glutton.Patches;

/**
 * 保温盖 —— v0.5.4.3 反馈 29：不再只在战斗结束的饥涸结算里减半，而是**任何**失去最大生命都减半。
 *
 * 为什么打补丁而不是写在遗物里：原版的扣上限走 CreatureCmd.LoseMaxHp，遗物没有对应钩子；
 * 在唯一出口处改金额，规则只有一个出处，也不会和饥涸结算重复减半（那边已经删掉旧逻辑）。
 */
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.LoseMaxHp))]
internal static class InsulatedLidPatch
{
    private static void Prefix(Creature creature, ref decimal amount)
    {
        try
        {
            if (creature.Player is not { } player) return;
            if (player.GetRelic<InsulatedLid>() is null) return;
            if (amount <= 0m) return;

            // 向上取整：1 点也要减成 1，不因为取整变成 0。
            amount = Math.Ceiling(amount / 2m);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn("[Glutton] InsulatedLidPatch failed: " + e.Message);
        }
    }
}
