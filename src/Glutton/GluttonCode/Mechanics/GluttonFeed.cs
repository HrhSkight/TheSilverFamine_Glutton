using Glutton.Api;
using Glutton.Cards;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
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
    // ---- 银质牌计数（v0.0.3；v0.7.7 改为从战斗历史推导）------------------------
    /// <summary>本场战斗已经打出的银质牌数量（含正在结算的这一张，用于「银质斩击」的成长）。</summary>
    public static int SilverPlayedThisCombat(Player player) => CountSilverPlays(player, thisTurnOnly: false);

    /// <summary>本回合已经打出的银质牌数量（含正在结算的这一张，用于「银弹倾泻」的当回合加伤）。</summary>
    public static int SilverPlayedThisTurn(Player player) => CountSilverPlays(player, thisTurnOnly: true);

    /// <summary>
    /// 数"这名玩家打出过几张银质牌"，数据来自引擎的战斗历史。
    /// </summary>
    /// <remarks>
    /// 为什么不再自己维护字典（v0.7.7）：静态字典不在引擎校验和范围内，多人锁步下两端只要差一笔
    /// 就会变成静默分歧（表现为血量/牌组不同，引擎不报错）；而历史条目由引擎在每次出牌时写入
    /// （<c>CardModel.cs:2097</c>，两端必然一致），天然可复现。
    /// 时序：历史条目写在 <c>Hook.BeforeCardPlayed</c> 之后、卡牌 <c>OnPlay</c> 之前，
    /// 所以本卡 OnPlay 读到的数已经包含自己 —— 与旧实现（在 BeforeCardPlayed 里 +1）完全等价。
    /// </remarks>
    private static int CountSilverPlays(Player player, bool thisTurnOnly)
    {
        if (CombatManager.Instance is not { } manager) return 0;

        ICombatState? combat = player.Creature.CombatState;
        int count = 0;
        foreach (CardPlayStartedEntry entry in manager.History.CardPlaysStarted)
        {
            // 按"实际出牌者"归属，而不是监听者卡牌的 Owner（多人时两者可能不同）。
            if (entry.CardPlay.Player != player) continue;
            if (!GluttonTags.IsSilver(entry.CardPlay.Card)) continue;
            if (thisTurnOnly && !entry.HappenedThisTurn(combat)) continue;

            count++;
        }

        return count;
    }

    /// <summary>
    /// 「终盘」的转化标记。用 PlayerCombatState 引用做作用域：
    /// 战斗结束后引擎会换一个新的 PlayerCombatState，标记自然失效，不需要额外的清理钩子。
    /// </summary>
    private static readonly Dictionary<Player, object> ConvertScope = new();

    public static bool IsConverting(Player player) =>
        ConvertScope.TryGetValue(player, out var scope) && ReferenceEquals(scope, player.PlayerCombatState);

    public static void BeginConverting(Player player) => ConvertScope[player] = player.PlayerCombatState;

    /// <summary>本回合能否获得饱食（「厌食症」当回合封锁、「终盘」会把饱食改成饥涸）。</summary>
    public static bool CanGainSated(Player player) =>
        player.PlayerCombatState != null
        && player.Creature.GetPower<AnorexiaPower>() == null
        && !IsConverting(player);

    /// <summary>本回合是否已经打出过牌（「即兴料理」的条件）。只读历史，不记状态。</summary>
    public static bool HasPlayedCardThisTurn(Player player)
    {
        if (player.Creature?.CombatState is not { } combatState)
        {
            return false;
        }

        return CombatManager.Instance.History.CardPlaysStarted.Any(
            entry => entry.HappenedThisTurn(combatState) && entry.CardPlay.Player == player);
    }

    public static int Sated(Player player)
    {
        int amount = player.Creature.GetPower<SatedPower>()?.Amount ?? 0;

        // 「画饼充饥」：本回合把饥涸视作饱食（叠加在真实饱食之上）。
        // v0.5.4.3 反馈 31：这条从「饮鸩止渴」挪到了「画饼充饥」。
        if (player.Creature.GetPower<EmptyPromisePower>() != null)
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
        // 「荒灾已至」要在每次获得时给敌人浇一层、「理智坍塌」要按层数换算成力量。
        // 两件事都只关心"涨了多少"，所以统一在这里通知，
        // 而不是让每张卡自己去改 FamishedPower（那会漏掉"被敌人/遗物加饥涸"的路径）。
        // 注意：v0.7.8 起「饥火」用的"本场累计获得层数"不再在这里记账，
        // 改为从引擎的 PowerReceivedEvent 历史推导（见 FamishedGainedThisCombat）。
        if (amount > 0)
        {
            await NotifyFamishedChanged(ctx, player, amount);
        }

        // 「厌食症」：本回合每获得 **一层** 饥涸就给若干力量（所以要乘上本次获得的层数）。
        var anorexia = player.Creature.GetPower<AnorexiaPower>();
        if (anorexia != null && anorexia.Amount > 0)
            await anorexia.GrantDexterity(ctx, amount);
    }

    /// <summary>
    /// 每场战斗开始时清空所有战斗内计数（由 <c>Patches/CombatResetPatch</c> 在
    /// <c>CombatManager.StartCombatInternal</c> 之前调用）。
    /// </summary>
    /// <remarks>
    /// v0.7.7 起银质牌计数、v0.7.8 起"累计获得饥涸"都改为从引擎战斗历史推导，
    /// 已没有对应的静态表；这里只剩「终盘」的转化标记需要清。
    /// 保留统一入口是为了让将来任何新的战斗内状态都有地方清，而不是散落在各自 OnPlay。
    /// </remarks>
    public static void ResetCombat()
    {
        ConvertScope.Clear();
    }

    /// <summary>
    /// 本场战斗累计获得过多少层饥涸（只加不减；被吞掉/清除的层数照样算"获得过"）。
    /// </summary>
    /// <remarks>
    /// v0.7.8 起不再自己记账，改为数引擎的历史事件 <see cref="PowerReceivedEntry"/>：
    /// 每次 <c>PowerCmd.Apply</c> / <c>ModifyAmount</c> 都会写入一条（`PowerCmd.cs:142/239`），
    /// 两端必然一致；只累加正数条目，等于"获得过多少层"，负数是失去（吞食消化/饥涸燃烧）。
    /// </remarks>
    public static int FamishedGainedThisCombat(Player player)
    {
        if (CombatManager.Instance is not { } manager) return 0;

        decimal total = 0m;
        foreach (PowerReceivedEntry entry in manager.History.Entries.OfType<PowerReceivedEntry>())
        {
            if (!ReferenceEquals(entry.Actor, player.Creature)) continue;
            if (entry.Power is not FamishedPower) continue;
            if (entry.Amount <= 0m) continue;

            total += entry.Amount;
        }

        return (int)total;
    }

    /// <summary>
    /// 饥涸层数发生变化时，通知玩家身上的本 mod 能力（正数=获得，负数=失去）。
    /// </summary>
    /// <remarks>
    /// 为什么不直接用原版钩子：原版没有"饥涸"这个概念，层数是我们自己用 PowerCmd 改的，
    /// 引擎不会为"某个自定义 Power 的层数变了"单独发事件。所以所有改层数的地方
    /// （获得 / 失去 / 吞食消化 / 衔尾交换）都必须显式走这里，否则「荒灾已至」「理智坍塌」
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
    public static async Task NotifySatedChanged(PlayerChoiceContext ctx, Player player, int delta)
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
    private static int EatValue(CardModel card)
    {
        if (card.Rarity == CardRarity.Curse) return -1;

        // v0.9.2 反馈 6：「血羹」是不可打出的 0 费牌，按费用算出来是 0，
        // 玩家看到的却是"吞下去什么都没发生"。不可打出 = 难吃，固定 -1。
        if (card.Keywords.Contains(CardKeyword.Unplayable)) return -1;
        if (card is Cards.BloodSoup) return -1;

        return Math.Max(0, card.EnergyCost.Canonical);
    }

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

    /// <summary>
    /// 吞食一次（可以包含多张牌，但**只算一次吞食事件**）：
    /// 全部 Exhaust；获得「所选牌费用之和」层饱食；
    /// 若持有者饥涸 ≥1 层，则同时扣 1 层饥涸。
    /// </summary>
    /// <remarks>
    /// v0.9 机制改动（用户 m11208）：饥涸不再"顶掉"这次吞食的饱食。
    /// 旧规则是"有饥涸则扣 1 层饥涸、本次不获得饱食"，即饥涸会吃掉整次吞食；
    /// 新规则是"饱食照常获得，饥涸同时减 1 层"，饥涸从"吞食的代价"变成"与饱食并存的对冲"。
    /// 顺序上先结算饱食、再减饥涸：饱食增益类的钩子（暴食者、饱和、无厌贪欲…）读到的是
    /// "还没被扣掉"的饥涸层数，与旧版"吞食前先判定"的观感一致。
    /// </remarks>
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

        // 遗物侧的吞食监听（「银质餐盘」每回合首吞抽牌、「盛宴之钟」第 5 次给额外回合）。
        foreach (var listener in player.Relics.OfType<Api.IGluttonEatListener>().ToList())
            await listener.OnGluttonEat(ctx, player, list, value);

        // v0.9：饱食照常获得，饥涸不再抵扣这次吞食（见上方 remarks）。
        await GainSated(ctx, player, value, source);

        // 观测行：吞食是本角色最高频的结算点，出问题时这一行能直接判定
        // 「没加 / 加了没花 / 加给了别人」（探伤 2026-12-07 建议）。
        if (player.PlayerCombatState is { } combatStateOfPlayer)
        {
            MainFile.Logger.Info(
                "[Glutton] eat by " + player.NetId + ": " + list.Count + " card(s), satedValue " + value
                + ", energy " + combatStateOfPlayer.Energy);
        }

        await ConsumeFamishedLayer(ctx, player, source);
    }

    /// <summary>
    /// 「吞食消化一层饥涸」：有饥涸就减 1 层并通知能力。
    /// </summary>
    /// <remarks>
    /// 抽成公开方法是 v0.9.5 的修正：v0.9 改机制时只改了 <see cref="Eat"/>，
    /// 而「饕餮形态」走的是 `GainSated + NoteDevour` 这条捷径，绕过了这里 ——
    /// 于是它"视为吞食"却不消化饥涸，玩家看到的就是【吞食不消饥涸】。
    /// 凡是"视为一次吞食"的路径都必须调这个，别再自己拼 GainSated。
    /// </remarks>
    public static async Task ConsumeFamishedLayer(PlayerChoiceContext ctx, Player player, CardModel? source)
    {
        var famished = player.Creature.GetPower<FamishedPower>();
        if (famished == null || famished.Amount < 1)
        {
            return;
        }

        await PowerCmd.ModifyAmount(ctx, famished, -1, player.Creature, source);

        // 吞食消化了一层饥涸 → 通知能力同步（「理智坍塌」要跟着掉力量）。
        await NotifyFamishedChanged(ctx, player, -1);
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
        var list = cards.ToList();
        if (list.Count == 0) return;

        // 战斗结束态（胜利/失败结算中）：引擎的 CardCmd.Exhaust 会静默空转（CardCmd.cs:257 直接 return null），
        // 这里直接收手 —— 不播咬合 VFX、不空转消耗、也不补跑消耗效果（探伤 2026-12-14「放任死循环卡死」）。
        if (CombatManager.Instance.IsOverOrEnding)
        {
            MainFile.Logger.Warn("[Glutton] exhaust skipped (combat ending): " + list.Count + " card(s), eater " + player.NetId);
            return;
        }

        foreach (var card in list)
        {
            // 上一张牌的效果可能刚好打死最后一个敌人 —— 每张牌前重新确认结束态，避免白白建 VFX。
            if (CombatManager.Instance.IsOverOrEnding)
            {
                MainFile.Logger.Warn("[Glutton] exhaust skipped (combat ending): " + card.Id.Entry);
                break;
            }

            // 吞食路径：必须在 CardCmd.Exhaust 之前打标 —— 引擎在 Exhaust 里会经 AfterCardExhausted
            // 先跑一次 ConsumeOnce(devoured: false)，把一次性闸门用掉；不预先标记的话，
            // 后面的 ConsumeAsDevoured 会被 _effectDone 挡掉（v0.5.5.0：线面被吞食不回能）。
            if (isEating && card is GourmetCard devouredGourmet)
                devouredGourmet.MarkDevourPending();

            // 吞食的消耗动画换成"上下尖牙咬合"（见 Vfx/DevourBiteVfx）；批量消耗不登记，保留原版溶解。
            if (isEating)
                Api.GluttonVfx.PlayDevourBite(card);

            // 先送进消耗堆（走引擎流程，会触发消耗相关钩子）。
            var result = await CardCmd.Exhaust(ctx, card);
            if (result is not { success: true })
            {
                // Exhaust 失败 = 牌没进消耗堆：不再补跑佳肴效果/OnEat（否则同一张牌会被反复触发），
                // 并清掉刚刚预定的吞食标记，避免污染之后真正发生的普通消耗。
                if (card is GourmetCard failedGourmet)
                    failedGourmet.ClearDevourPending();
                // 并且这次排查最痛的就是"Exhaust 静默失败零日志"，补一行 Warn 方便下次定位。
                MainFile.Logger.Warn("[Glutton] exhaust skipped (combat ending): " + card.Id.Entry
                    + " pile=" + (card.Pile?.Type.ToString() ?? "null")
                    + " result=" + (result.HasValue ? result.Value.success.ToString() : "null"));
                break;
            }

            // 再补跑佳肴自己的"主动消耗"效果。
            if (card is GourmetCard gourmet)
                await gourmet.ConsumeAsDevoured(ctx);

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
