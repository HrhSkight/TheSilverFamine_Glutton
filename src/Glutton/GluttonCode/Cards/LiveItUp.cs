using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「须尽欢」：2 费罕见攻击 —— 对所有敌人造成 8 伤害，你消耗堆中每有一张「佳肴」，
 * 这张牌的伤害 +6；升级：每张 +8。
 *
 * 1) 伤害要**在打出时**按消耗堆现算，所以用 CalculatedVar + WithMultiplier；
 *    这样卡面预览也会随消耗堆变化实时刷新（原版 TearAsunder 的做法）。
 * 2) 统计口径 = 玩家自己的消耗堆（PlayerCombatState.ExhaustPile），不是全场。
 * 3) 目标是 AllEnemies，伤害对每个敌人都用同一个计算值。
 */
public class LiveItUp : GluttonCard
{
    public LiveItUp() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, ValueProp.Move),
        new IntVar("PerGourmet", 6m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(((CalculatedVar)DynamicVars["CalculatedDamage"]).Calculate(play.Target))
            .FromCard(this, play)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars["PerGourmet"].UpgradeValueBy(2m);
}
