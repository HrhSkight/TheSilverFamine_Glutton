using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「就地取材」：1 费普通攻击 —— 造成 9 伤害；若造成未被格挡的伤害，将一张随机「佳肴」加入手牌。
 * 升级：伤害 12。
 *
 * 1) 「未被格挡」的判定数据源（v0.9.1 修复，v0.9 预改动 #3）：
 *    旧版读 `attack.Results.SelectMany(r => r).Sum(r => r.UnblockedDamage)`，
 *    结果实测拿到的永远是空集合 —— 条件恒为 false，这张牌的效果从来没触发过。
 *    现在改为读引擎自己的战斗历史：统计目标身上 `UnblockedDamage > 0` 的 DamageReceivedEntry 条数，
 *    这次攻击让条数增加 = 打出了未被格挡的伤害。
 *    这与原版 Spite（`MegaCrit.Sts2.Core.Models.Cards/Spite.cs:48`）同一数据源，
 *    历史由引擎在结算时写入，多人锁步下两端必然一致；也不再依赖 AttackCommand.Results 的形状。
 *    比"对方有没有格挡"更准确 —— 打 8 点、对方 3 格挡，仍有 5 点未被格挡，同样算数。
 * 2) 加牌统一走 GourmetKit.AddRandomToHand，保证以后新增佳肴自动进候选池。
 */
public class Forage : GluttonCard
{
    public Forage() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");

        int unblockedHitsBefore = CountUnblockedHits(play.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        if (CountUnblockedHits(play.Target) > unblockedHitsBefore)
        {
            await GourmetKit.AddRandomToHand(ctx, Owner, 1);
        }
    }

    /// <summary>
    /// 目标身上"有未被格挡伤害的受击记录"的条数。
    /// 战斗历史不可用时返回 0 —— 攻击前后都取 0，条件自然不成立，不会误触发。
    /// </summary>
    private static int CountUnblockedHits(Creature target)
    {
        if (CombatManager.Instance?.History is not { } history)
        {
            return 0;
        }

        return history.Entries
            .OfType<DamageReceivedEntry>()
            .Count(e => e.Receiver == target && e.Result.UnblockedDamage > 0);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
