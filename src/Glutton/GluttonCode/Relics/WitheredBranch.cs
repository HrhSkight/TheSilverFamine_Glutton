using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Relics;

/// <summary>
/// 枯树枝（v5 新增，普通）：你每回合第一次获得饥涸时，获得 1 点力量。
/// </summary>
/// <remarks>
/// 遗物侧拿不到能力的钩子（能力挂 Creature，遗物挂 Player），
/// 所以走 v0.6.0 新加的 <see cref="IGluttonFamishedListener"/>。
/// 用 `_lastTurn` 记"这回合已经给过"，而不是在回合开始时重置布尔值
/// —— 少一个钩子，也不会因为回合开始事件顺序问题漏判。
/// </remarks>
public class WitheredBranch : GluttonRelic, IGluttonFamishedListener
{
    private int _lastTurn = -1;

    public override RelicRarity Rarity => RelicRarity.Common;

    public override Task BeforeCombatStart()
    {
        _lastTurn = -1;
        return Task.CompletedTask;
    }

    public async Task OnGluttonFamishedGained(PlayerChoiceContext ctx, Player player, int amount)
    {
        if (player != Owner) return;
        if (Owner.Creature is null) return;
        if (Owner.PlayerCombatState is not { } state) return;

        if (_lastTurn == state.TurnNumber) return;
        _lastTurn = state.TurnNumber;

        await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, 1, Owner.Creature, null);
    }
}
