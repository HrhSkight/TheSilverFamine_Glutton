using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models.Events;

namespace Glutton.Patches;

/**
 * 【为什么需要这个补丁】
 *
 * 玩家反馈「通关后无法进入结算页面」。日志里的真凶是：
 *
 *   [ERROR] System.NullReferenceException
 *     at MegaCrit.Sts2.Core.Models.Events.TheArchitect.WinRun()
 *
 * 原因链条：
 *   1. TheArchitect.LoadDialogue() 用
 *        DialogueSet.GetValidDialogues(角色 Id, 该角色通关次数, 总胜场, allowAnyCharacterDialogues: false)
 *      取对话，然后 Dialogue = Rng.NextItem(列表)。
 *   2. 原版的 CharacterDialogues 只登记了 Ironclad/Silent/Defect/Necrobinder/Regent/Fool —— **没有 mod 角色**，
 *      所以对「贪食」来说列表是空的，NextItem(空) 返回 null，Dialogue 变成 null。
 *   3. GenerateInitialOptions() 对 null 做了判断（`if (Dialogue == null || Dialogue.Lines.Count == 0)`），
 *      于是只给一个 PROCEED 按钮 —— 到这里一切正常。
 *   4. 但 WinRun() 里 **没有** 判空：`await AnimPlayerAttackIfNecessary(Dialogue.EndAttackers);` 直接解引用，
 *      抛 NRE → RunManager.Instance.WinRun() 永远不会被调用 → 存档没结算 → 结算页面不出现，
 *      玩家被留在胜利房间里（之后再进游戏还能「继续」这次已经打完的 run）。
 *
 * 【修法】
 * 在 LoadDialogue 之后补一个「零行对话」：这样
 *   - GenerateInitialOptions 仍然只给 PROCEED（Lines.Count == 0）；
 *   - OnRoomEnter / PlayCurrentLine 都有 `Lines.Count` 保护，不会尝试播放不存在的台词；
 *   - WinRun 读到非 null 的 Dialogue，EndAttackers = None（不播任何攻击动画），
 *     于是顺利走到 RunManager.Instance.WinRun()，正常进入结算。
 *
 * 之所以不复用「写 THE_ARCHITECT.talk.<角色>.0-0.char 本地化 key」的官方路线：
 * 那条路会真的插入一段对话（要编剧情），而这里只要让流程跑通。两者并不冲突 ——
 * 以后真给「贪食」写了远古对话，LoadDialogue 就不会再返回 null，本补丁自然不触发。
 *
 * 注意：这是**对所有 mod 角色生效**的通用兜底，不只针对我们自己的角色。
 */
[HarmonyPatch(typeof(TheArchitect), "LoadDialogue")]
internal static class ArchitectDialogueFallbackPatch
{
    /// <summary>TheArchitect 的私有字段 `private AncientDialogue? _dialogue;`。</summary>
    private static readonly FieldInfo? ArchitectDialogueField =
        AccessTools.Field(typeof(TheArchitect), "_dialogue");

    /// <summary>`AncientDialogue.Lines { get; }` 的自动属性后备字段。</summary>
    private static readonly FieldInfo? LinesField =
        AccessTools.Field(typeof(AncientDialogue), "<Lines>k__BackingField");

    private static readonly FieldInfo? StartAttackersField =
        AccessTools.Field(typeof(AncientDialogue), "<StartAttackers>k__BackingField");

    private static readonly FieldInfo? EndAttackersField =
        AccessTools.Field(typeof(AncientDialogue), "<EndAttackers>k__BackingField");

    private static bool _logged;

    [HarmonyPostfix]
    private static void Postfix(TheArchitect __instance)
    {
        try
        {
            if (ArchitectDialogueField == null || LinesField == null)
            {
                return;
            }

            // 已经有对话（原版角色，或未来给 mod 角色写了 talk key）→ 什么都不做。
            if (ArchitectDialogueField.GetValue(__instance) is not null)
            {
                return;
            }

            AncientDialogue empty = CreateEmptyDialogue();
            ArchitectDialogueField.SetValue(__instance, empty);

            if (!_logged)
            {
                _logged = true;
                MainFile.Logger.Warn(
                    "[Glutton] TheArchitect.LoadDialogue returned null for this character; " +
                    "injected an empty dialogue so WinRun does not NRE (v0.2.4 fallback).");
            }
        }
        catch (Exception ex)
        {
            // 兜底补丁本身绝不能把游戏搞崩：失败就维持原样（顶多回到原来的 NRE 行为）。
            MainFile.Logger.Warn($"[Glutton] ArchitectDialogueFallbackPatch failed: {ex.Message}");
        }
    }

    /// <summary>
    /// 造一个 `Lines` 为空数组的 AncientDialogue。
    /// 不能直接 new：AncientDialogue(params string[] sfxPaths) 在长度为 0 时会抛
    /// ArgumentException("Requires at least 1 SFX path")，而我们恰恰要一个「零行」的对话。
    /// 所以用 GetUninitializedObject 绕过构造器，再手动把 Lines 的后备字段设为空数组。
    /// </summary>
    private static AncientDialogue CreateEmptyDialogue()
    {
        var dialogue = (AncientDialogue)RuntimeHelpers.GetUninitializedObject(typeof(AncientDialogue));

        LinesField!.SetValue(dialogue, Array.Empty<AncientDialogueLine>());
        StartAttackersField?.SetValue(dialogue, ArchitectAttackers.None);
        EndAttackersField?.SetValue(dialogue, ArchitectAttackers.None);
        return dialogue;
    }
}
