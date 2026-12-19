using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models.Events;

namespace Glutton.Patches;

/// <summary>
/// 控制台 `architect [index]` 的对话段强制状态。命令进入建筑师事件前写入，
/// TheArchitect.LoadDialogue 的补丁消费一次后清空。
/// </summary>
internal static class ArchitectConsoleDialogueOverride
{
    internal static int? PendingIndex;
}

/// <summary>
/// 调试用：在 `TheArchitect.LoadDialogue()` 里按指定 index 取贪食的结局对话，
/// 绕过「角色总胜场」限制，方便逐段检查结局文本与演出。
/// 未设置 PendingIndex 时完全走原版逻辑。
/// </summary>
[HarmonyPatch(typeof(TheArchitect), "LoadDialogue")]
internal static class ArchitectConsoleDialoguePatch
{
    private static readonly FieldInfo? DialogueField = AccessTools.Field(typeof(TheArchitect), "_dialogue");

    [HarmonyPrefix]
    private static bool Prefix(TheArchitect __instance)
    {
        int? forcedIndex = ArchitectConsoleDialogueOverride.PendingIndex;
        if (!forcedIndex.HasValue)
        {
            return true;
        }

        // 只消费一次，避免下一次正常进入建筑师时继续强制同一段。
        ArchitectConsoleDialogueOverride.PendingIndex = null;

        try
        {
            if (DialogueField is null)
            {
                return true;
            }

            if (__instance.Owner is not { } owner)
            {
                return true;
            }

            // 传一个非 0 的总访问数，绕开 FirstVisitEverDialogue；TheArchitect 本身该字段为 null。
            // charVisits=index：0/1/2 命中各自的 VisitIndex，3+ 命中可重复段。
            var dialogues = __instance.DialogueSet
                .GetValidDialogues(owner.Character.Id, forcedIndex.Value, 1, allowAnyCharacterDialogues: false)
                .ToList();
            if (dialogues.Count == 0)
            {
                MainFile.Logger.Warn(
                    $"[Glutton] architect command: no dialogue found for forced index {forcedIndex.Value}.");
                return true;
            }

            DialogueField.SetValue(__instance, dialogues[0]);
            MainFile.Logger.Info(
                $"[Glutton] architect command: forced dialogue index {forcedIndex.Value}.");
            return false;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Glutton] architect command forced dialogue failed: {ex.Message}");
            return true;
        }
    }
}
