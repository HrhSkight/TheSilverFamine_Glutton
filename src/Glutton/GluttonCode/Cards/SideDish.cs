using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「小菜」（R30）：0 费罕见攻击，造成 4 伤害（升级 6），获得 1 层饱食；
 * 若本回合你尚未获得过饱食，抽 1 张牌。
 * 它是"零费铺饱食"的底层砖：既能补伤害，又能在开局把饱食堆到 6（为了「回味」）。
 * 设计要求"本回合未获得过饱食才抽牌"，所以必须先读一次"本回合是否已获得饱食"的快照，
 * 再执行获得饱食——否则自己刚加的那一层会把判断结果改成 true，永远抽不到牌。
 * 实现要点：
 *   1) 三个数值都走变量：Damage(4)、PowerVar<SatedPower>(1)、Cards(1)；
 *   2) 先取快照 gainedBefore，再打伤害、再加饱食、最后按快照决定是否抽牌；
 *   3) 抽牌用 CommonActions.Draw，读取 Cards 变量，与卡面描述同源。
 */
public class SideDish : GluttonCard
{
    public SideDish() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new PowerVar<SatedPower>(1),
        new CardsVar(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：在改动饱食之前先记下"本回合此前有没有获得过饱食"（顺序错了判断就永远为真）。
        bool gainedBefore = GluttonFeed.GainedSatedThisTurn(Owner);

        // 第二步：结算伤害。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第三步：获得饱食，层数取 SatedPower 变量（默认 1）。
        await GluttonFeed.GainSated(ctx, Owner, DynamicVars["SatedPower"].IntValue, this);

        // 第四步：本回合此前没获得过饱食，才抽牌（抽牌数取 Cards 变量）。
        if (!gainedBefore)
            await CommonActions.Draw(this, ctx);
    }

    /// <summary>升级：伤害 4 → 6（设计稿 R30 的升级值）。</summary>
    protected override void OnUpgrade()
    {
        // 伤害 4 → 6（设计稿 v0.2：数值不变）。
        DynamicVars.Damage.UpgradeValueBy(2m);

        // 饱食 1 → 2（v0.2 新增：「获得 1(2) 层饱食」）。
        DynamicVars["SatedPower"].UpgradeValueBy(1m);
    }

    /// <summary>金边（条件已满足）：本回合还没获得过饱食。</summary>
    protected override bool ShouldGlowGoldInternal => HasNotGainedSatedThisTurn();
}
