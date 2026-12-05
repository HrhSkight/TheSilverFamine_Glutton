using Glutton.Mechanics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;

namespace Glutton.Patches;

/**
 * 【为什么需要这个补丁】
 * GluttonFeed 里有一批"本场战斗/本回合"的计数（本场银质牌数、本回合银质牌数、本场累计饥涸、
 * 终盘转化标记、一次出牌的去重集合）。它们全是 static 的：
 *
 *  - 键里带 PlayerCombatState，换战斗后旧键自然取不到 → 数值上不会串场；
 *  - 但"取不到"不等于"被释放"：static 字典会把整局的 PlayerCombatState 连同其五个牌堆里的
 *    全部 CardModel 一直钉在内存里。单人几十场战斗还能忍，四人合作一局上百场战斗时只涨不落。
 *  - 并且这些表不在引擎的校验和覆盖范围（ChecksumTracker 只哈希 RunState + 战斗态）里，
 *    一旦某端多记/漏记，引擎发现不了，只会表现为"血少了 4 点"。
 *
 * 【做法】
 * 在 CombatManager.StartCombatInternal 之前统一清空。选这个方法而不是各自的 AfterCombatEnd，
 * 是因为它**每场战斗必然执行一次、且在所有端以同样方式执行**（确定性锁步的前提），
 * 不会因为"某个端先结束战斗"造成时序差。
 *
 * 注意：只清计数，不动任何游戏状态，所以这个 Prefix 不需要 try/catch 之外的保护。
 */

[HarmonyPatch(typeof(CombatManager), "StartCombatInternal")]
public static class CombatResetPatch
{
    [HarmonyPrefix]
    private static void Prefix()
    {
        GluttonFeed.ResetCombat();
    }
}
