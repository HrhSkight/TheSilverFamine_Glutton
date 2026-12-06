using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「鉴赏家」（R77）：1 费普通技能，获得 6 格挡（升级 8），
 * **若你拥有饱食，再获得 4 格挡**（升级 5）—— 饱食轴的"防御兑现"，
 * 与前几张不同：它不改层数，只是"看层数给钱"，所以是无风险的稳定防御牌。
 * 实现要点：
 *   1) 基础格挡用 BlockVar，让卡面 `{Block:diff()}` 自动显示与高亮；
 *   2) 额外格挡用 IntVar("Bonus")，因为它是**条件性**的第二段，不能进 BlockVar，
 *      否则卡面会把两段加起来显示成一个数，与实际打出不符；
 *   3) 两段都走引擎的 GainBlock，保证格挡加成（如敏捷）只生效一次。
 */
public class Connoisseur : GluttonCard
{
    public Connoisseur() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6, ValueProp.Move),
        // v0.2.4：额外格挡从 IntVar 改为 BlockVar。
        // IntVar 没有附魔预览逻辑（BlockVar.UpdateCardPreview 才会把 EnchantBlockAdditive 算进去），
        // 所以带「灵巧」时卡面只有 {Block:diff()} 变大、{Bonus:diff()} 仍是 4，玩家会以为只有基础值吃附魔。
        // 改成 BlockVar 后卡面与实际一致；数值本身不变（4 / 升级 5）。
        new BlockVar("Bonus", 6m, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一段：无条件的基础格挡。
        await CommonActions.CardBlock(this, play);

        // 第二段（v0.9.5）：消耗 1 层饱食，换 6(7) 点格挡。
        if (GluttonFeed.Sated(Owner) > 0)
        {
            await GluttonFeed.LoseSated(ctx, Owner, 1, this);
            await CreatureCmd.GainBlock(Owner.Creature, (BlockVar)DynamicVars["Bonus"], play);
        }
    }

    /// <summary>升级：基础 6 → 8、额外 6 → 7（v0.9.5 口径）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars["Bonus"].UpgradeValueBy(1m);
    }

    /// <summary>金边（条件已满足）：有饱食才有额外格挡。</summary>
    protected override bool ShouldGlowGoldInternal => HasSated(1);
}
