/**
 * Famine（灾荒）—— 设计稿里的「状态」牌：不能被打出；抽到时获得 2 层饥涸。无升级。
 *
 * 实现思路：
 * 1. 这是状态牌，不是角色池卡牌，所以直接用 GluttonCard + CardRarity.Token
 *    （原版 Void 就是 CardRarity.Token + CardType.Status + 费用 -1 + Unplayable）。
 * 2. "抽到时触发"用原版的 AfterCardDrawn 钩子：签名是
 *    (PlayerChoiceContext, CardModel card, bool fromHandDraw)，对每张被抽到的牌都会广播，
 *    所以要先判 card == this，否则抽任意牌都会扣层（原版 Void 同款写法）。
 * 3. 层数走 PowerVar<FamishedPower>，卡面显示与实际结算同源。
 * 4. MaxUpgradeLevel = 0：状态牌不可升级。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>灾荒：抽到就掉两层饥涸的诅咒型状态。</summary>
/// <remarks>
/// v0.2.4 修正：灾荒是「生成物」而不是角色池卡牌，必须显式标 <c>[Pool(typeof(TokenCardPool))]</c>。
/// 父类 <c>GluttonCard</c> 带 <c>[Pool(typeof(GluttonCardPool))]</c>，而 <c>PoolAttribute</c> 是
/// <c>Inherited = true</c> 的 —— 不显式覆盖时 BaseLib 会把它当成角色卡池的一员，于是它出现在
/// 卡牌奖励里（玩家反馈「灾荒应该被归类到 TOKEN 池」）。这与银质餐刀等衍生牌走
/// <c>GluttonTokenCard</c> 是同一个道理，只是状态牌不能继承 Token 基类（稀有度要 Status）。
/// </remarks>
[Pool(typeof(TokenCardPool))]
public class Famine : GluttonCard
{
    public Famine() : base(-1, CardType.Status, CardRarity.Token, TargetType.None)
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
        // 只对自己这张实例的"被抽到"生效。用 ReferenceEquals 而不是 `!=`：
        // 后者走的是类型重载的运算符（若将来有人给 CardModel 加了值相等语义就会误判）。
        if (!ReferenceEquals(card, this))
        {
            return;
        }

        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }
}
