using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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
    public override PowerType Type => PowerType.Buff;

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (Owner?.Player is not { } player) return;
        if (cardPlay.Card is not { } card || card.Owner != player) return;
        if (!GluttonTags.IsSilver(card)) return;

        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Move, cardPlay);
    }
}
