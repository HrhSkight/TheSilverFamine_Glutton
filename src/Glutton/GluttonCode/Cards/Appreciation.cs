/**
 * Appreciation（鉴赏）—— 设计稿 v5：1 费攻击（先古），造成 4 点伤害 3 次，
 * 每次攻击命中时失去一层饱食以获得 1 点力量。升级：4 点伤害 4 次。
 *
 * 这是初始卡「品尝」的先古版本，由先古之民「欧罗巴斯」的先古遗物「先古之牙」
 * （`ArchaicTooth`）通过「初始卡 → 先古卡」映射提供，见
 * `Patches/ArchaicToothTranscendencePatch.cs`。
 *
 * 实现要点：
 * 1. 逐段结算而不是一次给 3 段：每段之后要单独扣一层饱食、给 1 点力量，
 *    用 `CommonActions.CardAttack(this, play, 3)` 会把三段并成一次结算，拿不到这个颗粒度。
 * 2. 目标已死就提前跳出：否则后面几段会打在尸体上白扣饱食。
 * 3. 力量**无条件**获得：每段命中先扣 1 层饱食、再给 1 点力量，扣减允许把饱食扣成负数
 *    （v0.5.6，用户 m07808「直接扣减饱食」的笔误更正）。
 *    饱食透支的代价留到战斗结束按掉血结算，不在出牌时卡人。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>鉴赏：先古版的「品尝」，把饱食一层层换成力量。</summary>
public class Appreciation : GluttonCard
{
    public Appreciation() : base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4m, ValueProp.Move),
        new HitCountVar(3),
        new PowerVar<StrengthPower>(1m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is null)
        {
            return;
        }

        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character?.AttackAnimDelay ?? 0.25f);
        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(combatState, ctx, play);

        for (int i = 0; i < DynamicVars.HitCount.IntValue; i++)
        {
            if (play.Target.IsDead)
            {
                break;
            }

            DamageTargetData[] targetData =
            [
                new DamageTargetData(play.Target)
                {
                    hitVfx = "vfx/vfx_attack_slash",
                    playVfxOnCreatureCenter = true,
                },
            ];
            IEnumerable<DamageResult> results = await CreatureCmd.Damage(
                ctx,
                targetData,
                DynamicVars.Damage.BaseValue,
                DynamicVars.Damage.Props,
                Owner.Creature,
                this,
                play);
            attackContext.AddHit(results);

            // 先扣饱食（允许扣成负数），再无条件给力量。
            await GluttonFeed.LoseSated(ctx, Owner, 1, this);
            await PowerCmd.Apply<StrengthPower>(
                ctx,
                Owner.Creature,
                DynamicVars["StrengthPower"].IntValue,
                Owner.Creature,
                this);
        }
    }

    /// <summary>升级：段数 3 → 4（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars["HitCount"].UpgradeValueBy(1m);
}
