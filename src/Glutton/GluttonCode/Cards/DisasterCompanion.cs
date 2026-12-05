using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 灾涸伴身（v5 设计稿 R128 之后新增）：1 费罕见技能，本回合受到的伤害减少「饥涸层数」点，带消耗。
 * 升级只加「保留」——数值本身跟着饥涸走，所以升级不再加数字，符合设计稿「1c,保留」。
 *
 * 实现要点：
 *   1) 减伤在 Apply 时就把当前饥涸层数固化成 Power 的层数：
 *      饥涸本回合内再变动不会让减伤跟着变，避免"先叠饥涸再打这张卡"的取巧。
 *   2) 减伤走 `DisasterCompanionPower.ModifyDamageAdditive` 返回负值；
 *      不自己监听伤害事件，避免与引擎的护甲/无实体顺序打架。
 *   3) 饥涸为 0 时打出去等于空放，所以直接 return（不白给一个空 Power）。
 */
public class DisasterCompanion : GluttonCard
{
    public DisasterCompanion() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int reduction = GluttonFeed.Famished(Owner);
        if (reduction <= 0) return;

        await PowerCmd.Apply<DisasterCompanionPower>(ctx, Owner.Creature, reduction, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
