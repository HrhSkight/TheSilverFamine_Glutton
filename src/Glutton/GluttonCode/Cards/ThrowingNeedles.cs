/**
 * ThrowingNeedles（抛掷银针）—— 设计稿 R122：1 费攻击（普通），对所有敌人造成 8 点伤害，
 * 并给予 1 层「易伤」和 1 层「脆弱」。升级：10 点伤害。
 *
 * 实现思路：
 * 1. 群体伤害用原版 Thunderclap 的写法：DamageCmd.Attack(Damage).FromCard(...).TargetingAllOpponents(CombatState)。
 * 2. 群体上负面也用同款写法：PowerCmd.Apply<T>(ctx, CombatState.HittableEnemies, 层数, Owner.Creature, this)
 *    —— 第二个参数接受 Creature 集合，引擎会自动逐目标施加。
 * 3. 三个数值（伤害 / 易伤 / 脆弱）都走 DynamicVar，升级只动伤害，
 *    负面层数固定在 1 层（升级不加强控制效果）。
 * 4. 先打伤害再上负面：这样这一下伤害本身吃不到自己刚上的易伤加成，符合"这一击没加成"的直觉。
 */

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

/// <summary>抛掷银针：群体小伤害 + 易伤 + 脆弱。</summary>
public class ThrowingNeedles : GluttonCard
{
    public ThrowingNeedles() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>伤害 8 点 / 易伤 1 层 / 脆弱 1 层，全部作为变量参与卡面显示与升级。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8m, ValueProp.Move),
        new PowerVar<VulnerablePower>(1m),
        new PowerVar<FrailPower>(1m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        GluttonFeed.NoteSilverPlayed(Owner);

        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        // 第一步：群体伤害（一次结算，命中所有可攻击敌人）。
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        // 第二步：群体挂易伤（层数取变量，升级不变）。
        await PowerCmd.Apply<VulnerablePower>(
            ctx, combatState.HittableEnemies, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);

        // 第三步：群体挂脆弱（降格挡，配合银质体系的群体攻击使用）。
        await PowerCmd.Apply<FrailPower>(
            ctx, combatState.HittableEnemies, DynamicVars["FrailPower"].BaseValue, Owner.Creature, this);
    }

    /// <summary>升级：伤害 8 → 10。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
