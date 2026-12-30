namespace Lumera.Core;

/// <summary>Les contrées des fonds marins (mondes au relief 4).</summary>
public enum SeaZone { Aucune, Corail, Varech, Coquilles, Jardins, Fosse }

/// <summary>
/// Les abysses : la mer creusée par endroits, et cinq contrées au fond (forêts de corail, cathédrales
/// de varech, champs de coquilles géantes, jardins engloutis, fosse aux cheminées).
/// Rien de tout cela dans les mondes d'avant le relief 4 : leur fond ne change pas.
/// </summary>
public sealed partial class TerrainGenerator
{
    public const int SeaRelief = 4;

    private bool HasAbysses => Relief >= SeaRelief;

    /// <summary>À partir de cette profondeur d'eau, on est dans les abysses : la vie et les galeries des fonds.</summary>
    public const int AbyssDepth = 32;

    /// <summary>
    /// La mer au large se creuse en grands bassins, traversés de fosses. Les côtes et les petits fonds ne
    /// bougent pas : la pente ne commence que là où la mer d'origine avait déjà sept blocs d'eau.
    /// </summary>
    private int DeepenSea(int x, int z, int height)
    {
        var depth = WorldConst.SeaLevel - height;
        if (depth <= 7 || Lake(x, z) > 0.3) return height;
        var open = Math.Clamp((depth - 7) / 14.0, 0, 1);
        open = open * open * (3 - 2 * open);
        var basin = Math.Clamp((Noise.Value2(Seed + 305, x, z, 380) - 20000) / 16000.0, 0, 1);
        var extra = (int)(open * (18 + 22 * basin) + TrenchAt(x, z) * 24 * Math.Clamp((depth - 14) / 12.0, 0, 1));
        // Jamais plus de 84 blocs d'eau là où la mer d'origine était moins creuse.
        return Math.Min(height, Math.Max(height - extra, WorldConst.SeaLevel - 84));
    }

    /// <summary>0 hors des fosses, 1 au plus creux ; les bords tombent vite.</summary>
    private double TrenchAt(int x, int z)
    {
        var ridge = Math.Abs(Noise.Value2(Seed + 302, x, z, 230) - 32768);
        if (ridge >= 4200) return 0;
        var t = (4200 - ridge) / 3000.0;
        t = Math.Min(t, 1);
        return t * t * (3 - 2 * t);
    }

    public SeaZone SeaZoneAt(int x, int z) => HasAbysses ? SeaZoneAt(x, z, HeightAt(x, z)) : SeaZone.Aucune;

    /// <summary>
    /// La contrée où vivent les bêtes des fonds : dans un monde d'avant les abysses, le décor manque mais
    /// les grandes profondeurs sont là, et elles les accueillent aussi.
    /// </summary>
    public SeaZone DwellingZoneAt(int x, int z) => SeaZoneAt(x, z, HeightAt(x, z));

    private SeaZone SeaZoneAt(int x, int z, int floor)
    {
        var depth = WorldConst.SeaLevel - floor;
        if (depth < AbyssDepth || Lake(x, z) > 0.4) return SeaZone.Aucune;
        if (depth >= 50 && TrenchAt(x, z) > 0.45) return SeaZone.Fosse;
        // Un bruit fin brouille les frontières.
        var n = Noise.Value2(Seed + 300, x, z, 150) + (Noise.Value2(Seed + 303, x, z, 17) - 32768) / 8;
        var m = Noise.Value2(Seed + 301, x, z, 170) + (Noise.Value2(Seed + 304, x, z, 19) - 32768) / 8;
        if (n < 29000) return SeaZone.Corail;
        if (n > 37500) return SeaZone.Varech;
        return m < 32768 ? SeaZone.Coquilles : SeaZone.Jardins;
    }

    private static readonly Block[] CoralPlants = [Block.CorailRose, Block.CorailBleu, Block.CorailBraise, Block.CorailTube, Block.AnemoneMarine, Block.EventailAbyssal];

    /// <summary>Le sol et les petites choses d'une colonne de mer.</summary>
    private void PlaceSeaColumn(Chunk chunk, int x, int z, int wx, int wz, int floor)
    {
        var zone = SeaZoneAt(wx, wz, floor);
        if (zone == SeaZone.Aucune) { PlaceReef(chunk, x, z, wx, wz, floor); return; }
        if (chunk.Get(x, floor, z) == Block.Air) return;
        var depth = WorldConst.SeaLevel - floor;
        var h = Noise.Hash(Seed + 80, wx, 0, wz);
        var pick = (int)((h >> 8) % 100);
        var patch = Noise.Value2(Seed + 310, wx, wz, 13);

        var ground = zone switch
        {
            SeaZone.Corail => patch > 36000 ? Block.Recif : Block.Sable,
            SeaZone.Varech => patch > 34000 ? Block.Vase : Block.Sable,
            SeaZone.Coquilles => patch > 45000 ? Block.Calcaire : Block.Sable,
            SeaZone.Jardins => patch > 40000 ? Block.BriqueAbysse : patch < 24000 ? Block.PierreMoussue : Block.Sable,
            _ => patch > 40000 ? Block.Ardoise : Block.Basalte,
        };
        chunk.Set(x, floor, z, ground);

        void Plant(Block b, int up = 1) => chunk.Set(x, floor + up, z, b);
        switch (zone)
        {
            case SeaZone.Corail:
            {
                var reef = Noise.Value2(Seed + 311, wx, wz, 15);
                if (reef > 39000)
                {
                    // Des mamelons de corail, jamais à fleur d'eau.
                    var rise = AbyssReserved(wx, wz, 2) ? 0 : Math.Min((reef - 39000) / 3000 + (int)((h >> 16) % 2), Math.Max(0, depth - 4));
                    for (var k = 1; k <= rise; k++)
                        Plant((Noise.Hash(Seed + 312, wx, k, wz) % 31) switch { 0 => Block.CorailLueur, < 11 => Block.CorailCerveau, < 14 => Block.NacreRose, _ => Block.Recif }, k);
                    if (h % 100 < 72) Plant(CoralPlants[(h >> 20) % CoralPlants.Length], rise + 1);
                }
                else if (h % 100 < 26)
                    Plant(pick < 30 ? Block.HerbeMarine : CoralPlants[(h >> 20) % CoralPlants.Length]);
                break;
            }
            case SeaZone.Varech:
                if (h % 100 < 46) Plant(pick < 70 ? Block.HerbeMarine : pick < 90 ? Block.Algue : Block.AnemoneMarine);
                break;
            case SeaZone.Coquilles:
                if (h % 100 < 9) Plant(pick < 40 ? Block.Coquillage : pick < 60 ? Block.EtoileDeMer : pick < 85 ? Block.HerbeMarine : Block.PlumeDeMer);
                break;
            case SeaZone.Jardins:
                // Des parterres serrés, chacun d'une seule plante.
                if (patch is > 24000 and <= 40000 && h % 100 < 60)
                    Plant((Noise.Value2(Seed + 313, wx, wz, 9) / 9000 % 4) switch { 0 => Block.AnemoneMarine, 1 => Block.PlumeDeMer, 2 => Block.EventailAbyssal, _ => Block.HerbeMarine });
                break;
            case SeaZone.Fosse:
                if (h % 100 < 8) Plant(pick < 45 ? Block.VersTubes : pick < 75 ? Block.PlumeDeMer : Block.EventailAbyssal);
                break;
        }
    }

    // ---------- Les grandes formes : une par case, qui peut déborder sur les chunks voisins ----------

    /// <summary>Pose un bloc aux coordonnées du monde, s'il tombe dans ce chunk.</summary>
    private delegate void SeaPut(int x, int y, int z, Block b);

    private void PlaceSeaWonders(Chunk chunk, int ox, int oz)
    {
        if (!HasAbysses) return;
        SeaPut at = (x, y, z, b) => Put(chunk, x - ox, y, z - oz, b);
        Cells(10, 4, SeaZone.Varech, 82, Kelp);
        Cells(15, 6, SeaZone.Corail, 55, CoralTree);
        Cells(24, 10, SeaZone.Coquilles, 75, GiantShell);
        Cells(30, 11, SeaZone.Jardins, 70, SunkenGarden);
        Cells(13, 4, SeaZone.Fosse, 70, Vent);

        void Cells(int size, int reach, SeaZone zone, int chance, Action<SeaPut, int, int, int, uint> build)
        {
            static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
            for (var cz = Cell(oz - reach, size); cz <= Cell(oz + 15 + reach, size); cz++)
            for (var cx = Cell(ox - reach, size); cx <= Cell(ox + 15 + reach, size); cx++)
            {
                var r = Noise.Hash(Seed + 330 + (int)zone, cx, 0, cz);
                if (r % 100 >= chance) continue;
                var x = cx * size + (int)((r >> 8) % (uint)size);
                var z = cz * size + (int)((r >> 16) % (uint)size);
                if (x + reach < ox || x - reach > ox + 15 || z + reach < oz || z - reach > oz + 15) continue;
                var floor = HeightAt(x, z);
                if (SeaZoneAt(x, z, floor) != zone || AbyssReserved(x, z, reach)) continue;
                build(at, x, floor, z, Noise.Hash(Seed + 340, cx, (int)zone, cz));
            }
        }
    }

    /// <summary>Une tige de varech géant qui monte en ondulant, ses frondes en couronnes et ses bulbes.</summary>
    private void Kelp(SeaPut at, int x, int floor, int z, uint r)
    {
        var room = WorldConst.SeaLevel - floor - 3;
        var tall = Math.Min(room, 16 + (int)(r % 28));
        if (tall < 7) return;
        double phase = (r >> 8) % 628 / 100.0, wide = 0.9 + (r >> 4) % 10 / 12.0;
        int lx = x, lz = z;
        // Les racines en crampons.
        foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            if (HeightAt(x + dx, z + dz) <= floor) at(x + dx, floor + 1, z + dz, Block.TigeVarech);
        for (var k = 0; k <= tall; k++)
        {
            var bend = Math.Min(1.0, k / 8.0) * wide;
            int nx = x + (int)Math.Round(Math.Sin(k * 0.23 + phase) * bend), nz = z + (int)Math.Round(Math.Cos(k * 0.17 + phase) * bend);
            var y = floor + 1 + k;
            // La tige reste d'un seul tenant quand elle se décale.
            if (nx != lx || nz != lz) at(lx, y, lz, Block.TigeVarech);
            (lx, lz) = (nx, nz);
            at(lx, y, lz, Block.TigeVarech);
            if (k < 3) continue;
            var turn = (int)((r >> 12) + (uint)k);
            if (k % 2 == 0)
            {
                var (dx, dz) = (turn / 2 % 4) switch { 0 => (1, 0), 1 => (0, 1), 2 => (-1, 0), _ => (0, -1) };
                for (var i = 1; i <= 2; i++) at(lx + dx * i, y - (i - 1), lz + dz * i, Block.FrondeVarech);
                at(lx - dx, y, lz - dz, Block.FrondeVarech);
            }
            if (k % 9 == 7)
            {
                var (dx, dz) = (turn % 4) switch { 0 => (0, 1), 1 => (-1, 0), 2 => (0, -1), _ => (1, 0) };
                at(lx + dx, y, lz + dz, Block.BulbeVarech);
            }
        }
        // Le bouquet du sommet.
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            if (dx * dx + dz * dz <= 5) at(lx + dx, floor + 2 + tall - (dx * dx + dz * dz > 2 ? 1 : 0), lz + dz, Block.FrondeVarech);
        at(lx, floor + 1 + tall, lz, Block.BulbeVarech);
    }

    /// <summary>Un arbre de corail : un tronc noueux, des branches, des bouts qui luisent.</summary>
    private void CoralTree(SeaPut at, int x, int floor, int z, uint r)
    {
        var room = WorldConst.SeaLevel - floor - 4;
        var trunk = Math.Min(room - 3, 3 + (int)(r % 5));
        if (trunk < 2) return;
        var body = ((r >> 4) % 3) switch { 0 => Block.NacreRose, 1 => Block.CorailCerveau, _ => Block.Recif };
        for (var y = floor; y <= floor + trunk; y++)
        {
            at(x, y, z, body);
            if (y <= floor + 1) { at(x + 1, y, z, body); at(x, y, z + 1, body); at(x - 1, y, z, body); at(x, y, z - 1, body); }
        }
        var ways = ((int, int)[])[(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, -1)];
        for (var i = 0; i < 4 + (int)((r >> 8) % 3); i++)
        {
            var (dx, dz) = ways[((r >> 12) + (uint)i) % ways.Length];
            var y = floor + trunk - (i % 3);
            var len = 2 + (int)((r >> (i + 6)) % 3);
            int bx = x, bz = z;
            for (var k = 1; k <= len; k++)
            {
                (bx, bz) = (x + dx * k, z + dz * k);
                if (k > 1 && y < floor + trunk + 2) y++;
                at(bx, y, bz, body);
                at(bx - dx, y, bz - dz, body);
            }
            at(bx, y + 1, bz, i % 2 == 0 ? Block.CorailLueur : body);
            at(bx, y + 2, bz, CoralPlants[((r >> 3) + (uint)i) % CoralPlants.Length]);
        }
        at(x, floor + trunk + 1, z, Block.CorailLueur);
        at(x, floor + trunk + 2, z, Block.EventailAbyssal);
    }

    /// <summary>Comble sous une construction des fonds jusqu'au terrain.</summary>
    private void SeaFooting(SeaPut at, int x, int top, int z, Block b)
    {
        for (var y = Math.Max(1, Math.Min(HeightAt(x, z), top)); y <= top; y++) at(x, y, z, b);
    }

    /// <summary>Un bénitier géant et sa perle, un éventail de Saint-Jacques dressé, ou une conque où l'on entre.</summary>
    private void GiantShell(SeaPut at, int x, int floor, int z, uint r)
    {
        var room = WorldConst.SeaLevel - floor - 3;
        if (room < 8) return;
        var turns = (int)(r >> 4) % 4;
        (int, int) Turn(int u, int v) => turns switch { 0 => (x + u, z + v), 1 => (x - v, z + u), 2 => (x - u, z - v), _ => (x + v, z - u) };
        void Set(int u, int y, int v, Block b)
        {
            var (wx, wz) = Turn(u, v);
            at(wx, y, wz, b);
        }
        switch (r % 3)
        {
            case 0: // le bénitier : une coupe festonnée, et sa valve haute relevée derrière
            {
                var R = 5 + (int)((r >> 8) % 2);
                for (var v = -R; v <= R; v++)
                for (var u = -R; u <= R; u++)
                {
                    var d = Math.Sqrt(u * u + v * v);
                    if (d > R + 0.4) continue;
                    var rib = (int)Math.Floor((Math.Atan2(v, u) + Math.PI) * 5) % 2 == 0;
                    var rim = d > R - 1.3;
                    var (wx, wz) = Turn(u, v);
                    var y = floor + 1 + (d > R * 0.55 ? 1 : 0) + (rim && rib ? 1 : 0);
                    SeaFooting(at, wx, floor + 1, wz, Block.Nacre);
                    for (var k = floor + 2; k <= y; k++) Set(u, k, v, rim ? Block.Nacre : Block.NacreRose);
                    if (d < 1.6) Set(u, floor + 2, v, Block.NacreRose);
                }
                Set(0, floor + 3, 0, Block.PerleGeante);
                // La valve relevée : un éventail incliné qui part du bord arrière.
                for (var k = 0; k <= R + 2 && floor + 2 + k < WorldConst.SeaLevel - 2; k++)
                {
                    var half = (int)Math.Round(R * Math.Sqrt(Math.Max(0, 1 - Math.Pow((k - R * 0.45) / (R * 0.75), 2))));
                    for (var u = -half; u <= half; u++)
                    {
                        var block = (u + 20) % 3 == 0 ? Block.NacreRose : Block.Nacre;
                        Set(u, floor + 2 + k, R + k / 3, block);
                        if (k % 3 == 2) Set(u, floor + 2 + k, R + k / 3 + 1, block);
                    }
                }
                break;
            }
            case 1: // la Saint-Jacques plantée debout dans le sable
            {
                var R = Math.Min(7 + (int)((r >> 8) % 3), room - 2);
                for (var u = -R; u <= R; u++)
                for (var k = -1; k <= R; k++)
                {
                    var d = Math.Sqrt(u * u + (k + 1) * (k + 1));
                    var scallop = R + 0.3 + (Math.Abs(u) % 3 == 0 ? 0.8 : 0);
                    if (d > scallop) continue;
                    var ray = (int)Math.Floor(Math.Atan2(k + 1, u) * 6) % 2 == 0;
                    var (wx, wz) = Turn(u, ray ? 0 : 1);
                    var block = d > R - 0.9 ? Block.Nacre : ray ? Block.Nacre : Block.NacreRose;
                    at(wx, floor + 1 + k, wz, block);
                    if (k <= 0) SeaFooting(at, wx, floor + k, wz, block);
                }
                Set(-2, floor + 1, -1, Block.Nacre);
                Set(2, floor + 1, -1, Block.Nacre);
                Set(0, floor + 1, -2, Block.PerleGeante);
                Set(0, floor, -2, Block.Nacre);
                break;
            }
            default: // la conque : une spirale creuse qui s'élargit vers sa bouche
            {
                for (var i = 0; i <= 120; i++)
                {
                    var t = i / 120.0;
                    var angle = t * Math.Tau * 1.6;
                    var radius = 6.5 * (1 - t) + 0.5;
                    var tube = 3.4 * (1 - t) + 0.9;
                    double cu = Math.Cos(angle) * radius, cv = Math.Sin(angle) * radius * 0.8, cy = floor + 2 + tube * 0.4 + t * 5;
                    var band = (int)(t * 22) % 3 == 0 ? Block.NacreRose : Block.Nacre;
                    var n = (int)Math.Ceiling(tube);
                    for (var dy = -n; dy <= n; dy++)
                    for (var dv = -n; dv <= n; dv++)
                    for (var du = -n; du <= n; du++)
                    {
                        var d = Math.Sqrt(du * du + dy * dy + dv * dv);
                        if (d > tube + 0.35 || d < tube - 0.9) continue;
                        // La bouche reste ouverte.
                        if (i < 14 && dv < 0) continue;
                        var y = (int)Math.Round(cy) + dy;
                        if (y > floor && y < WorldConst.SeaLevel - 1) Set((int)Math.Round(cu) + du, y, (int)Math.Round(cv) + dv, band);
                    }
                }
                Set(6, floor + 2, 0, Block.PerleGeante);
                Set(6, floor + 1, 0, Block.Nacre);
                break;
            }
        }
    }

    /// <summary>Un jardin englouti : un parvis rond, sa colonnade, ses arches, ses parterres et un bulbe au centre.</summary>
    private void SunkenGarden(SeaPut at, int x, int floor, int z, uint r)
    {
        var room = WorldConst.SeaLevel - floor - 3;
        if (room < 9) return;
        var R = 7 + (int)((r >> 4) % 3);
        var tall = Math.Min(7, room - 3);
        var top = floor + 1;
        for (var dz = -R; dz <= R; dz++)
        for (var dx = -R; dx <= R; dx++)
        {
            var d = Math.Sqrt(dx * dx + dz * dz);
            if (d > R + 0.4) continue;
            SeaFooting(at, x + dx, top - 1, z + dz, Block.BriqueAbysse);
            var path = Math.Abs(dx) <= 1 || Math.Abs(dz) <= 1;
            var bed = !path && d is > 2.6 and < 5.6;
            at(x + dx, top, z + dz, bed ? Block.Vase : path || d > R - 1 ? Block.PaveNacre : Block.BriqueAbysse);
            var h = Noise.Hash(Seed + 341, x + dx, 0, z + dz);
            if (bed && h % 3 != 0)
                at(x + dx, top + 1, z + dz, ((dx > 0 ? 1 : 0) + (dz > 0 ? 2 : 0)) switch { 0 => Block.AnemoneMarine, 1 => Block.PlumeDeMer, 2 => Block.EventailAbyssal, _ => Block.CorailRose });
            for (var y = top + 1; y <= top + 3; y++) if (!bed || y > top + 1) at(x + dx, y, z + dz, Block.Eau);
        }
        // Douze colonnes, certaines brisées, reliées par un linteau quand elles sont entières.
        var whole = new bool[12];
        for (var i = 0; i < 12; i++)
        {
            var a = (i + 0.5) * Math.Tau / 12;
            int cx = x + (int)Math.Round(Math.Cos(a) * (R - 0.6)), cz = z + (int)Math.Round(Math.Sin(a) * (R - 0.6));
            whole[i] = (r >> i & 1) == 1 || i % 4 == 0;
            var h = whole[i] ? tall : 2 + (int)((r >> i) % 3);
            for (var k = 1; k <= h; k++) at(cx, top + k, cz, k == 1 ? Block.BriqueAbysse : Block.PierreSculptee);
            if (whole[i]) at(cx, top + h + 1, cz, i % 4 == 0 ? Block.LampeNacre : Block.BriqueAbysse);
            else at(cx, top + h + 1, cz, Block.AnemoneMarine);
        }
        for (var i = 0; i < 12; i++)
        {
            if (!whole[i] || !whole[(i + 1) % 12]) continue;
            for (var s = 1; s < 12; s++)
            {
                var a = (i + 0.5 + s / 12.0) * Math.Tau / 12;
                at(x + (int)Math.Round(Math.Cos(a) * (R - 0.6)), top + tall + 1, z + (int)Math.Round(Math.Sin(a) * (R - 0.6)), Block.BriqueAbysse);
            }
        }
        // Au centre, une vasque qui porte un grand bulbe de lumière.
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            at(x + dx, top + 1, z + dz, Block.PierreSculptee);
        at(x, top + 2, z, Block.PierreSculptee);
        at(x, top + 3, z, Block.Nacre);
        at(x, top + 4, z, Block.PerleGeante);
        foreach (var (dx, dz) in ((int, int)[])[(1, 1), (-1, -1), (1, -1), (-1, 1)])
            at(x + dx, top + 2, z + dz, Block.PlumeDeMer);
    }

    /// <summary>Une cheminée de la fosse : un fût noir qui s'affine, sa bouche rougeoyante et ses vers.</summary>
    private void Vent(SeaPut at, int x, int floor, int z, uint r)
    {
        var tall = 4 + (int)(r % 11);
        if (WorldConst.SeaLevel - floor - tall < 6) return;
        for (var dz = -3; dz <= 3; dz++)
        for (var dx = -3; dx <= 3; dx++)
        {
            var d = Math.Sqrt(dx * dx + dz * dz);
            if (d > 3.2) continue;
            var h = Noise.Hash(Seed + 342, x + dx, 0, z + dz);
            var rise = (int)Math.Max(0, tall * Math.Pow(1 - d / 3.2, 1.7)) + (d < 1.2 ? 1 : (int)(h % 2));
            if (d < 1.2) rise = tall + (dx == 0 && dz == 0 ? 0 : 1 - (int)(h % 2));
            var ground = HeightAt(x + dx, z + dz);
            var top = floor + rise;
            for (var y = Math.Min(ground, floor); y <= top; y++)
                at(x + dx, y, z + dz, Noise.Hash(Seed + 343, x + dx, y, z + dz) % 9 == 0 ? Block.Ardoise : Block.Basalte);
            if (dx == 0 && dz == 0) at(x, top, z, Block.CheminéeThermale);
            else if (d > 1.6 && h % 3 == 0 && top >= ground) at(x + dx, top + 1, z + dz, Block.VersTubes);
        }
    }
}
