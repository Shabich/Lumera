namespace Lumera.Core;

/// <summary>Le village orune : quatre halles monumentales de granit autour d'une place à fontaine.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La famille « vallées » du catalogue, et celles qui lui font contraste.</summary>
    private const int ValleyKit = 8, DarkKit = 5, WhiteKit = 7, RedKit = 2, GreenKit = 1;

    private void PlaceHalls(Chunk chunk, int ox, int oz, Village v)
    {
        const int Reach = 26;
        if (ox + 15 < v.X - Reach || ox > v.X + Reach || oz + 15 < v.Z - Reach || oz > v.Z + Reach) return;
        var g = v.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        var a = new Architect(Set, ValleyKit, v.X, g, v.Z);

        // On met à niveau : remblai dessous, dégagement dessus.
        void Level(Architect at, int x, int z, string top)
        {
            for (var y = -8; y < 0; y++) at.Put(x, y, z, "Pierre brute");
            at.Put(x, 0, z, top);
            for (var y = 1; y <= 36; y++) at.Air(x, y, z);
        }

        // La place : une grande étoile sombre sur fond de marbre clair, cerclée de rouge.
        var dark = a.At(0, 0, 0, otherFamily: DarkKit);
        var white = a.At(0, 0, 0, otherFamily: WhiteKit);
        var red = a.At(0, 0, 0, otherFamily: RedKit);
        for (var z = -8; z <= 8; z++)
        for (var x = -8; x <= 8; x++)
        {
            var d = x * x + z * z;
            var ray = x == 0 || z == 0 || Math.Abs(x) == Math.Abs(z);
            var (at, top) = d is >= 42 and <= 56 ? (red, "Briques") : d is >= 57 and <= 68 ? (dark, "Frise")
                : ray ? (dark, "Grandes dalles") : d is >= 12 and <= 20 ? (red, "Mosaïque") : (white, "Carrelage");
            Level(at, x, z, top);
        }

        Fountain(a.At(0, 0, 0, otherFamily: WhiteKit));
        for (var way = 0; way < 4; way++)
            GiantHall(a.At(0, 0, 0, otherFront: way), Level, way);
        // Deux tours de guet et deux jardins clos, en diagonale.
        for (var way = 0; way < 4; way++)
            if (way % 2 == 0) Garden(a.At(0, 0, 0, otherFront: way), Level, way);
            else Watchtower(a.At(0, 0, 0, otherFront: way), Level, way == 1 ? RedKit : GreenKit);
    }

    private static void Fountain(Architect a)
    {
        // Le bassin, son rebord, l'eau, puis la colonne et son cristal.
        for (var z = -2; z <= 2; z++)
        for (var x = -2; x <= 2; x++)
        {
            if (Math.Abs(x) == 2 && Math.Abs(z) == 2) { a.Put(x, 1, z, "Borne"); continue; }
            if (Math.Max(Math.Abs(x), Math.Abs(z)) == 2) a.Put(x, 1, z, "Muret (briques)");
            else a.Raw(x, 1, z, Block.Eau);
        }
        a.Put(0, 1, 0, "Pierre ciselée");
        a.Put(0, 2, 0, "Socle de colonne");
        for (var y = 3; y <= 6; y++) a.Put(0, y, 0, "Colonne cannelée");
        a.Put(0, 7, 0, "Chapiteau");
        a.Put(0, 8, 0, "Vasque");
        a.Put(0, 9, 0, "Grappe de cristaux");
        foreach (var (x, z) in new[] { (5, 5), (-5, 5), (5, -5), (-5, -5) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            a.Put(x, 2, z, "Colonnette");
            a.Put(x, 3, z, "Brasero");
        }
    }

    /// <summary>Une tour de guet au coin nord-est : pied sombre, fût blanc à colombages, haute flèche.</summary>
    private static void Watchtower(Architect a, Action<Architect, int, int, string> level, int roofKit)
    {
        const int Cx = 13, Cz = -13, R = 3, Top = 20;
        var dark = a.At(0, 0, 0, otherFamily: DarkKit);
        var white = a.At(0, 0, 0, otherFamily: WhiteKit);
        var roof = a.At(Cx, 0, Cz, otherFamily: roofKit);
        for (var z = Cz - R - 2; z <= Cz + R + 2; z++)
        for (var x = Cx - R - 2; x <= Cx + R + 2; x++)
            level(dark, x, z, "Grandes dalles");
        for (var y = 1; y <= Top; y++)
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            if (Math.Abs(x) != R && Math.Abs(z) != R) continue;
            var corner = Math.Abs(x) == R && Math.Abs(z) == R;
            if (y <= 6) dark.Put(Cx + x, y, Cz + z, corner ? "Grandes dalles" : "Briques");
            else if (corner || y is 7 or 13 or Top) a.Put(Cx + x, y, Cz + z, "Rondin");
            else white.Put(Cx + x, y, Cz + z, (x == 0 || z == 0) && y is >= 9 and <= 11 or >= 15 and <= 18 ? "Vitrail" : "Petites briques");
        }
        // La porte, le chemin de ronde en encorbellement et ses braseros.
        for (var y = 1; y <= 4; y++) a.Air(Cx, y, Cz + R);
        for (var z = -R - 1; z <= R + 1; z++)
        for (var x = -R - 1; x <= R + 1; x++)
            if (Math.Max(Math.Abs(x), Math.Abs(z)) == R + 1)
            {
                dark.Put(Cx + x, Top - 6, Cz + z, "Dalle (briques)", 1);
                if (Math.Abs(x) == R + 1 && Math.Abs(z) == R + 1) a.Put(Cx + x, Top - 5, Cz + z, "Brasero");
                else a.Put(Cx + x, Top - 5, Cz + z, "Clôture");
            }
        var height = roof.HipRoof(Top + 1, R);
        a.Put(Cx, height + 1, Cz, "Poteau");
        a.Put(Cx, height + 2, Cz, "Poteau");
        a.Put(Cx, height + 3, Cz, "Grappe de cristaux");
    }

    /// <summary>Une halle au nord de la place, façade au sud : de z = -9 (façade) à z = -21.</summary>
    private static void GiantHall(Architect a, Action<Architect, int, int, string> level, int use)
    {
        const int W = 6, Front = -9, Back = -19, Mid = -14, H = 9;
        var dark = a.At(0, 0, 0, otherFamily: DarkKit);
        var white = a.At(0, 0, 0, otherFamily: WhiteKit);
        // Nord et sud coiffés de rouge, est et ouest de vert.
        var tiles = a.At(0, 0, 0, otherFamily: use % 2 == 0 ? RedKit : GreenKit);
        var cloth = a.At(0, 0, 0, otherFamily: use % 2 == 0 ? RedKit : WhiteKit);
        for (var z = Back - 1; z <= Front; z++)
        for (var x = -W - 2; x <= W + 2; x++)
        {
            var inside = z > Back && Math.Abs(x) < W && z < Front;
            level(inside ? a : dark, x, z, inside ? (x + z) % 2 == 0 ? "Parquet" : "Planches" : "Grandes dalles");
        }

        // Les murs : haut soubassement violet, puis marbre blanc barré de cèdre.
        for (var z = Back; z <= Front; z++)
        for (var x = -W; x <= W; x++)
        {
            if (Math.Abs(x) != W && z != Back && z != Front) continue;
            var along = Math.Abs(x) == W ? z - Back : x + W;
            var post = along % 4 == 0 || (Math.Abs(x) == W && (z == Back || z == Front));
            for (var y = 1; y <= H; y++)
                if (y <= 2) dark.Put(x, y, z, post ? "Grandes dalles" : "Briques");
                else if (y == 3) dark.Put(x, y, z, "Frise");
                else if (post || y is 7 or H) a.Put(x, y, z, "Rondin");
                else white.Put(x, y, z, "Petites briques");
        }
        // Les contreforts sombres à chapeau blanc, et les fenêtres à vitraux sous leurs linteaux.
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var z in new[] { Front - 1, Mid, Back + 1 })
            {
                var x = side * (W + 1);
                for (var y = 1; y <= 5; y++) dark.Put(x, y, z, y == 1 ? "Grandes dalles" : "Briques");
                white.Put(x, 6, z, "Escalier (briques)", side > 0 ? Architect.W : Architect.E);
            }
            foreach (var z in new[] { Front - 3, Front - 7 })
            {
                for (var y = 4; y <= 6; y++)
                {
                    a.Put(side * W, y, z, "Vitrail");
                    a.Put(side * W, y, z - 1, "Vitrail");
                }
                foreach (var dz in new[] { 0, -1 })
                    dark.Put(side * (W + 1), 3, z + dz, "Dalle (briques)", 1);
            }
        }
        // Le grand portail : cinq de large sous une voûte sombre qui s'avance.
        for (var x = -2; x <= 2; x++)
        for (var y = 1; y <= 7; y++)
            a.Air(x, y, Front);
        a.Put(-2, 7, Front, "Arche (côté gauche)");
        a.Put(2, 7, Front, "Arche (côté droit)");
        for (var y = 1; y <= 8; y++)
        foreach (var side in new[] { -1, 1 })
            dark.Put(side * 3, y, Front + 1, y == 8 ? "Frise" : "Grandes dalles");
        for (var x = -3; x <= 3; x++) dark.Put(x, 8, Front + 1, "Frise");
        for (var x = -2; x <= 2; x++) dark.Put(x, 9, Front + 1, Math.Abs(x) == 2 ? "Dalle (briques)" : "Briques");
        dark.Put(0, 10, Front + 1, "Pierre ciselée");
        dark.Put(0, 11, Front + 1, "Borne");

        foreach (var side in new[] { -1, 1 })
        {
            // Une longue tenture de couleur de chaque côté, et un brasero au pied.
            for (var y = 4; y <= 8; y++) cloth.Put(side * 5, y, Front + 1, y is 4 or 8 ? "Étoffe brodée" : "Étoffe");
            a.Put(side * 4, 3, Front + 1, "Applique", Architect.N);
            dark.Put(side * 4, 1, Front + 2, "Socle de colonne");
            a.Put(side * 4, 2, Front + 2, "Brasero");
            // Un gardien géant de pierre blanche : jambes, torse, épaules, tête et lance.
            var x = side * 7;
            dark.Put(x, 1, Front + 1, "Grandes dalles");
            white.Put(x, 2, Front + 1, "Pilier");
            white.Put(x, 3, Front + 1, "Pilier");
            white.Put(x, 4, Front + 1, "Pierre ciselée");
            white.Put(x - 1, 4, Front + 1, "Dalle (pierre polie)", 1);
            white.Put(x + 1, 4, Front + 1, "Dalle (pierre polie)", 1);
            white.Put(x, 5, Front + 1, "Pierre ciselée");
            white.Put(x, 6, Front + 1, "Chapiteau");
            for (var y = 2; y <= 7; y++) a.Put(x + side, y, Front + 1, "Poteau");
            a.Put(x + side, 8, Front + 1, "Grappe de cristaux");
        }

        // Le grand toit pentu, ses pignons à colombages et leur rosace.
        tiles.At(0, 0, Mid).GableRoof(H + 1, W, 5, "Planches", "Vitrail");
        foreach (var z in new[] { Back, Front })
        {
            for (var k = 0; k <= W; k++)
            for (var x = -(W - k); x <= W - k; x++)
                if (k is 0 || Math.Abs(x) == W - k || x == 0) a.Put(x, H + 1 + k, z, "Rondin");
                else white.Put(x, H + 1 + k, z, "Petites briques");
            for (var x = -2; x <= 2; x++)
            for (var y = -2; y <= 2; y++)
                if (Math.Abs(x) + Math.Abs(y) <= 2) a.Put(x, H + 3 + y, z, "Vitrail");
        }
        // Deux lucarnes sur chaque versant.
        foreach (var side in new[] { -1, 1 })
        foreach (var z in new[] { Mid - 2, Mid + 2 })
        {
            var x = side * 5;
            white.Put(x, H + 3, z, "Petites briques");
            a.Put(x + side, H + 3, z, "Vitrail");
            a.Put(x + side, H + 2, z, "Dalle (planches)", 1);
            tiles.Put(x, H + 4, z, "Tuiles");
            tiles.Put(x + side, H + 4, z, "Dalle (tuiles)");
            tiles.Put(x + side, H + 3, z - 1, "Dalle (tuiles)", 1);
            tiles.Put(x + side, H + 3, z + 1, "Dalle (tuiles)", 1);
        }
        // Une haute cheminée sombre, qui dépasse le faîte.
        for (var y = 1; y <= H + 9; y++) dark.Put(-4, y, Back - 1, "Briques");
        dark.Put(-4, H + 10, Back - 1, "Muret (briques)");
        a.Put(-4, 1, Back + 1, "Brasero");

        // Au fond, deux bannières.
        foreach (var x in new[] { -3, 3 })
        foreach (var y in new[] { 4, 5 })
            a.Put(x, y, Back + 1, "Bannière", Architect.N);

        // L'intérieur, à la taille des géants.
        foreach (var x in new[] { -3, 3 })
        foreach (var z in new[] { Front - 3, Front - 7 })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= H - 1; y++) a.Put(x, y, z, "Pilier");
            a.Put(x, H, z, "Chapiteau");
        }
        for (var z = Back + 1; z < Front; z++)
        {
            a.Put(0, 1, z, "Tapis");
            a.Put(-1, 1, z, "Tapis");
            a.Put(1, 1, z, "Tapis");
        }
        for (var x = -W + 1; x < W; x++)
        {
            a.Put(x, H, Front - 3, "Poutre", 0);
            a.Put(x, H, Front - 7, "Poutre", 0);
        }
        foreach (var x in new[] { -2, 2 })
        {
            a.Put(x, H, Front - 5, "Poteau");
            a.Put(x, H - 1, Front - 5, "Lanterne suspendue");
        }
        switch (use)
        {
            case 0: // la grande table
                for (var z = Front - 7; z <= Front - 3; z++)
                {
                    a.Put(4, 2, z, "Table");
                    a.Put(4, 1, z, "Poteau");
                    a.Put(4, 3, z, z % 2 == 0 ? "Bougies" : "Urne");
                    a.Put(5, 1, z, "Banc", Architect.E);
                    a.Put(-5, 1, z, z % 2 == 0 ? "Tonneau" : "Caisse");
                }
                a.Raw(0, 1, Back + 1, Block.Four);
                break;
            case 1: // l'atelier
                for (var z = Front - 7; z <= Front - 3; z++)
                {
                    a.Put(5, 1, z, z % 2 == 0 ? "Étoffe" : "Étoffe brodée");
                    a.Put(5, 2, z, "Tapis");
                    a.Put(-5, 1, z, "Table");
                    a.Put(-5, 3, z, "Applique", Architect.W);
                }
                a.Raw(0, 1, Back + 1, Block.Table);
                break;
            case 2: // la mémoire : des murs de livres
                for (var z = Back + 1; z < Front - 1; z++)
                for (var y = 1; y <= 4; y++)
                {
                    a.Put(-5, y, z, "Bibliothèque", Architect.W);
                    a.Put(5, y, z, "Bibliothèque", Architect.E);
                }
                a.Raw(0, 1, Back + 1, Block.Coffre);
                a.Put(1, 1, Back + 1, "Stèle gravée");
                a.Put(-1, 1, Back + 1, "Stèle gravée");
                break;
            default: // les dortoirs
                foreach (var z in new[] { Front - 2, Front - 5, Front - 8 })
                for (var x = 4; x <= 5; x++)
                {
                    a.Put(x, 1, z, "Étoffe");
                    a.Put(-x, 1, z, "Étoffe");
                    a.Put(x, 1, z - 1, "Coussin");
                    a.Put(-x, 1, z - 1, "Coussin");
                }
                a.Raw(0, 1, Back + 1, Block.Etabli);
                break;
        }
    }

    /// <summary>Un jardin clos, au nord-est : murets, allée, cultures et un arbre taillé.</summary>
    private static void Garden(Architect a, Action<Architect, int, int, string> level, int corner)
    {
        const int From = 9, To = 15;
        for (var z = -To; z <= -From; z++)
        for (var x = From; x <= To; x++)
        {
            var rim = x is From or To || z == -From || z == -To;
            level(a, x, z, rim ? "Briques moussues" : x == 12 || z == -12 ? "Pavés" : "Pierre brute");
            if (rim)
            {
                // Une ouverture vers la place.
                if (!(x == From && z == -12) && !(z == -From && x == 12)) a.Put(x, 1, z, "Muret (pavés)");
            }
            else if (x != 12 && z != -12)
            {
                a.Raw(x, 0, z, Block.Terre);
                a.Raw(x, 1, z, corner % 2 == 0 ? Block.BleMur : Block.BuissonBaies);
            }
        }
        a.Put(12, 1, -12, "Socle de colonne");
        a.Put(12, 2, -12, "Poteau");
        a.Put(12, 3, -12, "Lampadaire");
        foreach (var (x, z) in new[] { (From, -From), (To, -From), (From, -To), (To, -To) })
        {
            a.Put(x, 1, z, "Pilier");
            a.Put(x, 2, z, "Urne");
        }
    }
}
