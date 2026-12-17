using BaseLib.Abstracts;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/**
 * 「就坐」的临时敏捷：继承原版 TemporaryDexterityPower，按约定
 *   - InternallyAppliedPower 自动给 DexterityPower；
 *   - 该方回合结束时自动反向扣回；
 *   - 原版的 Title/Description 会回落到 OriginModel（卡牌）的标题，这里改写成本地化键，
 *     让状态栏直接显示「临时敏捷」，卡面也就省掉「（本回合）」这类括号补充。
 */
public class SitDownDexterityPower : TemporaryDexterityPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<SitDown>();

    public string? CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/sit_down_dexterity_power.png";

    public string? CustomBigIconPath => $"{MainFile.ResPath}/images/powers/big/sit_down_dexterity_power.png";

    public override LocString Title => new LocString("powers", "GLUTTON-SIT_DOWN_DEXTERITY_POWER.title");

    public override LocString Description =>
        new LocString("powers", "GLUTTON-SIT_DOWN_DEXTERITY_POWER.description");
}
