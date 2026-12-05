/**
 * DelayedGratificationPower（延迟满足）—— 每回合抽到的第六张牌获得本回合保留。
 *
 * 实现要点：
 * 1. **从回合开始算起，含回合开始时的那次抽牌**（v0.4.0 反馈 3）。
 *    所以不能再自己维护"进入本回合后抽了几张"的计数器 —— 那样在回合中途打出这张牌时，
 *    前面的抽牌全都不算，第六张会变成第十一张。改成查战斗历史里本回合的抽牌记录。
 * 2. `CombatHistory.CardDrawn` 在 `Hook.AfterCardDrawn` 之前写入（`CardPileCmd.cs:1063-1064`），
 *    所以查到的条数天然包含"正在抽的这一张"，等于第六张时条数正好是 6。
 * 3. 只数自己的抽牌：`CardDrawnEntry.Actor` 是持牌者生物，敌人塞给你的状态牌不算。
 * 4. 已经带保留的牌不重复施加，省一次事件派发。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace Glutton.Powers;

/// <summary>延迟满足：第六张牌留手。</summary>
public class DelayedGratificationPower : GluttonPower
{
    private const int Threshold = 6;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (Owner?.Player is not { } owner || card.Owner != owner)
        {
            return Task.CompletedTask;
        }

        if (owner.Creature.CombatState is not { } combatState)
        {
            return Task.CompletedTask;
        }

        // 本回合（含回合初始抽牌）已经抽到的张数，历史里已经包含这一张。
        // 注意：`ICombatState` 本身不暴露 History，要从 `CombatManager.Instance` 取。
        int drawn = CombatManager.Instance.History.Entries
            .OfType<CardDrawnEntry>()
            .Count(e => e.HappenedThisTurn(combatState) && e.Actor == owner.Creature);

        if (drawn != Threshold || card.Keywords.Contains(CardKeyword.Retain))
        {
            return Task.CompletedTask;
        }

        CardCmd.ApplySingleTurnRetain(card);

        // v0.5.3 反馈第 3 条：玩家要求"获得保留"这件事要显式告知，不能只默默给个徽章。
        // 复用原版的卡牌变换闪光场景（NCardTransformShineVfx），那是游戏自带资源，
        // 不需要我们额外打包 .tscn（PckPacker 不支持场景文件）。
        // 多人模式：表现层不能挡在逻辑钩子里。
        // 这里只"发起"闪光而不 await —— 本地动画时长不能影响行动队列的推进速度，
        // 否则两端出牌节奏会错拍（确定性锁步要求逻辑路径上不出现本地耗时）。
        // fire-and-forget 是安全的：PlayGrantFeedback 内部整段 try/catch，不会抛出未观察异常。
        _ = PlayGrantFeedback(card);

        return Task.CompletedTask;
    }

    /// <summary>给"这张牌获得了保留"一个短暂的金色闪光提示。</summary>
    private static async Task PlayGrantFeedback(CardModel card)
    {
        try
        {
            if (NCard.FindOnTable(card, null) is not { } cardNode)
            {
                return;
            }

            NCardTransformShineVfx? shine = NCardTransformShineVfx.Create(cardNode, card, null);
            if (shine != null)
            {
                await shine.PlayAnimation(shortVersion: true);
            }
        }
        catch (Exception ex)
        {
            // 纯表现层，失败不影响机制。
            MainFile.Logger.Warn("[延迟满足] 保留闪光提示失败：" + ex.Message);
        }
    }
}
