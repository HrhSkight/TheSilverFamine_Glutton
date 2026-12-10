/**
 * SilverPlating（镀银）—— 设计稿 R36：1 费攻击，8 伤害，本回合该敌人受到的银质牌伤害 +50%。
 * 升级：10 伤害、+75%。
 *
 * 实现思路：
 * 1. 先结算一次单体伤害（Damage 变量），命中 CardPlay 指向的目标。
 * 2. 再给该目标挂 SilverPlatingPower，层数就是百分比（PerSilver 变量：50 / 75）。
 * 3. Power 自己负责"本回合"的过期与伤害放大，卡牌不重复实现。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>镀银：单体伤害 + 让目标本回合多吃银质牌伤害。</summary>
public class SilverPlating : GluttonCard
{
    public SilverPlating() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    /// <summary>银质牌标记，供「镀银」之外的银质联动识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>Damage = 基础伤害；SilverBonus = 挂上去的百分比（50 / 升级 75）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, ValueProp.Move),
        new IntVar("SilverBonus", 50),
        new IntVar("Turns", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 记录一张银质牌打出（供银质斩击/银弹倾泻的成长读取）。

        // 第一步：结算单体伤害。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第二步：给被打到的目标挂增伤标记。
        Creature? victim = play.Target;
        if (victim != null)
        {
            await PowerCmd.Apply<SilverPlatingPower>(ctx, victim,
                DynamicVars["SilverBonus"].IntValue, Owner.Creature, this);

            // v0.5.4.3 反馈 25：本回合 + 接下来 Turns 个回合。
            if (victim.GetPower<SilverPlatingPower>() is { } plating)
            {
                plating.RemainingTurns = 1 + DynamicVars["Turns"].IntValue;
            }
        }
    }

    /// <summary>升级：伤害 8 → 10，百分比 50 → 75（设计稿值）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["SilverBonus"].UpgradeValueBy(25m);
        DynamicVars["Turns"].UpgradeValueBy(1m);
    }
}
