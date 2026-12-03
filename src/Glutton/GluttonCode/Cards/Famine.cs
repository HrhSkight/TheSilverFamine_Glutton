/**
 * Famine（灾荒）—— 设计稿里的「状态」牌：不能被打出；抽到时获得 2 层饥涸。无升级。
 *
 * 实现思路：
 * 1. 这是状态牌，不是角色池卡牌，所以直接用 GluttonCard + CardRarity.Status
 *    （原版 Void 就是 CardRarity.Status + CardType.Status + 费用 -1 + Unplayable）。
 * 2. "抽到时触发"用原版的 AfterCardDrawn 钩子：签名是
 *    (PlayerChoiceContext, CardModel card, bool fromHandDraw)，对每张被抽到的牌都会广播，
 *    所以要先判 card == this，否则抽任意牌都会扣层（原版 Void 同款写法）。
 * 3. 层数走 PowerVar<FamishedPower>，卡面显示与实际结算同源。
 * 4. MaxUpgradeLevel = 0：状态牌不可升级。
 */

using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>灾荒：抽到就掉两层饥涸的诅咒型状态。</summary>
public class Famine : GluttonCard
{
    public Famine() : base(-1, CardType.Status, CardRarity.Status, TargetType.None)
    {
    }

    /// <summary>状态牌不可升级（原版 Void 同款）。</summary>
    public override int MaxUpgradeLevel => 0;

    /// <summary>不可被打出。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];

    /// <summary>抽到时获得的饥涸层数（设计稿 2 层）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FamishedPower>(2m)];

    public override async Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        // 只对自己的抽到生效。
        if (card != this)
            return;

        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }
}
