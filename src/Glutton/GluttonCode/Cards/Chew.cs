using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「咀嚼」（R69）：1 费普通攻击，造成 5 伤害 2 次（升级 6 伤害 2 次），
 * **若饱食不少于 3 层，再打一次** —— 它与「丰裕打击」不同：不要求有饱食也能打，
 * 但吃够了才吃满收益，卡在"半饱"状态时是纯亏损牌，逼玩家把饱食推过 3。
 * 实现要点：
 *   1) 阈值与基础次数都走变量（Threshold / HitCount），改数值不用改逻辑；
 *   2) 判断放在第一段伤害之后：先打完后 2 下，此时目标可能已经死，需要判活；
 *   3) 追加的那 1 次用同一张牌的 Damage 变量，因此力量/易伤照样生效。
 */
public class Chew : GluttonCard
{
    public Chew() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Move),
        new HitCountVar(2),
        new IntVar("Threshold", 5m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        Creature? target = play.Target;
        ArgumentNullException.ThrowIfNull(target, "cardPlay.Target");
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character?.AttackAnimDelay ?? 0.25f);
        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(combatState, ctx, play);

        int hits = DynamicVars.HitCount.IntValue;
        for (int i = 0; i < hits && !target.IsDead; i++)
        {
            IEnumerable<DamageResult> results = await CreatureCmd.Damage(
                ctx,
                target,
                DynamicVars.Damage,
                Owner.Creature,
                this,
                play);
            attackContext.AddHit(results);
        }

        // 目标已被打死就不再追加，避免攻击落在尸体上。
        if (target.IsDead) return;

        // 饱食达标 → 再打一次（设计稿：「若你的饱食不小于 3，再造成一次」）。
        if (GluttonFeed.Sated(Owner) >= DynamicVars["Threshold"].IntValue)
        {
            IEnumerable<DamageResult> results = await CreatureCmd.Damage(
                ctx,
                target,
                DynamicVars.Damage,
                Owner.Creature,
                this,
                play);
            attackContext.AddHit(results);
        }
    }

    /// <summary>升级：饱食阈值 5 → 3。</summary>
    protected override void OnUpgrade() => DynamicVars["Threshold"].UpgradeValueBy(-2m);

    /// <summary>金边（条件已满足）：饱食达到阈值才会追加一段。</summary>
    protected override bool ShouldGlowGoldInternal => HasSated(DynamicVars["Threshold"].IntValue);
}
