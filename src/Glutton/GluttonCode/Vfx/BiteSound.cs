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

    private static AudioStreamWav? _whoosh;
    private static bool _whooshLoaded;

    private static AudioStreamWav? _gulp;
    private static bool _gulpLoaded;

    /// <summary>
    /// 在指定节点下挂一个一次性播放器并播放咬合声。
    /// 音高默认随机 ±6%（避免连吞时完全一样），再用 <paramref name="pitchScale"/> 做轻咬/巨咬的区分。
    /// </summary>
    public static void Play(Node parent, float pitchScale = 1f, float volumeDb = -2f)
    {
        var stream = GetStream();
        PlayStream(parent, stream, volumeDb, (0.94f + (float)GD.RandRange(0.0, 0.12)) * pitchScale);
    }

    /// <summary>吸入气流声：程序合成的噪声白噪包络（不依赖任何额外资源）。</summary>
    public static void PlayWhoosh(Node parent)
    {
        PlayStream(parent, GetWhoosh(), -9f, 1f);
    }

    /// <summary>吞咽声：程序合成的低频下扫 + 噪声瞬态。</summary>
    public static void PlayGulp(Node parent)
    {
        PlayStream(parent, GetGulp(), -5f, 1f);
    }

    private static void PlayStream(Node parent, AudioStreamWav? stream, float volumeDb, float pitchScale)
    {
        try
        {
            if (stream == null || !GodotObject.IsInstanceValid(parent))
            {
                return;
            }

            var player = new AudioStreamPlayer
            {
                Stream = stream,
                Bus = new StringName("SFX"),
                VolumeDb = volumeDb,
                PitchScale = pitchScale,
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
            GD.PrintErr($"[Glutton] 吞食音效播放失败: {e.Message}");
        }
    }

    /// <summary>吸入气流：低通的噪声，包络先涨后收，配合牙齿逼近。</summary>
    private static AudioStreamWav? GetWhoosh()
    {
        if (_whooshLoaded)
        {
            return _whoosh;
        }

        _whooshLoaded = true;
        try
        {
            const int sampleRate = 22050;
            const float duration = 0.30f;
            var n = (int)(duration * sampleRate);
            var samples = new short[n];
            var rng = new Random(1337);
            var lp = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                // 前 88% 膨胀上升，最后 12% 快速收尾，避免接轻咬时爆音。
                var env = Mathf.Pow(t, 2.2f);
                if (t > 0.88f)
                {
                    env *= 1f - (t - 0.88f) / 0.12f;
                }

                var white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.16f;
                samples[i] = (short)(Mathf.Clamp(lp * env * 0.55f, -1f, 1f) * 32767f);
            }

            _whoosh = ToWav16(samples, sampleRate);
        }
        catch (Exception e)
        {
            GD.PrintErr($"[Glutton] 吸入音效生成失败: {e.Message}");
            _whoosh = null;
        }

        return _whoosh;
    }

    /// <summary>吞咽：150Hz → 55Hz 的低频下扫，叠一点噪声瞬态。</summary>
    private static AudioStreamWav? GetGulp()
    {
        if (_gulpLoaded)
        {
            return _gulp;
        }

        _gulpLoaded = true;
        try
        {
            const int sampleRate = 22050;
            const float duration = 0.24f;
            var n = (int)(duration * sampleRate);
            var samples = new short[n];
            var rng = new Random(4242);
            var phase = 0.0;
            var lp = 0f;
            for (var i = 0; i < n; i++)
            {
                var tt = i / (float)sampleRate;
                var t = i / (float)n;
                var freq = Mathf.Lerp(150f, 55f, Mathf.Pow(t, 0.7f));
                phase += 2.0 * Math.PI * freq / sampleRate;
                var env = Mathf.Exp(-tt * 9f) * Mathf.Min(1f, tt * 60f);
                var tone = (float)Math.Sin(phase) * env * 0.6f;
                var white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.05f;
                var noise = lp * Mathf.Exp(-tt * 30f) * 0.5f;
                samples[i] = (short)(Mathf.Clamp(tone + noise, -1f, 1f) * 32767f * 0.9f);
            }

            _gulp = ToWav16(samples, sampleRate);
        }
        catch (Exception e)
        {
            GD.PrintErr($"[Glutton] 吞咽音效生成失败: {e.Message}");
            _gulp = null;
        }

        return _gulp;
    }

    private static AudioStreamWav ToWav16(short[] samples, int sampleRate)
    {
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return new AudioStreamWav
        {
            Data = bytes,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = false,
        };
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
