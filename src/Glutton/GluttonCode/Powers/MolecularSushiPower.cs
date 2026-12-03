using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/**
 * 「分子寿司」的能力本体：接下来 N 个回合开始时各获得 1 层饱食。
 *
 * 实现要点：
 *   1) 层数即"剩余回合数"，每结算一次就 -1，归零时移除自己；
 *   2) 只在自己回合触发（多人局挡住队友回合）；
 *   3) 获得饱食走 GluttonFeed.GainSated，这样「终盘」把饱食转成饥涸时，这份收益也会被一起转掉 ——
 *      避免出现"寿司跳过了终盘"的特例。
 */
public class MolecularSushiPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (player != Owner.Player)
        {
            return;
        }

        await GluttonFeed.GainSated(ctx, player, 1, null);

        if (Amount <= 1)
        {
            await PowerCmd.Remove(this);
            return;
        }

        await PowerCmd.ModifyAmount(ctx, this, -1, Owner, null);
    }
}
