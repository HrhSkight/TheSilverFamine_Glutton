using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/**
 * 「噬灾」的能力本体（v0.5.3.6 反馈 1）：每当你抽到状态牌，将其消耗并获得 1 层饥涸。
 *
 * 实现要点：
 *   1) 挂在 `AfterCardDrawn`，只认「牌主是我、类型是状态」的牌 —— 队友的状态牌不归我管（多人逐端确定性）；
 *   2) 用 `CardCmd.Exhaust` 而不是 `GluttonFeed.Eat`：状态牌不是佳肴，不该触发吞食链路与饱食；
 *   3) 饥涸走 `GluttonFeed.GainFamished`，这样「枯树枝」「荒灾已至」「理智坍塌」等钩子照常生效。
 */
public class FamineDevourerPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (Owner.Player is not { } player || card.Owner != player || card.Type != CardType.Status)
        {
            return;
        }

        await CardCmd.Exhaust(ctx, card);
        await GluttonFeed.GainFamished(ctx, player, 1, null);
    }
}
