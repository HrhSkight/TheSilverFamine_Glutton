/**
 * TasteTest（试吃）—— 设计稿 R74：1 费技能，获得 8 格挡，将一张随机「佳肴」加入手牌，它获得「虚无」。
 * 升级：格挡 8 → 11。
 *
 * 实现思路：
 * 1. 牌自己**不带**虚无（虚无是给生成出来的那张佳肴的），所以 CanonicalKeywords 里没有 Ethereal。
 * 2. 候选池 = 本 mod 所有「佳肴」（GourmetCard 子类，也就是 Token 池里的那批），
 *    用引擎的 CardFactory.GetDistinctForCombat 随机取 1 张 —— 与 InfernalBlade 取随机牌的方式一致，
 *    这样以后补新佳肴，试吃会自动把它们纳入候选，不需要改这张卡。
 * 3. 取到的实例先 AddKeyword(Ethereal) 再进手牌：此时牌还没进任何牌堆，处于可变状态，
 *    AssertMutable 不会拦；一旦进了手牌就不能再加关键词了。
 */

using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>试吃：一点格挡 + 一张"会馊掉"的随机佳肴。</summary>
public class TasteTest : GluttonCard
{
    public TasteTest() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>Block = 格挡值（8 / 升级 11）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：拿格挡。
        await CommonActions.CardBlock(this, play);

        // 第二步：从「佳肴」池里随机取 1 张（战斗中实例）。
        List<CardModel> gourmets = ModelDb.AllCards
            .Where(c => c is GourmetCard)
            .Cast<CardModel>()
            // 多人：候选顺序必须与加载顺序无关（ModelDb 是字典插入序），否则同一颗种子两端抽到不同菜。
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal)
            .ToList();

        if (gourmets.Count == 0) return;

        // v0.6.0 反馈 4：从「三张随机佳肴」里选一张，而不是直接塞一张。
        List<CardModel> candidates = CardFactory
            .GetDistinctForCombat(Owner, gourmets, 3, Owner.RunState.Rng.CombatCardGeneration)
            .ToList();

        if (candidates.Count == 0) return;

        CardModel? pick = await CardSelectCmd.FromChooseACardScreen(ctx, candidates, Owner);

        // 玩家关掉选择界面时不给牌（费用与格挡照常结算）。
        if (pick == null) return;

        // 第三步：给它加「虚无」（只影响这一张实例）。
        pick.AddKeyword(CardKeyword.Ethereal);

        // 第四步：进手牌。
        await CardPileCmd.AddGeneratedCardToCombat(pick, PileType.Hand, Owner);
    }

    /// <summary>升级：格挡 8 → 11（设计稿 R74）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
