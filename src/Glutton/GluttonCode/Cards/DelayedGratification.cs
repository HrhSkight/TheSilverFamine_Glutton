/**
 * 延迟满足 —— 设计稿 v5：1 费罕见**能力**，你每回合抽到的第六张牌将会获得「保留」；升级：保留。
 *
 * 实现要点：
 * 1. 计数必须在**抽牌之前**归零：用 `BeforeHandDraw` 重置，`AfterCardDrawn` 累加。
 *    注意 `AfterCardDrawn` 的 `fromHandDraw` 参数也能识别"回合开始的初始抽牌"，
 *    但设计稿说的是"抽到的第六张"，不区分来源，所以不做过滤（初始 5 张 + 第 6 张正好触发）。
 * 2. 只给**第六张那一张**保留：`CardCmd.ApplySingleTurnRetain(card)`（原版"本回合保留"的唯一入口）。
 * 3. 一回合只触发一次：`_triggered` 标记，第 7 张往后不再给，避免抽牌流一回合满手保留。
 *    保留效果不随层数叠加（每回合仍只给第 6 张）；
 * 4. 升级是给**能力牌自己**加「保留」（设计稿升级列写的就是"保留"），不是让你保留更多牌。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>延迟满足：每回合的第六张抽牌自带保留。</summary>
public class DelayedGratification : GluttonCard
{
    public DelayedGratification() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 每打出一张叠加 1 层：层数 = 每回合首次抽到佳肴的额外抽牌数；保留效果仍只触发一次。
        await PowerCmd.Apply<DelayedGratificationPower>(ctx, Owner.Creature, 1m, Owner.Creature, this);
    }

    /// <summary>升级：这张牌自己获得「保留」（设计稿升级列）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
