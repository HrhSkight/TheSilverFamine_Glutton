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

    public override Color ShaderColor => new("c8a24a");

    public override Color DeckEntryCardColor => new("c8a24a");

    public override Color EnergyOutlineColor => new("c8a24a");

    /// <summary>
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
