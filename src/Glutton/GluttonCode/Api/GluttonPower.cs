using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有能力的基类：图标走 &lt;ResPath&gt;/images/powers/&lt;slug&gt;.png（64x64）。
/// </summary>
public abstract class GluttonPower : CustomPowerModel
{
    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string? CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/{Slug}.png";

    /// <summary>
    /// 「吞食了一张牌」的扩展点。GluttonFeed.Eat 在每张牌进消耗堆后调用它。
    /// </summary>
    /// <remarks>
    /// 为什么要有这个钩子：原版没有"吞食"这种事件，靠 AfterCardExhausted 无法区分
    /// "吞食"和"被狼吞虎咽/虚无消耗"，而「银质餐具」这类牌只应该对吞食生效。
    /// 把它做成基类的虚方法，后加的吞食联动能力只要重写这个方法即可，
    /// 不需要回头改 GluttonFeed（降低卡牌与机制层的耦合）。
    /// </remarks>
    public virtual Task OnEat(PlayerChoiceContext ctx, CardModel card) => Task.CompletedTask;
}
