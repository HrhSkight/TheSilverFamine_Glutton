/**
 * SilverChime（银铃飘荡）—— 设计稿 R42：1 费技能，消耗手中所有状态牌，每消耗一张生成一张银质餐刀。
 * 升级：生成的是升级过的银质餐刀。
 *
 * 实现思路：
 * 1. 先在手里数出所有 Status 类型的牌（Status = 原版的状态牌，如灾荒、伤口）。
 * 2. 逐张消耗掉（主动消耗的一种：它们不是虚无，所以算）。
 * 3. 按张数造等量银质餐刀进手牌；升级时先把餐刀升级再放进去。
 * 4. 一张状态牌都没有时也不报错，只是什么都不发生。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银铃飘荡：把手里拖后腿的状态牌转成银质餐刀。</summary>
public class SilverChime : GluttonCard
{
    public SilverChime() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>升级后造的餐刀是升级过的。</summary>
    private bool _upgradedKnives;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        GluttonFeed.NoteSilverPlayed(Owner);

        var state = Owner.PlayerCombatState;
        if (state == null) return;

        // 第一步：把手牌里的状态牌抄一份清单（边遍历边消耗会改变集合，必须先快照）。
        List<MegaCrit.Sts2.Core.Models.CardModel> statuses =
            state.Hand.Cards.Where(c => c.Type == CardType.Status).ToList();

        // 第二步：逐张消耗。用 CardCmd.Exhaust 走引擎流程（会触发消耗相关的钩子）。
        foreach (var status in statuses)
            await CardCmd.Exhaust(ctx, status);

        if (statuses.Count == 0) return;

        // 第三步：按状态牌张数造银质餐刀，升级态由 _upgradedKnives 决定。
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        for (int i = 0; i < statuses.Count; i++)
        {
            var knife = combatState.CreateCard<SilverKnife>(Owner);
            if (_upgradedKnives) CardCmd.Upgrade(knife);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, Owner);
        }
    }

    /// <summary>升级：生成升级过的银质餐刀（设计稿值）。</summary>
    protected override void OnUpgrade() => _upgradedKnives = true;
}
