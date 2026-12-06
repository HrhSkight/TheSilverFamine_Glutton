/**
 * CupGuard（举杯格挡）—— 设计稿 v5：0 费普通技能，获得 10 点格挡；每次打出使这张牌的格挡数减少 4。
 * 升级：初始 14 点格挡。
 *
 * 命名（v0.4.0 反馈 7）：这张牌的意思是"举起杯子挡住攻击"，不是"举杯敬酒"，
 * 所以英文名从 `Toasting Guard` 改为 `Cup Guard`，类名/ID 也从 `JuBeiGeDang` 改为 `CupGuard`。
 *
 * 实现要点：
 * 1. **衰减只在本场战斗内生效**（v0.4.0 反馈 5）。原版「巨镰」那种"永久成长"才需要
 *    `[SavedProperty]` + 回写 `DeckVersion`；这张牌是"一场战斗里越用越薄"，所以
 *    只改 `DynamicVars.Block.BaseValue` 这种战斗内的运行时值就够了 ——
 *    战斗开始时牌组里的原件会被复制一份进抽牌堆，副本的 BaseValue 每场都从 10/14 重新开始。
 * 2. 卡面数字、结算、升级预览三处仍然同源：都读 `DynamicVars.Block`。
 * 3. 减到 0 就停（`Math.Max(0, ...)`）：不然会出现负格挡反向吸血。
 * 4. 升级是"初始 14"，不是"每次 +4"：`OnUpgrade` 只抬初始值，之后的递减照旧。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>举杯格挡：一次性杯子，越用越薄（只在这一场战斗里变薄）。</summary>
public class CupGuard : GluttonCard
{
    private const int BaseBlock = 10;
    private const int DecayPerPlay = 4;

    public CupGuard() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(BaseBlock, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先按当前值给格挡，再扣掉这一发的衰减，卡面立刻反映"用掉了一次"。
        int block = DynamicVars.Block.IntValue;
        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, play);

        DynamicVars.Block.BaseValue = Math.Max(0, block - DecayPerPlay);
    }

    /// <summary>升级：初始格挡 10 → 14（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    /// <summary>金边（条件已满足）：当前费用为 0。</summary>
    protected override bool ShouldGlowGoldInternal => EnergyCost.GetResolved() == 0;
}
