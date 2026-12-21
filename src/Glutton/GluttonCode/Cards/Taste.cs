using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「品尝」：初始卡，1 费攻击，若你拥有饱食，失去 1 层并获得 1 点力量；
 * 造成 5 伤害 2 次（升级 7）。
 * 它是「饱食 → 力量」这条兑换轴最直接的入口，也是角色第一回合的默认节奏点：
 * 先吃（前菜/小菜）积累饱食，再用品尝把饱食换成力量，进入中期输出。
 * 实现要点：
 *   1) 三件数值全部走 DynamicVar：Damage(8)、PowerVar<StrengthPower>(2)、IntVar("SatedCost", 1)，
 *      描述里分别是 {Damage:diff()} / {StrengthPower:diff()} / {SatedCost:diff()}，升级时自动高亮；
 *   2) 先结算伤害再扣饱食：避免"伤害还没打出去，饱食就被扣了"的视觉与结算顺序问题；
 *   3) 只有真的拥有饱食（Amount > 0）才扣层与加力量，没饱食时只当普通攻击。
 */
public class Taste : GluttonCard
{
    public Taste() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HitCountVar(2),
        new DamageVar(5, ValueProp.Move),
        new PowerVar<StrengthPower>(1),
        new IntVar("SatedCost", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：若拥有饱食，先失去 1 层并获得 1 点力量。
        var sated = Owner.Creature.GetPower<SatedPower>();
        if (sated is { Amount: > 0 })
        {
            // 扣 SatedCost 层饱食（默认 1 层），来源记为这张卡，便于钩子识别。
            int cost = DynamicVars["SatedCost"].IntValue;
            await PowerCmd.ModifyAmount(ctx, sated, -cost, Owner.Creature, this);

            // 直接改 Power 层数不会触发「吸收」/「银质手铠」这类监听，必须显式通知（v0.9.2 反馈 2）。
            await GluttonFeed.NotifySatedChanged(ctx, Owner, -cost);

            await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, DynamicVars["StrengthPower"].IntValue, Owner.Creature, this);
        }

        // 第二步：造成伤害两次（单体，目标由玩家点击选择）。
        await CommonActions.CardAttack(this, play, DynamicVars.HitCount.IntValue).Execute(ctx);
    }

    /// <summary>升级：每次伤害 5 → 7；力量固定为 1。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }

    /// <summary>金边（条件已满足）：够付饱食才会换力量。</summary>
    protected override bool ShouldGlowGoldInternal => HasSated(DynamicVars["SatedCost"].IntValue);
}
