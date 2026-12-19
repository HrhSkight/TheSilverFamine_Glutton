using System;
using System.Linq;
using System.Threading.Tasks;
using Glutton.Patches;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Glutton.Api;

/// <summary>
/// 调试用控制台指令：直接进入建筑师结局事件。
///
/// TheArchitect 是 EventModel（不是 AncientEventModel），不在 ModelDb.AllAncients 里，
/// 也不在 ModelDb.AllEvents 里（AllEvents 只含各幕事件 + 共享事件），所以原版的
/// `event THE_ARCHITECT` / `ancient THE_ARCHITECT` 都找不到它。
///
/// 用法：
///   architect         按当前贪食总胜场走正常对话选择
///   architect 0/1/2   强制对应的一次性结局对话
///   architect 3       强制重复段（3 及以上都映射到重复段）
/// 仅单人调试使用；联机下不执行。
/// </summary>
public sealed class ArchitectConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "architect";

    public override string Args => "[index]";

    public override string Description =>
        "architect: jumps directly to The Architect ending event. "
        + "Optional index 0/1/2 (one-time dialogues) or 3+ (repeating dialogue); "
        + "omit to use the normal win-count selection. Single-player only.";

    public override bool IsNetworked => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer is null)
        {
            return new CmdResult(false, "No player context.");
        }

        if (!RunManager.Instance.IsInProgress)
        {
            return new CmdResult(false, "A run is currently not in progress!");
        }

        if (RunManager.Instance.NetService?.Type.IsMultiplayer() == true)
        {
            return new CmdResult(false, "architect 仅在单人模式下可用（联机请走正常通关流程）。");
        }

        if (args.Length > 1)
        {
            return new CmdResult(false, "Usage: architect [index]");
        }

        int? forcedIndex = null;
        if (args.Length == 1)
        {
            if (!int.TryParse(args[0], out int parsed) || parsed < 0)
            {
                return new CmdResult(
                    false,
                    "Invalid dialogue index. Use a non-negative integer: 0, 1, 2, or 3+ (3 = repeating dialogue).");
            }

            forcedIndex = parsed;
        }

        ArchitectConsoleDialogueOverride.PendingIndex = forcedIndex;
        Task task = EnterArchitectAsync();
        string message = forcedIndex.HasValue
            ? $"Entering The Architect with forced dialogue index {forcedIndex.Value}."
            : "Entering The Architect with normal win-count dialogue selection.";
        return new CmdResult(task, success: true, message);
    }

    private static async Task EnterArchitectAsync()
    {
        try
        {
            await RunManager.Instance.EnterRoom(new EventRoom(ModelDb.Event<TheArchitect>()));
        }
        catch (Exception ex)
        {
            // 进房失败时清掉强制标记，避免影响下一次正常通关。
            ArchitectConsoleDialogueOverride.PendingIndex = null;
            MainFile.Logger.Warn($"[Glutton] architect command failed: {ex.Message}");
            throw;
        }
    }

    public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
    {
        return args.Length <= 1
            ? CompleteArgument(["0", "1", "2", "3"], [], args.FirstOrDefault() ?? "")
            : new CompletionResult
            {
                Type = CompletionType.Argument,
                ArgumentContext = CmdName
            };
    }
}
