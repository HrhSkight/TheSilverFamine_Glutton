using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「啃噬」（R63）：0 费普通攻击，造成 6 伤害（升级 8），获得 1 层饥涸。
 * 它是"饥涸轴"的零费起点：几乎无成本地推进饥涸层数，用来喂「回味」以外的饥涸收益牌
 * （理智坍塌、厌食症、须尽欢…），代价是每层 -1 力量与战斗结束 -1 生命上限。
 * 实现要点：
 *   1) 伤害与饥涸层数都走变量：Damage(6)、PowerVar<FamishedPower>(1)；
 *   2) 先伤害后加饥涸——保证这次攻击按"加饥涸前的力量"结算，符合玩家直觉；
 *   3) 饥涸统一走 GluttonFeed.GainFamished，这样"获得饥涸"的钩子（如理智坍塌）都能收到。
 */
public class Gnaw : GluttonCard
{
    public Gnaw() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new PowerVar<FamishedPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：先结算伤害。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第二步：再加饥涸，层数取 FamishedPower 变量（默认 1），来源记为这张卡。
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }

    /// <summary>升级：伤害 6 → 8（设计稿 R63 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
