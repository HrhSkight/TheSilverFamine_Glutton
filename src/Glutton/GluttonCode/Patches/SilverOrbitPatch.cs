using Glutton.Vfx;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Glutton.Patches;

/**
 * 银质环绕占位（v0.5.7.0）：在每个玩家角色节点完成初始化后挂上 SilverOrbitVfx。
 * 只处理玩家本人的主角色（Entity.Player.Creature == 该节点实体），宠物/召唤物不挂。
 */
[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class SilverOrbitPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCreature __instance)
    {
        if (__instance.Entity?.Player is not { } player)
        {
            return;
        }

        if (!ReferenceEquals(player.Creature, __instance.Entity))
        {
            return;
        }

        __instance.AddChildSafely(new SilverOrbitVfx { Creature = __instance });
    }
}
