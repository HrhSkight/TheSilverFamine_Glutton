/**
 * YanChiManZuPower（延迟满足）—— 每回合抽到的第六张牌获得本回合保留。
 *
 * 实现要点：
 * 1. `BeforeHandDraw` 里归零（这一钩子在回合初始抽牌之前），`AfterCardDrawn` 里累加，
 *    顺序天然正确，不需要自己记回合号。
 * 2. `AfterCardDrawn` 只对**自己的抽牌**计数：`card.Owner != Owner.Player` 直接返回，
 *    否则敌人给你塞的状态牌也会算进"第六张"。
 * 3. 已经带保留的牌（`card.Keywords.Contains(CardKeyword.Retain)`）不重复施加，省一次事件派发。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>延迟满足：第六张牌留手。</summary>
public class YanChiManZuPower : GluttonPower
{
    private const int Threshold = 6;

    private int _drawn;
    private bool _triggered;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (Owner?.Player is { } owner && player == owner)
        {
            _drawn = 0;
            _triggered = false;
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (Owner?.Player is not { } owner || _triggered || card.Owner != owner)
        {
            return Task.CompletedTask;
        }

        _drawn++;
        if (_drawn < Threshold)
        {
            return Task.CompletedTask;
        }

        _triggered = true;
        if (!card.Keywords.Contains(CardKeyword.Retain))
        {
            CardCmd.ApplySingleTurnRetain(card);
        }

        return Task.CompletedTask;
    }
}
