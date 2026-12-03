/**
 * SilverCutlery（银质餐具）—— 设计稿 R131：1 费能力（罕见），每当你吞食一张牌，获得 4 点格挡（升级 6）。
 *
 * 实现思路：
 * 1. 卡牌本体只做一件事：把能力挂到自己身上，并把「每次给多少格挡」作为 Amount 传进去
 *    （这样数值只有一处定义，Power 里没有魔数）。
 * 2. 真正干活的是 SilverCutleryPower.OnEat —— 那是本 mod 自建的"吞食"钩子，
 *    只有 GluttonFeed.Eat 会触发（狼吞虎咽这种批量消耗不会）。
 * 3. 升级只改 Block 变量（4 → 6），能力不用重写。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银质餐具：吞食即防御。</summary>
public class SilverCutlery : GluttonCard
{
    public SilverCutlery() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>每吞食一张给 4 点格挡，升级 6 点。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Block", 4m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 把格挡值作为 Amount 挂上能力：Power 内部直接拿 Amount 用。
        await PowerCmd.Apply<SilverCutleryPower>(
            ctx, Owner.Creature, DynamicVars["Block"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：每张吞食的格挡 4 → 6。</summary>
    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(2m);
}
