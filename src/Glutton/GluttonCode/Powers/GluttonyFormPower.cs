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
/// 饕餮形态：你的「佳肴」牌获得「虚无」并可被免费打出，打出时视为一次吞食。
/// </summary>
/// <remarks>
/// 设计表备注写明：**只是免费打出，吞食时的饱食判定仍按原始费用**。
/// 所以这里在改费用时把「原始费用」记进 `_originals`，等牌真的打出去时再用它结算饱食，
/// 而不是用被改成 0 的当前费用。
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

        // 原来这里靠 `TryModifyEnergyCostInCombat` 期间往字典里记"原始费用"，打完再取出来。
        // 那个字典是**非序列化的实例字段**，而 `TryModifyEnergyCostInCombat` 会被卡面渲染、
        // 费用预览等查询路径反复调用 —— 只要某端的调用次数/时机不同，字典状态就可能不同，
        // 打完时 `Remove` 失败的一端就拿不到饱食（多人锁步下的静默分歧）。
        // 改成直接读卡牌的 `EnergyCost.Canonical`：它是"这张牌自己的费用"，与本次战斗的
        // 临时修正无关，天然各端一致，也不需要任何额外状态。
        int sated = (int)Math.Max(0m, gourmet.EnergyCost.Canonical);
        if (sated > 0)
            await GluttonFeed.GainSated(ctx, player, sated, gourmet);

        // v0.9.5 修正：既然"视为一次吞食"，就要和 Eat 一样消化一层饥涸 ——
        // 以前这里只 GainSated + 派发事件，漏了 ConsumeFamishedLayer，表现为「饕餮形态吞食不清饥涸」。
        await GluttonFeed.ConsumeFamishedLayer(ctx, player, gourmet);

        await GluttonFeed.NoteDevour(ctx, player, 1, gourmet);
        // 无论 OnPlay 里是否已经把标记消费掉，这里都兜底清一遍，避免残留影响下一次消耗。
        gourmet.ClearDevourPending();
    }
}
