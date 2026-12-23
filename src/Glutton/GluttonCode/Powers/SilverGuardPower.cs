using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 银质盾面：「银质盾面」打出后挂上的临时能力 —— 本回合每打出一张银质牌，获得 Amount 点格挡。
/// </summary>
/// <remarks>
/// 继承 <see cref="TemporaryPower"/>：本方回合结束时自动移除，
/// 与文案里的「在这个回合」严格一致，也不会跨回合残留。
/// </remarks>
public class SilverGuardPower : TemporaryPower
{
    private CardModel? _sourceCard;
    private int _sourcePriorAmount;

    public override PowerType Type => PowerType.Buff;

    /// <summary>记录本次施加该能力的来源牌，以及施加前已存在的层数，用于跳过来源牌自身的触发。</summary>
    internal void MarkSourcePlay(CardModel sourceCard, int priorAmount)
    {
        _sourceCard = sourceCard;
        _sourcePriorAmount = priorAmount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (Owner?.Player is not { } player) return;
        if (cardPlay.Card is not { } card || card.Owner != player) return;
        if (!GluttonTags.IsSilver(card)) return;

        int gain = Amount;
        if (ReferenceEquals(card, _sourceCard))
        {
            gain = _sourcePriorAmount;
            _sourceCard = null;
        }

        if (gain > 0)
            await CreatureCmd.GainBlock(Owner, gain, ValueProp.Unpowered, null);
    }
}
