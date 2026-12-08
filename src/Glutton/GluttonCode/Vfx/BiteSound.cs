using System;
using System.IO;
using Godot;

namespace Glutton.Vfx;

/// <summary>
/// 咬合音效（草案 2「清脆」）：wav 以**嵌入资源**随 DLL 分发，
/// 运行时用 <see cref="AudioStreamWav"/> 直接喂原始 PCM —— 不经过 Godot 的
/// .import/.godot/imported 导入管线（mod 的 pck 是纯文本打包，塞不进 oggvorbisstr）。
/// </summary>
internal static class BiteSound
{
    private const string ResourceName = "Glutton.bite_crunch.wav";

    private static AudioStreamWav? _stream;
    private static bool _loaded;

    /// <summary>在指定节点下挂一个一次性播放器并播放（音高随机 ±6%，避免连吞时完全一样）。</summary>
    public static void Play(Node parent)
    {
        try
        {
            var stream = GetStream();
            if (stream == null || !GodotObject.IsInstanceValid(parent))
            {
                return;
            }

            var player = new AudioStreamPlayer
            {
                Stream = stream,
                Bus = new StringName("SFX"),
                VolumeDb = -2f,
                PitchScale = 0.94f + (float)GD.RandRange(0.0, 0.12),
            };

            parent.AddChild(player);
            player.Finished += () =>
            {
                if (GodotObject.IsInstanceValid(player))
                {
                    player.QueueFree();
                }
            };
            player.Play();
        }
        catch (Exception e)
        {
            // 音效失败绝不能影响演出。
            GD.PrintErr($"[Glutton] 咬合音效播放失败: {e.Message}");
        }
    }

    /// <summary>解析一次即可，之后复用同一个 AudioStreamWav。</summary>
    private static AudioStreamWav? GetStream()
    {
        if (_loaded)
        {
            return _stream;
        }

        _loaded = true;

        try
        {
            using var raw = typeof(BiteSound).Assembly.GetManifestResourceStream(ResourceName);
            if (raw == null)
            {
                GD.PrintErr($"[Glutton] 找不到嵌入音效资源 {ResourceName}");
                return null;
            }

            using var ms = new MemoryStream();
            raw.CopyTo(ms);
            _stream = ParseWav(ms.ToArray());
        }
        catch (Exception e)
        {
            GD.PrintErr($"[Glutton] 咬合音效解析失败: {e.Message}");
            _stream = null;
        }

        return _stream;
    }

    /// <summary>最小 WAV 解析：只认 PCM 16bit（我们自己的资源就是这个格式）。</summary>
    private static AudioStreamWav? ParseWav(byte[] bytes)
    {
        if (bytes.Length < 44 || bytes[0] != (byte)'R' || bytes[1] != (byte)'I' || bytes[2] != (byte)'F' || bytes[3] != (byte)'F')
        {
            return null;
        }

        var pos = 12;
        var channels = 1;
        var sampleRate = 44100;
        var bitsPerSample = 16;
        var dataOffset = -1;
        var dataLength = 0;

        while (pos + 8 <= bytes.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
            var size = BitConverter.ToInt32(bytes, pos + 4);
            var body = pos + 8;

            if (id == "fmt " && body + 16 <= bytes.Length)
            {
                channels = BitConverter.ToInt16(bytes, body + 2);
                sampleRate = BitConverter.ToInt32(bytes, body + 4);
                bitsPerSample = BitConverter.ToInt16(bytes, body + 14);
            }
            else if (id == "data")
            {
                dataOffset = body;
                dataLength = Math.Min(size, bytes.Length - body);
            }

            if (size <= 0)
            {
                break;
            }

            pos = body + size + (size % 2);
        }

        if (dataOffset < 0 || dataLength <= 0)
        {
            return null;
        }

        var pcm = new byte[dataLength];
        Array.Copy(bytes, dataOffset, pcm, 0, dataLength);

        return new AudioStreamWav
        {
            Data = pcm,
            Format = bitsPerSample == 8 ? AudioStreamWav.FormatEnum.Format8Bits : AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = channels >= 2,
        };
    }
}
