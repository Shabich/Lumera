using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les cris des créatures frappées (à part des autres sons).</summary>
public sealed partial class SoundBoard
{
    private static readonly Dictionary<(HurtFamily, bool), AudioStreamWav> HurtCries = [];

    public void Cry(HurtFamily family, bool death, Vector3 at, float pitch)
    {
        if (!HurtCries.TryGetValue((family, death), out var stream))
        {
            var samples = Sounds.Cry(family, death);
            var bytes = new byte[samples.Length * 2];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            HurtCries[(family, death)] = stream = new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Sounds.Rate };
        }
        var player = _placed[_next = (_next + 1) % Voices];
        player.Stream = stream;
        player.Position = at;
        player.VolumeDb = Mathf.LinearToDb(Effects);
        player.PitchScale = pitch;
        player.Play();
    }
}
