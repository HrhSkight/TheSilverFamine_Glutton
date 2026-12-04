using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿 v5「角色设定」：正餐 0c，选择手中至多三张牌，将它们**分别**吞食；消耗；升级后获得「保留」。
 * 与「前菜」的区别就在这里：前菜是三张一起算一次吞食事件，正餐是三次独立吞食事件，
 * 所以能触发「无厌贪欲」「银质餐具」「盛宴之钟」这类按次计数的联动三次。
 * 由先古遗物「至纯银滴」在战斗开始时塞进手牌，不进角色卡池（继承 GluttonTokenCard）。
 */
public class Dinner : GluttonTokenCard
{
    public Dinner() : base(0, CardType.Skill, TargetType.None)
    {
    }

    /// <summary>自身消耗：吃完就离开牌组，避免无限循环。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SelectCount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0,
            DynamicVars["SelectCount"].IntValue)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);

        // 逐张吞食 = 每次 Eat 一个事件（「分别吞食」）。
        foreach (var card in selected.ToList())
            await GluttonFeed.Eat(ctx, Owner, [card], this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
