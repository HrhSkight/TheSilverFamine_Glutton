/**
 * GluttonStrike（打击）—— 角色初始卡，1 费攻击（基础），造成 6 点伤害。
 *
 * 【为什么要有这张牌】
 * 原版「打击」属于铁甲战士卡池（StrikeIronclad.Pool == IroncladCardPool）。
 * 而引擎在变形时取的是「这张牌自己的 Pool」：
 *   CardFactory.GetDefaultTransformationOptions(original, inCombat)
 *     -> original.Pool.GetUnlockedCards(...)
 * 所以只要初始卡组里放的是战士的打击/防御，任何"变化卡牌"事件都会换成战士的牌（v0.1.0 反馈第 2 条）。
 * 用本角色自己的基础牌替换掉，变形才会落在 Glutton 卡池里。
 *
 * 【实现要点】
 * 1) 数值走 DynamicVar：卡面全靠 {Damage:diff()} 模板，升级只改变量，不需要改本地化文本。
 * 2) 稀有度 Basic：引擎的变形过滤会排除 Basic/Token，避免"打击变成打击"这种无意义结果。
 */

using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>本角色的基础攻击牌：6 点伤害，1 费。</summary>
public class GluttonStrike : GluttonCard
{
    public GluttonStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
    }

    /// <summary>
    /// v0.5.3 反馈第 8 条：原版「潘多拉魔盒」按 <c>IsBasicStrikeOrDefend</c> 过滤，
    /// 而该属性要求 Rarity==Basic <b>且</b> 带 <c>CardTag.Strike</c>；缺 tag 时魔盒不会选中这张牌。
    /// </summary>
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    /// <summary>基础 6 点伤害（升级 +3，与原版打击一致）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];

    /// <summary>直接按 Damage 变量结算：没有额外效果，所以用 CommonActions 一步打完。</summary>
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);
    }

    /// <summary>升级：基础 6 → 9 点伤害。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
