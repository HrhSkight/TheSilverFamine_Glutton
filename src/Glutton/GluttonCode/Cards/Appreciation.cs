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
 * 3. 只有真的扣到了饱食才给力量（`LoseSated` 返回是否扣成），
 *    避免"没有饱食也白嫖力量"。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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

        for (int i = 0; i < DynamicVars.HitCount.IntValue; i++)
        {
            if (play.Target.IsDead)
            {
                break;
            }

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(ctx);

            if (await GluttonFeed.LoseSated(ctx, Owner, 1, this))
            {
                await PowerCmd.Apply<StrengthPower>(
                    ctx,
                    Owner.Creature,
                    DynamicVars["StrengthPower"].IntValue,
                    Owner.Creature,
                    this);
            }
        }
    }

    /// <summary>升级：段数 3 → 4（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars["HitCount"].UpgradeValueBy(1m);
}
