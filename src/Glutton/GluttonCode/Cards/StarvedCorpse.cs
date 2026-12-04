/**
 * StarvedCorpse（饿殍）—— 设计稿：1 费攻击（普通），造成 5 点伤害，你每有 1 层饥涸则多攻击一次；消耗。
 * 升级：7 点伤害。
 *
 * 实现要点：
 * 1. 命中次数 = 1 + 当前饥涸层数，取的是**打出瞬间**的层数（打完再涨的饥涸不算）。
 * 2. 用 `CommonActions.CardAttack(this, play, hitCount)` 一次性给命中数，和原版「连续拳」这类
 *    多段攻击同一条路子 —— 每段独立结算力量/易伤/格挡，比循环多次调用更贴近原版手感。
 * 3. 消耗：这张牌是"一次性倾泻饥涸"的爆发，配「上菜」「厌食症」形成一回合大伤害。
 */

using Glutton.Api;
using Glutton.Mechanics;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>饿殍：饥涸越多，段数越多。</summary>
public class StarvedCorpse : GluttonCard
{
    public StarvedCorpse() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int hits = 1 + GluttonFeed.Famished(Owner);
        await CommonActions.CardAttack(this, play, hits).Execute(ctx);
    }

    /// <summary>升级：5 → 7 点伤害（设计稿升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
