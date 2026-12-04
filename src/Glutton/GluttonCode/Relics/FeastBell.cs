using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Relics;

/// <summary>盛宴之钟：每场战斗你第 5 次吞食时，获得一个额外回合（每场一次）。</summary>
/// <remarks>
/// 把「吃够五口」变成爆发窗口。额外回合是**完整回合**（重置 3 能量 + 抽 5 张），
/// 用原版 <see cref="ExtraTurnPower"/> 实现，不自己造回合。
/// </remarks>
public class FeastBell : GluttonRelic, IGluttonEatListener
{
    private const int Threshold = 5;

    public override RelicRarity Rarity => RelicRarity.Rare;

    private int _eatCount;
    private bool _granted;

    public override Task BeforeCombatStart()
    {
        _eatCount = 0;
        _granted = false;
        return Task.CompletedTask;
    }

    public async Task OnGluttonEat(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> eaten,
        int satedValue)
    {
        if (player != Owner || _granted) return;

        _eatCount++;
        if (_eatCount < Threshold) return;

        _granted = true;
        await PowerCmd.Apply<ExtraTurnPower>(ctx, Owner.Creature, 1, Owner.Creature, null);
    }
}
