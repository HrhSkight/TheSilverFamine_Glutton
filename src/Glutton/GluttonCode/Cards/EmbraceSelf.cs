using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 拥抱自我（v5 新增）：0 费罕见技能，获得 4 格挡；若同时拥有饥涸与饱食，
 * 各减一层，并把这张卡放回手牌（升级 5 格挡）。
 *
 * 实现要点：
 *   1)「放回手牌」用 `CardPileCmd.Add(this, PileType.Hand)`：
 *      牌此刻还在 Play 堆里，Add 会负责搬回手牌并通知 UI，不需要额外做视觉。
 *   2) 先给格挡再判断条件：格挡是这张卡的保底收益，不该因为条件不满足就吞掉。
 *   3) 减层顺序固定为「先饱食后饥涸」：饱食是增益、饥涸是代价，
 *      先扣增益更符合"自我克制"的语义，也避免 `Famished` 归零后触发别的收尾逻辑。
 */
public class EmbraceSelf : GluttonCard
{
    public EmbraceSelf() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);

        if (GluttonFeed.Sated(Owner) <= 0 || GluttonFeed.Famished(Owner) <= 0) return;

        await GluttonFeed.LoseSated(ctx, Owner, 1, this);
        await GluttonFeed.LoseFamished(ctx, Owner, 1, this);

        await CardPileCmd.Add(this, PileType.Hand);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);

    /// <summary>金边（条件已满足）：两者都有才会回手。</summary>
    protected override bool ShouldGlowGoldInternal => HasSated(1) && HasFamished(1);
}
