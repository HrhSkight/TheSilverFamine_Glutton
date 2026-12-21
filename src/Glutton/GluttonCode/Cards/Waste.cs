using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「浪费」：X 费稀有攻击 —— 随机消耗 X 张「佳肴」，造成 8 伤害 X 次；
 * 升级：随机消耗 X+1 张，伤害 11。
 *
 * 1) X 费统一用 HasEnergyCostX + ResolveEnergyXValue（与「罪与罚」一致）。
 * 2) 消耗的是手牌里的佳肴：先洗牌取前 N 张，再交给 GluttonFeed.ActivelyConsume 统一结算
 *    （它会先 Exhaust 再补跑佳肴的 OnActivelyConsumed，保证「吃掉的佳肴仍触发自己的效果」）。
 * 3) 次数按 X 算，不按实际消耗到的张数算 —— 手里佳肴不够时伤害会打折，这是设计上的代价。
 * 4) 升级只加「多消耗 1 张」和伤害，不改次数公式。
 */
public class Waste : GluttonCard
{
    public Waste() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");

        int x = ResolveEnergyXValue();

        // 先按「随机顺序」把要吃的佳肴定下来，再逐张消耗。
        int toConsume = x + (IsUpgraded ? 1 : 0);
        List<CardModel> gourmets = GourmetKit.InHand(Owner);
        List<CardModel> picked = [];
        for (int i = 0; i < toConsume && gourmets.Count > 0; i++)
        {
            CardModel pick = GluttonFeed.Pick(Owner, gourmets)!;
            gourmets.Remove(pick);
            picked.Add(pick);
        }

        if (picked.Count > 0)
        {
            await GluttonFeed.ActivelyConsume(ctx, Owner, picked, this);
        }

        if (x > 0)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .WithHitCount(x)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(ctx);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    /// <summary>金边（条件已满足）：手牌里有佳肴可吞。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}
