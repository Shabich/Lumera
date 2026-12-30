using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les sanctuaires : leur colonne de lumière, ce que les Orunes en disent et les repères sur la carte.</summary>
public sealed partial class Game
{
    private ShrineBeacons _beacons = null!;
    /// <summary>Les sanctuaires qu'on nous a indiqués (x, z).</summary>
    private readonly HashSet<(int X, int Z)> _toldShrines = [];

    private void StartShrines(List<int[]>? saved)
    {
        foreach (var s in saved ?? [])
            if (s is [var x, var z]) _toldShrines.Add((x, z));
        _beacons = new ShrineBeacons(_world.Generator);
        AddChild(_beacons);
    }

    private List<int[]>? SaveShrines() => _toldShrines.Count == 0 ? null : [.. _toldShrines.Select(s => new[] { s.X, s.Z })];

    /// <summary>Après un échange, un Orune montre sur la carte où dort son dieu.</summary>
    private void TellShrine()
    {
        if (_world.Generator.NearestShrine(_body.X, _body.Z) is not { } shrine || !_toldShrines.Add((shrine.X, shrine.Z))) return;
        double dx = shrine.X - _body.X, dz = shrine.Z - _body.Z;
        var far = (int)Math.Round(Math.Sqrt(dx * dx + dz * dz) / 50) * 50;
        var ns = Math.Abs(dz) > Math.Abs(dx) / 2 ? dz < 0 ? "nord" : "sud" : "";
        var ew = Math.Abs(dx) > Math.Abs(dz) / 2 ? dx < 0 ? "ouest" : "est" : "";
        var way = ns.Length > 0 && ew.Length > 0 ? $"{ns}-{ew}" : ns + ew;
        _hud.Announce($"L'Orune marque ta carte : Dorrun, le Dormeur de pierre, dort à {far} pas au {way}.");
    }

    /// <summary>Sur la carte : les sanctuaires indiqués, et ceux qu'on a vus soi-même.</summary>
    private IEnumerable<(double X, double Z, Color Color)> ShrineMarks()
    {
        var amber = new Color("ffd020");
        foreach (var (x, z) in _toldShrines) yield return (x, z, amber);
        foreach (var s in _beacons.Known)
            if (!_toldShrines.Contains((s.X, s.Z)) && _map.ColorAt(s.X, s.Z) != WorldMap.Unknown)
                yield return (s.X, s.Z, amber);
    }

    /// <summary>Test : « x,y,z,cap,inclinaison » par rapport au sanctuaire, cap en degrés (0 : nord, 90 : ouest).</summary>
    public void LookAtShrine(string view)
    {
        var spawn = _world.Generator.FindSpawn();
        if (_world.Generator.NearestShrine(spawn.X, spawn.Z) is not { } s) return;
        var v = view.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        (_body.X, _body.Y, _body.Z, _body.Flying) = (s.X + 0.5 + v[0], s.Ground + v[1], s.Z + 0.5 + v[2], true);
        (_yaw, _pitch) = (Mathf.DegToRad(v[3]), Mathf.DegToRad(v[4]));
        GD.Print($"Sanctuaire : {s.X}, {s.Ground}, {s.Z}");
    }

    /// <summary>
    /// Test : se place à <paramref name="distance"/> blocs au sud du sanctuaire le plus proche du départ,
    /// tourné vers lui. Une distance négative mène à l'intérieur.
    /// </summary>
    public void GoToShrine(double distance, float? pitch = null)
    {
        var spawn = _world.Generator.FindSpawn();
        if (_world.Generator.NearestShrine(spawn.X, spawn.Z) is not { } s)
        {
            GD.PushError("Aucun sanctuaire dans ce monde.");
            return;
        }
        var above = distance <= 45 ? 1.0 : distance * 0.22;
        (_body.X, _body.Y, _body.Z, _body.Flying) = (s.X + 0.5, s.Ground + above, s.Z + 0.5 + distance, true);
        // On regarde à mi-hauteur du géant ; dans la salle, droit vers le disque du dieu.
        var aim = distance > 0 ? Math.Atan2(34 - above, Math.Max(10, distance)) : 0.12;
        (_yaw, _pitch) = (0, pitch ?? (float)aim);
        GD.Print($"Sanctuaire : {s.X}, {s.Ground}, {s.Z}");
    }
}
