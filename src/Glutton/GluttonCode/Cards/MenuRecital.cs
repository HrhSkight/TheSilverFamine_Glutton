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

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // v0.8 预改动 #7：原「每抽到一张佳肴，失去一层饥涸」→「每抽到一张佳肴，再抽一张牌」。
        // 第一步：抽 Cards 张。
        var drawn = await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);

        // 第二步：每抽到一张佳肴就再抽一张；新抽到的若也是佳肴，继续触发（链式），
        // 用 iterations 兜底，避免牌堆被无限循环（牌堆有限，正常最多抽满）。
        int pending = drawn.Count(c => c is GourmetCard);
        int iterations = 0;
        while (pending > 0 && iterations++ < 64)
        {
            pending--;
            var more = (await CardPileCmd.Draw(ctx, 1, Owner)).ToList();
            if (more.Count == 0)
            {
                break;
            }

            if (more.Any(c => c is GourmetCard))
            {
                pending++;
            }
        }
    }

    /// <summary>升级：抽牌 3 → 4（设计稿 R39 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
