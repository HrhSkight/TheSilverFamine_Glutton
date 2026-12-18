using System;
using Glutton.Vfx;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace Glutton.Patches;

/**
 * 选人界面立绘（v0.5.7.3 临时静态方案，v0.5.8.0 起叠加轻量动态效果）。
 *
 * 原版选人背景是场景（CharacterSelectBg）里带 SpineSprite 的 2560×1200 舞台，
 * PckPacker 不支持打包 .tscn，所以保留 BaseLib 的占位场景，在 SelectCharacter 之后
 * 再把 AnimatedBg 里刚载入的占位背景替换成一张本 mod 的 TextureRect
 * （CharacterSelectBackgroundAnim：极缓慢的呼吸缩放 + 轻微漂浮）。
 * 只处理本角色且未锁定时；其它角色、锁定状态仍走原版背景。
 */
[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
internal static class CharacterSelectBackgroundPatch
{
    private const string BgResPath = "res://Glutton/images/ui/char_select/char_select_bg_glutton.png";

    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
    {
        try
        {
            if (charSelectButton.IsLocked || charSelectButton.Character is not Glutton.Character.Glutton)
            {
                return;
            }

            Control? bgContainer = __instance.GetNodeOrNull<Control>("AnimatedBg");
            if (bgContainer == null)
            {
                return;
            }

            // 移除 SelectCharacter 刚添加的占位背景（原版或 BaseLib 默认）。
            foreach (Node child in bgContainer.GetChildren())
            {
                bgContainer.RemoveChildSafely(child);
                child.QueueFreeSafely();
            }

            Texture2D? texture = ResourceLoader.Load<Texture2D>(BgResPath, null, ResourceLoader.CacheMode.Reuse);
            if (texture == null)
            {
                MainFile.Logger.Warn($"[Glutton] 选人背景缺失：{BgResPath}");
                return;
            }

            var rect = new CharacterSelectBackgroundAnim
            {
                Name = "GluttonSelectBg",
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                GrowHorizontal = Control.GrowDirection.Both,
                GrowVertical = Control.GrowDirection.Both,
            };
            rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            bgContainer.AddChildSafely(rect);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn("[Glutton] CharacterSelectBackgroundPatch failed: " + e.Message);
        }
    }
}
