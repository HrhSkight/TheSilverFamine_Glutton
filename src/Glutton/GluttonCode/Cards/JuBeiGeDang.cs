/**
 * 举杯格挡 —— 设计稿 v5：0 费普通技能，获得 10 点格挡；每次打出使这张牌的格挡数减少 4。
 * 升级：初始 14 点格挡。
 *
 * 实现要点：
 * 1. 这是"牌自己记着数值"的牌，写法同原版「巨镰」（`TheScythe`）与本模组「唇齿留香」：
 *    `[SavedProperty]` 存当前格挡数，setter 里同步 `DynamicVars.Block.BaseValue`，
 *    这样卡面数字、提示、结算三处永远同一个值。
 * 2. **战斗中的牌是克隆**，只改克隆不会跨战斗保留 —— 所以每次结算后还要回写
 *    `DeckVersion`（`CardModel.cs:1010`），这才是"这张牌永久变弱"的落点。
 * 3. 减到 0 就停（`Math.Max(0, ...)`）：不然会出现负格挡反向吸血。
 * 4. 升级是"初始 14"，不是"每次 +4"：`OnUpgrade` 直接把当前值加 4，之后再被递减，
 *    行为与设计稿的"升级后从 14 开始掉"一致。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>举杯格挡：一次性杯子，越用越薄。</summary>
public class JuBeiGeDang : GluttonCard
{
    private const int BaseBlock = 10;
    private const int DecayPerPlay = 4;

    private int _blockValue = BaseBlock;

    public JuBeiGeDang() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>这张牌当前的格挡值：跨战斗保留，每次打出后减 4。</summary>
    [SavedProperty]
    public int BlockValue
    {
        get => _blockValue;
        set
        {
            AssertMutable();
            _blockValue = Math.Max(0, value);
            DynamicVars.Block.BaseValue = _blockValue;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(_blockValue, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, BlockValue, ValueProp.Move, play);

        BlockValue -= DecayPerPlay;
        if (DeckVersion is JuBeiGeDang deckCopy)
        {
            deckCopy.BlockValue -= DecayPerPlay;
        }
    }

    /// <summary>升级：初始格挡 10 → 14（设计稿升级列）。</summary>
    protected override void OnUpgrade() => BlockValue += 4;
}
