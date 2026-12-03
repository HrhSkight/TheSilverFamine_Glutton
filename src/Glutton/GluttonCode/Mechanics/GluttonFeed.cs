using Glutton.Api;
using Glutton.Cards;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;

namespace Glutton.Mechanics;

/// <summary>
/// 「饱食/饥涸/吞食」三条机制的唯一收口点。
/// 所有卡牌都必须通过这里改数值，避免同一个效果散落在 8 张卡里。
/// </summary>
public static class GluttonFeed
{
    // ---- 银质牌计数（v0.0.3，v0.0.7 加"本回合"）--------------------------------
    // 键里带上 PlayerCombatState：战斗结束后它会被换成新实例，计数自然失效，
    // 不需要在战后手动清零，也不会把上一场的数据带进下一场。
    private static readonly System.Collections.Generic.Dictionary<(Player, object), int> SilverPlayed = new();

    // 本回合计数单独一份，键里再加 TurnNumber（PlayerCombatState.TurnNumber 由引擎每回合自增），
    // 这样「银弹倾泻」这类"本回合"收益的牌不会读成上一回合的数据，也不需要注册回合结束钩子。
    private static readonly System.Collections.Generic.Dictionary<(Player, object, int), int> SilverPlayedTurn = new();

    /// <summary>记录"又打出了一张银质牌"，由每张银质卡的 OnPlay 调用。</summary>
    public static void NoteSilverPlayed(Player player)
    {
        if (player.PlayerCombatState is not { } pcs) return;

        // 本场计数（「银质斩击」的成长用）。
        var key = (player, (object)pcs);
        SilverPlayed[key] = SilverPlayed.TryGetValue(key, out int n) ? n + 1 : 1;

        // 本回合计数（「银弹倾泻」的当回合加伤用）。
        var turnKey = (player, (object)pcs, pcs.TurnNumber);
        SilverPlayedTurn[turnKey] = SilverPlayedTurn.TryGetValue(turnKey, out int m) ? m + 1 : 1;
    }

    /// <summary>本场战斗已经打出的银质牌数量（用于「银质斩击」的成长）。</summary>
    public static int SilverPlayedThisCombat(Player player) =>
        player.PlayerCombatState is { } pcs && SilverPlayed.TryGetValue((player, (object)pcs), out int n) ? n : 0;

    /// <summary>本回合已经打出的银质牌数量（不含正在打出的这一张，用于「银弹倾泻」）。</summary>
    public static int SilverPlayedThisTurn(Player player) =>
        player.PlayerCombatState is { } pcs
        && SilverPlayedTurn.TryGetValue((player, (object)pcs, pcs.TurnNumber), out int n)
            ? n
            : 0;

    // 幂等标记：同一次出牌会被"每个监听者"各通知一次（手牌/抽牌堆/弃牌堆里的卡都是监听者），
    // 所以用 CardPlay 实例本身做去重，保证一次出牌只记一笔。
    private static CardPlay? _lastCountedPlay;

    /// <summary>
    /// 由 GluttonCard.BeforeCardPlayed 调用：银质牌打出时统一记账（一次出牌只记一次）。
    /// 放在基类是为了让所有银质牌都参与计数，而不是靠每张卡自己在 OnPlay 里手动调。
    /// </summary>
    public static void CountSilverOnce(CardPlay play)
    {
        // 只认银质牌（用 CardTag 判断，悬赏/生成出来的银质牌同样算）。
        if (play.Card is null || !play.Card.Tags.Contains(GluttonTags.Silver)) return;

        // 同一次出牌已经被别的监听者记过，直接跳过。
        if (ReferenceEquals(_lastCountedPlay, play)) return;
        _lastCountedPlay = play;

        // 记在"实际出牌者"名下，而不是监听者卡牌的 Owner（多人时两者可能不同）。
        NoteSilverPlayed(play.Card.Owner);
    }

    /// <summary>
    /// 「终盘」的转化标记。用 PlayerCombatState 引用做作用域：
    /// 战斗结束后引擎会换一个新的 PlayerCombatState，标记自然失效，不需要额外的清理钩子。
    /// </summary>
    private static readonly Dictionary<Player, object> ConvertScope = new();

    public static bool IsConverting(Player player) =>
        ConvertScope.TryGetValue(player, out var scope) && ReferenceEquals(scope, player.PlayerCombatState);

    public static void BeginConverting(Player player) => ConvertScope[player] = player.PlayerCombatState;

    public static int Sated(Player player)
    {
        int amount = player.Creature.GetPower<SatedPower>()?.Amount ?? 0;

        // 「饮鸩止渴」：本回合把饥涸视作饱食（叠加在真实饱食之上）。
        if (TurnKey(player) is { } key && FamishedAsSated.Contains(key))
            amount += Famished(player);

        return amount;
    }

    public static int Famished(Player player) => player.Creature.GetPower<FamishedPower>()?.Amount ?? 0;

    // ---- 随机与手牌：所有卡都从这里取，别各自 new Random / 各自筛手牌 ------------------
    /// <summary>战斗内的卡牌随机流（与原版一致：CombatCardGeneration）。</summary>
    public static Rng Rng(Player player) => player.RunState.Rng.CombatCardGeneration;

    /// <summary>从候选里随机取一个；空池返回 null（调用方必须处理）。</summary>
    public static T? Pick<T>(Player player, IEnumerable<T> source)
    {
        var list = source as IList<T> ?? source.ToList();
        return list.Count == 0 ? default : Rng(player).NextItem(list);
    }

    /// <summary>手牌（战斗实例）的快照。</summary>
    public static List<CardModel> Hand(Player player) =>
        player.PlayerCombatState?.Hand.Cards.ToList() ?? [];

    /// <summary>
    /// 随机吞食手牌里满足 <paramref name="filter"/> 的一张；返回是否真的吃到。
    /// 五张卡（冷碟/饥不择食/生吞/放任/银质餐叉）原本各写一遍"取手牌→筛→随机→Eat"，收口到这里。
    /// </summary>
    public static async Task<bool> EatFromHand(PlayerChoiceContext ctx, Player player,
        CardModel? source, Func<CardModel, bool>? filter = null)
    {
        var pick = Pick(player, Hand(player).Where(c => filter?.Invoke(c) ?? true));
        if (pick is null) return false;

        await Eat(ctx, player, [pick], source);
        return true;
    }

    /// <summary>本回合是否已经获得过饱食（小菜用）。</summary>
    public static bool GainedSatedThisTurn(Player player)
    {
        var power = player.Creature.GetPower<SatedPower>();
        return power != null && power.LastGainTurn == player.PlayerCombatState.TurnNumber;
    }

    /// <summary>获得饱食；若「终盘」已生效，则改为获得等量饥涸。</summary>
    public static async Task GainSated(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount == 0) return;

        // 「厌食症」：本回合封锁获得饱食（在源头拦截，所有产粮路径一起失效）。
        if (TurnKey(player) is { } blockedKey && SatedGainBlocked.Contains(blockedKey)) return;

        if (IsConverting(player))
        {
            await GainFamished(ctx, player, amount, source);
            return;
        }

        var power = await PowerCmd.Apply<SatedPower>(ctx, player.Creature, amount, player.Creature, source);
        power?.MarkGained(player);

        // 「寻香」：每次实际获得饱食后，把所有「寻香」收回手牌。
        await ScentSeeking.PullIntoHand(ctx, player);
    }

    public static async Task GainFamished(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount == 0) return;

        await PowerCmd.Apply<FamishedPower>(ctx, player.Creature, amount, player.Creature, source);

        // 「厌食症」：本回合每获得一次饥涸就给玩家若干力量。
        if (TurnKey(player) is { } key && FamishedStrength.TryGetValue(key, out int strength) && strength > 0)
            await PowerCmd.Apply<StrengthPower>(ctx, player.Creature, strength, player.Creature, source);
    }

    // ---- v0.3.0 的"本回合"效果（饥涸视作饱食 / 封锁获得饱食 / 获得饥涸给力量）---------
    // 三个都用 (玩家, 战斗状态, 回合号) 做键：换回合或换战斗时键自然不再命中，
    // 不需要注册回合结束钩子去清理，也不会把上一回合的状态带进来。
    private static readonly HashSet<(Player, PlayerCombatState, int)> FamishedAsSated = [];
    private static readonly HashSet<(Player, PlayerCombatState, int)> SatedGainBlocked = [];
    private static readonly Dictionary<(Player, PlayerCombatState, int), int> FamishedStrength = new();

    private static (Player, PlayerCombatState, int)? TurnKey(Player player)
    {
        var state = player.PlayerCombatState;
        return state is null ? null : (player, state, state.TurnNumber);
    }

    /// <summary>本回合把饥涸视为饱食（饮鸩止渴）。</summary>
    public static void TreatFamishedAsSatedThisTurn(Player player)
    {
        if (TurnKey(player) is { } key) FamishedAsSated.Add(key);
    }

    /// <summary>本回合无法获得饱食（厌食症）。</summary>
    public static void BlockSatedGainThisTurn(Player player)
    {
        if (TurnKey(player) is { } key) SatedGainBlocked.Add(key);
    }

    /// <summary>本回合每次获得饥涸时获得若干力量（厌食症）。</summary>
    public static void GainStrengthOnFamishedThisTurn(Player player, int strength)
    {
        if (TurnKey(player) is { } key) FamishedStrength[key] = strength;
    }

    /// <summary>一张牌的「吞食价值」：诅咒/不可打出为 -1，其余为费用。</summary>
    public static int EatValue(CardModel card)
    {
        if (card.Rarity == CardRarity.Curse) return -1;
        if (card.Keywords.Contains(CardKeyword.Unplayable)) return -1;
        return Math.Max(0, card.EnergyCost.Canonical);
    }

    /// <summary>
    /// 吞食一次（可以包含多张牌，但**只算一次吞食事件**）：
    /// 全部 Exhaust；若持有者饥涸 ≥1 层，则扣 1 层饥涸且本次不获得饱食；
    /// 否则获得「所选牌费用之和」层饱食。
    /// </summary>
    public static async Task Eat(PlayerChoiceContext ctx, Player player, IEnumerable<CardModel> cards, CardModel? source)
    {
        var list = cards.ToList();
        if (list.Count == 0) return;

        int value = list.Sum(EatValue);

        // 吞食 = 主动消耗，走同一条消耗路径（消耗 + 派发佳肴效果），
        // 并额外把 isEating 置真，让「银质餐具」这类只认吞食的能力收到通知。
        await ActivelyConsume(ctx, player, list, source, isEating: true);

        var famished = player.Creature.GetPower<FamishedPower>();
        if (famished != null && famished.Amount >= 1)
        {
            await PowerCmd.ModifyAmount(ctx, famished, -1, player.Creature, source);
            return;
        }

        await GainSated(ctx, player, value, source);
    }

    /// <summary>
    /// 主动消耗一组牌：逐张 Exhaust，并对「佳肴」补跑它自己的消耗效果。
    /// 用户口径（m02756）：「主动消耗」= 除虚无外所有回合内消耗方式，包括吞食。
    /// 因此吞食（Eat）与「狼吞虎咽」这类批量消耗都走这里，保证行为一致。
    /// 打出的佳肴由 GourmetCard.OnPlay 自己触发，不经过本方法，所以不会重复。
    /// </summary>
    public static async Task ActivelyConsume(PlayerChoiceContext ctx, Player player,
        IEnumerable<CardModel> cards, CardModel? source, bool isEating = false)
    {
        foreach (var card in cards.ToList())
        {
            // 先送进消耗堆（走引擎流程，会触发消耗相关钩子）。
            await CardCmd.Exhaust(ctx, card);

            // 再补跑佳肴自己的"主动消耗"效果。
            if (card is GourmetCard gourmet)
                await gourmet.OnActivelyConsumed(ctx, null);

            // 只有"吞食"才通知 OnEat：狼吞虎咽这类批量消耗不是吞食，
            // 不应该触发「银质餐具」（每吞食一张 +格挡）。
            if (isEating)
                foreach (var power in player.Creature.Powers.OfType<Api.GluttonPower>())
                    await power.OnEat(ctx, card);
        }
    }

    /// <summary>失去 N 层饥涸（不会变成负数）。「报菜名」用。</summary>
    public static async Task LoseFamished(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        var power = player.Creature.GetPower<FamishedPower>();
        if (power == null || power.Amount <= 0) return;
        await PowerCmd.ModifyAmount(ctx, power, -Math.Min(amount, power.Amount), player.Creature, source);
    }

    /// <summary>
    /// 「本回合不受饥涸影响」（画饼充饥）。用 (玩家, 战斗状态, 回合号) 做键，
    /// 换回合/换战斗自动失效，无需清理钩子。
    /// </summary>
    private static readonly HashSet<(Player, PlayerCombatState, int)> FamishedSuppressed = [];

    public static void SuppressFamishedThisTurn(Player player)
    {
        var state = player.PlayerCombatState;
        if (state != null) FamishedSuppressed.Add((player, state, state.TurnNumber));
    }

    public static bool IsFamishedSuppressed(Player player)
    {
        var state = player.PlayerCombatState;
        return state != null && FamishedSuppressed.Contains((player, state, state.TurnNumber));
    }

    /// <summary>
    /// 立即结算一次饱食：正数回血（Heal 自带封顶），负数掉血且**可以致死**
    /// （SetCurrentHp 内部会在 IsDead 时走 Kill；绝不能给 Heal 传负数，那会绕过 0 的下限），然后清零。
    /// </summary>
    public static async Task SettleSated(PlayerChoiceContext ctx, Player player)
    {
        int amount = Sated(player);
        if (amount == 0) return;

        var creature = player.Creature;

        // 结算 = 只把层数"折现"成血量，**层数本身原样保留**（用户口径 m02853：
        // 「终盘结算时饱食层数不应该归零，而是保持原样，表现上就像恢复了饱食层数的血量」）。
        // 所以这里只动 HP，绝不 ModifyAmount / Remove。
        if (amount > 0)
            await CreatureCmd.Heal(creature, amount);
        else
            await CreatureCmd.SetCurrentHp(creature, Math.Max(0, creature.CurrentHp + amount));

        MainFile.Logger.Info($"[Glutton] Sated settled (kept {amount}): {(amount > 0 ? "+" : "")}{amount} HP");
    }
}
