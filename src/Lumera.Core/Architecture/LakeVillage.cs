namespace Lumera.Core;

/// <summary>Le village néli : maisons de bambou sur pilotis, pontons à garde-corps et kiosque central.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La famille « lacs » du catalogue.</summary>
    private const int LakeKit = 4;

    private void PlaceStilts(Chunk chunk, int ox, int oz, Village v)
    {
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        const int deck = WorldConst.SeaLevel + 1;

        foreach (var house in v.Nests)
        {
            int dx = v.X - house.X, dz = v.Z - house.Z;
            var front = Math.Abs(dx) > Math.Abs(dz) ? dx > 0 ? Architect.E : Architect.W : dz > 0 ? Architect.S : Architect.N;
            LakeHouse(new Architect(Set, LakeKit, house.X, deck, house.Z, front), house.Job);
        }
        Kiosk(new Architect(Set, LakeKit, v.X, deck, v.Z));
        // Les pontons en dernier : ils ouvrent les garde-corps.
        foreach (var house in v.Nests) Pontoon(Set, v, house, deck);
    }

    private static void Pile(Architect a, int x, int z)
    {
        for (var y = -9; y < 0; y++) a.Put(x, y, z, "Rondin");
        a.Put(x, -1, z, "Socle de colonne");
    }

    private static void LakeHouse(Architect a, Job job)
    {
        const int Half = 3, Deck = 5;
        a.Clear(-Deck, 1, -Deck, Deck, 11, Deck);

        // La plateforme : natte au centre, planches, bordure de rondins et lisse sous le bord.
        for (var z = -Deck; z <= Deck; z++)
        for (var x = -Deck; x <= Deck; x++)
        {
            var edge = Math.Max(Math.Abs(x), Math.Abs(z));
            a.Put(x, 0, z, edge == Deck ? "Rondin" : edge >= Half ? "Planches" : "Parquet");
            if (edge == Deck)
            {
                a.Put(x, 1, z, "Clôture");
                a.Put(x, -1, z, "Dalle (planches)", 1);
            }
        }
        foreach (var x in new[] { -Deck, 0, Deck })
        foreach (var z in new[] { -Deck, 0, Deck })
            if (x != 0 || z != 0) Pile(a, x, z);
        // Des croisillons entre les pieux.
        for (var k = -Deck + 1; k < Deck; k++)
        {
            if (k == 0) continue;
            a.Put(k, -1, -Deck, "Treillis");
            a.Put(k, -1, Deck, "Treillis");
            a.Put(-Deck, -1, k, "Treillis");
            a.Put(Deck, -1, k, "Treillis");
        }
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) })
        {
            a.Put(x, 1, z, "Poteau");
            a.Put(x, 2, z, "Lampadaire");
            a.Put(x, -2, z, "Lanterne suspendue");
        }

        // Les murs : soubassement de lambris, bambou, encadrements de rondins.
        foreach (var (x, z, _, along) in Architect.Ring(Half))
        {
            var corner = Math.Abs(x) == Half && Math.Abs(z) == Half;
            for (var y = 1; y <= 4; y++)
                a.Put(x, y, z, corner ? "Rondin" : y == 1 ? "Lambris" : y == 4 ? "Planches" : Math.Abs(along) == 2 ? "Rondin" : "Planches");
        }
        // Fenêtres sur les côtés, garnies de volets et de fleurs ; une grande baie de treillis au fond.
        foreach (var way in new[] { Architect.E, Architect.W })
        {
            var wall = a.At(0, 0, 0, otherFront: way);
            foreach (var x in new[] { -1, 1 })
            {
                wall.Put(x, 2, Half, "Fenêtre à croisillons", Architect.N);
                wall.Put(x, 3, Half, "Fenêtre à croisillons", Architect.N);
                wall.Put(x, 1, Half + 1, "Jardinière", Architect.N);
            }
            wall.Put(0, 3, Half + 1, "Applique", Architect.N);
        }
        for (var x = -1; x <= 1; x++)
        {
            a.Put(x, 2, -Half, "Vitre en vitrail");
            a.Put(x, 3, -Half, "Vitre en vitrail");
            a.Put(x, 4, -Half - 1, "Auvent", Architect.S);
        }
        // La porte, sous son auvent.
        for (var x = -1; x <= 1; x++)
        for (var y = 1; y <= 3; y++)
            a.Air(x, y, Half);
        a.Put(-1, 3, Half, "Arche (côté gauche)");
        a.Put(1, 3, Half, "Arche (côté droit)");
        for (var x = -2; x <= 2; x++) a.Put(x, 4, Half + 1, "Auvent", Architect.N);
        foreach (var x in new[] { -2, 2 })
        {
            a.Put(x, 3, Half + 1, "Bannière", Architect.N);
            a.Put(x, 1, Half + 1, "Haute fleur");
        }

        foreach (var (x, z, _, _) in Architect.Ring(Half)) a.Put(x, 5, z, "Rondin");
        a.GableRoof(5, Half, Half, "Planches");
        for (var i = -2; i <= 2; i++) a.Put(i, 5, 0, "Poutre", 0);
        a.Put(0, 4, 0, "Lanterne suspendue");
        Furnish(a, job);
    }

    /// <summary>Le kiosque du ponton : un toit sur colonnes, des bancs, des étals et un brasero.</summary>
    private static void Kiosk(Architect a)
    {
        const int R = 7;
        a.Clear(-R, 1, -R, R, 11, R);
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            var edge = Math.Max(Math.Abs(x), Math.Abs(z));
            a.Put(x, 0, z, edge == R ? "Rondin" : edge == 4 ? "Lambris" : x * x + z * z is >= 4 and <= 8 ? "Mosaïque" : "Planches");
            if (edge != R) continue;
            a.Put(x, -1, z, "Dalle (planches)", 1);
            a.Put(x, 1, z, "Balustrade");
        }
        foreach (var x in new[] { -R, 0, R })
        foreach (var z in new[] { -R, 0, R })
            Pile(a, x, z);
        foreach (var (x, z) in new[] { (7, 7), (-7, 7), (7, -7), (-7, -7) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            a.Put(x, 2, z, "Lampadaire");
        }

        foreach (var (x, z) in new[] { (3, 3), (-3, 3), (3, -3), (-3, -3) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= 4; y++) a.Put(x, y, z, "Colonne cannelée");
            a.Put(x, 5, z, "Chapiteau");
            a.Put(x, 4, z + Math.Sign(z), "Lanterne suspendue");
        }
        foreach (var (x, z, _, _) in Architect.Ring(3)) a.Put(x, 6, z, "Rondin");
        for (var i = -2; i <= 2; i++) a.Put(i, 6, 0, "Poutre", 0);
        var top = a.HipRoof(6, 3);
        a.Put(0, top + 1, 0, "Urne");
        a.Put(0, top + 2, 0, "Grappe de cristaux");
        a.Put(0, 1, 0, "Brasero");

        // Deux étals face à face, et des bancs.
        foreach (var way in new[] { Architect.E, Architect.W })
        {
            var stall = a.At(0, 0, 0, otherFront: way);
            foreach (var x in new[] { -2, 2 })
            {
                for (var y = 1; y <= 2; y++) stall.Put(x, y, 5, "Poteau");
                stall.Put(x, 3, 5, "Poteau");
            }
            for (var x = -2; x <= 2; x++) stall.Put(x, 3, 6, "Auvent", Architect.N);
            stall.Put(-1, 1, 5, "Tonneau");
            stall.Put(0, 1, 5, "Table");
            stall.Put(0, 2, 5, "Vasque");
            stall.Put(1, 1, 5, "Caisse");
            stall.Put(1, 2, 5, "Urne");
        }
        foreach (var way in new[] { Architect.N, Architect.S })
        {
            var side = a.At(0, 0, 0, otherFront: way);
            side.Put(-3, 1, 5, "Jardinière", Architect.N);
            side.Put(3, 1, 5, "Jardinière", Architect.N);
            // Des séchoirs à filets.
            side.Put(-5, 1, 4, "Treillis");
            side.Put(-5, 2, 4, "Treillis");
            side.Put(5, 1, 4, "Treillis");
            side.Put(5, 2, 4, "Treillis");
        }
    }

    /// <summary>Un ponton de trois de large, entre le kiosque et la galerie d'une maison.</summary>
    private static void Pontoon(Action<int, int, int, Block> set, Village v, Nest house, int deck)
    {
        var a = new Architect(set, LakeKit, 0, 0, 0);
        double dx = house.X - v.X, dz = house.Z - v.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        var (ux, uz) = (dx / length, dz / length);
        var widest = Math.Max(Math.Abs(ux), Math.Abs(uz));
        var floor = new HashSet<(int, int)>();
        for (var s = 6.5 / widest; s <= length - 4.5 / widest; s += 0.25)
            foreach (var side in new[] { -0.8, 0.0, 0.8 })
                floor.Add(((int)Math.Round(v.X + ux * s - uz * side), (int)Math.Round(v.Z + uz * s + ux * side)));
        foreach (var (x, z) in floor)
        {
            a.Raw(x, deck, z, a.Of("Planches"));
            for (var up = 1; up <= 3; up++) a.Air(x, deck + up, z);
        }
        var count = 0;
        for (var s = 8.0 / widest; s <= length - 6 / widest; s += 1)
        foreach (var side in new[] { -1.9, 1.9 })
        {
            var (x, z) = ((int)Math.Round(v.X + ux * s - uz * side), (int)Math.Round(v.Z + uz * s + ux * side));
            if (floor.Contains((x, z))) continue;
            a.Raw(x, deck, z, a.Of("Rondin"));
            a.Raw(x, deck + 1, z, a.Of("Clôture"));
            if (++count % 5 != 0) continue;
            for (var y = deck - 8; y < deck; y++) a.Raw(x, y, z, a.Of("Rondin"));
            a.Raw(x, deck + 2, z, a.Of("Lampadaire"));
        }
    }
}
