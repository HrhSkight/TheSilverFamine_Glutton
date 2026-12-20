using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Glutton.Patches;

/// <summary>
/// 控制台 `ancientindex` 的预览状态：
/// - PendingDialogueIndex：进入事件后由 GetValidDialogues 前缀消费一次；
/// - PendingAncientEntry / SuppressHeal：由 BeforeEventStarted 前缀消费一次，跳过回血；
/// - PreviewEvent：标记预览事件实例，期间不写先古选项历史、也不在事件完成时保存。
/// </summary>
internal static class AncientIndexConsoleState
{
    internal static int? PendingDialogueIndex;
    internal static string? PendingAncientEntry;
    internal static bool SuppressHeal;
    internal static AncientEventModel? PreviewEvent;

    internal static void BeginPreview(string ancientEntry, int? forcedIndex)
    {
        PendingAncientEntry = ancientEntry;
        PendingDialogueIndex = forcedIndex;
        SuppressHeal = true;
        PreviewEvent = null;
    }

    internal static void Clear()
    {
        PendingAncientEntry = null;
        PendingDialogueIndex = null;
        SuppressHeal = false;
        PreviewEvent = null;
    }

    internal static bool ConsumeHealSkip(AncientEventModel ancient)
    {
        if (!SuppressHeal)
        {
            return false;
        }

        if (!string.Equals(ancient.Id.Entry, PendingAncientEntry, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        SuppressHeal = false;
        PendingAncientEntry = null;
        PreviewEvent = ancient;
        return true;
    }

    internal static bool IsPreviewEvent(EventModel eventModel)
    {
        return PreviewEvent != null && ReferenceEquals(PreviewEvent, eventModel);
    }
}

[HarmonyPatch(typeof(AncientDialogueSet), nameof(AncientDialogueSet.GetValidDialogues))]
internal static class AncientIndexConsoleDialoguePatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        AncientDialogueSet __instance,
        ModelId characterId,
        ref IEnumerable<AncientDialogue> __result)
    {
        int? forcedIndex = AncientIndexConsoleState.PendingDialogueIndex;
        if (!forcedIndex.HasValue)
        {
            return true;
        }

        AncientIndexConsoleState.PendingDialogueIndex = null;
        try
        {
            // 传 totalVisits=1 以绕开 FirstVisitEverDialogue；charVisits 用强制 index。
            List<AncientDialogue> dialogues = __instance
                .GetValidDialogues(characterId, forcedIndex.Value, 1, allowAnyCharacterDialogues: false)
                .ToList();
            if (dialogues.Count == 0)
            {
                MainFile.Logger.Warn(
                    $"[Glutton] ancientindex command: no dialogue for {characterId.Entry} at index {forcedIndex.Value}; "
                    + "falling back to normal selection.");
                return true;
            }

            __result = dialogues;
            MainFile.Logger.Info(
                $"[Glutton] ancientindex command: forced {characterId.Entry} dialogue index {forcedIndex.Value}.");
            return false;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Glutton] ancientindex command forced dialogue failed: {ex.Message}");
            return true;
        }
    }
}

[HarmonyPatch(typeof(AncientEventModel), "BeforeEventStarted")]
internal static class AncientIndexConsoleHealPatch
{
    [HarmonyPrefix]
    private static bool Prefix(AncientEventModel __instance, ref Task __result)
    {
        if (!AncientIndexConsoleState.ConsumeHealSkip(__instance))
        {
            return true;
        }

        // 原方法为 async Task；跳过时补一个已完成 Task，避免 BeginEvent await null。
        __result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(AncientEventModel), "UpdateRunHistory")]
internal static class AncientIndexConsoleRunHistoryPatch
{
    [HarmonyPrefix]
    private static bool Prefix(AncientEventModel __instance)
    {
        return !AncientIndexConsoleState.IsPreviewEvent(__instance);
    }
}

[HarmonyPatch(typeof(EventRoom), "OnEventStateChanged")]
internal static class AncientIndexConsoleEventRoomPatch
{
    [HarmonyPrefix]
    private static bool Prefix(EventModel eventModel)
    {
        // 正常先古事件在完成时会把事件房标记为 pre-finished 并写盘；
        // 预览模式跳过这次自动存档，避免把预览事件写进存档。
        return !AncientIndexConsoleState.IsPreviewEvent(eventModel);
    }
}
