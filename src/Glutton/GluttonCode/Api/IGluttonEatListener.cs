using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/// <summary>
/// 遗物侧的「吞食」监听（v0.5.6）。
/// </summary>
/// <remarks>
/// 能力（Power）侧走 <see cref="GluttonPower.OnEat"/> / <see cref="GluttonPower.OnDevour"/>，
/// 但遗物没有对应的虚方法，所以另开一个接口：<see cref="Mechanics.GluttonFeed.Eat"/>
/// 里对 <c>player.Relics.OfType&lt;IGluttonEatListener&gt;()</c> 逐个派发。
/// 这样「餐巾/盛宴之钟」这类"每 N 次吞食"的遗物不必各自去改机制层。
/// </remarks>
public interface IGluttonEatListener
{
    /// <summary>
    /// 一次吞食事件（一次 Eat 调用算一次，即使同时吞了多张）。
    /// </summary>
    /// <param name="eaten">本次被吞掉的牌。</param>
    /// <param name="satedValue">本次吞食折算出的饱食值（未经过遗物翻倍）。</param>
    Task OnGluttonEat(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> eaten, int satedValue);
}
