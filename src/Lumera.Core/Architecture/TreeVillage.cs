namespace Lumera.Core;

/// <summary>Le village kitsa : des pavillons de bois perchés autour d'un arbre colossal, reliés par des passerelles.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La famille « jungle » du catalogue.</summary>
    private const int JungleKit = 1;

    private void PlaceTreeVillage(Chunk chunk, int ox, int oz, Village v)
    {
        foreach (var lantern in v.Lanterns) Put(chunk, lantern.X - ox, lantern.Y, lantern.Z - oz, Block.LanternePerdue);
        if (ox + 15 < v.X - VillageRadius || ox > v.X + VillageRadius || oz + 15 < v.Z - VillageRadius || oz > v.Z + VillageRadius)
            return;

        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        var deck = v.Ground + 9;

        GreatTree(new Architect(Set, JungleKit, v.X, v.Ground, v.Z), deck - v.Ground);
        foreach (var nest in v.Nests)
        {
            // La porte regarde l'arbre.
            int dx = v.X - nest.X, dz = v.Z - nest.Z;
            var front = Math.Abs(dx) > Math.Abs(dz) ? dx > 0 ? Architect.E : Architect.W : dz > 0 ? Architect.S : Architect.N;
            Pavilion(new Architect(Set, JungleKit, nest.X, nest.Y, nest.Z, front), nest, v.Ground);
        }
        // Les passerelles en dernier : elles ouvrent les garde-corps.
        foreach (var nest in v.Nests) Footbridge(Set, v, nest, deck);

        // La liane pour monter depuis le sol, au bord de la place.
        for (var y = v.Ground + 1; y <= deck + 2; y++) Set(v.X + 4, y, v.Z + 4, Block.Liane);
    }

    /// <summary>L'arbre du village : racines, place en mosaïque, garde-corps, et une ramure chargée de lanternes.</summary>
    private static void GreatTree(Architect a, int deck)
    {
        const int R = 8;
        static bool Inside(int x, int z, int r) => x * x + z * z <= r * r + r / 2;

        for (var y = 1; y <= deck + 7; y++)
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
            if (Inside(x, z, R)) a.Air(x, deck + y - deck, z);

        // Le tronc, évasé au pied et noueux.
        for (var y = -2; y <= 30; y++)
        {
            var r = y <= 0 ? 4 : y <= 2 ? 3 : y < 24 ? 2 : 1;
            for (var z = -r; z <= r; z++)
            for (var x = -r; x <= r; x++)
                if (Inside(x, z, r)) a.Raw(x, y, z, Block.TroncVoute);
        }
        // Quatre grosses racines en gradins.
        for (var way = 0; way < 4; way++)
        {
            var arm = a.At(0, 0, 0, otherFront: way);
            for (var step = 3; step <= 6; step++)
            {
                for (var y = 0; y <= (6 - step) / 1; y++) arm.Raw(0, y, step, Block.TroncVoute);
                arm.Put(0, 7 - step, step, "Escalier (planches)", Architect.N);
            }
        }

        // La place : étoile de parquet et d'écorce, bord en poutres.
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            if (!Inside(x, z, R) || Inside(x, z, 2)) continue;
            var d = x * x + z * z;
            var piece = !Inside(x, z, R - 1) ? "Rondin" : d is >= 18 and <= 28 ? "Mosaïque" : x == 0 || z == 0 || Math.Abs(x) == Math.Abs(z) ? "Lambris" : "Parquet";
            a.Put(x, deck, z, piece);
            if (!Inside(x, z, R - 1))
            {
                a.Put(x, deck + 1, z, "Clôture");
                // Sous le bord, une dalle haute qui fait corniche.
                a.Put(x, deck - 1, z, "Dalle (planches)", 1);
            }
        }
        // Les jambes de force, sous le plancher.
        for (var way = 0; way < 4; way++)
        {
            var arm = a.At(0, 0, 0, otherFront: way);
            for (var k = 0; k < 4; k++)
            {
                arm.Put(0, deck - 1 - k, 6 - k, "Escalier (planches)", Architect.S | 4);
                arm.Put(0, deck - 1 - k, 5 - k, "Planches");
            }
        }
        // Autour de la place : lampadaires, bancs tournés vers le tronc, bannières contre l'arbre.
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) })
        {
            a.Put(x, deck + 1, z, "Poteau");
            a.Put(x, deck + 2, z, "Lampadaire");
        }
        for (var way = 0; way < 4; way++)
        {
            var side = a.At(0, deck, 0, otherFront: way);
            side.Put(-1, 1, 3, "Banc", Architect.N);
            side.Put(0, 1, 3, "Banc", Architect.N);
            side.Put(1, 1, 3, "Jardinière", Architect.N);
            side.Put(0, 3, 3, "Bannière", Architect.N);
            side.Put(0, 4, 3, "Applique", Architect.N);
        }

        // La ramure : des disques irréguliers, des lanternes et des lianes qui pendent.
        ReadOnlySpan<(int Y, int R)> crown = [(24, 7), (25, 11), (26, 13), (27, 12), (28, 11), (29, 12), (30, 10), (31, 8), (32, 5), (33, 2)];
        foreach (var (y, r) in crown)
            for (var z = -r - 1; z <= r + 1; z++)
            for (var x = -r - 1; x <= r + 1; x++)
            {
                var ragged = (int)(Noise.Hash(77, x, y / 2, z) % 3) - 1;
                if (x * x + z * z > (r + ragged) * (r + ragged) || Inside(x, z, 1) && y < 30) continue;
                a.Raw(x, y, z, Block.FeuillageVoute);
            }
        // Les maîtresses branches.
        for (var way = 0; way < 4; way++)
        {
            var arm = a.At(0, 0, 0, otherFront: way);
            for (var k = 2; k <= 9; k++) arm.Raw(k % 2, 20 + k / 2, k, Block.TroncVoute);
            for (var chain = 23; chain >= 20; chain--) arm.Put(1, chain, 9, "Poteau");
            arm.Put(1, 19, 9, "Lanterne suspendue");
        }
        for (var i = 0; i < 40; i++)
        {
            var h = Noise.Hash(78, i, 0, 0);
            var angle = h % 628 / 100.0;
            var reach = 7 + (int)((h >> 10) % 5);
            int x = (int)Math.Round(Math.Cos(angle) * reach), z = (int)Math.Round(Math.Sin(angle) * reach);
            a.Raw(x, 24, z, Block.FeuillageVoute);
            var length = 1 + (int)((h >> 16) % 4);
            for (var k = 1; k <= length; k++) a.Put(x, 24 - k, z, "Liane");
        }
    }

    /// <summary>Un pavillon : plancher sur consoles, galerie, murs à colombages, fenêtres à volets, toit de jaspe.</summary>
    private void Pavilion(Architect a, Nest nest, int ground)
    {
        const int Deck = 5, Half = 3;
        a.Clear(-Deck, 1, -Deck, Deck, 11, Deck);

        // Le tronc porteur et ses contreforts.
        for (var y = ground - 6 - nest.Y; y < 0; y++)
        {
            a.Raw(0, y, 0, Block.TroncVoute);
            if (y < ground - nest.Y + 3)
                foreach (var (x, z) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) a.Raw(x, y, z, Block.TroncVoute);
        }
        for (var way = 0; way < 4; way++)
        {
            var arm = a.At(0, 0, 0, otherFront: way);
            for (var k = 1; k <= 4; k++) arm.Put(0, k - 5, k, "Escalier (planches)", Architect.S | 4);
            for (var k = 1; k <= 3; k++) arm.Put(0, k - 4, k, "Planches");
        }

        // Plancher : un tapis de parquet, une bordure de rondins, des corniches dessous.
        foreach (var r in new[] { 0, 1, 2, 3, 4, 5 })
            foreach (var (x, z, outward, along) in Architect.Ring(r))
            {
                                a.Put(x, 0, z, r == Deck ? "Rondin" : r >= Half ? "Planches" : "Parquet");
                if (r == Deck) a.Put(x, -1, z, "Dalle (planches)", 1);
                // Le garde-corps.
                if (r == Deck) a.Put(x, 1, z, "Clôture");
            }
        a.Put(0, 0, 0, "Mosaïque");
        // Aux angles du garde-corps : la galerie reste libre tout autour.
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) })
        {
            a.Put(x, 1, z, "Poteau");
            a.Put(x, 2, z, "Lampadaire");
        }

        // Les murs : un soubassement de lambris, du colombage, des poteaux d'angle en rondins.
        foreach (var (x, z, outward, along) in Architect.Ring(Half))
        {
            var corner = Math.Abs(x) == Half && Math.Abs(z) == Half;
            for (var y = 1; y <= 4; y++)
                a.Put(x, y, z, corner ? "Rondin" : y == 1 ? "Lambris" : y == 4 ? "Planches" : Math.Abs(along) == 2 ? "Colombage croisé" : "Colombage");
        }
        // Sur chaque côté, sauf la façade : une fenêtre, ses volets, sa jardinière.
        foreach (var way in new[] { Architect.N, Architect.E, Architect.W })
        {
            var wall = a.At(0, 0, 0, otherFront: way);
            // « wall » a cette façade au sud.
            wall.Put(0, 2, Half, "Fenêtre à croisillons", Architect.N);
            wall.Put(0, 3, Half, "Fenêtre à croisillons", Architect.N);
            wall.Put(-1, 2, Half + 1, "Volets", Architect.N);
            wall.Put(-1, 3, Half + 1, "Volets", Architect.N);
            wall.Put(1, 2, Half + 1, "Volets", Architect.N);
            wall.Put(1, 3, Half + 1, "Volets", Architect.N);
            wall.Put(0, 1, Half + 1, "Jardinière", Architect.N);
            wall.Put(0, 4, Half + 1, "Auvent", Architect.N);
            wall.Put(-2, 3, Half + 1, "Applique", Architect.N);
        }
        // La façade : une large porte en arche, centrée, entre deux bannières.
        for (var x = -1; x <= 1; x++)
        for (var y = 1; y <= 3; y++)
            a.Air(x, y, Half);
        a.Put(-1, 3, Half, "Arche (côté gauche)");
        a.Put(1, 3, Half, "Arche (côté droit)");
        foreach (var x in new[] { -2, 2 })
        {
            a.Put(x, 1, Half, "Rondin");
            a.Put(x, 2, Half, "Rondin");
            a.Put(x, 3, Half, "Rondin");
            a.Put(x, 3, Half + 1, "Bannière", Architect.N);
            a.Put(x, 1, Half + 1, "Haute fleur");
        }
        foreach (var x in new[] { -3, 3 }) a.Put(x, 3, Half + 1, "Applique", Architect.N);
        for (var x = -1; x <= 1; x++) a.Put(x, 4, Half + 1, "Auvent", Architect.N);

        // La frise sous le toit, puis le toit et son épi.
        foreach (var (x, z, _, _) in Architect.Ring(Half)) a.Put(x, 5, z, "Rondin");
        var top = a.HipRoof(5, Half);
        a.Put(0, top + 1, 0, "Colonnette");
        a.Put(0, top + 2, 0, "Grappe de cristaux");
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) }) a.Put(x, 4, z, "Lanterne suspendue");

        // La charpente apparente et la lampe du plafond.
        for (var i = -2; i <= 2; i++) a.Put(i, 5, 0, "Poutre", 0);
        a.Put(0, 4, 0, "Lanterne suspendue");

        Furnish(a, nest.Job);
    }

    /// <summary>L'intérieur dit le métier de celui qui vit là. Le centre reste libre.</summary>
    private static void Furnish(Architect a, Job job)
    {
        for (var z = -1; z <= 1; z++)
        for (var x = -1; x <= 1; x++)
            a.Put(x, 1, z, "Tapis");
        switch (job)
        {
            case Job.Cuisine:
                a.Raw(-2, 1, -2, Block.Four);
                a.Put(-1, 1, -2, "Caisse");
                a.Put(0, 1, -2, "Tonneau");
                a.Put(2, 1, -2, "Tonneau");
                a.Put(2, 2, -2, "Bougies");
                a.Put(-2, 1, 0, "Table");
                a.Put(-2, 2, 0, "Urne");
                a.Put(-2, 1, 1, "Tabouret");
                a.Put(2, 1, 0, "Table");
                a.Put(2, 1, 1, "Chaise", Architect.S);
                a.Put(1, 3, -2, "Applique", Architect.N);
                break;
            case Job.Tissage:
                a.Put(-2, 1, -2, "Étoffe");
                a.Put(-2, 2, -2, "Étoffe brodée");
                a.Put(-1, 1, -2, "Étoffe brodée");
                a.Put(1, 1, -2, "Treillis");
                a.Put(1, 2, -2, "Treillis");
                a.Put(2, 1, -2, "Caisse");
                a.Put(-2, 1, 0, "Table");
                a.Put(-2, 1, 1, "Chaise", Architect.S);
                a.Put(2, 1, 0, "Coussin");
                a.Put(2, 1, 1, "Coussin");
                a.Put(-2, 3, 0, "Bannière", Architect.W);
                a.Put(2, 3, 0, "Bannière", Architect.E);
                break;
            case Job.Memoire:
                foreach (var x in new[] { -2, -1, 1, 2 })
                {
                    a.Put(x, 1, -2, "Bibliothèque", Architect.N);
                    a.Put(x, 2, -2, "Bibliothèque", Architect.N);
                    a.Put(x, 3, -2, "Bibliothèque", Architect.N);
                }
                a.Put(0, 1, -2, "Stèle gravée");
                a.Raw(-2, 1, 0, Block.Coffre);
                a.Put(2, 1, 0, "Table");
                a.Put(2, 2, 0, "Bougies");
                a.Put(2, 1, 1, "Chaise", Architect.S);
                a.Put(-2, 1, 1, "Coussin");
                break;
            default:
                a.Raw(-2, 1, -2, Block.Lit);
                a.Raw(-1, 1, -2, Block.Lit);
                a.Put(0, 1, -2, "Bibliothèque", Architect.N);
                a.Put(1, 1, -2, "Table");
                a.Put(1, 2, -2, "Bougies");
                a.Put(2, 1, -2, "Haute fleur");
                a.Put(2, 1, 0, "Banc", Architect.E);
                a.Put(-2, 1, 1, "Vasque");
                a.Put(2, 1, 1, "Coussin");
                break;
        }
    }

    /// <summary>La passerelle : planches à la demi-hauteur, garde-corps, une lanterne de temps en temps.</summary>
    private static void Footbridge(Action<int, int, int, Block> set, Village v, Nest nest, int deck)
    {
        var a = new Architect(set, JungleKit, 0, 0, 0);
        double dx = nest.X - v.X, dz = nest.Z - v.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        var (ux, uz) = (dx / length, dz / length);
        // De la place jusqu'au bord de la galerie du pavillon.
        var end = length - 4.5 / Math.Max(Math.Abs(ux), Math.Abs(uz));
        var floor = new Dictionary<(int, int), double>();
        var rails = new List<(int X, int Z, int Y, int Step)>();
        for (var s = 7.0; s <= end; s += 0.25)
        {
            var t = Math.Clamp((s - 7.5) / Math.Max(1, end - 8), 0, 1);
            var top = Math.Round((deck + 1 + (nest.Y - deck) * t) * 2) / 2;
            foreach (var side in new[] { -0.6, 0.0, 0.6 })
                floor.TryAdd(((int)Math.Round(v.X + ux * s - uz * side), (int)Math.Round(v.Z + uz * s + ux * side)), top);
            foreach (var side in new[] { -1.7, 1.7 })
                rails.Add(((int)Math.Round(v.X + ux * s - uz * side), (int)Math.Round(v.Z + uz * s + ux * side), (int)Math.Ceiling(top), (int)s));
        }
        foreach (var ((x, z), top) in floor)
        {
            var y = (int)Math.Floor(top);
            a.Raw(x, y - 1, z, a.Of("Planches"));
            a.Raw(x, y, z, top > y ? a.Of("Dalle (planches)") : Block.Air);
            a.Raw(x, y - 2, z, a.Of("Dalle (planches)", 1));
            for (var up = 1; up <= 3; up++) a.Air(x, y + up, z);
        }
        foreach (var (x, z, y, step) in rails)
        {
            if (floor.ContainsKey((x, z))) continue;
            a.Raw(x, y - 1, z, a.Of("Rondin"));
            a.Raw(x, y, z, a.Of("Clôture"));
            if (step % 5 == 0) a.Raw(x, y + 1, z, a.Of("Lampadaire"));
        }
    }
}
