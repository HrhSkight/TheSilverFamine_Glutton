/**
 * GluttonDefend（防御）—— 角色初始卡，1 费技能（基础），获得 5 点格挡。
 *
 * 【为什么要有这张牌】
 * 与 GluttonStrike 同一个原因：原版「防御」属于铁甲战士卡池，用它当初始卡会让
 * "变化卡牌"事件产出战士牌（v0.1.0 反馈第 2 条）。换成自建基础牌后，
 * CardFactory.GetDefaultTransformationOptions 取到的就是 Glutton 卡池。
 *
 * 【实现要点】
 * 1) 数值走 DynamicVar，卡面用 {Block:diff()}，升级只改变量。
 * 2) 目标是自己，所以 TargetType.Self；格挡用 CommonActions.CardBlock 结算，
 *    它会自动处理敏捷、虚弱等修正。
 */

using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>本角色的基础技能牌：5 点格挡，1 费。</summary>
public class GluttonDefend : GluttonCard
{
    public GluttonDefend() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
    }

    /// <summary>
    /// v0.5.3 反馈第 8 条：原版「潘多拉魔盒」按 <c>IsBasicStrikeOrDefend</c> 过滤，
    /// 而该属性要求 Rarity==Basic <b>且</b> 带 <c>CardTag.Defend</c>；缺 tag 时魔盒不会选中这张牌。
    /// </summary>
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    /// <summary>基础 5 点格挡（升级 +3，与原版防御一致）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];

    /// <summary>按 Block 变量结算格挡（CommonActions.CardBlock 会走引擎的格挡修正链）。</summary>
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);
    }

    /// <summary>升级：基础 5 → 8 点格挡。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
