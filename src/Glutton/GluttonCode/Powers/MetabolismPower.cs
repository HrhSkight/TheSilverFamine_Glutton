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
 * 「新陈代谢」的能力本体：回合开始（抽牌阶段前）检查饱食层数，
 * ≥ 5 层就扣 1 层、抽 Amount 张牌。
 * 注意：这里读的是**玩家自己**的饱食，所以要先用 `player != Owner.Player` 挡住别人的回合，
 * 否则多人局会在队友回合也触发。
 */
public class MetabolismPower : GluttonPower
{
    /// <summary>设计稿固定的触发阈值：5 层饱食。</summary>
    private const int Threshold = 4;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        // 只在自己回合触发。
        if (player != Owner.Player)
        {
            return;
        }

        // 层数不够就什么都不做。
        if (GluttonFeed.Sated(player) < Threshold)
        {
            return;
        }

        // v0.5.4.3 反馈 19：消耗 Amount 层（默认 2，升级 1），改为给 1 点能量而不是抽牌。
        int consume = Math.Min(Amount, GluttonFeed.Sated(player));
        if (consume <= 0)
        {
            return;
        }

        await GluttonFeed.LoseSated(ctx, player, consume, null);
        await PlayerCmd.GainEnergy(consume, player);
    }
}
