using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Powers;

/**
 * 【实现思路】
 * 「无厌贪欲」的能力本体：只做一件事 —— 每次吞食事件发生时，对所有敌人造成 Amount 点伤害。
 * 为什么单独做成 Power 而不是写在卡牌里：吞食可能发生在别的牌上（贪吃/失态/生吞…），
 * 只有常驻能力才能跨卡牌收到通知；Amount 同时承担"伤害值"与"层数"两种语义，
 * 所以 StackType 用 Counter（再挂一次就叠加伤害）。
 */
public class InsatiableGreedPower : GluttonPower
{
    private const string IconSlug = "insatiable_greed_power";

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>吞食事件（由 GluttonFeed.Eat 派发，一次吞食 = 一次调用，与吃掉几张无关）。</summary>
    public override async Task OnDevour(PlayerChoiceContext ctx, int cardCount)
    {
        if (Owner.Player is not { } player || player.Creature.CombatState is not { } combatState)
        {
            return;
        }

        foreach (Creature enemy in combatState.HittableEnemies.ToList())
        {
            await CreatureCmd.Damage(ctx, enemy, Amount, ValueProp.Unpowered, Owner);
        }
    }
}
