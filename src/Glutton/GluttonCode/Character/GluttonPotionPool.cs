using BaseLib.Abstracts;

namespace Glutton.Character;

/// <summary>贪食的药水池（空实现，内容由 BaseLib 从程序集自动收集）。</summary>
public class GluttonPotionPool : CustomPotionPoolModel
{
    // 药水也会用到 {Energy:energyIcons()}：BaseLib 会按池的 EnergyColorName 查找
    // ICustomEnergyIconPool 的图标路径；不覆写时拼出的原版路径不存在，能量图标会丢失。
    public override string BigEnergyIconPath =>
        "res://Glutton/images/ui/combat/glutton_energy_icon.png";

    public override string TextEnergyIconPath =>
        "res://Glutton/images/ui/combat/glutton_text_energy_icon.png";
}
