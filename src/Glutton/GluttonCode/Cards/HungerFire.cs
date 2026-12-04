/**
 * HungerFire（饥火）—— 设计稿：1 费攻击（罕见），造成 6 点伤害，本场战斗中每获得 1 层饥涸伤害 +6。
 * 升级：基础 8、每层 8。
 *
 * 实现要点：
 * 1. 用 `CalculatedDamageVar` 把"基础 + 每层加成 × 本场累计获得的饥涸层数"表达成一个数值，
 *    这样卡面预览会显示真实伤害（和「银刀挥砍」「须尽欢」同一条路子），而不是死板的 6。
 * 2. 计数取 `GluttonFeed.FamishedGainedThisCombat`：**只加不减**。设计稿说的是"每获得一层"，
 *    被吞食抵扣掉的层数不该让伤害缩回去。
 * 3. 计数器的作用域绑在 `PlayerCombatState` 上，换战斗自动归零，不需要清表。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>饥火：越饿打得越狠的成长型攻击。</summary>
public class HungerFire : GluttonCard
{
    public HungerFire() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6m),
        new ExtraDamageVar(6m),
        new CalculatedDamageVar(ValueProp.Move)
            .WithMultiplier((card, _) => GluttonFeed.FamishedGainedThisCombat(card.Owner))
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { } target)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：基础 6 → 8，每层加成 6 → 8（设计稿升级值）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2m);
        DynamicVars.ExtraDamage.UpgradeValueBy(2m);
    }
}
