using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「回头客」：1 费稀有技能，获得 8(10) 点格挡，
 * 从你的消耗堆中选择至多两(三)张「佳肴」，将它们的「虚无」复制品加入手牌。
 *
 * 实现要点：
 *   1) 消耗堆用 `PileType.Exhaust.GetPile(Owner)`；原版 `Cleanse` 等处同款。
 *      ⚠️ 「佳肴」被吞食/主动消耗后才在消耗堆里，所以这张牌是"回收轴"的关键件。
 *   2) 复制品用 `CreateCloneForPlayer(Owner)` 再造，然后 `AddKeyword(CardKeyword.Ethereal)`
 *      让复制品带「虚无」—— 打出或留到回合结束都会消失，避免二次回收无限循环。
 *   3) 用 `CardPileCmd.AddGeneratedCardToCombat` 而非直接 Add：它会走"生成卡牌"的钩子，
 *      与其他生成类效果（例如给生成牌加虚无的能力）行为一致。
 */
public class RegularCustomer : GluttonCard
{
    public RegularCustomer() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars.Cards.IntValue)
        {
            Cancelable = true
        };

        var picked = await CardSelectCmd.FromCombatPile(
            ctx, PileType.Exhaust.GetPile(Owner), Owner, prefs, card => card is GourmetCard);

        foreach (var card in picked.ToList())
        {
            var clone = card.CreateCloneForPlayer(Owner);
            await CardGift.Give(Owner, clone, PileType.Hand, CardKeyword.Ethereal);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    /// <summary>金边（条件已满足）：消耗堆里有佳肴才有素材。</summary>
    protected override bool ShouldGlowGoldInternal => ExhaustHasGourmet();
}
