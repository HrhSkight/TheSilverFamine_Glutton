using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace Glutton.Relics;

/// <summary>
/// 灾之庭（v5 新增，稀有）：战斗开始时把一张「灾荒」放进弃牌堆；
/// 每当你抽到「灾荒」，获得 1 层无实体；触发后进入 3 回合冷却。
/// </summary>
/// <remarks>
/// 这是把"灾荒"从纯惩罚变成资源的一件遗物：灾荒越多，无实体越多，
/// 正好和「噬灾」（消耗手牌里的灾荒换饱食）形成两条应对路线。
/// 抽到才触发，所以弃牌堆里的那张必须在战斗中被真正抽上来。
///
/// 投放时机与写法照抄原版同类的两件遗物（`FuneraryMask` 送「灵魂」、
/// `BlessedAntler` 送「眩晕」）：**在第一回合的 `BeforeHandDraw` 里显式 Add，
/// 再用 `CardCmd.PreviewCardPileAdd` 播一次入堆预览**。
/// 早先放在 `BeforeCombatStart` 是错的 —— 那时 `CombatManager.Instance.IsInProgress`
/// 还未置位，`CardPileCmd.AddGeneratedCardToCombat` 会直接返回空结果（卡没进堆），
/// 而弃牌堆图标上的计数却已经按"生成了一张牌"走过一轮，于是显示的层数与实际牌数对不上。
/// </remarks>
public class CourtOfCalamity : GluttonRelic
{
    private const int CooldownTurns = 3;
    private bool _placed;
    private int _cooldownTurns;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override bool ShowCounter => _cooldownTurns > 0;

    public override int DisplayAmount => _cooldownTurns;

    /// <summary>更新冷却计数：冷却期间遗物变暗并显示剩余回合数，归零后恢复并隐藏计数。</summary>
    private void SetCooldown(int turns)
    {
        _cooldownTurns = turns < 0 ? 0 : turns;
        Status = _cooldownTurns > 0 ? RelicStatus.Disabled : RelicStatus.Normal;
        InvokeDisplayAmountChanged();
    }

    /// <summary>遗物实例跨战斗复用，每场开局把"已投放"标记清掉。</summary>
    public override Task BeforeCombatStart()
    {
        _placed = false;
        SetCooldown(0);
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        SetCooldown(0);
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _cooldownTurns <= 0)
        {
            return Task.CompletedTask;
        }

        SetCooldown(_cooldownTurns - 1);
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (_placed) return;
        if (player != Owner) return;
        if (player.PlayerCombatState?.TurnNumber != 1) return;
        if (!CombatManager.Instance.IsInProgress) return;

        CardModel? card = combatState.CreateCard<Famine>(Owner);
        if (card is null) return;

        _placed = true;
        Flash();
        CardPileAddResult result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Discard, Owner);
        CardCmd.PreviewCardPileAdd(result);
    }

    /// <summary>描述里点名了「灾荒」，悬停时要能预览那张卡（与「相食」同一规范）。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Famine>()];

    public override async Task AfterCardDrawn(PlayerChoiceContext ctx, CardModel card, bool fromHandDraw)
    {
        if (card is not Famine) return;
        if (card.Owner != Owner) return;
        if (Owner.Creature is null) return;
        if (_cooldownTurns > 0) return;

        SetCooldown(CooldownTurns);
        Flash();
        await PowerCmd.Apply<IntangiblePower>(ctx, Owner.Creature, 1, Owner.Creature, null);
    }
}
