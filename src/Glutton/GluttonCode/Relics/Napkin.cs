using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Relics;

/// <summary>餐巾：每回合你第一次吞食时，抽 1 张牌。</summary>
/// <remarks>
/// 把吞食从「资源消耗」变成「节奏推进」。判定靠吞食监听 + 当前回合号，
/// 不用自己维护"本回合是否已经抽过"的布尔位，换回合自然失效。
/// </remarks>
public class Napkin : GluttonRelic, IGluttonEatListener
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    private int _lastDrawnTurn = -1;

    public override Task BeforeCombatStart()
    {
        _lastDrawnTurn = -1;
        return Task.CompletedTask;
    }

    public async Task OnGluttonEat(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> eaten,
        int satedValue)
    {
        if (player != Owner) return;
        if (Owner.PlayerCombatState is not { } combatState) return;

        int turn = combatState.TurnNumber;
        if (_lastDrawnTurn == turn) return;

        _lastDrawnTurn = turn;
        await CardPileCmd.Draw(ctx, 1, Owner);
    }
}
