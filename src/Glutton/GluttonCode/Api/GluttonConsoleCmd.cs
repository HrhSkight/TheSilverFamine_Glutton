using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using Glutton.Character;

namespace Glutton.Api;

/// <summary>
/// 调试用控制台指令：把本 mod 的全部卡牌一次性塞进当前牌组（Deck 堆），方便整池试玩。
///
/// 为什么能自动出现：<c>MegaCrit.Sts2.Core.DevConsole.DevConsole</c> 的构造函数会
/// <c>AbstractConsoleCmdSubtypes.All.Concat(ReflectionHelper.GetSubtypesInMods&lt;AbstractConsoleCmd&gt;())</c>，
/// 也就是说 mod 程序集里所有 <see cref="AbstractConsoleCmd"/> 子类都会被注册，不需要额外注册代码。
/// <see cref="DebugOnly"/> 默认为 true，所以只在允许调试指令的控制台里出现，正常游玩看不到。
/// </summary>
public sealed class GluttonConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "glutton";

    public override string Args => "[tokens]";

    public override string Description =>
        "Adds every Glutton card to your deck (takes effect at the next combat). Add 'tokens' to also include the token cards (Gourmet dishes / silver utensils / Appetizer / Dinner). Single-player only.";

    /// <summary>这是纯本地调试指令，不同步给联机队友。</summary>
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

        // 多人模式直接拒绝：这条指令往**当前 RunState 的牌组**里塞 90 多张卡，
        // 而 IsNetworked=false 意味着它不会同步给其它玩家 —— 两端牌组从此不同，
        // 下一次校验和比对必然不符，表现为"有人被踢出房间"。
        // 调试用指令没必要为联机做一套同步协议，直接挡住最简单也最安全。
        if (RunManager.Instance.NetService?.Type.IsMultiplayer() == true)
        {
            return new CmdResult(false, "glutton 指令仅在单人模式下可用（多人会破坏各端牌组一致性）");
        }

        bool withTokens = false;
        if (args.Length > 0)
        {
            if (!args[0].Equals("tokens", StringComparison.OrdinalIgnoreCase))
            {
                return new CmdResult(false, $"Unknown argument '{args[0]}'. Valid arguments: tokens");
            }

            withTokens = true;
        }

        // 主池取池对象本身而不是 `is GluttonCard`：Token 牌也是 GluttonCard 的子孙，
        // 用类型判断会把 Token 牌一起卷进来（它们不该出现在正常牌组里）。
        List<CardModel> canonicalModels = ModelDb.CardPool<GluttonCardPool>().AllCards.ToList();

        if (withTokens)
        {
            canonicalModels.AddRange(
                ModelDb.CardPool<TokenCardPool>().AllCards.Where(card => card is GluttonTokenCard));
        }

        // 注意要经 RunState/CreateCard 造"属于本局玩家"的实例，不能直接把 ModelDb 里的
        // 规范实例塞进牌堆——那些是全局只读模板，塞进去会污染后续每一局。
        IRunState runState = issuingPlayer.RunState;
        List<CardModel> cards = canonicalModels
            .Select(model => runState.CreateCard(model, issuingPlayer))
            .ToList();

        Task task = CardPileCmd.Add(cards, PileType.Deck);

        return new CmdResult(
            task,
            success: true,
            $"Added {cards.Count} Glutton card(s) to your deck. They enter the draw pile at the next combat start.");
    }

    public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
    {
        return args.Length <= 1
            ? CompleteArgument(["tokens"], [], args.FirstOrDefault() ?? "")
            : new CompletionResult
            {
                Type = CompletionType.Argument,
                ArgumentContext = CmdName
            };
    }
}
