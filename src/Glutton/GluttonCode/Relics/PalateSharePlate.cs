using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Relics;

/// <summary>分餐盘：战斗开始时，获得 2 层饱食与 1 层饥涸。</summary>
/// <remarks>
/// 「饥渴在所难免」的最小代价版本：先垫 2 层饱食，代价是 1 层饥涸
/// （−1 力量 / 战后 −1 生命上限）。
/// </remarks>
public class PalateSharePlate : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task BeforeCombatStart()
    {
        var ctx = new BlockingPlayerChoiceContext();
        await GluttonFeed.GainSated(ctx, Owner, 2, null);
        await GluttonFeed.GainFamished(ctx, Owner, 1, null);
    }
}
