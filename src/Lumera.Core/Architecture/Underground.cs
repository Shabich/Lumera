namespace Lumera.Core;

public enum DeepKind { Mine, Bibliotheque, Sanctuaire, Nid }

/// <summary>
/// Les lieux enfouis : mines abandonnées, bibliothèques des veilleurs, sanctuaires de cristal et nids de
/// guivres. Chacun se signale en surface par un petit édicule, d'où un puits à lianes descend.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int DeepCell = 192, DeepReach = 24;

    public readonly record struct DeepPlace(DeepKind Kind, int X, int Floor, int Z, int Ground, uint Seed);

    public DeepPlace? DeepIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 110, cx, 0, cz);
        if (r % 100 >= 70) return null;
        var x = cx * DeepCell + 40 + (int)((r >> 8) % 112);
        var z = cz * DeepCell + 40 + (int)((r >> 20) % 112);
        var ground = HeightAt(x, z);
        // Sous la terre ferme, loin des villages et des lacs.
        if (ground is < 200 or > 250 || InVillage(x, z) || Lake(x, z) > 0.2 || Lake(x + 20, z) > 0.2 || Lake(x - 20, z) > 0.2 ||
            Canyon(x, z) > 0.4 || !Level(x, z, 5, 4))
            return null;
        var floor = ground - 34 - (int)((r >> 32) % 18);
        return new((DeepKind)((r >> 40) % 4), x, floor, z, ground, r);
    }

    /// <summary>Les lieux enfouis et les nids de dragons autour d'un point, pour la carte.</summary>
    public IEnumerable<(int X, int Z, bool Nest)> SecretsNear(double px, double pz)
    {
        var (dx0, dz0) = ((int)Math.Floor(px / DeepCell), (int)Math.Floor(pz / DeepCell));
        for (var cz = dz0 - 3; cz <= dz0 + 3; cz++)
        for (var cx = dx0 - 3; cx <= dx0 + 3; cx++)
            if (DeepIn(cx, cz) is { } p) yield return (p.X, p.Z, false);
        var (ix, iz) = ((int)Math.Floor(px / IslandCell), (int)Math.Floor(pz / IslandCell));
        for (var cz = iz - 7; cz <= iz + 7; cz++)
        for (var cx = ix - 7; cx <= ix + 7; cx++)
            if (IslandIn(cx, cz) is { } island && DragonNestOn(island) is { } nest) yield return (nest.X, nest.Z, true);
    }

    private void PlaceDeep(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)DeepCell);
        for (var cz = Cell(oz - DeepReach); cz <= Cell(oz + 15 + DeepReach); cz++)
        for (var cx = Cell(ox - DeepReach); cx <= Cell(ox + 15 + DeepReach); cx++)
        {
            if (DeepIn(cx, cz) is not { } p) continue;
            if (p.X + DeepReach < ox || p.X - DeepReach > ox + 15 || p.Z + DeepReach < oz || p.Z - DeepReach > oz + 15) continue;
            switch (p.Kind)
            {
                case DeepKind.Mine: Mine(chunk, ox, oz, p); break;
                case DeepKind.Bibliotheque: Library(chunk, ox, oz, p); break;
                case DeepKind.Sanctuaire: CrystalShrine(chunk, ox, oz, p); break;
                default: WyvernNest(chunk, ox, oz, p); break;
            }
        }
    }

    private Architect DeepPlan(Chunk chunk, int ox, int oz, int family, int x, int y, int z) =>
        new((bx, by, bz, b) => Put(chunk, bx - ox, by, bz - oz, b), family, x, y, z);

    /// <summary>Un coffre et son contenu : dès qu'on y touche, la zone est sauvegardée et le butin ne revient pas.</summary>
    private static void Treasure(Chunk chunk, int ox, int oz, int x, int y, int z, params (int Item, int Count)[] loot)
    {
        int lx = x - ox, lz = z - oz;
        if (lx is < 0 or > 15 || lz is < 0 or > 15) return;
        chunk.Set(lx, y, lz, Block.Coffre);
        var slots = new Stack?[Chunk.ChestSlots];
        for (var i = 0; i < loot.Length; i++) slots[i * 2 + 1] = new Stack(loot[i].Item, loot[i].Count);
        chunk.Chests[(lx, y, lz)] = slots;
    }

    /// <summary>L'édicule en surface et le puits à lianes jusqu'au sol du lieu.</summary>
    private void Entrance(Chunk chunk, int ox, int oz, int x, int z, int ground, int floor, int family)
    {
        var a = DeepPlan(chunk, ox, oz, family, x, ground, z);
        for (var dz = -3; dz <= 3; dz++)
        for (var dx = -3; dx <= 3; dx++)
        {
            for (var y = -4; y < 0; y++) a.Put(dx, y, dz, "Pierre brute");
            a.Put(dx, 0, dz, Math.Max(Math.Abs(dx), Math.Abs(dz)) == 3 ? "Grandes dalles" : "Pavés");
        }
        // Une clairière autour, pour que l'édicule se voie entre les arbres.
        for (var dz = -6; dz <= 6; dz++)
        for (var dx = -6; dx <= 6; dx++)
            if (dx * dx + dz * dz <= 40)
                for (var y = 2; y <= 14; y++) a.Air(dx, y, dz);
        for (var dz = -3; dz <= 3; dz++)
        for (var dx = -3; dx <= 3; dx++)
            a.Air(dx, 1, dz);
        foreach (var (px, pz) in new[] { (2, 2), (-2, 2), (2, -2), (-2, -2) })
        {
            a.Put(px, 1, pz, "Socle de colonne");
            a.Put(px, 2, pz, "Colonnette");
            a.Put(px, 3, pz, "Chapiteau");
        }
        a.HipRoof(4, 2);
        a.Put(0, 3, 0, "Lanterne suspendue");
        for (var k = -2; k <= 2; k++) a.Put(k, 4, 0, "Poutre", 0);
        a.Put(2, 1, 0, "Tonneau");
        a.Put(-2, 1, 0, "Caisse");

        // Le puits : trois de côté, chemisé, une liane dans un angle.
        for (var y = floor - ground + 1; y <= 0; y++)
        {
            for (var dz = -2; dz <= 2; dz++)
            for (var dx = -2; dx <= 2; dx++)
            {
                var edge = Math.Max(Math.Abs(dx), Math.Abs(dz)) == 2;
                if (!edge) a.Air(dx, y, dz);
                else if (y < 0 && y > floor - ground + 4) a.Put(dx, y, dz, y % 6 == 0 ? "Frise" : "Briques");
            }
            a.Raw(-1, y, -1, Block.Liane);
            if (y % 8 == 0 && y < 0) a.Put(1, y, 1, "Lanterne suspendue");
        }
        a.Raw(-1, 1, -1, Block.Liane);
    }

    private void Mine(Chunk chunk, int ox, int oz, DeepPlace p)
    {
        var a = DeepPlan(chunk, ox, oz, 0, p.X, p.Floor, p.Z);
        // Le carrefour.
        for (var z = -4; z <= 4; z++)
        for (var x = -4; x <= 4; x++)
        {
            a.Put(x, 0, z, (x + z) % 3 == 0 ? "Planches" : "Pavés");
            for (var y = 1; y <= 4; y++) a.Air(x, y, z);
        }
        foreach (var (x, z) in new[] { (4, 4), (-4, 4), (4, -4), (-4, -4) })
        {
            for (var y = 1; y <= 4; y++) a.Put(x, y, z, "Poteau");
            a.Put(x - Math.Sign(x), 4, z - Math.Sign(z), "Lanterne suspendue");
        }
        a.Put(3, 1, 2, "Tonneau");
        a.Put(3, 1, 3, "Caisse");
        a.Put(2, 1, 3, "Caisse");
        a.Put(3, 2, 3, "Bougies");
        a.Raw(-3, 1, 3, Block.Etabli);

        for (var way = 0; way < 4; way++)
        {
            var g = a.At(0, 0, 0, otherFront: way);
            for (var z = 5; z <= 20; z++)
            {
                for (var x = -1; x <= 1; x++)
                {
                    g.Put(x, 0, z, x == 0 ? "Planches" : "Pierre brute");
                    for (var y = 1; y <= 3; y++) g.Air(x, y, z);
                }
                // Des filons dans les parois.
                foreach (var x in new[] { -2, 2 })
                for (var y = 1; y <= 3; y++)
                {
                    var roll = Noise.Hash(Seed + 111, p.X + way * 40 + x, p.Floor + y, p.Z + z) % 100;
                    if (roll < 6) g.Raw(x, y, z, Block.Lunargent);
                    else if (roll < 11) g.Raw(x, y, z, Block.AmbreBraise);
                }
                if (z % 4 != 1) continue;
                // Un boisage tous les quatre pas.
                foreach (var x in new[] { -1, 1 })
                    for (var y = 1; y <= 2; y++) g.Put(x, y, z, "Poteau");
                for (var x = -1; x <= 1; x++) g.Put(x, 3, z, "Rondin");
                if (z % 8 == 1 && Noise.Hash(Seed + 112, p.X, way, z) % 3 != 0) g.Put(0, 2, z, "Lanterne suspendue");
            }
        }
        // Au bout : deux trésors et deux éboulements.
        for (var way = 0; way < 4; way++)
        {
            var g = a.At(0, 0, 0, otherFront: way);
            if (way % 2 != 0)
                for (var x = -1; x <= 1; x++)
                {
                    g.Put(x, 1, 20, "Rocher", x + 1);
                    g.Put(x, 2, 20, x == 0 ? "Galets" : "Stalagmite");
                }
        }
        Treasure(chunk, ox, oz, p.X, p.Floor + 1, p.Z + 20, (Items.PiochePierre, 1), ((int)Block.Lunargent, 4), (Items.Galette, 3));
        Treasure(chunk, ox, oz, p.X, p.Floor + 1, p.Z - 20, ((int)Block.AmbreBraise, 6), ((int)Block.Lanterne, 4), (Items.Baume, 2));
        Entrance(chunk, ox, oz, p.X, p.Z, p.Ground, p.Floor, 0);
    }

    private void Library(Chunk chunk, int ox, int oz, DeepPlace p)
    {
        const int W = 10, D = 8, H = 10;
        var a = DeepPlan(chunk, ox, oz, WatcherKit, p.X, p.Floor, p.Z);
        // La coque : la salle est close, quelle que soit la roche autour.
        for (var z = -D - 1; z <= D + 1; z++)
        for (var x = -W - 1; x <= W + 1; x++)
        for (var y = -1; y <= H + 1; y++)
        {
            var wall = Math.Abs(x) == W + 1 || Math.Abs(z) == D + 1 || y == -1 || y == H + 1;
            if (wall) a.Put(x, y, z, y == H + 1 ? "Briques moussues" : "Briques");
            else if (y > 0) a.Air(x, y, z);
        }
        for (var z = -D; z <= D; z++)
        for (var x = -W; x <= W; x++)
        {
            var d = x * x + z * z;
            a.Put(x, 0, z, d is >= 14 and <= 22 ? "Mosaïque" : x == 0 || z == 0 ? "Pierre gravée" : (x + z) % 2 == 0 ? "Grandes dalles" : "Carrelage");
            a.Put(x, H, z, Math.Abs(x) % 5 == 0 || Math.Abs(z) % 4 == 0 ? "Frise" : "Pierre polie");
        }
        // Les rayonnages, sur deux étages, entre des piliers.
        for (var x = -W; x <= W; x++)
        foreach (var (z, way) in new[] { (-D, Architect.N), (D, Architect.S) })
        for (var y = 1; y <= H - 1; y++)
            if (x % 5 == 0) a.Put(x, y, z, "Pilier");
            else if (y != 5) a.Put(x, y, z, "Bibliothèque", way);
        for (var z = -D + 1; z < D; z++)
        foreach (var (x, way) in new[] { (-W, Architect.W), (W, Architect.E) })
        for (var y = 1; y <= H - 1; y++)
            if (z % 4 == 0) a.Put(x, y, z, "Pilier");
            else if (y != 5) a.Put(x, y, z, "Bibliothèque", way);
        // La galerie à mi-hauteur, sa balustrade, et la liane pour y monter.
        for (var z = -D; z <= D; z++)
        for (var x = -W; x <= W; x++)
        {
            var inner = Math.Max(Math.Abs(x) - (W - 3), Math.Abs(z) - (D - 3));
            if (inner <= 0 || Math.Abs(x) == W || Math.Abs(z) == D) { if (inner > 0) a.Put(x, 5, z, "Planches"); continue; }
            a.Put(x, 5, z, "Parquet");
            if (inner == 1) a.Put(x, 6, z, "Balustrade");
        }
        for (var y = 1; y <= 6; y++) a.Raw(W - 3, y, D - 3, Block.Liane);
        a.Air(W - 3, 7, D - 3);
        // Les grandes colonnes, les lustres et la table des veilleurs.
        foreach (var (x, z) in new[] { (5, 4), (-5, 4), (5, -4), (-5, -4) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= H - 2; y++) a.Put(x, y, z, "Colonne cannelée");
            a.Put(x, H - 1, z, "Chapiteau");
        }
        foreach (var (x, z) in new[] { (0, 0), (5, 0), (-5, 0) })
        {
            a.Put(x, H - 1, z, "Poteau");
            a.Put(x, H - 2, z, "Poteau");
            a.Put(x, H - 3, z, "Lanterne suspendue");
        }
        for (var x = -2; x <= 2; x++)
        {
            a.Put(x, 1, 0, "Table");
            a.Put(x, 2, 0, x % 2 == 0 ? "Bougies" : "Urne");
            a.Put(x, 1, -1, "Chaise", Architect.N);
            a.Put(x, 1, 1, "Chaise", Architect.S);
        }
        foreach (var x in new[] { -4, 4 })
        {
            a.Put(x, 1, -D + 1, "Brasero");
            a.Put(x, 1, D - 1, "Brasero");
        }
        a.Put(0, 1, -D + 1, "Stèle gravée");
        a.Put(2, 1, -D + 1, "Stèle gravée");
        a.Put(-2, 1, -D + 1, "Stèle gravée");
        Treasure(chunk, ox, oz, p.X - 8, p.Floor + 1, p.Z + 5, (Items.Rappel, 3), ((int)Block.Glyphe, 8), (Items.Nectar, 2));
        Treasure(chunk, ox, oz, p.X + 8, p.Floor + 6, p.Z - 6, (Items.Talisman, 1), ((int)Block.Lunargent, 6), ((int)Block.Cristal, 4));
        // Le couloir d'arrivée, depuis le puits, à l'ouest.
        var c = DeepPlan(chunk, ox, oz, WatcherKit, p.X - W - 8, p.Floor, p.Z);
        for (var x = -2; x <= 7; x++)
        for (var z = -2; z <= 2; z++)
        for (var y = 0; y <= 4; y++)
            if (y == 0) c.Put(x, y, z, "Grandes dalles");
            else if (Math.Abs(z) == 2 || y == 4) c.Put(x, y, z, "Briques");
            else c.Air(x, y, z);
        for (var y = 1; y <= 3; y++)
        for (var z = -1; z <= 1; z++)
            c.Air(7, y, z);
        c.Put(3, 3, 0, "Lanterne suspendue");
        Entrance(chunk, ox, oz, p.X - W - 8, p.Z, p.Ground, p.Floor, WatcherKit);
    }

    private void CrystalShrine(Chunk chunk, int ox, int oz, DeepPlace p)
    {
        const int R = 14;
        // Un dôme creusé, hérissé de cristaux, au milieu d'un lac immobile.
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            var flat = x * x + z * z;
            if (flat > R * R) continue;
            var high = (int)Math.Sqrt((R * R - flat) * 0.55) + 1;
            var roll = Noise.Hash(Seed + 113, p.X + x, p.Floor, p.Z + z);
            for (var y = 1; y <= high; y++) Put(chunk, p.X + x - ox, p.Floor + y, p.Z + z - oz, Block.Air);
            var water = flat is > 30 and < 130 && Math.Abs(x) > 1 && Math.Abs(z) > 1;
            Put(chunk, p.X + x - ox, p.Floor, p.Z + z - oz, water ? Block.Eau : Block.Calcaire);
            Put(chunk, p.X + x - ox, p.Floor - 1, p.Z + z - oz, roll % 7 == 0 ? Block.Cristal : Block.Calcaire);
            if (flat < 130) continue;
            if (roll % 6 == 0)
                for (var k = 0; k <= (int)((roll >> 8) % 3); k++) Put(chunk, p.X + x - ox, p.Floor + 1 + k, p.Z + z - oz, Block.Cristal);
            if (roll % 9 == 1)
                for (var k = 0; k <= (int)((roll >> 16) % 3); k++) Put(chunk, p.X + x - ox, p.Floor + high - k, p.Z + z - oz, Block.CristalAzur);
        }
        var a = DeepPlan(chunk, ox, oz, SkyKit, p.X, p.Floor, p.Z);
        // L'île de marbre et son baldaquin.
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
        {
            var d = x * x + z * z;
            if (d <= 30) a.Put(x, 0, z, d is >= 8 and <= 14 ? "Mosaïque" : d > 22 ? "Frise" : "Pierre polie");
        }
        foreach (var (x, z) in new[] { (3, 3), (-3, 3), (3, -3), (-3, -3) })
        {
            a.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= 4; y++) a.Put(x, y, z, "Colonne cannelée");
            a.Put(x, 5, z, "Chapiteau");
            a.Put(x, 6, z, "Grappe de cristaux");
        }
        for (var k = -2; k <= 2; k++)
        {
            a.Put(k, 6, -3, "Frise");
            a.Put(k, 6, 3, "Frise");
            a.Put(-3, 6, k, "Frise");
            a.Put(3, 6, k, "Frise");
        }
        a.Put(0, 1, 0, "Socle de colonne");
        a.Put(0, 2, 0, "Vasque");
        a.Raw(0, 3, 0, Block.Cristal);
        a.Put(0, 5, 0, "Lanterne suspendue");
        Treasure(chunk, ox, oz, p.X, p.Floor + 1, p.Z - 3, ((int)Block.CristalAzur, 12), ((int)Block.Cristal, 8), (Items.Ragout, 3));
        Entrance(chunk, ox, oz, p.X + R + 2, p.Z, HeightAt(p.X + R + 2, p.Z), p.Floor, SkyKit);
        for (var x = R - 2; x <= R + 2; x++)
        for (var z = -1; z <= 1; z++)
        {
            Put(chunk, p.X + x - ox, p.Floor, p.Z + z - oz, Block.Calcaire);
            for (var y = 1; y <= 3; y++) Put(chunk, p.X + x - ox, p.Floor + y, p.Z + z - oz, Block.Air);
        }
    }

    private void WyvernNest(Chunk chunk, int ox, int oz, DeepPlace p)
    {
        const int R = 13;
        void Set(int x, int y, int z, Block b) => Put(chunk, p.X + x - ox, p.Floor + y, p.Z + z - oz, b);
        for (var z = -R; z <= R; z++)
        for (var x = -R; x <= R; x++)
        {
            var flat = x * x + z * z;
            if (flat > R * R) continue;
            var rough = (int)(Noise.Hash(Seed + 114, p.X + x, 0, p.Z + z) % 3);
            var high = (int)Math.Sqrt((R * R - flat) * 0.5) + rough;
            for (var y = 1; y <= high; y++) Set(x, y, z, Block.Air);
            Set(x, 0, z, flat < 60 ? Block.SableAmbre : Block.Basalte);
            var roll = Noise.Hash(Seed + 115, p.X + x, p.Floor, p.Z + z);
            // La couronne du nid : des racines et des os entrelacés.
            if (flat is >= 30 and <= 48)
            {
                Set(x, 1, z, roll % 3 == 0 ? Block.OsFossile : Block.RacineAncienne);
                if (roll % 4 == 1) Set(x, 2, z, Block.RacineAncienne);
            }
            else if (flat > 70 && roll % 23 == 0) Set(x, 1, z, Block.OsFossile);
            else if (flat > 70 && roll % 29 == 1)
                for (var k = 1; k <= 3; k++) Set(x, k, z, Block.Basalte);
        }
        // Les œufs, qui luisent faiblement.
        foreach (var (x, z) in new[] { (-2, -1), (1, -2), (2, 1), (-1, 2) })
        {
            Set(x, 1, z, Block.ChapeauLueur);
            Set(x, 2, z, Block.CristalAzur);
        }
        // Les côtes d'un très vieux festin.
        foreach (var x in new[] { -10, -8 })
        foreach (var side in new[] { -1, 1 })
        {
            for (var y = 1; y <= 4; y++) Set(x, y, side * 4, Block.OsFossile);
            for (var k = 2; k <= 3; k++) Set(x, 5, side * k, Block.OsFossile);
        }
        var a = DeepPlan(chunk, ox, oz, 2, p.X, p.Floor, p.Z);
        foreach (var (x, z) in new[] { (8, 6), (-6, 8), (7, -7), (-7, -7) }) a.Put(x, 1, z, "Grappe de cristaux");
        foreach (var (x, z) in new[] { (10, 2), (3, 10), (-3, -10) }) a.Put(x, 1, z, "Rocher");
        Treasure(chunk, ox, oz, p.X, p.Floor + 1, p.Z, (Items.Ecaille, 2), ((int)Block.AmbreBraise, 8), ((int)Block.Lunargent, 3));
        Entrance(chunk, ox, oz, p.X + R + 1, p.Z, HeightAt(p.X + R + 1, p.Z), p.Floor, 2);
        for (var x = R - 3; x <= R + 1; x++)
        for (var z = -1; z <= 1; z++)
        {
            Set(x, 0, z, Block.Basalte);
            for (var y = 1; y <= 3; y++) Set(x, y, z, Block.Air);
        }
    }
}
