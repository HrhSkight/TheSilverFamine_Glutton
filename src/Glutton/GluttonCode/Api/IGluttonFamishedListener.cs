using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Api;

/// <summary>
/// 「获得饥涸」的遗物侧扩展点。
/// </summary>
/// <remarks>
/// 为什么不在 <see cref="GluttonPower"/> 里：能力挂在生物（Creature）上，遗物挂在玩家（Player）上，
/// 两者是不同的集合。能力侧走 <see cref="GluttonPower.OnFamishedChanged"/>，
/// 遗物侧走这里，`GluttonFeed.NotifyFamishedChanged` 会在 delta &gt; 0 时逐个派发。
/// </remarks>
public interface IGluttonFamishedListener
{
    /// <summary>玩家刚刚获得 <paramref name="amount"/> 层饥涸（amount 恒为正数）。</summary>
    Task OnGluttonFamishedGained(PlayerChoiceContext ctx, Player player, int amount);
}
