namespace Lumera.Core;

/// <summary>Les grandes ruines des veilleurs : le temple à degrés, la cité engloutie et l'observatoire.</summary>
public sealed partial class TerrainGenerator
{
    private Architect RuinPlan(Chunk chunk, int ox, int oz, Ruin r, int y) =>
        new((x, yy, z, b) => Put(chunk, x - ox, yy, z - oz, b), WatcherKit, r.X, y, r.Z);

    /// <summary>Vrai une fois sur <paramref name="one"/> : ce que le temps a emporté.</summary>
    private bool Gone(int x, int y, int z, int one) => Noise.Hash(Seed + 97, x, y, z) % (uint)one == 0;

    private void Temple(Chunk chunk, int ox, int oz, Ruin r)
    {
        var h = r.Ground;
        var a = RuinPlan(chunk, ox, oz, r, h);
        for (var dz = -12; dz <= 13; dz++)
        for (var dx = -12; dx <= 12; dx++)
        for (var y = 1; y <= 22; y++)
            a.Air(dx, y, dz);

        // Quatre degrés de deux blocs, chacun souligné d'une corniche et bordé de marches moulurées.
        ReadOnlySpan<int> tiers = [10, 8, 6, 5];
        for (var t = 0; t < tiers.Length; t++)
        {
            var w = tiers[t];
            var y0 = 1 + t * 2;
            for (var dz = -w; dz <= w; dz++)
            for (var dx = -w; dx <= w; dx++)
            {
                var edge = Math.Max(Math.Abs(dx), Math.Abs(dz));
                var corner = Math.Abs(dx) == w && Math.Abs(dz) == w;
                if (t == 0) Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
                a.Raw(dx, y0, dz, edge == w ? Watcher("Grandes dalles") : RuinStone(r.X + dx, h + y0, r.Z + dz));
                a.Raw(dx, y0 + 1, dz, edge == w
                    ? corner ? Watcher("Pierre ciselée") : Watcher("Frise")
                    : RuinStone(r.X + dx, h + y0 + 1, r.Z + dz, edge >= w - 1 ? 60 : 20));
                if (edge != w) continue;
                // Aux angles, des obélisques ; le long du bord, des créneaux ébréchés.
                if (corner)
                {
                    a.Put(dx, y0 + 2, dz, "Socle de colonne");
                    a.Put(dx, y0 + 3, dz, "Pilier");
                    if (!Gone(dx, t, dz, 3)) a.Put(dx, y0 + 4, dz, "Grappe de cristaux");
                }
                else if ((dx + dz) % 2 == 0 && !Gone(dx, y0, dz, 3))
                    a.Put(dx, y0 + 2, dz, "Muret (briques)");
                // Des lianes le long des faces.
                if (Gone(dx, 7, dz, 5) && !(dz > 0 && Math.Abs(dx) <= 2))
                {
                    var ex = Math.Abs(dx) == w ? dx + Math.Sign(dx) : dx;
                    var ez = Math.Abs(dx) == w ? dz : dz + Math.Sign(dz);
                    for (var k = 0; k < 2; k++) a.Put(ex, y0 + 1 - k, ez, "Liane");
                }
            }
            // Un relief sculpté au milieu de chaque face, sauf sous l'escalier.
            foreach (var way in new[] { Architect.N, Architect.E, Architect.W })
            {
                var face = a.At(0, 0, 0, otherFront: way);
                face.Put(0, y0, w, "Pierre gravée");
                face.Put(0, y0, w + 1, "Panneau sculpté", Architect.N);
            }
        }

        // Le grand escalier du sud, entre deux rampes.
        for (var k = 1; k <= 8; k++)
        {
            var z = 14 - k;
            for (var dx = -3; dx <= 3; dx++)
            {
                Foundation(chunk, ox, oz, r.X + dx, r.Z + z, h);
                for (var y = 1; y < k; y++) a.Raw(dx, y, z, RuinStone(r.X + dx, h + y, r.Z + z, 25));
                if (Math.Abs(dx) == 3)
                {
                    a.Raw(dx, k, z, Watcher("Grandes dalles"));
                    a.Put(dx, k + 1, z, "Dalle (pierre polie)");
                }
                else a.Put(dx, k, z, "Escalier (pierre polie)", Architect.N);
                for (var y = k + (Math.Abs(dx) == 3 ? 2 : 1); y <= 14; y++) a.Air(dx, y, z);
            }
        }
        foreach (var dx in new[] { -3, 3 })
        {
            a.Put(dx, 3, 13, "Brasero");
            a.Put(dx, 10, 6, "Brasero");
        }

        // Le sanctuaire : colonnes, arches, toit à degrés à moitié tombé.
        const int Top = 8;
        for (var dz = -4; dz <= 4; dz++)
        for (var dx = -4; dx <= 4; dx++)
            a.Put(dx, Top, dz, Math.Max(Math.Abs(dx), Math.Abs(dz)) == 4 ? "Frise" : dx * dx + dz * dz <= 5 ? "Mosaïque" : "Carrelage");
        foreach (var (x, z) in new[] { (-4, -4), (0, -4), (4, -4), (-4, 0), (4, 0), (-4, 4), (4, 4), (-2, 4), (2, 4) })
        {
            a.Put(x, Top + 1, z, "Socle de colonne");
            var broken = x == 4 && z == 0;
            for (var y = Top + 2; y <= Top + (broken ? 2 : 4); y++) a.Put(x, y, z, "Colonne cannelée");
            if (!broken) a.Put(x, Top + 5, z, "Chapiteau");
        }
        foreach (var (x, z, _, _) in Architect.Ring(4))
            if (!Gone(x, 20, z, 7)) a.Put(x, Top + 6, z, "Frise");
        foreach (var (x, z, outward, along) in Architect.Ring(5))
            if (Math.Abs(along) < 5 && !Gone(x, 21, z, 5)) a.Put(x, Top + 6, z, "Corniche", Architect.Opposite(outward));
        for (var k = 4; k >= 1; k--)
        foreach (var (x, z, outward, along) in Architect.Ring(k))
        {
            var y = Top + 11 - k;
            // Le pan nord-est s'est effondré.
            if (x > 0 && z < 0 && !Gone(x, y, z, 3)) continue;
            if (Math.Abs(along) == k) a.Put(x, y, z, "Tuiles");
            else a.Put(x, y, z, "Escalier (tuiles)", Architect.Opposite(outward));
        }
        a.Put(0, Top + 11, 0, "Chapiteau");
        a.Put(0, Top + 12, 0, "Grappe de cristaux");
        // L'autel, ses stèles, et ce qui reste de la rosace.
        a.Put(0, Top + 1, 0, "Socle de colonne");
        a.Raw(0, Top + 2, 0, Block.Cristal);
        foreach (var x in new[] { -2, 2 })
        {
            a.Put(x, Top + 1, -3, "Stèle gravée");
            a.Put(x, Top + 1, 2, "Urne");
        }
        for (var x = -2; x <= 2; x++)
        for (var y = 2; y <= 4; y++)
            if (Math.Abs(x) + Math.Abs(y - 3) <= 2 && !Gone(x, y, -4, 4)) a.Put(x, Top + y, -4, "Vitrail");
        // Des blocs tombés au pied des degrés.
        for (var i = 0; i < 18; i++)
        {
            var roll = Noise.Hash(Seed + 98, r.X, i, r.Z);
            int x = (int)(roll % 25) - 12, z = (int)((roll >> 8) % 25) - 12;
            if (Math.Max(Math.Abs(x), Math.Abs(z)) <= 10) continue;
            var ground = HeightAt(r.X + x, r.Z + z) - h;
            if (i % 3 == 0) a.Put(x, ground + 1, z, "Rocher");
            else if (i % 3 == 1) a.Put(x, ground + 1, z, "Dalle (briques)");
            else a.Raw(x, ground + 1, z, RuinStone(r.X + x, h, r.Z + z, 80));
        }
    }

    private void SunkenCity(Chunk chunk, int ox, int oz, Ruin r)
    {
        var h = r.Ground;
        var room = WorldConst.SeaLevel - h - 3;
        // Sous l'eau seulement : rien ne doit dépasser des flots.
        var a = new Architect((x, y, z, b) =>
        {
            if (y < WorldConst.SeaLevel - 1) Put(chunk, x - ox, y, z - oz, b);
        }, WatcherKit, r.X, h, r.Z);

        // Le parvis : une grande rosace de mosaïque, trouée par le temps.
        for (var dz = -12; dz <= 12; dz++)
        for (var dx = -12; dx <= 12; dx++)
        {
            var d = dx * dx + dz * dz;
            if (d > 150 || Gone(dx, 1, dz, 9)) continue;
            Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
            a.Put(dx, 1, dz, d is >= 56 and <= 72 ? "Mosaïque" : d >= 130 ? "Frise" : dx == 0 || dz == 0 ? "Pierre gravée"
                : (dx + dz) % 2 == 0 ? "Grandes dalles" : "Carrelage");
        }

        // La colonnade : des colonnes cannelées, certaines brisées, d'autres encore reliées par des arches.
        (int X, int Z)[] ring = [(10, 0), (8, 6), (3, 10), (-3, 10), (-8, 6), (-10, 0), (-8, -6), (-3, -10), (3, -10), (8, -6)];
        for (var i = 0; i < ring.Length; i++)
        {
            var (dx, dz) = ring[i];
            var roll = Noise.Hash(Seed + 95, r.X + dx, 0, r.Z + dz);
            var tall = Math.Min(room - 1, 3 + (int)(roll % 6));
            a.Put(dx, 2, dz, "Socle de colonne");
            for (var y = 3; y <= 1 + tall; y++) a.Put(dx, y, dz, "Colonne cannelée");
            if (tall >= 4)
            {
                a.Put(dx, 2 + tall, dz, "Chapiteau");
                a.Put(dx, 3 + tall, dz, "Grappe de cristaux");
            }
            else
                // La colonne s'est couchée à côté.
                for (var k = 1; k <= 4; k++) a.Put(dx - Math.Sign(dx) * k, 2, dz, k % 4 == 0 ? "Chapiteau" : "Colonnette");
        }

        // La rotonde centrale : quatre arches et les côtes d'un dôme.
        for (var way = 0; way < 4; way++)
        {
            var side = a.At(0, 0, 0, otherFront: way);
            foreach (var x in new[] { -3, 3 })
                for (var y = 2; y <= Math.Min(room, 5); y++) side.Put(x, y, 4, y == 2 ? "Grandes dalles" : "Briques");
            if (room >= 6)
            {
                side.Put(-3, 6, 4, "Arche (côté gauche)");
                side.Put(3, 6, 4, "Arche (côté droit)");
                for (var x = -2; x <= 2; x++) side.Put(x, 7, 4, x == 0 ? "Pierre ciselée" : "Frise");
            }
            for (var k = 0; k <= 3; k++)
                if (8 + k <= room && !Gone(way, k, 0, 3)) side.Put(0, 8 + k / 2, 4 - k, "Escalier (pierre polie)", Architect.N);
        }
        a.Put(0, 2, 0, "Socle de colonne");
        a.Put(0, 3, 0, "Vasque");
        a.Raw(0, 4, 0, Block.Cristal);
        foreach (var (x, z) in new[] { (2, 2), (-2, 2), (2, -2), (-2, -2) })
        {
            a.Put(x, 2, z, "Stèle gravée");
            a.Put(x * 3, 2, z * 2, "Urne");
        }
    }

    private void Observatory(Chunk chunk, int ox, int oz, Ruin r, in Island island)
    {
        var floor = r.Ground;
        var a = RuinPlan(chunk, ox, oz, r, floor);
        for (var dz = -8; dz <= 8; dz++)
        for (var dx = -8; dx <= 8; dx++)
        {
            var d2 = dx * dx + dz * dz;
            if (d2 > 56) continue;
            for (var y = 1; y <= 14; y++) a.Air(dx, y, dz);
            var ground = IslandTopAt(island, r.X + dx, r.Z + dz);
            for (var y = Math.Min(ground, floor); y < floor; y++) a.Raw(dx, y - floor, dz, RuinStone(r.X + dx, y, r.Z + dz, 60));
            // Le sol est une carte du ciel : étoile gravée, cercles de mosaïque.
            a.Put(dx, 0, dz, d2 >= 49 ? "Frise" : d2 is >= 14 and <= 18 ? "Mosaïque" : (dx == 0 || dz == 0) && d2 <= 36 ? "Pierre gravée"
                : Math.Abs(dx) == Math.Abs(dz) && d2 <= 24 ? "Pierre ciselée" : d2 % 3 == 0 ? "Carrelage" : "Pierre polie");
            if (d2 < 44) continue;
            // Le tambour de la coupole, écroulé par endroits.
            var height = Gone(dx, 3, dz, 3) ? 1 : Gone(dx, 4, dz, 3) ? 3 : 5;
            var window = (dx == 0 || dz == 0 || Math.Abs(dx) == Math.Abs(dz));
            if (dz > 5 && Math.Abs(dx) <= 1) continue; // l'entrée
            for (var y = 1; y <= height; y++)
                if (window && y is 2 or 3) a.Put(dx, y, dz, "Vitrail");
                else a.Raw(dx, y, dz, y == 5 ? Watcher("Frise") : RuinStone(r.X + dx, floor + y, r.Z + dz, 30));
            if (height == 5 && !window) a.Put(dx, 6, dz, "Borne");
        }
        // Les pupitres des astronomes.
        foreach (var (x, z) in new[] { (4, 4), (-4, 4), (4, -4), (-4, -4) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            a.Put(x, 2, z, "Stèle gravée", x > 0 ? Architect.E : Architect.W);
        }
        // La sphère armillaire : deux grands anneaux dressés autour d'un cristal, dont l'un est rompu.
        for (var y = -5; y <= 5; y++)
        for (var k = -5; k <= 5; k++)
        {
            if (k * k + y * y is < 21 or > 30) continue;
            a.Put(k, 7 + y, 0, "Pierre ciselée");
            if (!(k > 0 && y > 0)) a.Put(0, 7 + y, k, "Pierre gravée");
        }
        a.Put(0, 1, 0, "Socle de colonne");
        for (var y = 2; y <= 5; y++) a.Put(0, y, 0, "Colonnette");
        a.Put(0, 6, 0, "Chapiteau");
        a.Raw(0, 7, 0, Block.Cristal);
    }
}
