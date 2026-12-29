namespace Lumera.Core;

/// <summary>Le village aïran : une terrasse de marbre, quatre tours à dômes, des voiles et un port aérien.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La famille « ciel » du catalogue.</summary>
    private const int SkyKit = 7;

    private void PlaceSkyTowers(Chunk chunk, int ox, int oz, Village v)
    {
        const int Reach = 23;
        if (ox + 15 < v.X - Reach || ox > v.X + Reach || oz + 15 < v.Z - Reach || oz > v.Z + Reach) return;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        var a = new Architect(Set, SkyKit, v.X, v.Ground, v.Z);

        Terrace(a);
        for (var way = 0; way < 4; way++)
        {
            // Chaque tour est dessinée au nord de la place, sa porte au sud, puis tournée.
            var side = a.At(0, 0, 0, otherFront: way);
            // Les habitants sont rangés nord, est, sud, ouest, comme les tours.
            SkyTower(side, v.Nests[way].Job);
        }
        Harbour(a);
        // La liane pour monter depuis le sol de l'île.
        for (var y = -DeckLift - 4; y <= 1; y++) a.Raw(-9, y, 0, Block.Liane);
    }

    private static bool Round(int x, int z, int r) => x * x + z * z <= r * r + r;

    private static void Terrace(Architect a)
    {
        const int R = 9;
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            if (!Round(x, z, R)) continue;
            for (var y = 1; y <= 8; y++) a.Air(x, y, z);
            var d = x * x + z * z;
            var piece = !Round(x, z, R - 1) ? "Frise"
                // Une rose des vents : les quatre branches, puis les diagonales plus courtes.
                : (x == 0 || z == 0) && d <= 56 ? "Mosaïque"
                : Math.Abs(x) == Math.Abs(z) && d <= 32 ? "Pierre ciselée"
                : d is >= 30 and <= 42 ? "Carrelage"
                : (x + z) % 2 == 0 ? "Grandes dalles" : "Pierre polie";
            a.Put(x, 0, z, piece);
            a.Put(x, -1, z, Round(x, z, R - 2) ? "Briques" : "Dalle (briques)", 1);
            if (!Round(x, z, R - 1)) a.Put(x, 1, z, "Balustrade");
        }
        // Les piles : des colonnes élancées sous la terrasse, avec leurs contreforts.
        foreach (var (x, z) in new[] { (-6, -5), (6, -5), (-6, 5), (6, 5), (0, 0) })
        {
            for (var y = -DeckLift - 3; y <= -2; y++) a.Put(x, y, z, "Pilier");
            a.Put(x, -2, z, "Chapiteau");
        }
        // Le mât central et son grand fanion.
        a.Put(0, 1, 0, "Socle de colonne");
        for (var y = 2; y <= 13; y++) a.Put(0, y, 0, "Colonnette");
        a.Put(0, 14, 0, "Grappe de cristaux");
        for (var k = 1; k <= 5; k++)
        for (var y = 13 - (k + 1) / 2; y <= 13; y++)
            a.Put(k, y, 0, y == 13 || y == 13 - (k + 1) / 2 ? "Étoffe brodée" : "Étoffe");
        // Lampadaires et bancs.
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) })
        {
            a.Put(x, 1, z, "Poteau");
            a.Put(x, 2, z, "Poteau");
            a.Put(x, 3, z, "Lampadaire");
            a.Put(x - Math.Sign(x), 1, z, "Jardinière", Architect.N);
            a.Put(x, 1, z - Math.Sign(z), "Jardinière", Architect.E);
        }
        foreach (var x in new[] { -3, 3 })
        {
            a.Put(x, 1, -3, "Banc", Architect.N);
            a.Put(x, 1, 3, "Banc", Architect.S);
        }
    }

    private static void SkyTower(Architect a, Job job)
    {
        const int Z = -14, R = 4;
        for (var y = 1; y <= 19; y++)
        for (var dz = -R - 1; dz <= R + 1; dz++)
        for (var dx = -R - 1; dx <= R + 1; dx++)
            if (Round(dx, dz, R + 1)) a.Air(dx, y, Z + dz);

        // Le fût sous la terrasse, évasé vers le haut comme une corolle.
        for (var y = -DeckLift - 3; y <= -1; y++)
        {
            var r = y >= -1 ? 4 : y >= -2 ? 3 : y >= -4 ? 2 : 1;
            for (var dz = -r; dz <= r; dz++)
            for (var dx = -r; dx <= r; dx++)
                if (Round(dx, dz, r)) a.Put(dx, y, Z + dz, y == -4 ? "Frise" : "Briques");
        }

        for (var dz = -R - 1; dz <= R + 1; dz++)
        for (var dx = -R - 1; dx <= R + 1; dx++)
        {
            if (!Round(dx, dz, R)) { if (Round(dx, dz, R + 1)) a.Put(dx, 0, Z + dz, "Dalle (briques)", 1); continue; }
            var shell = !Round(dx, dz, R - 1);
            a.Put(dx, 0, Z + dz, shell ? "Frise" : dx == 0 || dz == 0 ? "Mosaïque" : "Parquet");
            if (!shell) continue;
            var door = dz > 0 && Math.Abs(dx) <= 1;
            var window = !door && (dx == 0 || dz == 0 || Math.Abs(dx) == Math.Abs(dz));
            for (var y = 1; y <= 7; y++)
                a.Put(dx, y, Z + dz, y == 1 ? "Grandes dalles" : y == 6 ? "Frise" : y == 7 ? "Pierre polie"
                    : window && y is >= 2 and <= 4 ? "Vitrail" : window && y == 5 ? "Pierre ciselée" : "Petites briques");
            if (door)
                for (var y = 1; y <= 4; y++) a.Air(dx, y, Z + dz);
        }
        a.Put(-1, 4, Z + R, "Arche (côté gauche)");
        a.Put(1, 4, Z + R, "Arche (côté droit)");
        // Des colonnes engagées autour du fût, et deux bannières à la porte.
        foreach (var (x, z) in new[] { (-5, 0), (5, 0), (-3, -4), (3, -4), (-3, 4), (3, 4) })
        {
            a.Put(x, 1, Z + z, "Socle de colonne");
            for (var y = 2; y <= 5; y++) a.Put(x, y, Z + z, "Colonne cannelée");
            a.Put(x, 6, Z + z, "Chapiteau");
            a.Put(x, 7, Z + z, "Borne");
        }
        foreach (var x in new[] { -2, 2 })
        {
            a.Put(x, 4, Z + R + 1, "Bannière", Architect.N);
            a.Put(x, 3, Z + R + 1, "Applique", Architect.N);
        }

        // La corniche, puis le dôme de tuiles et sa flèche.
        ReadOnlySpan<int> dome = [5, 4, 4, 4, 3, 3, 2, 1];
        for (var k = 0; k < dome.Length; k++)
        {
            var r = dome[k];
            for (var dz = -r; dz <= r; dz++)
            for (var dx = -r; dx <= r; dx++)
            {
                if (!Round(dx, dz, r)) continue;
                var above = k + 1 < dome.Length ? dome[k + 1] : 0;
                if (k > 0 && Round(dx, dz, Math.Min(above, r - 1))) continue;
                var piece = k == 0 ? Round(dx, dz, R - 1) ? "Planches" : "Dalle (briques)" : dx == 0 || dz == 0 ? "Pierre polie" : "Tuiles";
                a.Put(dx, 8 + k, Z + dz, piece, k == 0 ? 1 : 0);
            }
        }
        a.Put(0, 15, Z, "Tuiles");
        a.Put(0, 16, Z, "Chapiteau");
        a.Put(0, 17, Z, "Colonnette");
        a.Put(0, 18, Z, "Colonnette");
        a.Put(0, 19, Z, "Grappe de cristaux");
        a.Put(0, 7, Z, "Lanterne suspendue");

        // La voile, tendue sur une vergue à l'ouest du dôme.
        for (var k = 1; k <= 7; k++)
        {
            a.Put(-k, 16, Z, "Poutre", 0);
            if (k < 3) continue;
            for (var y = 15; y >= 6 + k; y--)
                a.Put(-k, y, Z, (y + k) % 5 == 0 ? "Étoffe brodée" : "Étoffe");
        }

        // La passerelle depuis la terrasse.
        for (var z = -9; z >= Z + R + 1; z--)
        {
            for (var x = -1; x <= 1; x++)
            {
                a.Put(x, 0, z, x == 0 ? "Mosaïque" : "Grandes dalles");
                for (var y = 1; y <= 3; y++) a.Air(x, y, z);
            }
            a.Put(-2, 0, z, "Frise");
            a.Put(2, 0, z, "Frise");
            a.Put(-2, 1, z, "Balustrade");
            a.Put(2, 1, z, "Balustrade");
        }

        // L'intérieur.
        for (var x = -1; x <= 1; x++) a.Put(x, 1, Z, "Tapis");
        switch (job)
        {
            case Job.Cuisine:
                a.Raw(0, 1, Z - 3, Block.Four);
                a.Put(-2, 1, Z - 2, "Tonneau");
                a.Put(2, 1, Z - 2, "Caisse");
                a.Put(2, 2, Z - 2, "Urne");
                a.Put(-3, 1, Z, "Table");
                a.Put(3, 1, Z, "Vasque");
                break;
            case Job.Tissage:
                a.Put(0, 1, Z - 3, "Étoffe brodée");
                a.Put(0, 2, Z - 3, "Étoffe");
                a.Put(-2, 1, Z - 2, "Treillis");
                a.Put(-2, 2, Z - 2, "Treillis");
                a.Put(2, 1, Z - 2, "Coussin");
                a.Put(-3, 1, Z, "Coussin");
                a.Put(3, 1, Z, "Table");
                break;
            case Job.Memoire:
                for (var x = -2; x <= 2; x++)
                {
                    var z = Math.Abs(x) == 2 ? Z - 2 : Z - 3;
                    a.Put(x, 1, z, "Bibliothèque", Architect.N);
                    a.Put(x, 2, z, "Bibliothèque", Architect.N);
                    a.Put(x, 3, z, "Bibliothèque", Architect.N);
                }
                a.Raw(-3, 1, Z, Block.Coffre);
                a.Put(3, 1, Z, "Table");
                a.Put(3, 2, Z, "Bougies");
                break;
            default:
                a.Raw(0, 1, Z - 3, Block.Lit);
                a.Raw(-1, 1, Z - 3, Block.Lit);
                a.Put(2, 1, Z - 2, "Bibliothèque", Architect.N);
                a.Raw(-3, 1, Z, Block.Etabli);
                a.Put(3, 1, Z, "Haute fleur");
                break;
        }
    }

    /// <summary>La jetée en diagonale, avec ses lampes et une barque du ciel amarrée.</summary>
    private static void Harbour(Architect a)
    {
        for (var k = 6; k <= 19; k++)
        for (var side = 0; side <= 2; side++)
        {
            int x = k + side, z = k - side + 1;
            a.Put(x, 0, z, "Planches");
            a.Put(x, -1, z, "Dalle (planches)", 1);
            for (var y = 1; y <= 3; y++) a.Air(x, y, z);
            if (side == 1 || k % 4 != 1) continue;
            a.Put(x, 1, z, "Poteau");
            a.Put(x, 2, z, "Lampadaire");
        }
        a.Put(16, 1, 17, "Tonneau");
        a.Put(17, 1, 16, "Caisse");

        // La barque : une coque de planches, une petite voile.
        const int X = 20, Z = 11;
        for (var i = -3; i <= 3; i++)
        {
            var wide = Math.Abs(i) == 3 ? 0 : 1;
            for (var w = -wide; w <= wide; w++)
            {
                a.Put(X + i, -1, Z - i / 2 + w, "Dalle (planches)", 1);
                a.Put(X + i, 0, Z - i / 2 + w, w == 0 ? "Planches" : "Dalle (planches)");
            }
            a.Put(X + i, 1, Z - i / 2 - wide, Math.Abs(i) == 3 ? "Poteau" : "Clôture");
        }
        for (var y = 1; y <= 6; y++) a.Put(X, y, Z, "Colonnette");
        for (var k = 1; k <= 3; k++)
        for (var y = 3 + k / 2; y <= 6; y++)
            a.Put(X + k, y, Z, "Étoffe");
        a.Put(X - 1, 1, Z, "Coussin");
    }
}
