using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Joue les sons : effets (placés ou non), ambiance selon le lieu, cris des créatures. La musique est à part (<see cref="MusicPlayer"/>).</summary>
public sealed partial class SoundBoard : Node3D
{
    private const int Voices = 10;
    private static readonly Dictionary<Sound, AudioStreamWav> Cache = [];
    // Les échantillons sont calculés à l'avance, hors du fil d'affichage : aucune saccade.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Sound, Lazy<short[]>> Samples = new();
    private readonly AudioStreamPlayer3D[] _placed = new AudioStreamPlayer3D[Voices];
    private readonly AudioStreamPlayer _own = new() { MaxPolyphony = 4 };
    private readonly AudioStreamPlayer _steps = new();
    // Trois créatures au plus se font entendre à la fois ; une quatrième attend son tour.
    private const int Callers = 3;
    private readonly AudioStreamPlayer3D[] _calls = new AudioStreamPlayer3D[Callers];
    private readonly Dictionary<(Species, int), AudioStreamWav> _cries = [];
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Species, int), Lazy<short[]>> Cries = new();
    private readonly Dictionary<Sound, AudioStreamPlayer> _ambiences = [];
    private readonly Random _random = new();
    private int _next;

    /// <summary>De 0 à 1, réglés dans les options.</summary>
    public float Effects = 0.8f;

    public override void _Ready()
    {
        for (var i = 0; i < Voices; i++) AddChild(_placed[i] = new AudioStreamPlayer3D { UnitSize = 6, MaxDistance = 40 });
        AddChild(_own);
        AddChild(_steps);
        for (var i = 0; i < Callers; i++) AddChild(_calls[i] = new AudioStreamPlayer3D { UnitSize = 5, MaxDistance = 32 });
        Task.Run(() =>
        {
            foreach (var sound in Enum.GetValues<Sound>())
                if (sound is not (Sound.MusiqueJour or Sound.MusiqueNuit)) _ = SamplesOf(sound);
            foreach (var species in Enum.GetValues<Species>())
            for (var v = 0; v < Sounds.CallVariants; v++) _ = CryOf(species, v);
        });
        foreach (var sound in new[] { Sound.AmbianceJour, Sound.AmbianceNuit, Sound.AmbianceGrotte, Sound.AmbianceJungle, Sound.AmbianceCanyon, Sound.AmbiancePluie, Sound.AmbiancePics, Sound.AmbianceLacs, Sound.AmbianceForge })
        {
            var player = new AudioStreamPlayer { VolumeDb = -80 };
            AddChild(player);
            _ambiences[sound] = player;
        }
    }

    private static short[] SamplesOf(Sound sound) =>
        Samples.GetOrAdd(sound, s => new Lazy<short[]>(() => Sounds.Make(s))).Value;

    private static short[] CryOf(Species species, int variant) =>
        Cries.GetOrAdd((species, variant), k => new Lazy<short[]>(() => Sounds.Call(k.Item1, k.Item2))).Value;

    /// <summary>Le cri d'une créature, à sa place. Rien si trop de voix parlent déjà.</summary>
    public void Call(Species species, int variant, Vector3 at, float pitch)
    {
        var player = _calls.FirstOrDefault(p => !p.Playing);
        if (player is null || Effects <= 0) return;
        if (!_cries.TryGetValue((species, variant), out var stream))
        {
            var samples = CryOf(species, variant);
            var bytes = new byte[samples.Length * 2];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            _cries[(species, variant)] = stream = new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Sounds.Rate };
        }
        player.Stream = stream;
        player.Position = at;
        player.VolumeDb = Mathf.LinearToDb(Effects * 0.8f);
        player.PitchScale = pitch;
        player.Play();
    }

    private static AudioStreamWav Stream(Sound sound)
    {
        if (Cache.TryGetValue(sound, out var ready)) return ready;
        var samples = SamplesOf(sound);
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        var stream = new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Sounds.Rate };
        if (Sounds.Loops(sound)) (stream.LoopMode, stream.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, samples.Length);
        return Cache[sound] = stream;
    }

    private float Pitch() => 0.92f + _random.NextSingle() * 0.16f;

    /// <summary>Un son du joueur lui-même.</summary>
    public void Play(Sound sound)
    {
        _own.Stream = Stream(sound);
        _own.VolumeDb = Mathf.LinearToDb(Effects);
        _own.Play();
    }

    public void Step(Sound sound)
    {
        _steps.Stream = Stream(sound);
        _steps.VolumeDb = Mathf.LinearToDb(Effects * 0.7f);
        _steps.PitchScale = Pitch();
        _steps.Play();
    }

    /// <summary>Un son venu d'un endroit du monde.</summary>
    public void PlayAt(Sound sound, Vector3 at, float pitch = 0)
    {
        var player = _placed[_next = (_next + 1) % Voices];
        player.Stream = Stream(sound);
        player.Position = at;
        player.VolumeDb = Mathf.LinearToDb(Effects);
        player.PitchScale = pitch > 0 ? pitch : Pitch();
        player.Play();
    }

    /// <summary>Fond enchaîné vers l'ambiance du lieu.</summary>
    public void Update(double delta, Sound ambience)
    {
        foreach (var (sound, player) in _ambiences)
        {
            var wanted = sound == ambience ? Effects * 0.6f : 0;
            var volume = Mathf.MoveToward(Mathf.DbToLinear(player.VolumeDb), wanted, (float)delta * 0.4f);
            player.VolumeDb = Mathf.LinearToDb(Math.Max(volume, 0.0001f));
            if (volume > 0.001f && !player.Playing)
            {
                player.Stream ??= Stream(sound);
                player.Play();
            }
            else if (volume <= 0.001f && player.Playing) player.Stop();
        }
    }
}
