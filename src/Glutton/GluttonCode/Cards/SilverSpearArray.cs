/**
 * SilverSpearArray（银枪列队）—— 设计稿 R21：1 费技能（稀有），将你手中所有状态牌和攻击牌变为「银质火铳」，消耗。
 * 升级：变为升级过的「银质火铳」。
 *
 * 实现思路：
 * 1. "变为"用引擎的 CardCmd.Transform(original, replacement)：它会把原牌从所在牌堆移除、
 *    把 replacement 放进同一个位置，并且照常触发"变化"相关的视觉与钩子 ——
 *    比"先 Exhaust 再 AddGeneratedCardToCombat"更贴近设计语义（不是消耗，是变化）。
 * 2. replacement 必须用 CombatState.CreateCard<T>(Player) 现造，并**在入堆前**决定升级态
 *    （CardCmd.Upgrade 之后再交给 Transform 放进手牌）。
 * 3. 遍历前先 ToList()：Transform 会改动手牌集合，直接遍历会有"集合被修改"的风险。
 * 4. 本牌自己是技能，不会被自己的效果转化；转化完再把自己消耗掉（设计稿"消耗"）。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银枪列队：把手牌里的攻击牌整排换成火铳。</summary>
public class SilverSpearArray : GluttonCard
{
    public SilverSpearArray() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>自身带「消耗」（设计稿 R21）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>
    /// v0.2.1 关联卡牌：悬停时直接看到「银质火铳」和它的下一形态「银质液珠」。
    /// 火铳的升级态跟着本牌的升级态走（升级版银枪列队铺出来的是升级过的火铳）。
    /// </summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverMusket>(_upgraded),
        GluttonTips.CardPreview<SilverDroplet>(),
    ];

    /// <summary>升级后转化出来的火铳也是升级过的。</summary>
    private bool _upgraded;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var state = Owner.Creature.CombatState;
        if (state == null)
            return;

        var hand = Owner.PlayerCombatState?.Hand;
        if (hand == null)
            return;

        // 先固化快照再遍历：Transform 会改动手牌。
        // v0.6.6：范围从「攻击牌」扩到「状态牌和攻击牌」——状态牌（灾荒等）同样会被换成火铳。
        var attacks = hand.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Status)
            .ToList();

        foreach (var attack in attacks)
        {
            // 造一张银质火铳，按升级态决定是否先升级。
            var musket = state.CreateCard<SilverMusket>(Owner);
            if (_upgraded)
                CardCmd.Upgrade(musket);

            // 用"变化"替换掉原来的攻击牌（原牌不会进消耗堆，符合"变为"的语义）。
            await CardCmd.Transform(attack, musket);
        }

        // 本牌自己是银质牌，记一笔供其它银质联动读取。
    }

    /// <summary>升级：转化出来的火铳改为升级过的（设计稿 R21 升级项）。</summary>
    protected override void OnUpgrade() => _upgraded = true;
}
