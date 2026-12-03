using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Glutton.Character;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Glutton.Api;

/**
 * 【实现思路】
 * 本 mod 所有卡的基类：统一卡池归属、卡图路径，以及「银质牌打出计数」。
 *
 * 为什么要在这里统一记账（v0.1.1，v0.1.0 反馈第 4 条）：
 *   v0.1.0 里只有「银质斩击」「银弹倾泻」「银之圆舞」三张牌自己在 OnPlay 里调
 *   GluttonFeed.NoteSilverPlayed，别的银质牌（银质餐刀、银叉打击……）根本不计数，
 *   于是这两张"随张数成长"的牌永远读到 0，伤害看起来就是固定值。
 *   正确做法是让"银质牌被打出"这件事由基类统一记账，所有子类自动受益。
 *
 * 为什么记账点选 BeforeCardPlayed 而不是 AfterCardPlayed：
 *   1) 成长型伤害（CalculatedDamageVar 的 WithMultiplier）是在结算瞬间读数的，
 *      必须在 OnPlay 之前就把这一张记进去，否则第一张打出去只算到 0；
 *   2) 引擎在 Hook.BeforeCardPlayed(combatState, cardPlay) 里会遍历所有监听者模型，
 *      手牌/抽牌堆/弃牌堆里的卡都是监听者，所以基类一定能收到通知（不必依赖 relic/power）。
 *
 * 为什么不会重复计数：
 *   同一次出牌会通知"每一个"监听者，一次出牌可能触发 N 次回调。
 *   GluttonFeed.CountSilverOnce 用 CardPlay 实例本身做幂等标记，保证一次出牌只记一笔。
 */
[Pool(typeof(GluttonCardPool))]
public abstract class GluttonCard(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary)
{
    /// <summary>
    /// 占位卡图：Glutton/images/cards/glutton/&lt;slug&gt;.png
    /// 缺图时 BaseLib/原版会回退到默认卡面并打日志，不会崩。
    /// </summary>
    public override string? CustomPortraitPath =>
        $"{MainFile.ResPath}/images/cards/glutton/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";

    /// <summary>
    /// 每次有牌被打出前（结算之前）都会被通知一次：如果是银质牌就统一记一笔。
    /// 注意这是"所有卡都能收到"的广播，不是"只有自己被打出时"才触发。
    /// </summary>
    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // 交给机制层做幂等记账：只有银质牌、且这次出牌还没记过时才会真正 +1。
        GluttonFeed.CountSilverOnce(cardPlay);
        return Task.CompletedTask;
    }

    /// <summary>
    /// v0.2.1：词条解释。
    /// 基类统一按"本卡描述里出现了哪个词"自动挂提示（饱食/饥涸/吞食/银质/佳肴/主动消耗/格挡/力量），
    /// 子类不要覆写本属性 —— 需要"关联卡牌预览"请覆写 <see cref="RelatedCardTips"/>。
    /// </summary>
    /// <remarks>
    /// 为什么 sealed：这是全 mod 的横切规则。若允许子类覆写，一旦某张卡自己写了
    /// ExtraHoverTips，就会把自动词条整段顶掉（原版 380 张卡各写各的，正是那种散落）。
    /// 需要额外提示就加 RelatedCardTips，两者是"合并"而不是"覆盖"关系。
    /// </remarks>
    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips =>
        (_conceptTips ??= GluttonTips.ConceptTips(this)).Concat(RelatedCardTips);

    private IReadOnlyList<IHoverTip>? _conceptTips;

    /// <summary>
    /// 本卡描述里"点名"的其他卡牌，会在悬停时显示它们的卡面预览。
    /// 例：「银枪列队」→「银质火铳」「银质液珠」；「餐前准备」→「银质餐刀」「银质餐叉」。
    /// </summary>
    protected virtual IEnumerable<IHoverTip> RelatedCardTips => [];
}
