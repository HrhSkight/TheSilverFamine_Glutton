/**
 * FamineHasComePower（荒灾已至）—— 自己每获得一层饥涸，所有敌人跟着 +Amount 层。
 *
 * 实现要点：
 * 1. 触发器是 `OnFamishedChanged`（由 `GluttonFeed.GainFamished` 广播），
 *    所以"敌人被浇饥涸"不会反过来再触发（敌人走不了 `GainFamished`），不存在互相点燃。
 * 2. 「每获得一层」按层数结算：一次拿 3 层就按 3 × Amount 浇给敌人（v0.5.4.3 反馈 2）。
 * 3. 敌方饥涸只减力量、不在战斗结束扣上限（`FamishedPower` 里有 `if (!creature.IsPlayer) return;`），
 *    所以这张牌是纯粹的"让敌人变弱"，不会误杀。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>荒灾已至：饥涸会传染给全场敌人。</summary>
public class FamineHasComePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task OnFamishedChanged(PlayerChoiceContext ctx, int delta)
    {
        if (delta <= 0 || Owner?.CombatState is not { } state)
        {
            return;
        }

        // v0.5.4.3 反馈 2：「每获得一层饥涸」而不是「每获得一次饥涸」。
        int apply = Math.Max(1, Amount * delta);
        foreach (var enemy in state.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<FamishedPower>(ctx, enemy, apply, Owner, null);
        }
    }
}
