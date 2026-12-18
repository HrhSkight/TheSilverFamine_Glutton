using Godot;

namespace Glutton.Vfx;

/// <summary>
/// 选人界面宽幅立绘的轻量动态效果（v0.5.8.0）。
/// 在不引入 Spine 骨骼的前提下，用极缓慢的呼吸缩放和轻微漂浮让静态立绘有生命感；
/// 属于临时动态方案，真正的骨骼/立绘动画仍需 Spine 资源。
/// </summary>
internal sealed partial class CharacterSelectBackgroundAnim : TextureRect
{
    private const float BaseScale = 1.03f;
    private const float ScaleAmplitude = 0.012f;
    private const float ScaleSpeed = 0.8f;
    private const float DriftX = 5f;
    private const float DriftY = 3f;
    private const float DriftSpeedX = 0.37f;
    private const float DriftSpeedY = 0.53f;

    private float _time;

    public override void _Ready()
    {
        SetProcess(true);
        Resized += UpdatePivot;
        UpdatePivot();
    }

    private void UpdatePivot()
    {
        PivotOffset = Size / 2f;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        UpdatePivot();

        float scale = BaseScale + ScaleAmplitude * Mathf.Sin(_time * ScaleSpeed);
        Scale = new Vector2(scale, scale);
        Position = new Vector2(
            Mathf.Sin(_time * DriftSpeedX) * DriftX,
            Mathf.Sin(_time * DriftSpeedY) * DriftY);
    }
}
