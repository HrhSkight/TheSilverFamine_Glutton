/**
 * SilverWaltz（银之圆舞）—— 设计稿 R20：7 费攻击（稀有），造成 33 点伤害（升级 44）。
 *
 * 设计口径（v0.1.1 按玩家反馈更正，原实现是"整场战斗累计"，见 v0.1.0 反馈第 1 条）：
 *   只有这张牌**在手上时**打出的银质牌才参与减费。
 *   也就是说：它在手里待着的时候，你每打出一张银质牌，它就便宜 1 费；
 *          它一旦被打出去（离开手牌），这次攒下的折扣作废，下次抽回手里又从 7 费开始。
 *
 * 实现思路：
 * 1. 用卡牌自己的字段 _playsWhileInHand 记账，而不是读 GluttonFeed 的全场计数
 *    —— 全场计数服务的是「银质斩击」「银弹倾泻」那种"本场/本回合"收益，语义不同，不能混用。
 * 2. 记账点选 BeforeCardPlayed：引擎在每次出牌前会通知所有"监听者模型"，
 *    手牌里的卡也在监听者之列（CombatState.IterateHookListeners 会把 AllPiles 里的牌都加进去）。
 *    这里只在自己确实位于手牌、且被打出的是一张银质牌（且不是自己）时 +1。
 * 3. 费用用 TryModifyEnergyCostInCombat 现算：7 - _playsWhileInHand，最低 0。
 *    用这个钩子而不是改 EnergyCost 实例，好处是不用维护"回合结束恢复原价"，离场即失效。
 * 4. 自己被打出时（OnPlay）把计数清零：它进弃牌堆再回手时应该是一张全新的 7 费牌。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银之圆舞：在手上时越铺银质牌越便宜的大伤害。</summary>
public class SilverWaltz : GluttonCard
{
    /// <summary>这张牌待在手上期间，打出的银质牌张数（只在手牌时累加，打出自己时清零）。</summary>
    private int _playsWhileInHand;

    public SilverWaltz() : base(7, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础 33 点伤害，升级 44 点。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(33m, ValueProp.Move)];

    /// <summary>
    /// 每次有牌被打出时（在结算之前）被通知：只统计"自己在手牌、且打出去的是银质牌、且不是自己"的情况。
    /// </summary>
    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // 先走基类：基类负责全局的"本场/本回合银质牌计数"（银质斩击、银弹倾泻要用）。
        base.BeforeCardPlayed(cardPlay);

        // 不在手里就不参与计数 —— 这是本次修正的核心。
        if (Pile?.Type != PileType.Hand) return Task.CompletedTask;

        // 自己被打出时不算（那一下是消费折扣，而不是累积折扣）。
        if (ReferenceEquals(cardPlay.Card, this)) return Task.CompletedTask;

        // 只认银质牌。
        if (!cardPlay.Card.Tags.Contains(GluttonTags.Silver)) return Task.CompletedTask;

        _playsWhileInHand++;
        return Task.CompletedTask;
    }

    /// <summary>
    /// 引擎每次询问"这张牌现在几费"时调用：7 费减去"在手上期间打出的银质牌数"。
    /// </summary>
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        // 先给出"未修改"的默认值，条件不满足就直接返回 false。
        modifiedCost = originalCost;

        // 只处理自己，否则会把全手牌都变成廉价牌。
        if (card != this) return false;

        // 没攒到折扣就不必报"我改了"，避免无意义的 UI 刷新。
        if (_playsWhileInHand <= 0) return false;

        // 最低 0 费。
        modifiedCost = Math.Max(0m, originalCost - _playsWhileInHand);
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 折扣是一次性的：这张牌出手后，攒的层数清零。
        _playsWhileInHand = 0;

        await CommonActions.CardAttack(this, play).Execute(ctx);
    }

    /// <summary>升级：33 → 44 点伤害。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(11m);
}
