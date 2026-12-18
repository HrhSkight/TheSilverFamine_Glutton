/**
 * SilverCalamity（银质天灾）—— 设计稿 R130：1 费技能（罕见），将 3 张升级过的随机「银质」牌加入你的手牌，
 * 并将一张「灾荒」加入你的弃牌堆。消耗。升级：加入张数 3 → 5（费用不变）。
 *
 * 实现思路：
 * 1. 随机取牌用原版的 CardFactory.GetDistinctForCombat —— 它保证抽出来的牌互不重复，
 *    并且会走"可生成"过滤（原版 InfernalBlade / 试吃 都这么做）。
 *    候选池 = ModelDb.AllCards 里所有带 GluttonTags.Silver 的牌，所以以后新增银质牌自动纳入。
 * 2. 取出来的牌先 CardCmd.Upgrade（设计稿要求"升级过的"），再 AddGeneratedCardToCombat 进手牌。
 * 3. 灾荒（Famine）= 本 mod 的状态牌，用 CreateCard + AddGeneratedCardToCombat 丢进弃牌堆；
 *    它自己会在被抽到时给 2 层饥涸（见 Famine.AfterCardDrawn）。
 * 4. 升级只把加入张数从 3 提高到 5，费用保持 1。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银质天灾：一口气铺满银质牌，代价是塞一张灾荒进弃牌堆。</summary>
public class SilverCalamity : GluttonCard
{
    public SilverCalamity() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>自身带「消耗」（设计稿 R130）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>加入手牌的银质牌张数（基础 3 张，升级 +2）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    /// <summary>v0.2.1 关联卡牌：代价是塞进弃牌堆的「灾荒」。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<Famine>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var state = Owner.Creature.CombatState;
        if (state == null)
            return;

        // 候选池：所有带「银质」标签、且**不是 TOKEN**、且**不是这张牌自己**的卡。
        // v0.1.3 修正：TOKEN 是衍生牌（银质餐刀/餐叉/火铳/液珠），让它们出现在"随机三张"里
        // 等于用一张稀有牌的代价换一堆零费小牌，手感与期望严重不符，且会挤掉真正的稀有银质牌。
        // v0.1.4 修正：再排掉 SilverCalamity 自己（用户反馈 #5 —— 不该印出自己）。
        // 比较类型而不是 Id：ModelDb.AllCards 给的是"范式实例"，与战斗内的实例不是同一个对象。
        var silverPool = ModelDb.AllCards
            .Where(c => c.Tags.Contains(GluttonTags.Silver))
            .Where(c => c.Rarity != CardRarity.Token)
            .Where(c => c.GetType() != GetType())
            // v0.5.5.0：多人专属牌在单人局不进候选池（与卡池奖励同口径）。
            .Where(c => GluttonTags.IsAvailableInRun(c, Owner?.RunState))
            // 多人：候选顺序必须与加载顺序无关，否则同一颗种子在两端可能抽到不同的牌。
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal)
            .ToList();

        if (silverPool.Count > 0)
        {
            // 取 N 张互不相同的牌（N = Cards 变量）。
            int count = DynamicVars.Cards.IntValue;
            var picks = CardFactory.GetDistinctForCombat(
                Owner, silverPool, count, Owner.RunState.Rng.CombatCardGeneration).ToList();

            foreach (var pick in picks)
            {
                // 设计稿要求"升级过的"。
                CardCmd.Upgrade(pick);

                // v0.5 预改动 #10：这三张牌在本场战斗内耗能 -1（只是本场有效，
                // 所以用 EnergyCost.AddThisCombat 而不是改 Canonical 费用）。
                pick.EnergyCost.AddThisCombat(-1);

                await CardPileCmd.AddGeneratedCardToCombat(pick, PileType.Hand, Owner);
            }
        }

        // 代价：一张灾荒进弃牌堆（下次抽到会掉 2 层饥涸）。
        var famine = state.CreateCard<Famine>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(famine, PileType.Discard, Owner);
    }

    /// <summary>升级：加入张数 3 → 5。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2m);
}
