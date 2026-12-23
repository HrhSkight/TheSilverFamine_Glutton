using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「画饼充饥」（R73）：0 费普通技能，在接下来的 Amount 回合内把「饥涸」当作「饱食」使用；
 * 自身消耗，升级**去掉**消耗。
 * 重复打出时叠加层数（Amount），每层延长 1 回合持续时间。
 * 它是一张"止血牌"：饥涸每层 -1 力量，堆到 5 层以上时一张牌就把当回合的力量损失抹掉，
 * 但只维持一个回合，所以玩家得算准"这一回合我要爆发"的时机。
 * 实现要点：
 *   1) 状态用可见能力 EmptyPromisePower 承载（v0.3.3）：FamishedPower 算 -力量时查它，
 *      玩家在状态栏能看到"本回合免疫饥涸"，而不是打完什么反馈都没有（v0.3.2 反馈 3）；
 *   2) 这张牌没有任何数值 → CanonicalVars 为空，描述里也没有占位符；
 *   3) 升级用 RemoveKeyword 摘掉 Exhaust，而不是"再加一个能回收的牌"。
 */
public class EmptyPromise : GluttonCard
{
    public EmptyPromise() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>v0.9.2 反馈 5：1 费 7 格挡（升级 10）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 挂"饥涸视为饱食"的可见能力；本次 +1 层，由 EmptyPromisePower 在本方回合结束时倒计时。
        await PowerCmd.Apply<EmptyPromisePower>(ctx, Owner.Creature, 1, Owner.Creature, this);

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    /// <summary>升级：格挡 7 → 10。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    /// <summary>金边（条件已满足）：当前拥有饥涸。</summary>
    protected override bool ShouldGlowGoldInternal => HasFamished(1);
}
