/**
 * DelayedGratificationPower（延迟满足）—— 每回合抽到的第六张牌获得本回合保留；
 * 每回合第一次抽到佳肴时，额外抽牌，额外抽牌数 = Amount（叠加层数）。
 *
 * 实现要点：
 * 1. **从回合开始算起，含回合开始时的那次抽牌**（v0.4.0 反馈 3）。
 *    所以不能再自己维护"进入本回合后抽了几张"的计数器 —— 那样在回合中途打出这张牌时，
 *    前面的抽牌全都不算，第六张会变成第十一张。改成查战斗历史里本回合的抽牌记录。
 * 2. `CombatHistory.CardDrawn` 在 `Hook.AfterCardDrawn` 之前写入（`CardPileCmd.cs:1063-1064`），
 *    所以查到的条数天然包含"正在抽的这一张"，等于第六张时条数正好是 6。
 * 3. 只数自己的抽牌：`CardDrawnEntry.Actor` 是持牌者生物，敌人塞给你的状态牌不算。
 * 4. 已经带保留的牌不重复施加，省一次事件派发；
 * 5. 额外抽牌在回合开始（BeforeHandDraw）前重置标志，且抽到佳肴的 AfterCardDrawn
 *    只有第一次触发，避免连锁递归。
 * 6. 保留不叠加（每回合第 6 张仍只触发一次）；叠层时只增加首次抽到佳肴的额外抽牌数。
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

namespace Glutton.Powers;

/// <summary>延迟满足：第六张牌留手。</summary>
public class DelayedGratificationPower : GluttonPower
{
    private const int Threshold = 6;
    private bool _drewGourmetThisTurn;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            _drewGourmetThisTurn = false;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (Owner?.Player is not { } owner || card.Owner != owner)
        {
            return;
        }

        if (owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        // 本回合（含回合初始抽牌）已经抽到的张数，历史里已经包含这一张。
        // 注意：`ICombatState` 本身不暴露 History，要从 `CombatManager.Instance` 取。
        int drawn = CombatManager.Instance.History.Entries
            .OfType<CardDrawnEntry>()
            .Count(e => e.HappenedThisTurn(combatState) && e.Actor == owner.Creature);

        if (drawn == Threshold && !card.Keywords.Contains(CardKeyword.Retain))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);

            // v0.5.3 反馈第 3 条：玩家要求"获得保留"这件事要显式告知，不能只默默给个徽章。
            // 表现层已收进 GluttonVfx（返回 void、内部 fire-and-forget + try/catch），
            // 所以这里不可能误 await 动画 —— 多人锁步下"逻辑路径无本地耗时"这条约束由类型系统保证。
            GluttonVfx.PlayRetainShine(card);
        }

        if (GourmetKit.Is(card) && !_drewGourmetThisTurn)
        {
            _drewGourmetThisTurn = true;
            await CardPileCmd.Draw(ctx, Amount, owner);
        }
    }
}
