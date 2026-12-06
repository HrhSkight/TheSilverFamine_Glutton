using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「可圈可点」：1 费罕见技能，保留 + 消耗 —— 随机吞食手中一张「佳肴」，
 * 在下个回合将一张它的**升级版本**放入手牌。
 * 升级：从"随机"改为"选择"。
 *
 * 1) 吞食走 GluttonFeed.Eat；被吃的牌在吃之前先记下它的规范模型（ModelId 对应的原型），
 *    这样"它的升级版"是同一道菜，而不是随机另一道。
 * 2) 延迟结算用 CommendablePower：下回合抽牌前把记下的菜升级后塞进手牌。
 * 3) 升级后由随机改为选择，用 CardSelectCmd.FromHand 过滤 `card is GourmetCard`。
 */
public class Commendable : GluttonCard
{
    public Commendable() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        CardModel? dish;
        if (IsUpgraded)
        {
            var prefs = new MegaCrit.Sts2.Core.CardSelection.CardSelectorPrefs(
                MegaCrit.Sts2.Core.CardSelection.CardSelectorPrefs.ExhaustSelectionPrompt, 1, 1);
            dish = (await CardSelectCmd.FromHand(ctx, Owner, prefs, c => c is GourmetCard, this)).FirstOrDefault();
        }
        else
        {
            dish = GourmetKit.RandomFromHand(Owner);
        }

        if (dish == null)
        {
            return;
        }

        // 先记下这道菜的规范模型（吞食后实例就进消耗堆了，但类型信息还在）。
        var model = ModelDb.GetById<CardModel>(dish.Id);

        await GluttonFeed.Eat(ctx, Owner, [dish], this);

        await PowerCmd.Apply<CommendablePower>(ctx, Owner.Creature, 1, Owner.Creature, this);

        // 不用 `GetPower<...>()!`：万一能力没挂上（被免疫/结算顺序变化），null 断言只会在
        // 其中一端抛 NRE，另一端照常跑完 —— 多人锁步下这就是永久分歧。取不到就安静跳过。
        if (Owner.Creature.GetPower<CommendablePower>() is { } commendable)
        {
            commendable.NextDish = model;
        }
    }

    /// <summary>金边（条件已满足）：手牌里有佳肴可复制。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}
