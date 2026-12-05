using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 饕餮形态（设计表 v6 新增）：3 费稀有**能力**，带「虚无」。
 * 你的「佳肴」牌可被免费打出，打出时视为一次吞食；升级后失去虚无。
 *
 * 实现要点：
 *   1) 免费打出：`GluttonyFormPower.TryModifyEnergyCostInCombat` 把佳肴的费用改成 0。
 *   2) 「视为吞食」但**不真的消耗**：设计表备注写明「佳肴牌只是可以被免费打出，
 *      吞食时的饱食判定仍按原始费用」，所以能力在改费用时记住原始费用，
 *      等牌打出去后用原始费用结算饱食，并派发一次 `OnDevour`（计入吞食次数类效果）。
 *   3) 升级只去掉「虚无」：费用与效果不变，符合设计表「升级后失去虚无」。
 */
public class GluttonyForm : GluttonCard
{
    public GluttonyForm() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<GluttonyFormPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Ethereal);
}
