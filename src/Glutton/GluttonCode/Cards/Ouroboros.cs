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
 * 设计稿「衔尾」（R19）：1 费稀有技能，**将你的饱食与饥涸层数交换**，消耗（升级去掉消耗）。
 * 它是两条轴的"换向阀"：把打出来的饥涸换成饱食回血，或把攒着的饱食换成饥涸去喂倍击牌。
 * 实现要点：
 *   1) 引擎没有"交换两个 Power 层数"的现成命令，所以要分三步：读出两边数值、
 *      各自 Remove、再按对方的值重建 —— 先全部移除再重建，避免同名 Power 叠加出错；
 *   2) 重建走 GluttonFeed.GainSated / GainFamished，让「获得饱食/饥涸」的联动
 *      （终盘转化、理智坍塌、厌食症）都能正常收到；
 *   3) 两边都为 0 时直接返回，不做无意义的 Remove。
 */
public class Ouroboros : GluttonCard
{
    public Ouroboros() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int sated = GluttonFeed.Sated(Owner);
        int famished = GluttonFeed.Famished(Owner);
        if (sated == 0 && famished == 0)
        {
            return;
        }

        var creature = Owner.Creature;

        // 第一步：把两个 Power 都摘掉（只摘存在的）。
        if (creature.GetPower<SatedPower>() is { } satedPower)
        {
            await PowerCmd.Remove(satedPower);
            await GluttonFeed.NotifySatedChanged(ctx, Owner, -sated);
        }

        if (creature.GetPower<FamishedPower>() is { } famishedPower)
        {
            await PowerCmd.Remove(famishedPower);

            // v0.4.0：饥涸被整层摘掉也要通知本 mod 的能力（「理智坍塌」按层数给力量，
            // 不通知的话交换之后力量会停留在旧值上，凭空多出一截）。
            await GluttonFeed.NotifyFamishedChanged(ctx, Owner, -famished);
        }

        // 第二步：按对方的值重建（饥涸 → 饱食，饱食 → 饥涸）。
        if (famished > 0)
        {
            await GluttonFeed.GainSated(ctx, Owner, famished, this);
        }

        if (sated > 0)
        {
            await GluttonFeed.GainFamished(ctx, Owner, sated, this);
        }

        // 第三步（v0.8 预改动 #12）：获得两者之和的格挡。
        // 交换不改变两者之和，所以直接用交换前的读数；为 0 时跳过，避免空格挡的动画。
        int total = sated + famished;
        if (total > 0)
        {
            await CreatureCmd.GainBlock(creature, total, ValueProp.Move, play);
        }
    }

    /// <summary>升级：去掉消耗（设计稿 R19 的升级值：升级后不再有"消耗"）。</summary>
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    /// <summary>金边（条件已满足）：两者都有才值得交换。</summary>
    protected override bool ShouldGlowGoldInternal => HasSated(1) && HasFamished(1);
}
