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
 * 设计稿「丰裕打击」（R36）：1 费罕见攻击，造成 4 伤害 3 次（升级 5 伤害 3 次），
 * 但**只能在持有饱食时打出** —— 它是饱食轴的"兑现牌"：把回血资源当成开火许可。
 * 实现要点：
 *   1) 能不能打交给引擎的 IsPlayable（原版 Clash / GrandFinale 都是这么做的），
 *      这样手牌里会自动变灰、悬停能看到原因，不需要自己在 OnPlay 里 return；
 *   2) 3 次伤害用 HitCount 变量 + CommonActions 的重载，别手写循环；
 *   3) ShouldGlowGoldInternal 让它在可打出时亮金边，跟原版可打出条件一致。
 */
public class BountifulStrike : GluttonCard
{
    public BountifulStrike() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    /// <summary>
    /// v0.5.3.6 反馈 4：名字带「打击」就要吃「打击木偶」等按 <see cref="CardTag.Strike"/> 判定的遗物加成，
    /// 原版 StrikeDummy 只认 `cardSource.Tags.Contains(CardTag.Strike)`。
    /// </summary>
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new HitCountVar(3)
    ];

    /// <summary>v0.9.5：改为「只能在没有饥涸时打出」——饱食不再是开火许可，饥涸才是障碍。</summary>
    protected override bool IsPlayable => GluttonFeed.Famished(Owner) == 0;

    /// <summary>可打出时亮金边，与原版 Clash 的处理一致。</summary>
    protected override bool ShouldGlowGoldInternal => IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 造成 HitCount 次 Damage：走 CommonActions 的 hitCount 重载，逐次结算力量/易伤。
        await CommonActions.CardAttack(this, play, DynamicVars.HitCount.IntValue).Execute(ctx);
    }

    /// <summary>升级：每次伤害 4 → 5（设计稿 R36 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.HitCount.UpgradeValueBy(1m);
}
