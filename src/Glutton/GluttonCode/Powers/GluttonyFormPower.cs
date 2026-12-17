using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 饕餮形态：你的「佳肴」牌获得「虚无」并可被免费打出，打出时视为一次吞食（但不获得饱食）。
/// </summary>
/// <remarks>
/// v0.5.6.2 反馈 6：「打出时视为吞食」不再按原始费用结算饱食。
/// 因此这里只负责改 0 费用、挂虚无、在出牌前后打「视为吞食」标记，
/// 打出后清一层饥涸并计入吞食事件，不再 GainSated。
/// 层数无意义（StackType.Single），这张卡是开关型能力。
/// </remarks>
public class GluttonyFormPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card is not GourmetCard) return false;
        if (Owner?.Player is not { } player || card.Owner != player) return false;

        modifiedCost = 0m;
        return true;
    }

    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card is not GourmetCard) return false;
        if (Owner?.Player is not { } player || card.Owner != player) return false;

        keywords.Add(CardKeyword.Ethereal);
        return true;
    }

    /// <summary>
    /// 「视为一次吞食」要在牌自己的 OnPlay 之前就打标（v0.5.5.0）：
    /// 佳肴的 OnPlay 会跑 `ConsumeOnce`，如果等到 AfterCardPlayed 才处理，
    /// `ConsumedByDevour` 已经被记成 false —— 线面这类「被吞食时」效果就收不到。
    /// </summary>
    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card is GourmetCard gourmet
            && Owner?.Player is { } player
            && gourmet.Owner == player)
        {
            gourmet.MarkDevourPending();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (cardPlay.Card is not GourmetCard gourmet) return;
        if (Owner?.Player is not { } player || gourmet.Owner != player) return;

        // v0.5.6.2 反馈 6：「打出时视为吞食但不获得饱食」，不再按原始费用结算饱食。

        // v0.9.5 修正：既然"视为一次吞食"，就要和 Eat 一样消化一层饥涸 ——
        // 以前这里只 GainSated + 派发事件，漏了 ConsumeFamishedLayer，表现为「饕餮形态吞食不清饥涸」。
        await GluttonFeed.ConsumeFamishedLayer(ctx, player, gourmet);

        await GluttonFeed.NoteDevour(ctx, player, 1, gourmet);
        // 无论 OnPlay 里是否已经把标记消费掉，这里都兜底清一遍，避免残留影响下一次消耗。
        gourmet.ClearDevourPending();
    }
}
