using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
 * 设计稿「无厌贪欲」（R56）：1 费罕见能力，**每当你吞食时，对所有敌人造成 8 伤害**（升级 11）。
 * 它是"吞食轴"的核心引擎：把吞食从"资源转换"变成"伤害来源"，
 * 与「贪吃」（一次吃两张）、「失态」（一次吃三张）配合时爆发最高。
 * 实现要点：
 *   1) 吞食没有原版钩子，用的是本 mod 自建的 GluttonPower.OnEat（由 GluttonFeed.Eat 派发），
 *      所以"一次吞食多张牌"只触发一次，符合用户 B1 的术语定义；
 *   2) 伤害挂在能力上（Amount），卡牌只负责按变量挂载，改数值只改卡面；
 *   3) 遍历 HittableEnemies 逐个结算，避免 TargetingAllOpponents 在多敌人时合并成一次。
 */
public class InsatiableGreed : GluttonCard
{
    public InsatiableGreed() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Damage", 8m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<InsatiableGreedPower>(
            ctx, Owner.Creature, DynamicVars["Damage"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：8 → 11（设计稿 R56 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(3m);
}
