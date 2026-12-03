/**
 * SilverOsmosis（银质渗透）—— 设计稿 R129：2 费攻击（少见），对所有敌人造成 12 点伤害；
 * 带有负面效果的敌人受到的伤害翻倍。升级：16 点。
 *
 * 实现思路：
 * 1. 「翻倍」是逐目标判定的，所以不能像原版卡那样一次性 TargetingAllOpponents 打完，
 *    必须遍历每个可以被攻击的敌人、各自算一次伤害、各自结算一次。
 * 2. 「带有负面效果」的判定：该生物身上挂着任意 type == Debuff 的 Power。
 *    原版 Debuff 的定义就是 PowerType.Debuff（易伤/虚弱/中毒/饥涸都属于这一类），
 *    所以这里直接查 Powers 列表，不重复维护一份"哪些算负面"的名单。
 * 3. 伤害数值来自 DynamicVars.Damage，翻倍用 ×2，升级只动 Damage 变量，
 *    代码里没有任何写死的数字 —— 以后调平衡只改 DynamicVar。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银质渗透：对带负面效果的敌人翻倍伤害。</summary>
public class SilverOsmosis : GluttonCard
{
    public SilverOsmosis() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础伤害 12 点，升级 +4（设计稿 R129 的"升级 16"）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 打出即计数：本牌是银质牌，供「银质斩击 / 银质涟漪 / 银弹倾泻」等读取。
        GluttonFeed.NoteSilverPlayed(Owner);

        // 没有战斗状态就没有敌人可打（防御性返回，避免空引用）。
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        // 第一步：先快照敌人清单——结算过程中有敌人可能死亡并从 HittableEnemies 里移除，
        // 直接遍历活集合会在中途改变时抛异常。
        List<Creature> targets = combatState.HittableEnemies.ToList();

        // 第二步：逐个敌人单独结算，因为每个敌人的伤害可能不同（翻倍与否）。
        foreach (Creature enemy in targets)
        {
            // 判"是否带负面效果"：任一 Debuff 类 Power 即算。
            bool afflicted = enemy.Powers.Any(p => p.Type == PowerType.Debuff);

            // 带负面效果就翻倍，否则用基础值。
            decimal damage = afflicted ? DynamicVars.Damage.BaseValue * 2m : DynamicVars.Damage.BaseValue;

            // 第三歩：对单个目标打出这一下伤害（FromCard 让卡牌相关的加伤/倍率照常生效）。
            await DamageCmd.Attack(damage)
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(ctx);
        }
    }

    /// <summary>升级：基础伤害 12 → 16。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}
