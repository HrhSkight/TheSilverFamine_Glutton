using MegaCrit.Sts2.Core.Entities.Players;

namespace Glutton.Api;

/// <summary>
/// 逻辑入口的防御性守卫。
/// </summary>
/// <remarks>
/// 【为什么需要】探伤 H3：手上有「正餐」→ 弹出多选牌界面 → 不选，直接按 QuickSL 重载 →
/// 旧局那条 <c>CardSelectCmd.FromHand</c> 的 await 续体在新局里恢复，
/// 此时 <c>RunState.Players</c> 里已经是新的 <see cref="Player"/> 实例（<c>Player</c> 不重写 Equals，
/// 是纯引用比较），于是 <c>RunState.cs:653 Players.IndexOf(旧player)</c> 返回 -1，
/// <c>PlayerChoiceSynchronizer.GetChoiceId</c> 只挡上界不挡下界 → <c>_choiceIds[-1]</c> 抛
/// <see cref="System.ArgumentOutOfRangeException"/>，而这个异常又会被异步任务日志器吞掉，
/// 表现为"这张牌的效果凭空消失、游戏不报错"。
///
/// 【为什么不改引擎】<c>PlayerChoiceSynchronizer</c> 是引擎类，BaseLib 已经在上面打了一堆补丁，
/// 我们去改它风险高于收益。
///
/// 【边界】这只是在"重载/离开本局"这种极端时序下提前退出，正常对局里恒为 true，
/// 不影响任何结算，也不参与校验和（纯本地判断，不产生状态）。
/// </remarks>
public static class GluttonGuard
{
    /// <summary>该玩家是否仍属于本局战斗。用引用比较，避免 <c>==</c> 被将来的值相等语义影响。</summary>
    public static bool IsStillInRun(Player? player)
    {
        if (player is null) return false;

        var players = player.RunState?.Players;
        if (players is null) return false;

        // 刻意不用 Linq.Contains：这里要的是引用相等，且避免给调用方引 using System.Linq。
        for (int i = 0; i < players.Count; i++)
        {
            if (ReferenceEquals(players[i], player)) return true;
        }

        return false;
    }
}
