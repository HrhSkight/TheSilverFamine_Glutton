using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「试吃」（R74）：1 费普通技能，获得 8 格挡（升级 11），
 * 从三张随机「佳肴」中选一张加入手牌，**它获得「虚无」**，自己带「虚无」。
 * v0.0.1 的 bug：生成的佳肴没有虚无（反馈第 2 条）。
 * 原因：只调了 AddGeneratedCardToCombat，从没给新实例 AddKeyword。
 * 修法：CreateCard 之后、进手牌之前调用 AddKeyword(CardKeyword.Ethereal)——
 *       此时牌还没进任何牌堆，处于可变状态，AssertMutable 不会拦。
 * 简化说明：目前只实装了一张佳肴（芒果千层），所以"三选一"退化成"直接给一张"；
 *       等佳肴补齐 9 张后，这里换成 CardSelectCmd.FromSimpleGrid(三张候选) 即可。
 */
public class Sample : GluttonCard
{
    public Sample() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>自身也带「虚无」：这一口是试吃，手上一停就馊了。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8, ValueProp.Move),
        new IntVar("Choices", 3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先给格挡：CardBlock 会读 Block 变量，附带格挡动画。
        await CommonActions.CardBlock(this, play);

        var state = CombatState;
        if (state == null) return;

        // 生成一张佳肴实例；此时它还没进入任何牌堆，是可变状态。
        var gourmet = state.CreateCard<MangoThousandLayer>(Owner);

        // 关键修复：把「虚无」直接加到这张**实例**上（不是 CanonicalKeywords，只影响这一张）。
        gourmet.AddKeyword(CardKeyword.Ethereal);

        // 再放进手牌：触发"获得一张牌"的表现与遗物/能力钩子。
        await CardPileCmd.AddGeneratedCardToCombat(gourmet, PileType.Hand, Owner);
    }

    /// <summary>升级：格挡 8 → 11（设计稿 R74 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
