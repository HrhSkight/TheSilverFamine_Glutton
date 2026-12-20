using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Glutton.Patches;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Glutton.Api;

/// <summary>
/// 调试用控制台指令：直接进入指定先古事件，并可按对话段 index 强制预览。
///
/// 用法：
///   ancientindex DARV [index]
///   - index 省略时按当前存档的正常规则选段；
///   - index 0/1/2 分别对应前三次造访的一次性段，3 及以上对应重复段；
///   - 不调用 AppendToMapPointHistory，不写入先古访问统计，也不回血。
/// 仅单人调试使用；联机下不执行。
/// </summary>
public sealed class AncientIndexConsoleCmd : AbstractConsoleCmd
{
    private static readonly MethodInfo? ClearScreensMethod =
        typeof(RunManager).GetMethod("ClearScreens", BindingFlags.Instance | BindingFlags.NonPublic);

    public override string CmdName => "ancientindex";

    public override string Args => "<id:string> [index:int]";

    public override string Description =>
        "ancientindex <id> [index]: enters an ancient event for dialogue preview without recording an ancient visit. "
        + "index 0/1/2 selects one-time dialogue visits; 3+ selects the repeating dialogue; omit for normal selection. "
        + "Single-player only; does not heal or write ancient visit history.";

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
            return new CmdResult(false, "ancientindex 仅在单人模式下可用（联机请走正常流程）。");
        }

        if (args.Length == 0 || args.Length > 2)
        {
            return new CmdResult(false, "Usage: ancientindex <id> [index]  (e.g. ancientindex DARV 2)");
        }

        AncientEventModel? ancient = ModelDb.AllAncients.FirstOrDefault(
            a => string.Equals(a.Id.Entry, args[0], StringComparison.OrdinalIgnoreCase));
        if (ancient is null)
        {
            string validIds = string.Join(", ", ModelDb.AllAncients.Select(a => a.Id.Entry));
            return new CmdResult(false, $"Unknown ancient ID '{args[0]}'. Valid IDs: {validIds}");
        }

        int? forcedIndex = null;
        if (args.Length == 2)
        {
            if (!int.TryParse(args[1], out int parsed) || parsed < 0)
            {
                return new CmdResult(
                    false,
                    "Invalid dialogue index. Use a non-negative integer: 0/1/2 (one-time) or 3+ (repeating).");
            }

            forcedIndex = parsed;
        }

        AncientIndexConsoleState.BeginPreview(ancient.Id.Entry, forcedIndex);
        Task task = EnterAncientAsync(ancient);
        string indexText = forcedIndex.HasValue
            ? $"forced dialogue index {forcedIndex.Value}"
            : "normal dialogue selection";
        return new CmdResult(
            task,
            success: true,
            $"Entering {ancient.Id.Entry} ({indexText}). Preview mode: no ancient visit recorded, no heal.");
    }

    private static async Task EnterAncientAsync(AncientEventModel ancient)
    {
        RunManager runManager = RunManager.Instance;
        try
        {
            await runManager.FadeOut();
            if (ClearScreensMethod is null)
            {
                MainFile.Logger.Warn(
                    "[Glutton] ancientindex command: RunManager.ClearScreens not found; "
                    + "existing overlays may block the event UI.");
            }
            else
            {
                ClearScreensMethod.Invoke(runManager, null);
            }

            await runManager.EnterRoom(new EventRoom(ancient));
            await runManager.FadeIn();
        }
        catch (Exception ex)
        {
            AncientIndexConsoleState.Clear();
            MainFile.Logger.Warn($"[Glutton] ancientindex command failed: {ex}");
            try
            {
                await runManager.FadeIn();
            }
            catch
            {
                // 保持原始异常上报。
            }

            throw;
        }
    }

    public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
    {
        if (args.Length <= 1)
        {
            return CompleteArgument(
                ModelDb.AllAncients.Select(a => a.Id.Entry).ToList(),
                Array.Empty<string>(),
                args.FirstOrDefault() ?? "");
        }

        if (args.Length == 2)
        {
            return CompleteArgument(["0", "1", "2", "3"], [args[0]], args[1]);
        }

        return new CompletionResult
        {
            Type = CompletionType.Argument,
            ArgumentContext = CmdName
        };
    }
}
