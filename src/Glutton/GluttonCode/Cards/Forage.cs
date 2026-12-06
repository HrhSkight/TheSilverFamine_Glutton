using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「就地取材」：1 费普通攻击 —— 造成 9 伤害；若造成未被格挡的伤害，将一张随机「佳肴」加入手牌。
 * 升级：伤害 12。
 *
 * 1) 「未被格挡」用攻击命令回传的 DamageResult.UnblockedDamage 判定（原版 Spite / TearAsunder 同源字段），
 *    比"对方有没有格挡"更准确 —— 打 8 点、对方 3 格挡，仍有 5 点未被格挡，同样算数。
 *    注：v0.9.1 曾误判「`AttackCommand.Results` 恒为空」并改成读战斗历史，实际该集合在
 *    `AttackCommand.cs:700/719` 每次结算都会写入，原判定一直是好的；v0.9.2 已改回。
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

        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        int unblocked = attack.Results.SelectMany(r => r).Sum(r => r.UnblockedDamage);
        if (unblocked > 0)
        {
            await GourmetKit.AddRandomToHand(ctx, Owner, 1);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    /// <summary>金边（条件已满足）：当前伤害打得穿至少一个敌人的格挡。</summary>
    protected override bool ShouldGlowGoldInternal => DamageBeatsAnyEnemyBlock();
}
