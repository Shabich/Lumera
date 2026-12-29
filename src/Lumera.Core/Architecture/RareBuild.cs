namespace Lumera.Core;

/// <summary>L'architecture des lieux rares : ce que les veilleurs ont bâti dans et sur les géants.</summary>
public sealed partial class TerrainGenerator
{
    private Architect Plan(Chunk chunk, int ox, int oz, int family, int x, int y, int z) =>
        new((bx, by, bz, b) => Put(chunk, bx - ox, by, bz - oz, b), family, x, y, z);

    /// <summary>L'escalier qui s'enroule autour de l'arbre-monde, jusqu'au belvédère.</summary>
    private void WorldTreeStairs(Chunk chunk, int ox, int oz, RarePlace p)
    {
        const int Deck = 40;
        var a = Plan(chunk, ox, oz, JungleKit, p.X, p.Ground, p.Z);
        var floor = new Dictionary<(int X, int Y, int Z), bool>();
        var rails = new List<(int X, int Y, int Z, bool Lamp)>();

        // Une montée en demi-marches : un tour et demi autour du tronc, qui s'affine en montant.
        var angle = Math.PI / 2 + 0.25;
        var height = 0.5;
        for (var step = 0; height < Deck; step++)
        {
            var radius = 14.5 - Math.Min(5, height / 9);
            var halves = Math.Ceiling(height * 2) / 2;
            var y = (int)Math.Ceiling(halves);
            for (var w = -1.0; w <= 1.0; w += 0.5)
            {
                var (x, z) = ((int)Math.Round(Math.Cos(angle) * (radius + w)), (int)Math.Round(Math.Sin(angle) * (radius + w)));
                floor.TryAdd((x, y, z), halves < y);
            }
            var out_ = radius + 1.9;
            rails.Add(((int)Math.Round(Math.Cos(angle) * out_), y, (int)Math.Round(Math.Sin(angle) * out_), step % 24 == 0));
            angle += 0.4 / radius;
            height += 0.4 * 0.42;
        }
        foreach (var ((x, y, z), half) in floor)
        {
            a.Put(x, y, z, half ? "Dalle (planches)" : "Planches");
            a.Put(x, y - 1, z, "Dalle (planches)", 1);
            for (var up = 1; up <= 3; up++)
                if (!floor.ContainsKey((x, y + up, z))) a.Air(x, y + up, z);
        }
        foreach (var (x, y, z, lamp) in rails)
        {
            if (floor.ContainsKey((x, y, z))) continue;
            a.Put(x, y, z, "Rondin");
            a.Put(x, y + 1, z, "Clôture");
            if (lamp) a.Put(x, y + 2, z, "Lampadaire");
        }

        // Le belvédère : un anneau de parquet, sa balustrade, des bancs tournés vers le monde.
        for (var z = -16; z <= 16; z++)
        for (var x = -16; x <= 16; x++)
        {
            var d = x * x + z * z;
            if (d > 240 || d < 70) continue;
            a.Put(x, Deck, z, d > 210 ? "Rondin" : d is >= 140 and <= 165 ? "Mosaïque" : "Parquet");
            a.Put(x, Deck - 1, z, "Dalle (planches)", 1);
            for (var up = 1; up <= 4; up++) a.Air(x, Deck + up, z);
            if (d > 210) a.Put(x, Deck + 1, z, "Clôture");
        }
        for (var way = 0; way < 4; way++)
        {
            var side = a.At(0, Deck, 0, otherFront: way);
            side.Put(-1, 1, 13, "Banc", Architect.N);
            side.Put(0, 1, 13, "Banc", Architect.N);
            side.Put(1, 1, 13, "Banc", Architect.N);
            foreach (var x in new[] { -4, 4 })
            {
                side.Put(x, 1, 13, "Poteau");
                side.Put(x, 2, 13, "Poteau");
                side.Put(x, 3, 13, "Lampadaire");
            }
            // Des consoles sous le plancher.
            for (var k = 0; k < 5; k++) side.Put(0, -2 - k, 14 - k, "Escalier (planches)", Architect.S | 4);
        }
    }

    /// <summary>La salle du cœur de l'arbre : un sanctuaire des veilleurs, à colonnes et vitraux.</summary>
    private void HeartSanctuary(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var a = Plan(chunk, ox, oz, WatcherKit, p.X, p.Ground, p.Z);
        for (var z = -6; z <= 6; z++)
        for (var x = -6; x <= 6; x++)
        {
            var d = x * x + z * z;
            if (d > 40) continue;
            a.Put(x, 0, z, d is >= 10 and <= 17 ? "Mosaïque" : d >= 30 ? "Frise" : x == 0 || z == 0 ? "Pierre gravée" : "Carrelage");
        }
        foreach (var (x, z) in new[] { (4, 3), (-4, 3), (4, -3), (-4, -3), (2, -5), (-2, -5) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= 4; y++) a.Put(x, y, z, "Colonne cannelée");
            a.Put(x, 5, z, "Chapiteau");
            a.Put(x, 6, z, "Grappe de cristaux");
        }
        // Une rosace au fond, des stèles de part et d'autre.
        for (var x = -2; x <= 2; x++)
        for (var y = 2; y <= 6; y++)
            if (Math.Abs(x) + Math.Abs(y - 4) <= 2) a.Put(x, y, -7, "Vitrail");
        foreach (var x in new[] { -5, 5 })
        {
            a.Put(x, 1, 0, "Stèle gravée", x < 0 ? Architect.E : Architect.W);
            a.Put(x, 1, 2, "Urne");
            a.Put(x, 1, -2, "Brasero");
        }
    }

    /// <summary>Le sanctuaire bâti sur le dos du golem, et le cœur orné.</summary>
    private void GolemShrine(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var a = Plan(chunk, ox, oz, WatcherKit, p.X, p.Ground + 22, p.Z - 9);
        // Une plateforme qui rattrape le dos arrondi.
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
        {
            var edge = Math.Max(Math.Abs(x), Math.Abs(z));
            // Le socle se resserre en encorbellement, pour ne pas faire un bloc massif.
            for (var y = -7; y < 0; y++)
                if (edge <= (y == -1 ? 4 : 3)) a.Put(x, y, z, y == -1 ? "Briques moussues" : "Briques");
            if (edge == 5) a.Put(x, -1, z, "Dalle (briques)", 1);
            a.Put(x, 0, z, edge == 5 ? "Frise" : x * x + z * z <= 6 ? "Mosaïque" : "Grandes dalles");
            for (var y = 1; y <= 12; y++) a.Air(x, y, z);
            if (edge == 5 && (x + z) % 2 == 0) a.Put(x, 1, z, "Créneau");
        }
        foreach (var (x, z) in new[] { (3, 3), (-3, 3), (3, -3), (-3, -3) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= 4; y++) a.Put(x, y, z, "Colonne cannelée");
            a.Put(x, 5, z, "Chapiteau");
        }
        foreach (var (x, z, _, _) in Architect.Ring(3)) a.Put(x, 6, z, "Frise");
        var top = a.HipRoof(6, 3, ridge: "Dalle (pierre polie)");
        a.Put(0, top + 1, 0, "Grappe de cristaux");
        a.Put(0, 1, 0, "Socle de colonne");
        a.Put(0, 2, 0, "Vasque");
        a.Put(0, 5, 0, "Lanterne suspendue");
        a.Put(-2, 1, -3, "Stèle gravée");
        a.Put(2, 1, -3, "Stèle gravée");

        // Autour du cœur, à l'intérieur.
        var heart = Plan(chunk, ox, oz, WatcherKit, p.X, p.Ground, p.Z - 8);
        foreach (var (x, z) in new[] { (4, 4), (-4, 4), (4, -4), (-4, -4) })
        {
            heart.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= 6; y++) heart.Put(x, y, z, "Colonne cannelée");
            heart.Put(x, 7, z, "Chapiteau");
        }
        foreach (var x in new[] { -5, 5 })
        {
            heart.Put(x, 1, 0, "Brasero");
            heart.Put(x, 1, 2, "Stèle gravée", x < 0 ? Architect.E : Architect.W);
            heart.Put(x, 1, -2, "Stèle gravée", x < 0 ? Architect.E : Architect.W);
        }
    }

    /// <summary>Le mémorial au milieu du cimetière : un cercle de stèles et de lumières.</summary>
    private void WhaleMemorial(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var g = HeightAt(p.X, p.Z);
        var a = Plan(chunk, ox, oz, WatcherKit, p.X, g, p.Z);
        for (var z = -7; z <= 7; z++)
        for (var x = -7; x <= 7; x++)
        {
            var d = x * x + z * z;
            if (d > 52) continue;
            for (var y = -4; y < 0; y++) a.Put(x, y, z, "Briques moussues");
            a.Put(x, 0, z, d >= 40 ? "Frise" : d is >= 12 and <= 20 ? "Mosaïque" : x == 0 || z == 0 ? "Pierre gravée" : "Grandes dalles");
            for (var y = 1; y <= 7; y++) a.Air(x, y, z);
        }
        for (var way = 0; way < 4; way++)
        {
            var side = a.At(0, 0, 0, otherFront: way);
            side.Put(0, 1, 6, "Stèle gravée", Architect.N);
            side.Put(-2, 1, 6, "Bougies");
            side.Put(2, 1, 6, "Bougies");
            side.Put(4, 1, 4, "Socle de colonne");
            side.Put(4, 2, 4, "Colonnette");
            side.Put(4, 3, 4, "Brasero");
        }
        a.Put(0, 1, 0, "Socle de colonne");
        a.Put(0, 2, 0, "Colonne cannelée");
        a.Put(0, 3, 0, "Chapiteau");
        a.Put(0, 4, 0, "Grappe de cristaux");
    }
}
