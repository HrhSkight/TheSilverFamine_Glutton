using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 饱和（设计稿 v5 一直挂在「未实现」，v0.6.7 补上）：1 费稀有能力，
 * 你每回合首次吞食时，获得 1 点能量；升级 1c，获得 2 点能量。
 *
 * 实现要点：
 *   1) 「每回合首次」由 `SaturatedPower` 自己按回合号判定，卡牌侧只负责挂能力。
 *   2) 层数即每次给的能量数，所以升级只升数值（1 → 2），费用不变。
 *   3) 能量走 `PlayerCmd.GainEnergy`（与「垂涎」同一个口子），会正常触发能量获得的
 *      UI 与「获得能量」类钩子。
 *   4) 卡面用 `{SaturatedPower:energyIcons()}` 显示能量图标，而 `EnergyIconsFormatter`
 *      只认 `EnergyVar`（原版 `PowerVar` 会抛 LocException），所以这里用同名 EnergyVar 声明。
 */
public class Saturated : GluttonCard
{
    public Saturated() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar("SaturatedPower", 1),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<SaturatedPower>(ctx, Owner.Creature,
            DynamicVars["SaturatedPower"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["SaturatedPower"].UpgradeValueBy(1m);
}
