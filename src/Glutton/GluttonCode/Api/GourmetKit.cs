using Glutton.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/**
 * 「佳肴」通用工具。
 *
 * 佳肴在本 mod 里统一继承 GourmetCard（Token 池 + CardRarity.Token + CardTag.Gourmet），
 * 所以判定一律用 `card is GourmetCard`，不要写具体的类名数组——
 * 以后再加新佳肴，这些卡会自动把它纳入候选。
 */
public static class GourmetKit
{
    /// <summary>是否佳肴。</summary>
    public static bool Is(CardModel card) => card is GourmetCard;

    /// <summary>所有佳肴的「规范模型」（ModelDb 里的原型，不是战斗实例）。</summary>
    /// <remarks>
    /// 显式按 <c>Id.Entry</c> 排序：<c>ModelDb.AllCards</c> 是 <c>_contentById.Values</c>（字典插入序），
    /// 插入序取决于 <c>Assembly.GetTypes()</c> 的返回顺序 —— 同一份 dll 在同类运行时上通常一致，
    /// 但这不是契约。多人确定性锁步下，任何"取顺序"都要显式排序，否则随机抽到哪张可能两端不同。
    /// </remarks>
    public static List<CardModel> CanonicalPool() =>
        ModelDb.AllCards.Where(c => c is GourmetCard).Cast<CardModel>()
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal)
            .ToList();

    /// <summary>玩家手牌里的佳肴（战斗实例）。</summary>
    public static List<CardModel> InHand(Player player) =>
        CardPile.GetCards(player, PileType.Hand).Where(Is).ToList();

    /// <summary>玩家消耗堆里的佳肴张数（「须尽欢」用）。</summary>
    public static int CountInExhaust(Player player) =>
        CardPile.GetCards(player, PileType.Exhaust).Count(Is);

    /// <summary>从手牌随机取一张佳肴；没有就返回 null。</summary>
    public static CardModel? RandomFromHand(Player player) =>
        player.RunState.Rng.CombatCardGeneration.NextItem(InHand(player));

    /// <summary>
    /// v0.8 预改动 #5：随机获得佳肴时的权重。
    /// 「血羹」1/6、「线面」1/3，其余 1 —— 这两张强度明显高于别的佳肴，
    /// 只在随机生成时降权（"前菜/正餐"让玩家自选、复制某张具体佳肴都不受影响）。
    /// </summary>
    private static float Weight(CardModel? card) => card switch
    {
        BloodSoup => 1f / 6f,
        RiceNoodle => 1f / 3f,
        _ => 1f,
    };

    /// <summary>
    /// 随机生成 <paramref name="count"/> 张佳肴的战斗实例（不重复、按权重）。
    /// <paramref name="upgraded"/> 为 true 时生成升级过的版本 —— 生成时牌还没进牌堆，可以安全升级。
    /// </summary>
    /// <remarks>
    /// **`WeightedNextItem` 返回的是 ModelDb 里的规范模型（原型），必须再过 `CombatState.CreateCard` 才算战斗实例。**
    /// 这条注释是 v0.8.0 回归的教训：当时为了支持权重，把 `CardFactory.GetDistinctForCombat`
    /// 换成了 `FilterForCombat + WeightedNextItem`，权重拿到了，但 `GetDistinctForCombat` 收尾那步
    /// `select CreateCard(c, player)` 被丢了 —— 原型直接进牌堆，引擎在 `CardModel.Owner` 的 getter 里
    /// `AssertMutable()` 抛 `CanonicalModelException`，效果静默丢失（0.9.1 实测「就地取材」6/6 复现）。
    /// 不要图省事去掉下面那行 `CreateCard`。
    /// </remarks>
    public static List<CardModel> CreateRandom(Player player, int count, bool upgraded = false)
    {
        List<CardModel> pool = CardFactory.FilterForCombat(CanonicalPool()).ToList();
        if (pool.Count == 0 || count <= 0)
        {
            return [];
        }

        // 逐个按权重抽，抽到的从候选里去掉（保证不重复）。
        // 用 WeightedNextItem 而不是 GetDistinctForCombat：后者不支持权重。
        var rng = player.RunState.Rng.CombatCardGeneration;
        ICombatState combat = player.Creature?.CombatState
            ?? throw new InvalidOperationException("CreateRandom 必须在战斗中调用：没有 CombatState 就无法把佳肴实例化");

        List<CardModel> picks = [];
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            CardModel? canonical = rng.WeightedNextItem(pool, Weight);
            if (canonical is null)
            {
                break;
            }

            pool.Remove(canonical);

            // 原型 → 实例：ToMutable + AddCard + AfterCreated 一次做完（CombatState.cs:443）。
            picks.Add(combat.CreateCard(canonical, player));
        }

        if (upgraded)
        {
            foreach (CardModel card in picks)
            {
                card.UpgradeInternal(silent: true);
                card.FinalizeUpgradeInternal();
            }
        }

        return picks;
    }

    /// <summary>随机生成若干佳肴并直接放进手牌。</summary>
    public static async Task AddRandomToHand(PlayerChoiceContext ctx, Player player, int count, bool upgraded = false)
    {
        foreach (CardModel card in CreateRandom(player, count, upgraded))
        {
            // 进堆统一走 CardGift（与其它"给一张牌"的路径保持同一条实现）。
            await CardGift.Give(player, card);
        }
    }

    /// <summary>把一张牌变成一张随机佳肴（「大宴会!」用）。</summary>
    public static async Task<bool> TransformToRandomGourmet(PlayerChoiceContext ctx, CardModel original, bool upgraded)
    {
        List<CardModel> picks = CreateRandom(original.Owner ?? throw new InvalidOperationException("卡牌没有归属"), 1, upgraded);
        if (picks.Count == 0)
        {
            return false;
        }

        await CardCmd.Transform(original, picks[0]);
        return true;
    }
}
