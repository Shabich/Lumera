using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>La résonance dans le monde : les battements, les accords au clic, le souffle et les clochettes.</summary>
public sealed partial class Game
{
    private double _sinceEcho;

    /// <summary>Test : tous les appareils devant soi, endormis à gauche de l'allée, éveillés derrière, et un pont.</summary>
    public void TestEchos()
    {
        var at = new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y), (int)Math.Floor(_body.Z) - 10);
        void Set(int dx, int dy, int dz, Block b)
        {
            _world.SetBlock(at.Offset(dx, dy, dz), b);
            _view.Refresh(at.Offset(dx, dy, dz));
        }
        for (var dx = -7; dx <= 7; dx++)
        for (var dz = -8; dz <= 4; dz++)
        {
            Set(dx, -1, dz, Block.Planches);
            for (var dy = 0; dy <= 4; dy++) Set(dx, dy, dz, Block.Air);
        }
        var kinds = Enum.GetValues<Echo>();
        for (var i = 0; i < (int)Echo.Pont; i++)
        {
            Set(-4 + i, 0, 2, Resonance.Of(kinds[i], i % 3, mode: kinds[i] == Echo.Tisseur ? 1 : 0));
            Set(-4 + i, 0, -1, Resonance.Of(kinds[i], i % 3, true, kinds[i] == Echo.Tisseur ? 1 : 0));
        }
        for (var color = 0; color < 3; color++)
        for (var dz = -7; dz <= -3; dz++)
            Set(-3 + color * 3, 0, dz, Resonance.Of(Echo.Pont, color));
        // Des portes de quatre pays, une sur deux entrouverte, et une échelle contre son mur.
        for (var i = 0; i < 4; i++)
        {
            var door = Kit.Find(i * 2, "Porte").First;
            if (i % 2 == 1) door = Kit.SwingOf(door, 0)!.Open;
            Set(-5 + i * 2, 0, 4, door);
            Set(-5 + i * 2, 1, 4, (Block)((int)door + 4));
        }
        var wall = Kit.Find(0, "Pierre polie").First;
        var ladder = Kit.Find(0, "Échelle").First;
        for (var dy = 0; dy <= 2; dy++)
        {
            Set(4, dy, 3, wall);
            Set(4, dy, 4, ladder);
        }
    }

    /// <summary>Cinq battements par seconde. Chez un invité, c'est l'hôte qui fait chanter.</summary>
    private void Resonate(double delta)
    {
        _sinceEcho += delta;
        if (_sinceEcho < 0.2 || Session is ClientSession || Paused && Session is null) return;
        _sinceEcho = 0;
        var night = Math.Sin((Time - 0.25) * Math.Tau) < -0.1;
        var players = new System.Collections.Generic.List<(double, double, double)> { (_body.X, _body.Y, _body.Z) };
        if (Session is not null)
            players.AddRange(Session.Others.Values.Select(o => ((double)o.X, (double)o.Y, (double)o.Z)));
        // La mousse sent aussi le poids des bêtes.
        var bodies = players.Concat(_wildlife.All.Select(c => ((double)c.X, (double)c.Y, (double)c.Z))).ToList();
        foreach (var change in Resonance.Tick(_world, players, bodies, night))
        {
            _view.Refresh(change.At);
            (Session as HostSession)?.Grown(change.At);
            if (Resonance.Is(change.Now) || Resonance.Is(change.Was))
            {
                // Un réveil s'entend ; un réglage qui change sous la main ne tinte pas deux fois.
                if (Resonance.Is(change.Was) && Resonance.Is(change.Now) && !Resonance.Read(change.Was).On) HearChime(change.At);
                UpdateMap(change.At.Chunk);
                continue;
            }
            // Une porte ou un volet ouvert par une oreille : on le voit bouger.
            if (Rules.IsDoor(change.Now)) SwingDoor(change.At);
            else if (Kit.SwingOf(change.Was, 0) is { } swing) SwingPanels(change.At, swing);
            _sounds.PlayAt(Sound.Poser, new Vector3(change.At.X + 0.5f, change.At.Y + 0.5f, change.At.Z + 0.5f));
        }
    }

    /// <summary>Une clochette éveillée donne sa note : la hauteur choisit le degré, la couleur l'octave.</summary>
    private void HearChime(BlockPos p)
    {
        if (_world.Peek(p) is not { } block || !Resonance.Is(block) || Resonance.Read(block) is not (Echo.Clochette, var color, true, _)) return;
        // Gamme de cinq notes : quel que soit l'ordre, la mélodie sonne juste.
        ReadOnlySpan<int> steps = [0, 2, 4, 7, 9];
        var semitones = steps[p.Y % steps.Length] + (color - 1) * 12;
        _sounds.PlayAt(Sound.Clochette, new Vector3(p.X + 0.5f, p.Y + 0.5f, p.Z + 0.5f), MathF.Pow(2, semitones / 12f));
    }

    /// <summary>Clic droit sur un appareil. Faux si le geste ne le concerne pas (on pose alors un bloc contre lui).</summary>
    private bool Tune(BlockPos p, Block block)
    {
        if (Resonance.Read(block).Kind == Echo.Pont) return false;
        Block? next = Held == Items.Diapason ? Resonance.Retune(block) : Resonance.Touched(block);
        // Les appareils sans geste propre changent de couleur à main nue.
        if (next is null && Held == 0) next = Resonance.Retune(block);
        if (next is not { } wanted || !Edit(p, wanted)) return false;
        if (Held == Items.Diapason) WearHeld();
        var (_, color, on, mode) = Resonance.Read(wanted);
        var kind = Resonance.Read(wanted).Kind;
        _hud.Announce(Resonance.Retune(block) == wanted ? $"Accord : {Resonance.ColorNames[color]}."
            : kind == Echo.Relais ? mode == 1 ? "Le relais inverse : il chante quand il n'entend rien." : "Le relais répète ce qu'il entend."
            : on ? "Le bourgeon s'ouvre et chante." : "Le bourgeon se referme.");
        _sounds.PlayAt(Sound.Clochette, new Vector3(p.X + 0.5f, p.Y + 0.5f, p.Z + 0.5f), 1.2f + color * 0.3f);
        return true;
    }

    /// <summary>Le souffle d'une vasque éveillée porte le joueur.</summary>
    private void Breathe()
    {
        if (_body.Mount is null && !_body.Flying && Resonance.Lifts(_world.Peek, _body.X, _body.Y, _body.Z))
            _body.VelocityY = Pressed(Act.Descend) ? -2 : 6;
    }
}
