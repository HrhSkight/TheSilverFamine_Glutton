using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「画饼充饥」（R73）：0 费普通技能，在这个回合你不受饥涸影响；自身消耗，
 * 升级**去掉**消耗。
 * 它是一张"止血牌"：饥涸每层 -1 力量，堆到 5 层以上时一张牌就把当回合的力量损失抹掉，
 * 但只维持一个回合，所以玩家得算准"这一回合我要爆发"的时机。
 * 实现要点：
 *   1) 不新增 Power，而是让 FamishedPower.ModifyDamageAdditive 在算 -力量时查一个"本回合抑制"集合：
 *      GluttonFeed.SuppressFamishedThisTurn 把 (Player, PlayerCombatState, 回合数) 记进去，
 *      换回合或换战斗时键自然失效，不需要手动清理；
 *   2) 这张牌没有任何数值 → CanonicalVars 为空，描述里也没有占位符；
 *   3) 升级用 RemoveKeyword 摘掉 Exhaust，而不是"再加一个能回收的牌"。
 */
public class EmptyPromise : GluttonCard
{
    public EmptyPromise() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>自身消耗；升级会把它摘掉，于是可以每回合重复使用。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 登记"本回合免疫饥涸"：FamishedPower 计算减力量时会先查这个集合。
        GluttonFeed.SuppressFamishedThisTurn(Owner);
        return Task.CompletedTask;
    }

    /// <summary>升级：去掉「消耗」。</summary>
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}
