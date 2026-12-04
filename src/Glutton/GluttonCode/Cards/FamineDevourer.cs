/**
 * 噬灾 —— 设计稿 v5：2 费稀有**能力**，获得 2 点生命上限；虚无（升级去掉虚无）。
 *
 * 实现要点：
 * 1. `CreatureCmd.GainMaxHp(creature, amount)` 是原版"加生命上限"的正规入口
 *    （`CreatureCmd.cs:1045`），内部会同步把当前血量抬到新增的上限之内，不需要自己补血。
 * 2. 虚无只在**未升级**时拥有 —— 用 `CanonicalKeywords => IsUpgraded ? [] : [CardKeyword.Ethereal]`，
 *    这是本项目处理"升级移除关键词"的统一写法（见 `Famine` 之外的几张银质牌）。
 * 3. 作为能力牌它没有持续效果，纯一次性收益；它存在的意义是把「饥涸」欠下的生命上限补回来。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>噬灾：拿血上限抵掉饥涸的亏空。</summary>
public class FamineDevourer : GluttonCard
{
    public FamineDevourer() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>未升级带虚无，升级后去掉（设计稿升级列；写法同原版「虚空形态」）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars["MaxHp"].BaseValue);
    }

    /// <summary>升级：去掉虚无（设计稿升级列）。</summary>
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Ethereal);
}
