using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有能力的基类：图标走 &lt;ResPath&gt;/images/powers/&lt;slug&gt;.png（64x64），
/// 大图走 &lt;ResPath&gt;/images/powers/big/&lt;slug&gt;.png（256x256，用于能力生效/消失/闪烁 VFX）。
/// </summary>
public abstract class GluttonPower : CustomPowerModel
{
    private const int MaxRelationTips = 4;
    private readonly List<IHoverTip> _relationTips = [];
    private bool _relationTipsReady;

    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string? CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/{Slug}.png";

    public override string? CustomBigIconPath => $"{MainFile.ResPath}/images/powers/big/{Slug}.png";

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

    /// <summary>
    /// 「吞食了一次」的扩展点。一次吞食可能吃掉多张牌，但只派发一次。
    /// </summary>
    /// <remarks>
    /// 为什么和 OnEat 分开：词条原文写的是"一次吞食多张牌仍然只算一次吞食"（v0.4.0 反馈 8），
    /// 「无厌贪欲」这类按次数结算的能力要用这个钩子；而「银质餐具」这类要按张数结算的仍用 OnEat。
    /// 两个钩子都在 GluttonFeed.Eat 里派发，卡牌侧不需要知道自己被"按次"还是"按张"统计。
    /// </remarks>
    public virtual Task OnDevour(PlayerChoiceContext ctx, int cardCount) => Task.CompletedTask;

    /// <summary>
    /// 「饥涸层数变了」的扩展点（正数=获得，负数=失去）。所有改层数的路径都会调它。
    /// </summary>
    /// <remarks>
    /// 原版没有"饥涸"这个概念，层数是本 mod 自己用 PowerCmd 改的，引擎不会为
    /// "自定义 Power 的层数变了"发事件。所以这里做一个和 OnEat 对称的钩子：
    /// 「荒灾已至」只关心正数（每次获得给敌人浇一层），「理智坍塌」关心正负（按层数换算力量）。
    /// 后加的能力只要重写本方法，不用回去改 GluttonFeed。
    /// </remarks>
    public virtual Task OnFamishedChanged(PlayerChoiceContext ctx, int delta) => Task.CompletedTask;

    /// <summary>
    /// 「饱食」层数变化的扩展点（增加与减少都会走到这里，delta 带符号）。
    /// </summary>
    public virtual Task OnSatedChanged(PlayerChoiceContext ctx, int delta) => Task.CompletedTask;

    /// <summary>
    /// 这个能力在描述里点名了哪几张卡（如「银之食客」会发银质餐叉/银质餐刀）。
    /// 基类会把它们作为卡面预览挂到悬停提示上。
    /// </summary>
    /// <remarks>
    /// 与卡牌侧 `GluttonCard.RelatedCardTips` 同一条规范：描述里出现具体卡名，
    /// 就要让玩家悬停时能看到那张卡，否则只能凭文字猜效果。
    /// 能力同样在 Preload/图鉴阶段被求值，所以这里做异常兜底 + 最多 4 条上限。
    /// </remarks>
    protected virtual IEnumerable<IHoverTip> RelatedCardTips => [];

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (!_relationTipsReady)
            {
                _relationTipsReady = true;
                try
                {
                    _relationTips.AddRange(RelatedCardTips.Take(MaxRelationTips));
                }
                catch
                {
                    // 本地化/ModelDb 尚未就绪时静默降级，避免提示层把启动流程带崩。
                }
            }

            return _relationTips;
        }
    }
}
