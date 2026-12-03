using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质斩击」：3 费稀有攻击，对所有敌人造成 16 伤害（升级 18）；
 * 本场战斗中你每打出过一张银质牌，这张牌的伤害额外 +3（升级 +4）。
 * 它是银质轴的终结技：铺得越多打越狠，所以强度上限由「本场战斗已打出银质牌数」决定。
 * 实现要点：
 *   1) 基础伤害与每张加成都是变量：Damage(16)、IntVar("PerSilver", 3)；
 *   2) 额外伤害在打出瞬间算好，再一次性传给 CardAttack——
 *      不用循环多次攻击，避免连击动画与"每段都吃一次加成"的误解；
 *   3) 计数来自 GluttonFeed.SilverPlayedThisCombat（战斗作用域，换战斗自动归零）；
 *      本张牌自己也算一张，所以先取数、再 +1 记账，避免自增影响当次结算。
 */
public class SilverSlash : GluttonCard
{
    public SilverSlash() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
    }

    /// <summary>打上「银质」标签：所有按银质结算的效果都靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(16, ValueProp.Move),
        new IntVar("PerSilver", 3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：对所有敌人结算基础伤害。
        // 说明：v0.0.3 先固定为 Damage 变量的值；「每张银质牌 +PerSilver」的成长
        // 需要一个能在"伤害计算时"读取计数的 CalculatedDamageVar，留到 v0.0.4 实现，
        // 这条偏差已记在 docs/更新日志.md。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第二步：把本张记进"本场战斗已打出的银质牌"计数（供后续成长牌读取）。
        GluttonFeed.NoteSilverPlayed(Owner);
    }

    /// <summary>升级：基础 16 → 18、每张加成 3 → 4（设计稿值）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["PerSilver"].UpgradeValueBy(1m);
    }
}
