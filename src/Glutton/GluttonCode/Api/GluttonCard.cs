using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Glutton.Character;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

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

    // ── 「条件已满足」的共享读法（供 ShouldGlowGoldInternal 使用）──────────────
    //
    // 原版 CardModel.ShouldGlowGold 会在手牌里**每帧**求值，因此这里只允许纯读、
    // 不分配、不 await；所有判定都必须能在两侧客户端上得到同样的结果（多人对局）。
    protected bool HasSated(int minimum) => HasSated(Owner, minimum);

    protected static bool HasSated(Player? player, int minimum) =>
        player != null && GluttonFeed.Sated(player) >= minimum;

    protected bool HasFamished(int minimum) => HasFamished(Owner, minimum);

    protected static bool HasFamished(Player? player, int minimum) =>
        player != null && GluttonFeed.Famished(player) >= minimum;

    /// <summary>手牌里是否有可吞食的佳肴（「大宴会!」这类需要素材的卡）。</summary>
    protected bool HandHasGourmet(bool excludingThis = false) =>
        HandOf(Owner)?.Any(card => GourmetKit.Is(card)
                                 && !(excludingThis && ReferenceEquals(card, this))) == true;

    /// <summary>手牌里是否有指定类型的牌（例如「灾荒」）。</summary>
    protected bool HandHas<TCard>() where TCard : CardModel =>
        HandOf(Owner)?.Any(card => card is TCard) == true;

    /// <summary>消耗堆里是否有佳肴（「回头客」需要素材）。</summary>
    protected bool ExhaustHasGourmet() =>
        Owner?.PlayerCombatState?.ExhaustPile.Cards.Any(card => GourmetKit.Is(card)) == true;

    /// <summary>弃牌堆是否非空（「反刍」需要素材）。</summary>
    protected bool DiscardHasCards() => Owner?.PlayerCombatState?.DiscardPile.IsEmpty == false;

    /// <summary>手牌是否还没满（「反刍」这类回手牌需要空位）。</summary>
    protected bool HandHasRoom() => HandOf(Owner)?.Count < CardPile.MaxCardsInHand;

    /// <summary>
    /// 本回合已打出的银质牌数（「银质手铠」的 N）。
    /// 注意：卡牌库/牌组预览里显示的是 canonical 模型，访问 Owner 会触发
    /// AssertMutable 抛 CanonicalModelException（异常会打断 NCard.UpdateVisuals，
    /// 表现为快速滚动卡牌库时整行卡牌空白、并连带 NCardGrid 行列表越界）。
    /// 所以这里必须先判断 IsMutable，canonical 模型一律按 0 显示。
    /// </summary>
    protected int SilverPlayedThisTurn =>
        IsMutable && Owner is { } owner ? GluttonFeed.SilverPlayedThisTurn(owner) : 0;

    private static IReadOnlyList<CardModel>? HandOf(Player? player) => player?.PlayerCombatState?.Hand.Cards;

    /// <summary>手牌里是否有状态牌（「银铃飘荡」需要素材）。</summary>
    protected bool HandHasStatus() =>
        HandOf(Owner)?.Any(card => card.Type == CardType.Status) == true;

    /// <summary>抽牌堆是否还有牌（「银叉打击」需要素材）。</summary>
    protected bool DrawPileHasCards() => Owner?.PlayerCombatState?.DrawPile.IsEmpty == false;

    /// <summary>场上是否有带负面效果的敌人（「银质渗透」翻倍条件）。</summary>
    protected bool AnyEnemyDebuffed()
    {
        var combat = Owner?.Creature?.CombatState;
        return combat != null && combat.HittableEnemies.Any(
            enemy => enemy.Powers.Any(power => power.Type == PowerType.Debuff));
    }

    /// <summary>手牌中费用最高的那张是不是佳肴（「生吞」的目标条件）。</summary>
    protected bool HandTopCostIsGourmet()
    {
        var hand = HandOf(Owner);
        if (hand == null || hand.Count == 0)
        {
            return false;
        }

        var top = hand.OrderByDescending(card => card.EnergyCost.GetResolved()).First();
        return GourmetKit.Is(top);
    }

    /// <summary>当前伤害是否打得穿至少一个敌人的格挡（「就地取材」的收益条件）。</summary>
    protected bool DamageBeatsAnyEnemyBlock()
    {
        if (Owner is not { } owner || owner.Creature?.CombatState is not { } combat)
        {
            return false;
        }

        decimal damage = DynamicVars.Damage.IntValue + owner.Creature.GetPowerAmount<StrengthPower>();
        return combat.HittableEnemies.Any(enemy => enemy.Block < damage);
    }

    /// <summary>饥涸是否多于饱食（「衔尾」交换才划算）。</summary>
    protected bool FamishedExceedsSated() =>
        Owner != null && GluttonFeed.Famished(Owner) > GluttonFeed.Sated(Owner);

    /// <summary>本回合还没获得过饱食（「小菜」的加成条件）。</summary>
    protected bool HasNotGainedSatedThisTurn() =>
        Owner != null && !GluttonFeed.GainedSatedThisTurn(Owner);

    /// <summary>本回合还能获得饱食（「满溢」的收益条件）。</summary>
    protected bool CanGainSated() => Owner != null && GluttonFeed.CanGainSated(Owner);

    /// <summary>是否第一回合（「催菜」的固有触发条件）。</summary>
    protected bool IsFirstTurn() => Owner?.PlayerCombatState?.TurnNumber == 1;

    /// <summary>玩家当前能量是否为 0（「举杯格挡」的条件）。</summary>
    protected bool EnergyIsZero() => Owner?.PlayerCombatState?.Energy == 0;

    /// <summary>本回合还没打出过牌（「即兴料理」的条件）。</summary>
    protected bool HasNotPlayedCardThisTurn() =>
        Owner != null && !GluttonFeed.HasPlayedCardThisTurn(Owner);
}
