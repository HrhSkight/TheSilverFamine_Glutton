using System;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models.Events;

namespace Glutton.Patches;

/**
 * 【贪食 × 建筑师对话的演出节奏】
 *
 * VisitIndex 2（第 2 次登顶）与 VisitIndex 3 起的重复段在贪食台词后都有【角色攻击】：
 *   建筑师：「我不会为你做什么。」
 *   贪食：「那就按老规矩——谁先离席，谁就为这顿饭付账。」
 *   【角色攻击】            ← 贪食出手
 *   建筑师：「……徒劳。」
 *   【建筑师攻击】          ← 建筑师反击，随后进入原版 WinRun 结算
 *
 * 原版 TheArchitect 只支持 StartAttackers/EndAttackers：
 *   - StartAttackers 在**第一行台词前**播放；
 *   - EndAttackers 在**最后一行台词结束后的 WinRun()** 里播放。
 * 因此无法直接用本地化 key 把「角色攻击」塞到第 2 行与第 3 行之间。
 *
 * 做法：在该段第 2 行（贪食台词，索引 1）的选项上挂 BeforeChosen。
 * 玩家点下该选项后，先等待原版 private AnimPlayerAttackIfNecessary(Player) 播完，
 * 再由原版 AdvanceDialogue 切到下一行（建筑师「……徒劳。」）。
 * 最后一行之后的【建筑师攻击】由本地化 `-endattack=Architect` 交给原版 WinRun 流程。
 *
 * 只对贪食的 VisitIndex 2 与重复段生效；其它角色及其它段落完全不受影响。
 */
[HarmonyPatch(typeof(TheArchitect), "CreateOptionForCurrentLine")]
internal static class ArchitectDialogueAttackCuePatch
{
    private const string GluttonEntry = "GLUTTON-GLUTTON";

    /// <summary>贪食台词位于索引 1，其后的选项触发【角色攻击】。</summary>
    private const int AttackCueLineIndex = 1;

    private static readonly MethodInfo? DialoguePropertyGetter =
        AccessTools.PropertyGetter(typeof(TheArchitect), "Dialogue");

    private static readonly MethodInfo? CurrentLineIndexPropertyGetter =
        AccessTools.PropertyGetter(typeof(TheArchitect), "CurrentLineIndex");

    private static readonly MethodInfo? AnimPlayerAttackMethod = AccessTools.Method(
        typeof(TheArchitect),
        "AnimPlayerAttackIfNecessary",
        new[] { typeof(ArchitectAttackers) });

    [HarmonyPostfix]
    private static void Postfix(TheArchitect __instance, EventOption __result)
    {
        try
        {
            if (__result == null)
            {
                return;
            }

            if (__instance.Owner is not { } owner || owner.Character?.Id.Entry != GluttonEntry)
            {
                return;
            }

            var dialogue = DialoguePropertyGetter?.Invoke(__instance, null) as AncientDialogue;
            if (dialogue == null || (!dialogue.IsRepeating && dialogue.VisitIndex != 2))
            {
                return;
            }

            object? currentLineIndex = CurrentLineIndexPropertyGetter?.Invoke(__instance, null);
            int lineIndex = currentLineIndex is int index ? index : -1;
            if (lineIndex != AttackCueLineIndex)
            {
                return;
            }

            __result.BeforeChosen += async _ =>
            {
                if (!LocalContext.IsMe(__instance.Owner))
                {
                    return;
                }

                try
                {
                    if (AnimPlayerAttackMethod?.Invoke(__instance, new object?[] { ArchitectAttackers.Player }) is Task task)
                    {
                        await task;
                    }
                }
                catch (Exception ex)
                {
                    // 演出失败不能卡住结局流程：记录后让原版继续切到下一行。
                    MainFile.Logger.Warn($"[Glutton] player attack cue in Architect dialogue failed: {ex.Message}");
                }
            };
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Glutton] ArchitectDialogueAttackCuePatch postfix failed: {ex.Message}");
        }
    }
}
