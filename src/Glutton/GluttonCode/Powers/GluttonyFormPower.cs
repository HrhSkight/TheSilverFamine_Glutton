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
    private readonly Dictionary<CardModel, decimal> _originals = new();

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card is not GourmetCard) return false;
        if (Owner?.Player is not { } player || card.Owner != player) return false;

        _originals[card] = originalCost;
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

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (cardPlay.Card is not GourmetCard gourmet) return;
        if (Owner?.Player is not { } player || gourmet.Owner != player) return;

        if (!_originals.Remove(gourmet, out decimal original)) return;

        int sated = (int)Math.Max(0m, original);
        if (sated > 0)
            await GluttonFeed.GainSated(ctx, player, sated, gourmet);

        await GluttonFeed.NoteDevour(ctx, player, 1, gourmet);
    }

    public override Task BeforeCombatStart()
    {
        _originals.Clear();
        return Task.CompletedTask;
    }
}
