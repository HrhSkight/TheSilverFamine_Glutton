using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「报菜名」（R39）：1 费罕见技能，抽 3 张牌（升级 4），
 * 失去其中「佳肴」牌数量的饥涸。
 * 它是「饥涸轴」的解压阀：饥涸堆太高时，用一张牌把"吃出来的债"还掉一部分，
 * 但还多少取决于运气（抽到几张佳肴），所以是"可控但不精确"的止损。
 * 实现要点：
 *   1) 抽牌数走 Cards 变量（3），每张佳肴回多少走 PowerVar<FamishedPower>(1)；
 *   2) CardPileCmd.Draw 会返回真正抽到的牌集合，直接按 `is GourmetCard` 数出佳肴张数，
 *      比"抽完再遍历手牌"准确（避免刚抽到的牌被其它钩子移动走后数错）；
 *   3) 只有真的抽到佳肴才调用 LoseFamished，避免 0 层时的空调用与日志噪音。
 */
public class MenuRecital : GluttonCard
{
    public MenuRecital() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(3),
        new PowerVar<FamishedPower>(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：抽牌，拿回"实际抽到了哪些牌"的集合。
        var drawn = await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);

        // 第二步：数出其中的佳肴张数（佳肴统一继承 GourmetCard）。
        int gourmet = drawn.Count(c => c is GourmetCard);

        // 第三步：每张佳肴回 FamishedPower 层饥涸（默认 1 层）。
        if (gourmet > 0)
            await GluttonFeed.LoseFamished(ctx, Owner, gourmet * DynamicVars["FamishedPower"].IntValue, this);
    }

    /// <summary>升级：抽牌 3 → 4（设计稿 R39 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
