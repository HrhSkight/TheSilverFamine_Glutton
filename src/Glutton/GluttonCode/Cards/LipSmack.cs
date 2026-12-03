using BaseLib.Utils;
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
 * 设计稿「唇齿留香」：3 费稀有攻击，消耗；造成 1 点伤害，这张牌的攻击**永久**增加
 * 你当前饱食层数的伤害（升级后获得「保留」）。
 *
 * 为什么用 SavedSpireField 而不是普通字段：
 *   原版「暴走」那种"永久成长"只在本场战斗内有效（卡牌实例每场战斗会被克隆，字段随之重置）。
 *   本卡的设计意图是**跨战斗永久成长**，所以必须把加成写进存档属性。
 *   BaseLib 的 SavedSpireField<TKey,TVal> 会把值塞进卡牌的 SavedProperties，
 *   随存档一起存取，并在联机时同步 —— 正好是"这张牌永久变强"所需的能力。
 *
 * 为什么还要回调 DamageVar.BaseValue：
 *   SavedSpireField 只影响结算，不影响卡面显示。把累计值写回 Damage 变量后，
 *   卡面数值会随成长一起变大，玩家能直接看到"这张牌养到多少了"。
 */
public class LipSmack : GluttonCard
{
    /// <summary>跨战斗保存的累计加成（名字写进存档，改名等于清档，别随便改）。</summary>
    private static readonly SavedSpireField<LipSmack, int> Bonus = new(() => 0, "lip_smack_bonus");

    public LipSmack() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(1m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "play.Target");

        // 先把历史累计写进卡面，再结算：这样"第 N 次打出"的伤害就是 1 + 之前累计的全部饱食。
        DynamicVars.Damage.BaseValue = 1m + Bonus.Get(this);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        // 结算完再把这回合的饱食计入永久加成（都在伤害之后，避免自己吃自己）。
        Bonus.Set(this, Bonus.Get(this) + GluttonFeed.Sated(Owner));
    }

    /// <summary>升级：获得「保留」（设计稿的升级内容）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
