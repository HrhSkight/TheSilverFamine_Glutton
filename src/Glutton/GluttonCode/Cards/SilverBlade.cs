/**
 * SilverBlade（银刀挥砍）—— 设计稿 R120：1 费攻击（普通），造成 10 点伤害；
 * 你的「力量」对这张牌生效两次。升级：13 点。
 *
 * 实现思路（v0.3.3 重写）：
 * 1. 用原版的 CalculatedDamageVar（AshenStrike/BodySlam 同款）表达"基础 + 动态加成"，
 *    这样**卡面会实时显示真实伤害**，包括力量翻倍后的数值。
 * 2. 伤害公式：CalculationBase(10) + ExtraDamage(1) × multiplier，
 *    其中 multiplier = 当前力量层数。于是计算出的是"基础 + 一份力量"。
 * 3. 真正结算时引擎还会在伤害管线里再叠一次力量（StrengthPower 走 ModifyDamageAdditive），
 *    所以最终伤害 = 基础 + 两份力量 —— 正好是"力量生效两次"。
 *    卡面预览同理（CalculatedDamageVar.UpdateCardPreview 会跑 ModifyDamage 全局钩子），
 *    预览值也同样叠两次，不会再出现"只显示一倍力量"的问题（v0.3.2 反馈 4）。
 * 4. 负力量时乘算可能把公式拉成负数，交给引擎的 Math.Max(0) 兜底。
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

/// <summary>银刀挥砍：力量双倍生效的单体攻击。</summary>
public class SilverBlade : GluttonCard
{
    public SilverBlade() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>
    /// 基础 10 + 1×力量（"1" 由 ExtraDamage 承载，方便升级只动基础值）。
    /// 升级 +3 只加基础伤害，"生效两次"永远保留。
    /// </summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(10m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move)
            // v0.9.5：力量生效两次（升级三次）—— 倍率放在这里，基础值不再随升级变化。
            .WithMultiplier((card, _) =>
                card.Owner.Creature.GetPowerAmount<StrengthPower>() * (card.IsUpgraded ? 3m : 2m))
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { } target) return;

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：力量生效次数 2 → 3（基础伤害不变）。</summary>
    protected override void OnUpgrade()
    {
    }
}
