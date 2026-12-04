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
 * 1) 伤害要**在打出时**按消耗堆现算，所以用原版的 CalculatedDamageVar + WithMultiplier；
 *    这样卡面预览也会随消耗堆变化实时刷新（原版 AshenStrike / TearAsunder 的做法）。
 *    v0.3.3 修复（v0.3.2 反馈 7「打出后无法运行」）：旧版声明的是 DamageVar，却在 OnPlay 里
 *    取 DynamicVars["CalculatedDamage"] —— 该键根本不存在，一打就抛 KeyNotFoundException。
 *    现在按原版规矩同时声明 CalculationBaseVar / ExtraDamageVar / CalculatedDamageVar。
 * 2) 统计口径 = 玩家自己的消耗堆（PileType.Exhaust.GetPile），不是全场。
 * 3) 目标是 AllEnemies，伤害对每个敌人都用同一个计算值。
 */
public class LiveItUp : GluttonCard
{
    public LiveItUp() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(12m),
        new ExtraDamageVar(4m),
        new CalculatedDamageVar(ValueProp.Move)
            .WithMultiplier((card, _) =>
                PileType.Exhaust.GetPile(card.Owner).Cards.Count(c => c is Api.GourmetCard))
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(2m);
}
