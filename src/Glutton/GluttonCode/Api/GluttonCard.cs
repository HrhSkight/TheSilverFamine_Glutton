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
 * 本 mod 所有卡的基类：统一卡池归属、卡图路径。
 *
 * 银质牌计数不在本类做（v0.1.1 曾用 BeforeCardPlayed 统一记账，v0.7.7 移除）：
 *   v0.7.7 起「本场/本回合打出过几张银质牌」由 GluttonFeed 从引擎战斗历史推导
 *   （CombatHistory.CardPlaysStarted），不再维护静态计数。
 *   理由：静态计数器不进引擎校验和，多人锁步下两端差一笔就是静默分歧；
 *   历史条目由引擎自己写入（CardModel.cs:2097），两端必然一致，且天然幂等
 *   （一次出牌只有一条记录），不需要 CardPlay 去重集合。
 *   时序等价：历史条目写在 Hook.BeforeCardPlayed 之后、OnPlay 之前，
 *   所以卡牌在 OnPlay 里读到的数已含自己 —— 与旧实现完全一致。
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

    // v0.7.7：这里原本覆写 BeforeCardPlayed 统一记账银质牌，现已删除。
    // 计数改由 GluttonFeed.SilverPlayedThisCombat/ThisTurn 从引擎战斗历史推导：
    // 静态计数器不在引擎校验和范围内，多人锁步下两端的任何一笔差异都会变成静默分歧，
    // 而历史条目由引擎自己写入（CardModel.cs:2097），两端必然一致。
    // 顺带好处：不再需要"每次出牌广播给所有卡"的钩子，省掉每张牌的一次回调。

    /// <summary>
    /// v0.2.1：词条解释。
    /// 基类统一按"本卡描述里出现了哪个词"自动挂提示（饱食/饥涸/吞食/银质/佳肴/主动消耗/格挡/力量），
    /// 子类不要覆写本属性 —— 需要"关联卡牌预览"请覆写 <see cref="RelatedCardTips"/>。
    /// </summary>
    /// <remarks>
    /// 为什么 sealed：这是全 mod 的横切规则。若允许子类覆写，一旦某张卡自己写了
    /// ExtraHoverTips，就会把自动词条整段顶掉（原版 380 张卡各写各的，正是那种散落）。
    /// 需要额外提示就加 RelatedCardTips，两者是"合并"而不是"覆盖"关系。
    ///
    /// 为什么这里还要再包一层 try/catch：本属性会在 ModelDb.Preload、图鉴、奖励预览等
    /// "还没进战斗"的时机被求值，而 RelatedCardTips 要经 ModelDb 造卡实例（FromCard）。
    /// 那个阶段若模型库尚未就绪就会抛，异常会顺着 HoverTips 属性链一路带到启动路径 ——
    /// 那是 v0.0.1 启动崩溃的同类问题。这里宁可丢掉预览，也不能让异常逃出去。
    /// </remarks>
    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            var conceptTips = _conceptTips ??= GluttonTips.ConceptTips(this);

            IEnumerable<IHoverTip> relatedTips;
            try
            {
                // ToArray：强制在这里完成枚举，异常才落在这个 try 里，
                // 而不是等到调用方 foreach 时才抛（那时已经没有保护了）。
                relatedTips = RelatedCardTips.ToArray();
            }
            catch
            {
                relatedTips = [];
            }

            return conceptTips.Concat(relatedTips);
        }
    }

    private IReadOnlyList<IHoverTip>? _conceptTips;

    /// <summary>
    /// 本卡描述里"点名"的其他卡牌，会在悬停时显示它们的卡面预览。
    /// 例：「银枪列队」→「银质火铳」「银质液珠」；「餐前准备」→「银质餐刀」「银质餐叉」。
    /// </summary>
    protected virtual IEnumerable<IHoverTip> RelatedCardTips => [];
}
