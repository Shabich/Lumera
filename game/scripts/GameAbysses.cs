using System;
using System.Linq;
using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Essais : se placer devant une chose des abysses (pour les photos et les vérifications).</summary>
public sealed partial class Game
{
    public void GoToAbyss(string what)
    {
        var g = _world.Generator;
        var spawn = g.FindSpawn();
        _body.Flying = true;

        // Les cases autour du départ, de la plus proche à la plus lointaine.
        T First<T>(int size, int rings, Func<int, int, T?> at, Func<T, bool>? keep = null) where T : struct
        {
            var (ci, cj) = ((int)Math.Floor(spawn.X / (double)size), (int)Math.Floor(spawn.Z / (double)size));
            for (var r = 0; r <= rings; r++)
            for (var j = -r; j <= r; j++)
            for (var i = -r; i <= r; i++)
                if (Math.Max(Math.Abs(i), Math.Abs(j)) == r && at(ci + i, cj + j) is { } found && (keep is null || keep(found))) return found;
            throw new InvalidOperationException($"Rien à montrer : {what}");
        }
        // Se poser en (x, y, z) en regardant le point (tx, ty, tz).
        void From(double x, double y, double z, double tx, double ty, double tz)
        {
            (_body.X, _body.Y, _body.Z) = (x, y, z);
            double dx = tx - x, dy = ty - (y + PlayerBody.EyeHeight), dz = tz - z;
            Look((float)Math.Atan2(-dx, -dz), (float)Math.Atan2(dy, Math.Sqrt(dx * dx + dz * dz)));
        }

        var sea = WorldConst.SeaLevel;
        if (what is "station" or "dedans" or "phare" or "voile")
        {
            var s = First<SeaStation>(208, 30, g.StationIn);
            switch (what)
            {
                case "station": From(s.X - 9, s.Floor + 13, s.Z - 14, s.X + 3, s.Floor + 2, s.Z); break;
                case "dedans": From(s.X - 6, s.Floor + 1, s.Z + 2, s.X + 4, s.Floor + 3, s.Z - 1); break;
                case "voile": From(s.X + 0.5, s.Floor + 1, s.Z - 4.5, s.X + 0.5, s.Floor + 2.5, s.Z - 12); break;
                default: From(s.ShaftX + 19, sea + 9, s.Z + 17, s.ShaftX, sea + 3, s.Z); break;
            }
            return;
        }
        if (what is "galerie" or "galeriedehors")
        {
            var gallery = First<(int X, int Z)>(208, 30, (i, j) => g.GalleryIn(i, j, true) is null ? null : (i, j));
            var path = g.GalleryIn(gallery.X, gallery.Z, true)!.Path;
            var at = path[path.Length / 3];
            var ahead = path[path.Length / 3 + 10];
            if (what == "galerie") From(at.X + 0.5, at.Floor + 1, at.Z + 0.5, ahead.X + 0.5, ahead.Floor + 2, ahead.Z + 0.5);
            else From(at.X + 11, at.Floor + 8, at.Z + 11, ahead.X, ahead.Floor + 1, ahead.Z);
            return;
        }
        if (what is "refuge" or "refugededans")
        {
            var f = First<SeaRefuge>(88, 60, g.RefugeIn);
            if (what == "refuge") From(f.X + 12, f.Floor + 5, f.Z + 8, f.X, f.Floor + 2, f.Z);
            else From(f.X - 2, f.Floor + 1, f.Z + 1, f.X + 5, f.Floor + 2, f.Z);
            return;
        }
        if (Enum.TryParse<WreckKind>(what, true, out var kind))
        {
            var w = First<Wreck>(104, 60, g.WreckIn, w => w.Kind == kind);
            double side = w.Yaw + Math.PI / 2 + 0.5;
            From(w.X + Math.Cos(side) * 20, w.Floor + 11, w.Z + Math.Sin(side) * 20, w.X, w.Floor + 3, w.Z);
            return;
        }
        if (what == "mat")
        {
            var w = First<Wreck>(104, 60, g.WreckIn, w => w.Kind == WreckKind.GrandMat && w.Floor > sea - 30 && w.Floor < sea - 14);
            From(w.X + 16, sea + 6, w.Z + 14, w.X, sea, w.Z);
            return;
        }
        // Une contrée : un endroit qui en est entouré de toutes parts.
        var zone = Enum.Parse<SeaZone>(what, true);
        for (var r = 0; r < 4000; r += 24)
        for (var a = 0; a < 24; a++)
        {
            int x = spawn.X + (int)(Math.Cos(a * Math.Tau / 24) * r), z = spawn.Z + (int)(Math.Sin(a * Math.Tau / 24) * r);
            if (new[] { (0, 0), (20, 0), (-20, 0), (0, 20), (0, -20), (0, -34) }.Any(d => g.SeaZoneAt(x + d.Item1, z + d.Item2) != zone) || g.AbyssReserved(x, z - 16, 6)) continue;
            var floor = g.HeightAt(x, z);
            var there = g.HeightAt(x, z - 18);
            var up = Math.Min(sea - 2, Math.Max(floor, there) + (zone == SeaZone.Varech ? 17 : 9));
            From(x + 0.5, up, z + 0.5, x, there + 3, z - 18);
            return;
        }
        throw new InvalidOperationException($"Contrée introuvable : {what}");
    }
}
