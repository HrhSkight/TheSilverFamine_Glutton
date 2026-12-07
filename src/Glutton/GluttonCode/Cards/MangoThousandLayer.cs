using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「芒果千层」（R111）：3 费 TOKEN 佳肴（技能），消耗；
 * 主动消耗时获得 3 点能量（升级 5）。
 * 它是一张"被吃比打出更划算"的牌：直接打出等于 3 费换 3 费（不亏不赚），
 * 但如果被「吞食」吃掉，就会按卡面费用折成 3 层饱食——所以它真正的价值在饱食轴上。
 * 实现要点：
 *   1) 继承 GourmetCard：自动获得 Token 稀有度、Token 池归属与 CardTag.Gourmet，
 *      因此所有"每消耗一张佳肴"的效果都能识别它；
 *   2) 能量数额走 EnergyVar（名字固定为 "Energy"，描述里写 {Energy:energyIcons()} 才认）；
 *   3) 已知简化：目前 OnPlay 直接给能量，尚未区分"被吞食消耗"与"主动打出"，
 *      等「主动消耗」钩子接上后再细分（见 docs/update 的已知未完成项）。
 */
public class MangoThousandLayer : GourmetCard
{
    public MangoThousandLayer() : base(4, CardType.Skill, TargetType.Self)
    {
    }

    /// <summary>消耗：作为佳肴，它本来就该进消耗堆。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar("Energy", 3)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // 获得能量，数量取 Energy 变量（默认 3，升级后 5）。
        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, Owner);
    }

    /// <summary>升级：能量 3 → 5（设计稿 R111 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Energy"].UpgradeValueBy(2m);
}
