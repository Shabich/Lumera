using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// La musique de fond, au menu comme en jeu : les morceaux sont calculés sur un autre fil,
/// puis joués avec des fondus. Deux lecteurs : l'un s'efface pendant que l'autre monte.
/// </summary>
public sealed partial class MusicPlayer : Node
{
    private readonly record struct Voice(AudioStreamPlayer Player)
    {
        public float Level { get; init; }
        public float Target { get; init; }
        public float Speed { get; init; }
    }

    private readonly MusicDirector _director = new(new Random());
    private readonly Dictionary<Song, Task<AudioStreamWav>> _songs = [];
    private readonly Voice[] _voices = new Voice[2];
    private int _active;

    /// <summary>De 0 à 1, réglé dans les options.</summary>
    public required Func<float> Volume { get; init; }
    public required Func<Mood> Mood { get; init; }
    /// <summary>Écrit dans la console ce qui se prépare et se joue (essais).</summary>
    public bool Trace { get; init; }

    public override void _Ready()
    {
        for (var i = 0; i < _voices.Length; i++)
        {
            var player = new AudioStreamPlayer();
            AddChild(player);
            _voices[i] = new Voice(player);
        }
    }

    private void Prepare(Song song)
    {
        if (_songs.ContainsKey(song)) return;
        var trace = Trace;
        _songs[song] = Task.Run(() =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var bytes = Synth.Render(song.Mood, song.Index).Bytes();
            if (trace) GD.Print($"RESULTAT musique calculée {song.Mood} {song.Index} en {clock.ElapsedMilliseconds} ms");
            // Le son de Godot se prépare aussi ici : copier dix mégaoctets figerait une image.
            return new AudioStreamWav
            {
                Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Sounds.Rate, Stereo = true,
            };
        });
    }

    public override void _Process(double delta)
    {
        var volume = Volume();
        // Musique coupée : rien n'est calculé.
        if (volume <= 0)
        {
            foreach (var voice in _voices) voice.Player.VolumeDb = -80;
            return;
        }

        var playing = _voices[_active].Player.Playing;
        var cue = _director.Update(delta, Mood(), playing, s => _songs.TryGetValue(s, out var t) && t.IsCompletedSuccessfully);
        if (cue is { } order) Apply(order);
        Prepare(_director.Next);
        Prepare(_director.Alarm);
        // On ne garde en mémoire que ce qui va servir.
        foreach (var old in _songs.Keys.Where(s => s != _director.Next && s != _director.Alarm && _songs[s].IsCompleted).ToArray())
            _songs.Remove(old);

        for (var i = 0; i < _voices.Length; i++)
        {
            var voice = _voices[i];
            if (!voice.Player.Playing) continue;
            voice = voice with { Level = Mathf.MoveToward(voice.Level, voice.Target, voice.Speed * (float)delta) };
            voice.Player.VolumeDb = Mathf.LinearToDb(Math.Max(voice.Level * volume, 0.0001f));
            if (voice.Level <= 0 && voice.Target <= 0) voice.Player.Stop();
            _voices[i] = voice;
        }
    }

    private void Apply(Cue cue)
    {
        var fade = (float)Math.Max(0.05, cue.Fade);
        _voices[_active] = _voices[_active] with { Target = 0, Speed = 1 / fade };
        if (cue.Play is not { } song) return;
        _active = 1 - _active;
        var player = _voices[_active].Player;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        player.Stream = _songs[song].Result;
        player.VolumeDb = -80;
        player.Play();
        _voices[_active] = new Voice(player) { Level = 0, Target = 1, Speed = 1 / fade };
        if (Trace) GD.Print($"RESULTAT musique joue {song.Mood} {song.Index} « {Scores.Get(song.Mood, song.Index).Title} » (mise en lecteur : {clock.Elapsed.TotalMilliseconds:F1} ms)");
    }
}
