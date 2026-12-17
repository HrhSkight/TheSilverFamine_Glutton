using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 「意犹未尽」：每当有「佳肴」被消耗时抽 Amount 张牌。
/// 用 AfterCardExhausted 钩子，判 `card is GourmetCard` ——
/// 这样不管是主动消耗（大宴会!/浪费）、吞食（放任）还是被别的效果消耗，都能抽到牌。
/// </summary>
public class LeftWantingPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (!GourmetKit.Is(card) || card.Owner != Owner.Player) return;

        await CardPileCmd.Draw(choiceContext, Amount, Owner.Player);
    }
}
