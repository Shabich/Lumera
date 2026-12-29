namespace Lumera.Core;

/// <summary>Le village orune : quatre halles monumentales de granit autour d'une place à fontaine.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La famille « vallées » du catalogue.</summary>
    private const int ValleyKit = 8;

    private void PlaceHalls(Chunk chunk, int ox, int oz, Village v)
    {
        const int Reach = 24;
        if (ox + 15 < v.X - Reach || ox > v.X + Reach || oz + 15 < v.Z - Reach || oz > v.Z + Reach) return;
        var g = v.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        var a = new Architect(Set, ValleyKit, v.X, g, v.Z);

        // On met à niveau : remblai dessous, dégagement dessus.
        void Level(Architect at, int x, int z, string top)
        {
            for (var y = -8; y < 0; y++) at.Put(x, y, z, "Pierre brute");
            at.Put(x, 0, z, top);
            for (var y = 1; y <= 20; y++) at.Air(x, y, z);
        }

        // La place : pavés, grande rosace de mosaïque, bordure gravée.
        for (var z = -8; z <= 8; z++)
        for (var x = -8; x <= 8; x++)
        {
            var d = x * x + z * z;
            Level(a, x, z, d is >= 42 and <= 56 ? "Frise" : d is >= 12 and <= 22 ? "Mosaïque"
                : x == 0 || z == 0 || Math.Abs(x) == Math.Abs(z) ? "Grandes dalles" : (x + z) % 2 == 0 ? "Pavés" : "Carrelage");
        }

        Fountain(a);
        for (var way = 0; way < 4; way++)
        {
            var side = a.At(0, 0, 0, otherFront: way);
            GiantHall(side, Level, way);
        }
        // Les jardins clos aux quatre coins.
        for (var way = 0; way < 4; way++)
            Garden(a.At(0, 0, 0, otherFront: way), Level, way);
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

    /// <summary>Une halle au nord de la place, façade au sud : de z = -9 (façade) à z = -19.</summary>
    private static void GiantHall(Architect a, Action<Architect, int, int, string> level, int use)
    {
        const int W = 6, Front = -9, Back = -19, Mid = -14, H = 8;
        for (var z = Back - 1; z <= Front; z++)
        for (var x = -W - 2; x <= W + 2; x++)
            level(a, x, z, z > Back && Math.Abs(x) < W && z < Front ? (x + z) % 2 == 0 ? "Carrelage" : "Pierre polie" : "Grandes dalles");

        // Les murs : soubassement, briques, chaînes d'angle, frise.
        for (var z = Back; z <= Front; z++)
        for (var x = -W; x <= W; x++)
        {
            if (Math.Abs(x) != W && z != Back && z != Front) continue;
            var corner = Math.Abs(x) == W && (z == Back || z == Front);
            for (var y = 1; y <= H; y++)
                a.Put(x, y, z, corner ? "Grandes dalles" : y == 1 ? "Pierre brute" : y == 2 ? "Pierre polie" : y == H ? "Frise" : "Briques");
        }
        // Les contreforts, coiffés de boules d'angle, et de hauts vitraux entre eux.
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var z in new[] { Front - 1, Mid, Back + 1 })
            {
                var x = side * (W + 1);
                a.Put(x, 1, z, "Grandes dalles");
                for (var y = 2; y <= 5; y++) a.Put(x, y, z, "Briques");
                a.Put(x, 6, z, "Escalier (briques)", side > 0 ? Architect.W : Architect.E);
                a.Put(x, 7, z, "Borne");
            }
            foreach (var z in new[] { Front - 3, Front - 7 })
            for (var dz = 0; dz >= -1; dz--)
            {
                for (var y = 3; y <= 6; y++) a.Put(side * W, y, z + dz, "Vitrail");
                a.Put(side * (W + 1), 2, z + dz, "Corniche", side > 0 ? Architect.W : Architect.E);
                a.Put(side * (W + 1), 7, z + dz, "Corniche", side > 0 ? Architect.W : Architect.E);
            }
        }
        // Le grand portail : cinq de large, voûté, entre deux colonnes et deux gardiens.
        for (var x = -2; x <= 2; x++)
        for (var y = 1; y <= 7; y++)
            a.Air(x, y, Front);
        a.Put(-2, 7, Front, "Arche (côté gauche)");
        a.Put(2, 7, Front, "Arche (côté droit)");
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * 3;
            a.Put(x, 1, Front + 1, "Socle de colonne");
            for (var y = 2; y <= 6; y++) a.Put(x, y, Front + 1, "Colonne cannelée");
            a.Put(x, 7, Front + 1, "Chapiteau");
            a.Put(x, 8, Front + 1, "Urne");
            a.Put(side * 5, 5, Front + 1, "Bannière", Architect.N);
            a.Put(side * 5, 6, Front + 1, "Bannière", Architect.N);
            a.Put(side * 4, 3, Front + 1, "Applique", Architect.N);
            // Un gardien de pierre assis de chaque côté de l'allée.
            a.Put(side * 5, 1, Front + 1, "Pierre ciselée");
            a.Put(side * 5, 2, Front + 1, "Stèle gravée", Architect.N);
        }
        for (var x = -2; x <= 2; x++) a.Put(x, H, Front + 1, "Corniche", Architect.N);
        a.Put(0, H, Front, "Pierre gravée");

        // Le toit à deux pans, percé de son jour, et une cheminée.
        a.At(0, 0, Mid, otherFront: (use + 2) & 3).GableRoof(H + 1, W, 5, "Briques", "Vitrail");
        for (var y = 1; y <= H + 7; y++) a.Put(-4, y, Back + 1, "Briques");
        a.Put(-4, H + 8, Back + 1, "Muret (briques)");
        a.Put(-4, 1, Back + 2, "Brasero");
        a.Put(-4, 2, Back + 1, "Vitre");

        // Au fond, une grande rosace entre deux bannières.
        for (var x = -2; x <= 2; x++)
        for (var y = 3; y <= 7; y++)
            if (Math.Abs(x) + Math.Abs(y - 5) <= 2) a.Put(x, y, Back, "Vitrail");
            else if (Math.Abs(x) + Math.Abs(y - 5) == 3) a.Put(x, y, Back, "Pierre ciselée");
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
        foreach (var z in new[] { Front - 5 })
        foreach (var x in new[] { -1, 1 })
        {
            a.Put(x * 2, H, z, "Poteau");
            a.Put(x * 2, H - 1, z, "Lanterne suspendue");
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
