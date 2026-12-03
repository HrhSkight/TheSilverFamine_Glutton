using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「贪吃」（R80）：1 费普通技能（升级 0 费），**随机吞食你手中的两张牌**，消耗。
 * 它是饱食轴的"暴力喂食器"：不挑食、不看费用，纯粹把手牌换成饱食，
 * 因此升到 0 费后就是"用 1 张牌换 2 张牌的费用总和的饱食"。
 * 实现要点：
 *   1) "吞食两张"按用户口径（B1 澄清）是**一次吞食事件**，所以只调一次 GluttonFeed.Eat，
 *      两张牌的费用会相加后再给饱食；
 *   2) 随机取牌用战斗随机流，并且排除自己；
 *   3) 消耗交给 CanonicalKeywords，升级只改费用，不学"去掉消耗"；
 *   4) 手牌不足两张时有几张吃几张。
 */
public class Gluttony : GluttonCard
{
    public Gluttony() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var hand = Owner.PlayerCombatState?.Hand;
        if (hand is null)
        {
            return;
        }

        var list = new List<CardModel>();
        var pool = hand.Cards.Where(c => !ReferenceEquals(c, this)).ToList();
        int want = DynamicVars.Cards.IntValue;

        // 逐张从候选池里随机抽，抽到的从池中移除，避免重复选到同一张。
        while (list.Count < want && pool.Count > 0)
        {
            CardModel? pick = Owner.RunState.Rng.CombatCardGeneration.NextItem(pool);
            if (pick is null)
            {
                break;
            }

            list.Add(pick);
            pool.Remove(pick);
        }

        if (list.Count > 0)
        {
            await GluttonFeed.Eat(ctx, Owner, list, this);
        }
    }

    /// <summary>升级：1 费 → 0 费（设计稿 R80 的升级值）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
