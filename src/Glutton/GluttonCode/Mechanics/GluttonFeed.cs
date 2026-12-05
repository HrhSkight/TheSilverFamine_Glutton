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
using MegaCrit.Sts2.Core.ValueProps;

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
    private static readonly System.Collections.Generic.HashSet<CardPlay> CountedPlays = new();

    /// <summary>
    /// 由 GluttonCard.BeforeCardPlayed 调用：银质牌打出时统一记账（一次出牌只记一次）。
    /// 放在基类是为了让所有银质牌都参与计数，而不是靠每张卡自己在 OnPlay 里手动调。
    /// </summary>
    public static void CountSilverOnce(CardPlay play)
    {
        // 只认银质牌（用 CardTag 判断，悬赏/生成出来的银质牌同样算）。
        if (play.Card is null || !play.Card.Tags.Contains(GluttonTags.Silver)) return;

        // 同一次出牌已经被别的监听者记过，直接跳过。
        // 用集合而不是"上一张"单槽：嵌套出牌（自动打出、遗物连击）会让单槽被内层覆盖，
        // 外层回来的监听者就会把同一张牌再记一次。
        if (!CountedPlays.Add(play)) return;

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
        if (player.Creature.GetPower<PoisonQuenchPower>() != null)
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
        if (player.Creature.GetPower<AnorexiaPower>() != null) return;

        if (IsConverting(player))
        {
            await GainFamished(ctx, player, amount, source);
            return;
        }

        var power = await PowerCmd.Apply<SatedPower>(ctx, player.Creature, amount, player.Creature, source);
        power?.MarkGained(player);

        await NotifySatedChanged(ctx, player, amount);

        // 「寻香」：每次实际获得饱食后，把所有「寻香」收回手牌。
        await ScentSeeking.PullIntoHand(ctx, player);
    }

    public static async Task GainFamished(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount == 0) return;

        await PowerCmd.Apply<FamishedPower>(ctx, player.Creature, amount, player.Creature, source);

        // ---- v0.4.0：「获得饥涸」本身也是一个可被观察的事件 ----------------------------------
        // 「饥火」要统计本场一共涨了多少层，「荒灾已至」要在每次获得时给敌人浇一层，
        // 「理智坍塌」要按层数换算成力量。三件事都只关心"涨了多少"，所以统一在这里通知，
        // 而不是让每张卡自己去改 FamishedPower（那会漏掉"被敌人/遗物加饥涸"的路径）。
        if (amount > 0)
        {
            if (player.PlayerCombatState is { } state)
            {
                var gainedKey = (player, (object)state);
                FamishedGained[gainedKey] = FamishedGained.TryGetValue(gainedKey, out int gained) ? gained + amount : amount;
            }

            await NotifyFamishedChanged(ctx, player, amount);
        }

        // 「厌食症」：本回合每获得 **一层** 饥涸就给若干力量（所以要乘上本次获得的层数）。
        var anorexia = player.Creature.GetPower<AnorexiaPower>();
        if (anorexia != null && anorexia.Amount > 0)
            await anorexia.GrantDexterity(ctx, amount);
    }

    // ---- 本场累计获得的饥涸层数（「饥火」的成长用）-------------------------------------
    // 键里带 PlayerCombatState：换战斗自动失效，不需要在战斗结束时清表。
    private static readonly Dictionary<(Player, object), int> FamishedGained = new();

    /// <summary>
    /// 每场战斗开始时清空所有战斗内计数（由 <c>Patches/CombatResetPatch</c> 在
    /// <c>CombatManager.StartCombatInternal</c> 之前调用）。
    /// </summary>
    /// <remarks>
    /// 键里虽然带 <c>PlayerCombatState</c>（换战斗后旧键自然取不到），但"取不到"不等于"被释放"：
    /// 四个静态字典会把整局的 PlayerCombatState 及其五个牌堆里的 CardModel 一直钉在内存里。
    /// 单人几十场战斗尚可，四人合作一局上百场战斗时内存只涨不落。
    /// 多人下这些表不进引擎的校验和，清空时机必须所有端一致，因此放在战斗开始的统一入口，
    /// 而不是散落在各自的 <c>OnPlay</c> 里。
    /// </remarks>
    public static void ResetCombat()
    {
        // 先在清空前把上一场战斗的计数汇总打一行日志 —— 这是阶段 C 双端实测的取证手段：
        // 这些表不进引擎校验和，两端若在"银质牌打了几张""累计饥涸几层"上不一致，
        // 引擎不会报错（只会在之后表现为血量/牌组不同）。把两端的这行日志对一下就能定位。
        LogCountersBeforeReset();

        SilverPlayed.Clear();
        SilverPlayedTurn.Clear();
        FamishedGained.Clear();
        ConvertScope.Clear();
        CountedPlays.Clear();
    }

    /// <summary>把当前累计的战斗内计数汇总写一行日志（无计数时什么都不输出，避免刷日志）。</summary>
    private static void LogCountersBeforeReset()
    {
        try
        {
            int silver = SilverPlayed.Values.Sum();
            int silverTurn = SilverPlayedTurn.Values.Sum();
            int famished = FamishedGained.Values.Sum();
            if (silver == 0 && silverTurn == 0 && famished == 0)
            {
                return;
            }

            MainFile.Logger.Info($"[Glutton] combat counters: silver={silver} silverTurn={silverTurn} famished={famished}");
        }
        catch (Exception ex)
        {
            // 纯取证日志，任何异常都不能影响战斗开始。
            MainFile.Logger.Warn("[Glutton] 计数日志写入失败：" + ex.Message);
        }
    }

    /// <summary>本场战斗累计获得过多少层饥涸（只加不减；被吞掉/清除的层数照样算"获得过"）。</summary>
    public static int FamishedGainedThisCombat(Player player) =>
        player.PlayerCombatState is { } state && FamishedGained.TryGetValue((player, (object)state), out int n) ? n : 0;

    /// <summary>
    /// 饥涸层数发生变化时，通知玩家身上的本 mod 能力（正数=获得，负数=失去）。
    /// </summary>
    /// <remarks>
    /// 为什么不直接用原版钩子：原版没有"饥涸"这个概念，层数是我们自己用 PowerCmd 改的，
    /// 引擎不会为"某个自定义 Power 的层数变了"单独发事件。所以所有改层数的地方
    /// （获得 / 失去 / 吞食抵扣 / 衔尾交换）都必须显式走这里，否则「荒灾已至」「理智坍塌」
    /// 会出现"涨了不触发、掉了不同步"的偏差。
    /// </remarks>
    public static async Task NotifyFamishedChanged(PlayerChoiceContext ctx, Player player, int delta)
    {
        if (delta == 0) return;

        foreach (var power in player.Creature.Powers.OfType<Api.GluttonPower>().ToList())
            await power.OnFamishedChanged(ctx, delta);

        // 遗物侧监听：只有「获得」才派发（失去不构成新事件）。
        if (delta > 0)
        {
            foreach (var relic in player.Relics.OfType<Api.IGluttonFamishedListener>().ToList())
                await relic.OnGluttonFamishedGained(ctx, player, delta);
        }
    }

    /// <summary>「饱食」层数变化的派发口（增加与减少都走这里，delta 带符号）。</summary>
    private static async Task NotifySatedChanged(PlayerChoiceContext ctx, Player player, int delta)
    {
        if (delta == 0) return;

        foreach (var power in player.Creature.Powers.OfType<Api.GluttonPower>().ToList())
            await power.OnSatedChanged(ctx, delta);
    }

    // ---- v0.3.3：三张"本回合"牌改为可见能力 -------------------------------------------
    // 原来用 (玩家, 战斗状态, 回合号) 做键的静态集合，逻辑没问题，但玩家在状态栏看不到任何东西，
    // 这三张牌就"像没生效"（v0.3.2 反馈 2/3）。现在改成 PoisonQuenchPower / EmptyPromisePower /
    // AnorexiaPower 三个可见能力，"本回合"语义由它们自己在 AfterSideTurnEnd 里移除。
    // 这里只保留一个判定入口，供 FamishedPower 查"饥涸是否被无视"。

    /// <summary>本回合「饥涸」是否不生效（画饼充饥 / 饮鸩止渴）。</summary>
    public static bool IsFamishedSuppressed(Player player) =>
        player.Creature.GetPower<EmptyPromisePower>() != null
        || player.Creature.GetPower<PoisonQuenchPower>() != null;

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
    /// <summary>
    /// 派发一次「吞食事件」给所有 <see cref="Api.GluttonPower"/>。
    /// </summary>
    /// <remarks>
    /// 抽出来是为了让非消耗路径也能算一次吞食 ——
    /// 例如「饕餮形态」把佳肴免费打出并视为吞食，但那张牌并没有真的被消耗。
    /// </remarks>
    public static async Task NoteDevour(PlayerChoiceContext ctx, Player player, int count, CardModel? eaten = null)
    {
        if (count <= 0) return;

        var powers = player.Creature.Powers.OfType<Api.GluttonPower>().ToList();

        // 非消耗路径（如「饕餮形态」把佳肴免费打出）没有经过 ActivelyConsume，
        // 所以要在这里补派「单张卡被吞食」的钩子，否则「饱和」这类只挂 OnEat 的能力收不到通知。
        if (eaten != null)
            foreach (var power in powers)
                await power.OnEat(ctx, eaten);

        foreach (var power in powers)
            await power.OnDevour(ctx, count);
    }

    public static async Task Eat(PlayerChoiceContext ctx, Player player, IEnumerable<CardModel> cards, CardModel? source)
    {
        var list = cards.ToList();
        if (list.Count == 0) return;

        int value = list.Sum(EatValue);

        // 吞食 = 主动消耗，走同一条消耗路径（消耗 + 派发佳肴效果），
        // 并额外把 isEating 置真，让「银质餐具」这类只认吞食的能力收到通知。
        await ActivelyConsume(ctx, player, list, source, isEating: true);

        // 「一次吞食」事件：多张牌同时被吞也只派发一次（词条原文口径，v0.4.0 反馈 8）。
        await NoteDevour(ctx, player, list.Count);

        // 遗物侧的吞食监听（「餐巾」每回合首吞抽牌、「盛宴之钟」第 5 次给额外回合）。
        // 放在饥涸抵扣分支之前：被饥涸吃掉的那次同样算"吞食过一次"。
        foreach (var listener in player.Relics.OfType<Api.IGluttonEatListener>().ToList())
            await listener.OnGluttonEat(ctx, player, list, value);

        var famished = player.Creature.GetPower<FamishedPower>();
        if (famished != null && famished.Amount >= 1)
        {
            await PowerCmd.ModifyAmount(ctx, famished, -1, player.Creature, source);

            // 吞食抵扣了一层饥涸 → 通知能力同步（「理智坍塌」要跟着掉力量）。
            await NotifyFamishedChanged(ctx, player, -1);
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

    /// <summary>
    /// 主动扣减若干层「饱食」（不是转化成饥涸，就是单纯扣掉）。
    /// </summary>
    /// <remarks>
    /// **允许扣成负数**（v0.5.6，用户 m07786 / m07808 口径）：
    /// 饱食本来就能透支（<see cref="Powers.SatedPower.AllowNegative"/> 为 true，
    /// 负数在战斗结束时按掉血结算），所以这里既不做 <c>Math.Min</c> 夹取，
    /// 也不要求当前已有饱食 —— 没有实例时 <see cref="PowerCmd.Apply{T}(PlayerChoiceContext, Creature, decimal, Creature?, CardModel?)"/>
    /// 会直接挂一层负的。调用方（「鉴赏」）因此可以无条件获得力量。
    /// </remarks>
    public static async Task LoseSated(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<SatedPower>(ctx, player.Creature, -amount, player.Creature, source);

        await NotifySatedChanged(ctx, player, -amount);
    }

    public static async Task LoseFamished(PlayerChoiceContext ctx, Player player, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        var power = player.Creature.GetPower<FamishedPower>();
        if (power == null || power.Amount <= 0) return;
        int applied = -Math.Min(amount, power.Amount);
        await PowerCmd.ModifyAmount(ctx, power, applied, player.Creature, source);

        // 层数真的减少了才通知，「上菜」这类"没饥涸可减"的牌不该触发联动。
        await NotifyFamishedChanged(ctx, player, applied);
    }

    /// <summary>
    /// 「本回合不受饥涸影响」（画饼充饥）。v0.3.3 起改由 EmptyPromisePower 承载，
    /// 判定统一走 <see cref="IsFamishedSuppressed"/>。
    /// </summary>

    /// <summary>
    /// 立即结算一次饱食：正数回血（Heal 自带封顶），负数**按受到伤害结算**（可致死）。
    /// </summary>
    /// <remarks>
    /// 为什么负数要走 <see cref="CreatureCmd.Damage"/> 而不是 SetCurrentHp（v0.3.2 反馈 5/6）：
    /// 1) 玩家要"看到自己被打了一下"——伤害有飘字、有受击表现，直接改血量什么都没有；
    /// 2) 死亡必须走引擎的伤害→死亡管线，SetCurrentHp 在出牌过程中把血改成 0 会让结算流程卡住
    ///    （反馈 6 的"无法正常结算"）。Unblockable 保证不吃格挡，Unpowered 保证不受力量/易伤影响，
    ///    这两点与"固定失去生命"的语义一致。
    /// 层数本身原样保留（用户口径 m02853：结算只把层数折现成血量，不消耗层数）。
    /// </remarks>
    public static async Task SettleSated(PlayerChoiceContext ctx, Player player)
    {
        int amount = Sated(player);
        if (amount == 0) return;

        var creature = player.Creature;

        if (amount > 0)
            await CreatureCmd.Heal(creature, amount);
        else
            await CreatureCmd.Damage(ctx, creature, -amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);

        MainFile.Logger.Info($"[Glutton] Sated settled (kept {amount}): {(amount > 0 ? "+" : "")}{amount} HP");
    }
}
