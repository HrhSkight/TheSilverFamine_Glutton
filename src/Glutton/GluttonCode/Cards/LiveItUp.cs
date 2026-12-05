using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「须尽欢」：2 费罕见攻击 —— 对所有敌人造成 12 伤害（v0.5.4 由 8 上调），
 * 你消耗堆中每有一张「佳肴」这张牌的伤害 +4（v0.5.4 由 6 下调）；升级：每张 +6。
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
            // 用 GourmetKit.CountInExhaust 而不是在这里再写一遍"数消耗堆里的佳肴"：
            // 判定口径（什么叫佳肴）只有 GourmetKit.Is 一处，避免两处漂移。
            .WithMultiplier((card, _) => GourmetKit.CountInExhaust(card.Owner))
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 不用 `CombatState!`：逻辑路径上的 null 断言只会在某一端抛异常，多人锁步下就是分歧。
        if (CombatState is not { } combatState)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(2m);
}
