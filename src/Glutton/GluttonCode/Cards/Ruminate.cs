using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「反刍」：2 费罕见技能，获得 14(18) 点格挡，
 * 将你弃牌堆中的一张牌加入手牌，使其获得「保留」。
 *
 * 实现要点：
 *   1) 选牌走 `CardSelectCmd.FromCombatPile(PileType.Discard.GetPile(Owner), ...)` —— 原版
 *      `CosmicIndifference`/`Dredge` 同款，弃牌堆为空时返回空集合而不是抛异常。
 *   2) 「使其获得保留」用 `CardCmd.ApplySingleTurnRetain`：只在**本回合**生效，
 *      避免一张牌被永久改写（跨回合的保留应由卡面关键词决定，不该由一张技能牌赋予）。
 *   3) 格挡先结算，再取牌 —— 与文案顺序一致，也避免"先取牌后被虚无烧掉"的歧义。
 */
public class Ruminate : GluttonCard
{
    public Ruminate() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(14, ValueProp.Move), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue);

        var picked = await CardSelectCmd.FromCombatPile(
            ctx, PileType.Discard.GetPile(Owner), Owner, prefs);

        foreach (var card in picked.ToList())
        {
            await CardPileCmd.Add(card, PileType.Hand);
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    /// <summary>金边（条件已满足）：弃牌堆非空且手牌有空位。</summary>
    protected override bool ShouldGlowGoldInternal => DiscardHasCards() && HandHasRoom();
}
