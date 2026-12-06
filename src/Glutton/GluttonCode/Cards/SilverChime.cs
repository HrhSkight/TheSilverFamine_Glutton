/**
 * SilverChime（银铃飘荡）—— 设计稿 R42：1 费技能。
 * 历史：v0.2 起"先给全体虚弱，再把手中状态牌换成银质餐刀"；v0.5 去掉升级餐刀。
 * v0.8 预改动 #8：虚弱改为「脆弱 3 层」，并新增自身格挡 5(8)。
 * v0.8.1 修正：v0.8 那次重写把"状态牌换餐刀"整段删掉了，用户指出这是**改过头**——
 *              转化部分是保留的，本次把状态牌→银质餐刀的流程加回来。
 *
 * 最终效果（1 费）：给予所有敌人 3 层脆弱；获得 5(8) 格挡；
 *                  消耗你手中所有状态牌，每消耗一张获得一张银质餐刀。
 *
 * 实现顺序：先脆弱（与手牌无关）→ 再格挡 → 最后快照手牌状态牌、逐张消耗、按张数造餐刀。
 * 快照是必须的：边遍历边消耗会改动集合。
 *
 * 注意：「本场/本回合打出过几张银质牌」由 GluttonFeed 从引擎战斗历史推导（v0.7.7），
 * 卡牌不要自己记账，否则一张牌会被算两次。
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
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银铃飘荡：削弱敌人、自身加甲，并把手里拖后腿的状态牌转成银质餐刀。</summary>
public class SilverChime : GluttonCard
{
    public SilverChime() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>脆弱 3 层（升级不加）+ 格挡 5（升级 8）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FrailPower>(3m),
        new BlockVar(5m, ValueProp.Move),
    ];

    /// <summary>状态牌换来的「银质餐刀」。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverKnife>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        // 第一步：全体敌人获得 3 层[脆弱]（Frail：受击时格挡收益降低，不是易伤）。
        await PowerCmd.Apply<FrailPower>(
            ctx, combatState.HittableEnemies, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);

        // 第二步：自身获得格挡。
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

        var playerState = Owner.PlayerCombatState;
        if (playerState == null)
            return;

        // 第三步：把手牌里的状态牌抄一份清单（边遍历边消耗会改变集合）。
        List<CardModel> statuses = playerState.Hand.Cards.Where(c => c.Type == CardType.Status).ToList();

        // 第四步：逐张消耗，走引擎流程（会触发消耗相关的钩子）。
        foreach (var status in statuses)
            await CardCmd.Exhaust(ctx, status);

        if (statuses.Count == 0)
            return;

        // 第五步：按状态牌张数造银质餐刀进手牌。
        for (int i = 0; i < statuses.Count; i++)
        {
            var knife = combatState.CreateCard<SilverKnife>(Owner);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, Owner);
        }
    }

    /// <summary>升级：格挡 5 → 8。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
