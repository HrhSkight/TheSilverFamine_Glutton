using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/**
 * 【实现思路】
 * 「拉丝土豆饼」在主动消耗时给的持续能力：本回合立即给一次拉伸，之后两个回合开始各给一次。
 *
 * 为什么要有这个能力：
 *   设计稿要求"在这个回合和接下来的两个回合开始时获得 8(10) 拉伸"，而「拉伸」是原版真机制
 *   （`StretchPower`），不能靠自己攒；所以需要一个"排程器"按回合发。
 *
 * 实现要点：
 *   1) 立即那一次由卡牌自己发（见 PotatoPancake），这里只负责"之后两个回合"；
 *   2) Amount = 剩余回合数，每发一次 `PowerCmd.Decrement` 一次，归零自动消失；
 *   3) 拉伸数值放在 `Stretch` 字段里（与 SilverOvenPower.GivesUpgraded 同款做法：
 *      这是纯战斗内的临时状态，不进存档）；
 *   4) 用 `AfterSideTurnStart` 而不是 `AfterPlayerTurnStart`：与 BlurPower 等原版能力的
 *      写法保持一致，且只在"玩家侧回合开始"时触发一次。
 */
public class PotatoPancakePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>每次发放的拉伸层数（由卡牌写入）。</summary>
    public int Stretch { get; set; }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        if (Stretch <= 0)
        {
            await PowerCmd.Remove(this);
            return;
        }

        await PowerCmd.Apply<StretchPower>(
            new BlockingPlayerChoiceContext(), Owner, Stretch, Owner, null);

        await PowerCmd.Decrement(this);
    }
}
