using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 「只在本回合有效」的能力基类。
/// </summary>
/// <remarks>
/// 为什么要有这个基类：v0.3.0 时「饮鸩止渴 / 画饼充饥 / 厌食症」三张牌的效果是记在
/// <c>GluttonFeed</c> 的静态集合里的 —— 逻辑没错，但玩家在状态栏看不到任何反馈，
/// 这三张牌看起来像"什么都没发生"（v0.3.2 反馈 2/3）。
/// 改成可见能力后，"本回合"的语义仍然由引擎保证：<see cref="AfterSideTurnEnd"/> 在自己这一方
/// 回合结束时移除，不需要额外的清理钩子，也不会跨回合残留。
/// 需要按层数叠加持续时间的子类（如 EmptyPromisePower / PoisonQuenchPower）可重写 AfterSideTurnEnd。
/// </remarks>
public abstract class TemporaryPower : GluttonPower
{
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side,
        IEnumerable<Creature> participants)
    {
        // participants = 刚刚结束回合的那一方所有生物；只有自己这方结束才移除。
        if (Owner != null && participants.Contains(Owner))
            await PowerCmd.Remove(this);
    }
}
