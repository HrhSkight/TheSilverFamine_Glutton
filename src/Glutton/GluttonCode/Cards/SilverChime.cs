/**
 * SilverChime（银铃飘荡）—— 设计稿 R42：1 费技能。
 * v0.2 改动（`v0.2预改动.txt` #8）：先使所有敌人获得 1 层虚弱，随后走原效果。
 * 原效果：消耗手中所有状态牌，每消耗一张生成一张银质餐刀（升级后是升级过的餐刀）。
 *
 * 实现思路：
 * 1. 先给全体上虚弱（WeakPower），这一步与手牌无关，所以放在最前面；
 * 2. 再在手里数出所有 Status 类型的牌（如灾荒），快照后逐张消耗；
 * 3. 按张数造等量银质餐刀进手牌；升级时先把餐刀升级再放进去；
 * 4. 一张状态牌都没有时也只上虚弱，不报错。
 *
 * 注意：v0.1.1 起「本场/本回合打出过几张银质牌」由 GluttonCard.BeforeCardPlayed 统一记账，
 * 这里**不能**再手动 NoteSilverPlayed，否则一张牌会被算两次（v0.2 顺手修掉）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/// <summary>银铃飘荡：把手里拖后腿的状态牌转成银质餐刀，顺手削弱敌人。</summary>
public class SilverChime : GluttonCard
{
    public SilverChime() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>虚弱层数（v0.2 #8：1 层）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(1m)];

    /// <summary>v0.2.1 关联卡牌：状态牌换来的「银质餐刀」（升级态跟着本牌走）。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverKnife>(_upgradedKnives),
    ];

    /// <summary>升级后造的餐刀是升级过的。</summary>
    private bool _upgradedKnives;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        // 第一步（v0.2 新增）：使所有敌人获得虚弱。
        await PowerCmd.Apply<WeakPower>(
            ctx, combatState.HittableEnemies, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);

        var playerState = Owner.PlayerCombatState;
        if (playerState == null)
            return;

        // 第二步：把手牌里的状态牌抄一份清单（边遍历边消耗会改变集合，必须先快照）。
        List<CardModel> statuses = playerState.Hand.Cards.Where(c => c.Type == CardType.Status).ToList();

        // 第三步：逐张消耗，走引擎流程（会触发消耗相关的钩子）。
        foreach (var status in statuses)
            await CardCmd.Exhaust(ctx, status);

        if (statuses.Count == 0)
            return;

        // 第四步：按状态牌张数造银质餐刀，升级态由 _upgradedKnives 决定。
        for (int i = 0; i < statuses.Count; i++)
        {
            var knife = combatState.CreateCard<SilverKnife>(Owner);
            if (_upgradedKnives)
                CardCmd.Upgrade(knife);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, Owner);
        }
    }

    /// <summary>升级：生成升级过的银质餐刀。</summary>
    protected override void OnUpgrade() => _upgradedKnives = true;
}
