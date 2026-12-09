using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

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

        await SushiTick(ctx, player, null);

        if (Amount <= 1)
        {
            await PowerCmd.Remove(this);
            return;
        }

        await PowerCmd.ModifyAmount(ctx, this, -1, Owner, null);
    }

    /// <summary>
    /// 一次寿司结算：1 层饱食 + 等同于当前饱食层数的格挡。
    /// 卡牌侧的「本回合那一跳」也复用这里，保证两处数值永远同源。
    /// </summary>
    public static async Task SushiTick(PlayerChoiceContext ctx, Player player, MegaCrit.Sts2.Core.Models.CardModel? source)
    {
        await GluttonFeed.GainSated(ctx, player, 1, source);

        int sated = GluttonFeed.Sated(player);
        if (sated > 0)
        {
            await CreatureCmd.GainBlock(player.Creature, sated, ValueProp.Move, null);
        }
    }
}
