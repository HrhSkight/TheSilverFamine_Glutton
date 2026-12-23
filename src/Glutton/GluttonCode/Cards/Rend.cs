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
 * 设计稿「撕扯」（R62）：2 费普通攻击，造成 4 伤害 3 次（升级 4 次），
 * **每次未被格挡的伤害都给 1 层饱食** —— 它把"打出伤害"直接换成饱食，
 * 是饱食轴里少见的"边打边吃"，也是「鉴赏家」「咀嚼」的喂食器。
 * 实现要点：
 *   1) 必须逐次结算，不能一次算 3 下再统一加饱食，否则无法判断哪一下被格挡；
 *   2) 判断是否被格挡：打之前记目标当前血，打之后比一次（掉血 = 有未被格挡的伤害）；
 *   3) 加饱食统一走 GluttonFeed.GainSated，保证「终盘」转化与「小菜」的回合标记都生效；
 *   4) 目标死了就提前结束，避免对着尸体继续打。
 */
public class Rend : GluttonCard
{
    public Rend() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new HitCountVar(3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        Creature? target = play.Target;
        if (target is null)
        {
            return;
        }

        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character?.AttackAnimDelay ?? 0.25f);
        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(combatState, ctx, play);

        int hits = DynamicVars.HitCount.IntValue;
        for (int i = 0; i < hits; i++)
        {
            // 记录这一下之前目标的血量，用来判断有没有被完全格挡。
            int hpBefore = target.CurrentHp;

            IEnumerable<DamageResult> results = await CreatureCmd.Damage(
                ctx,
                target,
                DynamicVars.Damage,
                Owner.Creature,
                this,
                play);
            attackContext.AddHit(results);

            // 掉血了说明这一下有未被格挡的部分 → 换 1 层饱食。
            if (target.CurrentHp < hpBefore)
            {
                await GluttonFeed.GainSated(ctx, Owner, 1, this);
            }

            if (target.IsDead)
            {
                return;
            }
        }
    }

    /// <summary>升级：3 次 → 4 次（设计稿 R62 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.HitCount.UpgradeValueBy(1m);
}
