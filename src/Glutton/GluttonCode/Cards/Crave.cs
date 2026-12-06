using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「垂涎」：3 费普通技能 —— 获得 3 能量；
 * 当前手牌中每有一张「佳肴」，这张牌的耗能减少 1（升级不变）。
 *
 * 1) 费用削减**不能用** OnPlay 里临时改，因为玩家需要在手里就看到真实费用，
 *    所以重写 TryModifyEnergyCostInCombat（原版 Coda 按旋律数减费，是同一个钩子）。
 * 2) 每张佳肴减 1、最低 0；减到 0 时卡面会显示 0 费，可以直接打出。
 * 3) 计数用 GourmetKit.InHand，和「饱足」口径一致。
 */
public class Crave : GluttonCard
{
    public Crave() : base(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(3)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card != this || originalCost <= 0m || Owner == null)
        {
            return false;
        }

        int dishes = GourmetKit.InHand(Owner).Count;
        if (dishes == 0)
        {
            return false;
        }

        modifiedCost = Math.Max(0m, originalCost - dishes);
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, Owner);
    }

    /// <summary>升级：获得的能量 3 → 4（v0.4.0 反馈 6，原设计稿升级列写错，以这条为准）。</summary>
    protected override void OnUpgrade() => DynamicVars["Energy"].UpgradeValueBy(1m);

    /// <summary>金边（条件已满足）：净赚能量。</summary>
    protected override bool ShouldGlowGoldInternal => EnergyCost.GetResolved() < DynamicVars["Energy"].IntValue;
}
