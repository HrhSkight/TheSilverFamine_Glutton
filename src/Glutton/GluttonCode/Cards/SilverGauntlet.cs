using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 银质手铠（v5 新增）：1 费稀有技能，获得 2 层覆甲；若这是你这回合打出的第 N 张银质卡
 * （N = 这张卡给的覆甲数），把「覆甲数」永久 +1。带消耗，升级 0 费。
 *
 * 实现要点：
 *   1) 成长值存 `[SavedProperty] PlatingAmount`，并同步回 `DeckVersion`
 *      —— 和「唇齿留香」同一套写法：战斗中的牌是克隆，不写回牌组副本就不会跨战斗保留。
 *   2) 设计稿要求卡面「动态显示 N」而不是写死数字，所以用 `{Threshold:diff()}`，
 *      并在每次设置成长值时同步 `DynamicVars["Threshold"]`。
 *   3) 判定「第 N 张」用 `GluttonFeed.SilverPlayedThisTurn`：本牌的记录在 OnPlay 之前已写入战斗历史，
 *      所以 OnPlay 里读到的计数已经包含自己。用 `==` 而不是 `>=`，这样只有"正好第 N 张"才成长，
 *      否则打出第 5、第 6 张都会继续涨。
 */
public class SilverGauntlet : GluttonCard
{
    private int _platingAmount = 2;

    public SilverGauntlet() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>这张卡给的覆甲层数（会永久成长，跨战斗保留）。</summary>
    [SavedProperty]
    public int PlatingAmount
    {
        get => _platingAmount;
        set
        {
            AssertMutable();
            _platingAmount = value;
            DynamicVars["Threshold"].BaseValue = value;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Threshold", 2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int plating = PlatingAmount;

        await PowerCmd.Apply<PlatingPower>(ctx, Owner.Creature, plating, Owner.Creature, this);

        // 本回合打出的银质卡张数（含自己）。
        if (GluttonFeed.SilverPlayedThisTurn(Owner) != plating) return;

        int grown = plating + 1;
        PlatingAmount = grown;
        (DeckVersion as SilverGauntlet)?.SetPlating(grown);

        // v0.9.2 反馈 9：永久成长要给玩家一个看得见的提示，否则只有卡面数字悄悄变。
        GluttonVfx.PlayUpgradeShine(this);
    }

    /// <summary>给牌组副本同步成长值（不经过 setter 的 AssertMutable，牌组副本在战斗中是只读的）。</summary>
    private void SetPlating(int value)
    {
        _platingAmount = value;
        DynamicVars["Threshold"].BaseValue = value;
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    /// <summary>金边（条件已满足）：再打一张正好凑满 N 张。</summary>
    protected override bool ShouldGlowGoldInternal => SilverPlayedThisTurn + 1 == DynamicVars["Threshold"].IntValue;

    /// <summary>
    /// 反馈 0.5.5.3 #2：卡面最下方动态显示「本回合已打出 N 张银质卡牌」。
    /// 计数从战斗历史派生（含正在结算的这张），由 GetDescriptionForPile 每次刷新时注入。
    /// </summary>
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("SilverPlayed", SilverPlayedThisTurn);
    }
}
