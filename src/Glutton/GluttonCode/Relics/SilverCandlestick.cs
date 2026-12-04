using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Relics;

/// <summary>银质烛台：你每回合打出的第一张「银质」牌时，获得 1 层饱食。</summary>
/// <remarks>银质轴 → 饱食轴的兑换口。每回合 1 层，不会失控。</remarks>
public class SilverCandlestick : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    private int _lastTurn = -1;

    public override Task BeforeCombatStart()
    {
        _lastTurn = -1;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner) return;
        if (!GluttonTags.IsSilver(cardPlay.Card)) return;
        if (Owner.PlayerCombatState is not { } combatState) return;

        int turn = combatState.TurnNumber;
        if (_lastTurn == turn) return;

        _lastTurn = turn;
        await GluttonFeed.GainSated(choiceContext, Owner, 1, null);
    }
}
