using BaseLib.Abstracts;
using Godot;

namespace Glutton.Character;

/// <summary>
/// 贪食的卡池。Title 必须返回角色 id（"Glutton"）：BaseLib 用它在存档/奖励里归属卡池。
/// </summary>
public class GluttonCardPool : CustomCardPoolModel
{
    public override string Title => Glutton.CharacterId;

    public override string CardFrameMaterialPath => "card_frame_red";

    public override Color ShaderColor => new("41305C");

    public override Color DeckEntryCardColor => new("8E6BC8");

    public override Color EnergyOutlineColor => new("2E1F45");

    /// <summary>
    /// 主题：紫黑（卡框/描边）+ 银白（光效/能量球）。ShaderColor 经 BaseLib 的 HSV 着色器染色，
    /// 值太亮会发灰、太暗会吃掉框上的纹样，41305C 是在两者之间取的位置。
    /// 能量图标。BaseLib 的 EnergyColorName 会拼成 "Category∴Entry" 形式，
    /// 若这里不提供路径就会去原版 atlas 里找 energy_&lt;prefix&gt;.tres（必然不存在），
    /// 所以两张图必须由 mod 自己提供（占位图，128×128 / 64×64）。
    /// </summary>
    public override string BigEnergyIconPath =>
        "res://Glutton/images/ui/combat/glutton_energy_icon.png";

    public override string TextEnergyIconPath =>
        "res://Glutton/images/ui/combat/glutton_text_energy_icon.png";

    public override bool IsColorless => false;
}
