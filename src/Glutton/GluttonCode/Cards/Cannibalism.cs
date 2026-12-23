/**
 * 相食 —— 设计稿 v5：1 费稀有攻击，**必须先打出**；造成 4 点伤害 8 次（随机敌人）；
 * 将一张「灾荒」加入你的弃牌堆。
 *
 * 实现要点：
 * 1. "必须先打出手牌中的这张牌"完全照抄原版诅咒「执迷」（`Enthralled`）的写法：覆写
 *    `ShouldPlay(card, autoPlayType)`，只要这张牌还在手牌里，同一玩家手里的其他牌就都打不出去。
 *    这样不需要动 UI，原版会把那些牌变灰并给出原因（`CardModel.cs` 的 `BlockedByHook`）。
 * 2. 8 段伤害走 `WithHitCount` + `TargetingRandomOpponents`，每段独立结算力量/易伤/格挡，
 *    和原版「回旋镖」这类"随机多次"一致，不是一次性 32 点。
 * 3. 灾荒用 `CombatState.CreateCard<Famine>` + `AddGeneratedCardToCombat(..., PileType.Discard, ...)`，
 *    与原版"往弃牌堆塞状态牌"同一条路。
 * 4. **升级值设计稿未给**（v5 表里基础/升级两列文字一致）。这里按"每段 +1（合计 +8）"实现，
 *    是本模组目前唯一的自拟升级值，等你定稿后可一行改掉。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>相食：手牌里有它就只能先打它，八段随机伤害换一张灾荒。</summary>
public class Cannibalism : GluttonCard
{
    public Cannibalism() : base(1, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4m, ValueProp.Move),
        new HitCountVar(7),
    ];

    /// <summary>
    /// 选中时展示会生成的「灾荒」卡面（v0.4.0 反馈 12）。
    /// 与「银质天灾」同一套做法：`GluttonTips.CardPreview` 走 `HoverTipFactory.FromCard`，
    /// 悬停就能看到灾荒的完整效果，不用玩家自己回忆。
    /// </summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips => [GluttonTips.CardPreview<Famine>()];

    /// <summary>与原版「执迷」同构：这张牌在手牌里时，其他牌不可打出。</summary>
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (card.Owner != Owner)
        {
            return true;
        }

        if (Pile?.Type != PileType.Hand)
        {
            return true;
        }

        // 反馈 0.5.5.3 #1：同在手牌里的多张「相食」必须能互相先打出（只拦非相食牌）。
        // v0.5.12.x 反馈：原版「执迷」应优先于相食，不能被相食拦成灰牌。
        if (card is Cannibalism or Enthralled)
        {
            return true;
        }

        return autoPlayType != AutoPlayType.None;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars.HitCount.IntValue)
            .FromCard(this, play)
            .TargetingRandomOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        var famine = combatState.CreateCard<Famine>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(famine, PileType.Discard, Owner);
    }

    /// <summary>升级：每段 4 → 5（设计稿未给，见类注释第 4 条）。</summary>
    protected override void OnUpgrade() => DynamicVars.HitCount.UpgradeValueBy(1m);

    /// <summary>
    /// 专属出牌演出（A 档：`OnEnqueuePlayVfx`）。
    /// 原版 4 张卡（FanOfKnives / Hellraiser / Inflame / Pyre）就是这条路径：
    /// 鼠标松开、动作入队**之前**触发，只做视觉、绝不写逻辑（原版注释明确警告）。
    /// 这里复用原版 `NSpikeSplashVfx`（血红地刺从脚下爆开）+ 施法动作，零新增素材。
    /// 注意：`NSpikeSplashVfx` 没暴露 `AssetPaths`（`_scenePath` 是私有），所以按
    /// `SceneHelper.GetScenePath("vfx/spike_splash_vfx")` 自己声明预加载路径。
    /// </summary>
    protected override IEnumerable<string> ExtraRunAssetPaths =>
        [SceneHelper.GetScenePath("vfx/spike_splash_vfx")];

    public override async Task OnEnqueuePlayVfx(Creature? target)
    {
        // 地刺 + 施法动作都走 GluttonVfx：Cards/ 下不许出现 Godot/节点命名空间（多人纪律 R7）。
        GluttonVfx.PlaySpikeSplash(Owner.Creature);

        if (Owner.Creature != null)
        {
            await CreatureCmd.TriggerAnim(Owner.Creature, "cast", Owner.Character?.CastAnimDelay ?? 0.25f);
        }
    }
}
