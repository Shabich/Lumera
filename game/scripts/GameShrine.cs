using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les sanctuaires : leur colonne de lumière, ce que les peuples en disent et les repères sur la carte.</summary>
public sealed partial class Game
{
    private ShrineBeacons _beacons = null!;
    /// <summary>Les sanctuaires qu'on nous a indiqués (x, z, divinité).</summary>
    private readonly HashSet<(int X, int Z, God God)> _toldShrines = [];

    private void StartShrines(List<int[]>? saved)
    {
        // Les anciennes sauvegardes n'ont que x et z : c'était Dorrun.
        foreach (var s in saved ?? [])
            if (s is [var x, var z, ..]) _toldShrines.Add((x, z, s.Length > 2 && Enum.IsDefined((God)s[2]) ? (God)s[2] : God.Dorrun));
        _beacons = new ShrineBeacons(_world.Generator);
        AddChild(_beacons);
    }

    private List<int[]>? SaveShrines() =>
        _toldShrines.Count == 0 ? null : [.. _toldShrines.Select(s => new[] { s.X, s.Z, (int)s.God })];

    /// <summary>Après un échange, l'habitant montre sur la carte où est le sanctuaire de son peuple.</summary>
    private void TellShrine(People people)
    {
        var deity = Gods.Of(people);
        if (_world.Generator.NearestShrine(_body.X, _body.Z, deity.God) is not { } shrine ||
            !_toldShrines.Add((shrine.X, shrine.Z, deity.God))) return;
        double dx = shrine.X - _body.X, dz = shrine.Z - _body.Z;
        var far = (int)Math.Round(Math.Sqrt(dx * dx + dz * dz) / 50) * 50;
        var ns = Math.Abs(dz) > Math.Abs(dx) / 2 ? dz < 0 ? "nord" : "sud" : "";
        var ew = Math.Abs(dx) > Math.Abs(dz) / 2 ? dx < 0 ? "ouest" : "est" : "";
        var way = ns.Length > 0 && ew.Length > 0 ? $"{ns}-{ew}" : ns + ew;
        _hud.Announce($"Ta carte est marquée : le sanctuaire de {deity.Name}, {deity.Title}, est à {far} pas au {way}.");
    }

    /// <summary>Sur la carte : les sanctuaires indiqués, et ceux qu'on a vus soi-même, à la couleur du dieu.</summary>
    private IEnumerable<MapMark> ShrineMarks()
    {
        MapMark Mark(int x, int z, God god) => new($"sanctuaire:{x}:{z}", $"Sanctuaire de {Gods.Of(god).Name}", x, z,
            god == God.Dorrun ? new Color("ffd020") : new Color(Gods.Of(god).Color));
        foreach (var (x, z, god) in _toldShrines) yield return Mark(x, z, god);
        foreach (var s in _beacons.Known)
            if (!_toldShrines.Contains((s.X, s.Z, s.God)) && _map.ColorAt(s.X, s.Z) != WorldMap.Unknown)
                yield return Mark(s.X, s.Z, s.God);
    }

    /// <summary>Test : « x,y,z,cap,inclinaison » par rapport au sanctuaire, cap en degrés (0 : nord, 90 : ouest).</summary>
    public void LookAtShrine(string view, God god = God.Dorrun)
    {
        var spawn = _world.Generator.FindSpawn();
        if (_world.Generator.NearestShrine(spawn.X, spawn.Z, god) is not { } s) return;
        var v = view.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        (_body.X, _body.Y, _body.Z, _body.Flying) = (s.X + 0.5 + v[0], s.Ground + v[1], s.Z + 0.5 + v[2], true);
        (_yaw, _pitch) = (Mathf.DegToRad(v[3]), Mathf.DegToRad(v[4]));
        GD.Print($"Sanctuaire de {Gods.Of(god).Name} : {s.X}, {s.Ground}, {s.Z}");
    }

    /// <summary>
    /// Test : se place à <paramref name="distance"/> blocs au sud du sanctuaire le plus proche du départ,
    /// tourné vers lui. Une distance négative mène à l'intérieur.
    /// </summary>
    public void GoToShrine(double distance, float? pitch = null, God god = God.Dorrun)
    {
        var spawn = _world.Generator.FindSpawn();
        if (_world.Generator.NearestShrine(spawn.X, spawn.Z, god) is not { } s)
        {
            GD.PushError($"Aucun sanctuaire de {Gods.Of(god).Name} dans ce monde.");
            return;
        }
        var above = distance <= 45 ? god == God.Dorrun ? 1.0 : 3.0 : distance * 0.22;
        (_body.X, _body.Y, _body.Z, _body.Flying) = (s.X + 0.5, s.Ground + above, s.Z + 0.5 + distance, true);
        // Dorrun : on regarde à mi-hauteur du géant ; dans la salle, droit vers le disque du dieu.
        var aim = god != God.Dorrun ? Math.Atan2(4 - above, Math.Max(10, Math.Abs(distance)))
            : distance > 0 ? Math.Atan2(34 - above, Math.Max(10, distance)) : 0.12;
        (_yaw, _pitch) = (0, pitch ?? (float)aim);
        GD.Print($"Sanctuaire de {Gods.Of(god).Name} : {s.X}, {s.Ground}, {s.Z}");
    }
}
