using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Relics;

/// <summary>银质餐盘：每回合你第一次吞食时，抽 1 张牌。</summary>
/// <remarks>
/// 设计稿 v5「角色设定」特殊遗物第 4 条（v4 草案里叫「餐巾」，以 v5 为准）。
/// 把吞食从「资源消耗」变成「节奏推进」，与无厌贪欲同向。
/// </remarks>
public class SilverPlate : GluttonRelic, IGluttonEatListener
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
