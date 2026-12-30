namespace Lumera.Core;

public enum TreeKind { Chene, Bouleau, Sapin, Saule, Fleuri, Dore, Ancien, Buisson, Palmier }

/// <summary>
/// Les forêts des clairières : de grands arbres de plusieurs espèces, regroupées en bosquets selon le terrain,
/// avec racines, branches, feuillages étagés et un sous-bois.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int TreeCell = 10, TreeReach = 14;

    public readonly record struct TreeSpot(TreeKind Kind, int X, int Ground, int Z, int Height, uint Seed);

    private (int X, int Z)? _start;

    private (int X, int Z) Start
    {
        get
        {
            if (_start is { } s) return s;
            var p = FindSpawn();
            return (_start = (p.X, p.Z)).Value;
        }
    }

    /// <summary>L'arbre (ou le buisson du sous-bois) de cette petite case, ou null.</summary>
    public TreeSpot? TreeIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 12, cx, 0, cz);
        var x = cx * TreeCell + 1 + (int)((r >> 16) % 8);
        var z = cz * TreeCell + 1 + (int)((r >> 19) % 8);
        var forest = Noise.Value2(Seed + 13, x, z, 220);
        var chance = forest > 34000 ? 72 : forest > 26000 ? 42 : 8;
        if (Options.Forests == Amount.Aucun) return null;
        chance = Options.Forests switch { Amount.Peu => chance / 3, Amount.Beaucoup => Math.Min(95, chance * 3 / 2 + 10), _ => chance };
        var roll = (int)(r % 100);
        // Sur la montagne d'un sanctuaire, la forêt remonte les pentes.
        var slope = ShrineSlope(x, z, HeightAt(x, z));
        if (slope > 0 && Options.Forests != Amount.Aucun) chance = Math.Max(chance, 40);
        // Là où il n'y a pas d'arbre en forêt, un buisson : le sous-bois reste fourni.
        var bush = roll >= chance && forest > 30000 && roll < chance + 26;
        if (roll >= chance && !bush) return null;

        var ground = HeightAt(x, z);
        // Sur les parois, rien que des buissons accrochés.
        if (slope == 2)
            return Built(x, z) || ground > 262 || (r >> 25) % 100 >= 40 ? null
                : new TreeSpot(TreeKind.Buisson, x, ground, z, 1 + (int)((r >> 8) % 2), Noise.Hash(Seed + 131, x, 0, z));
        // En jungle, sous les colosses : des palmiers-fougères et d'épais buissons.
        if (IsJungle(x, z, ground))
        {
            if (r % 100 >= 55 || NearGiant(x, z) || Built(x, z)) return null;
            var young = (r >> 25) % 100 < 60;
            return new TreeSpot(young ? TreeKind.Palmier : TreeKind.Buisson, x, ground, z,
                young ? 4 + (int)((r >> 8) % 9) : 1 + (int)((r >> 8) % 3), Noise.Hash(Seed + 131, x, 0, z));
        }
        // Sur les îlots des lacs : des saules, les pieds au ras de l'eau.
        if (Lake(x, z) > 0.3)
            return ground <= WorldConst.SeaLevel || (r >> 25) % 100 >= 5 || Built(x, z) ? null
                : new TreeSpot(TreeKind.Saule, x, ground, z, 6 + (int)((r >> 8) % 4), Noise.Hash(Seed + 131, x, 0, z));
        if (ground <= WorldConst.SeaLevel + 1 || ground > 250 || Canyon(x, z) > 0.3 || Mist(x, z) > 0.3)
            return null;
        if (Math.Abs(x - Start.X) < 9 && Math.Abs(z - Start.Z) < 9) return null;
        if (Built(x, z)) return null;

        // Les essences se tiennent en bosquets ; l'altitude et l'eau décident d'abord.
        var stand = Noise.Value2(Seed + 130, x, z, 190) + (int)((r >> 22) % 16000) - 8000;
        var kind = bush ? TreeKind.Buisson
            // Au bord de l'eau, un saule de temps en temps parmi les autres : des saules serrés font un mur.
            : ground <= WorldConst.SeaLevel + 3 && (r >> 9) % 100 < 28 ? TreeKind.Saule
            : ground > WorldConst.SeaLevel + 26 ? TreeKind.Sapin
            : forest > 34000 && (r >> 8) % 30 == 0 ? TreeKind.Ancien
            : stand < 25000 ? TreeKind.Bouleau
            : stand < 41000 ? TreeKind.Chene
            : stand < 43500 ? TreeKind.Fleuri
            : stand < 47000 ? TreeKind.Dore
            : TreeKind.Sapin;
        // Des hauteurs très différentes dans un même bosquet : jeunes, adultes, grands sujets.
        var age = (int)((r >> 25) % 100);
        // Surtout des arbres moyens, et quelques très grands qui dépassent la forêt.
        age = age >= 90 ? 130 + (age - 90) * 5 : age * age / 90;
        var (low, high) = kind switch
        {
            TreeKind.Chene => (7, 19),
            TreeKind.Bouleau => (8, 19),
            TreeKind.Sapin => (8, 24),
            TreeKind.Saule => (8, 13),
            TreeKind.Fleuri => (7, 12),
            TreeKind.Dore => (7, 17),
            TreeKind.Ancien => (26, 34),
            _ => (1, 3),
        };
        // Seules les grandes essences ont des sujets hors norme.
        if (kind is not (TreeKind.Chene or TreeKind.Bouleau or TreeKind.Sapin or TreeKind.Dore)) age = Math.Min(age, 99);
        return new TreeSpot(kind, x, ground, z, low + (high - low) * age / 99, Noise.Hash(Seed + 131, x, 0, z));
    }

    private bool NearGiant(int x, int z)
    {
        var (cx, cz) = ((int)Math.Floor(x / (double)GiantCell), (int)Math.Floor(z / (double)GiantCell));
        return GiantTreeIn(cx, cz) is { } giant && Math.Abs(x - giant.X) < 6 && Math.Abs(z - giant.Z) < 6;
    }

    private bool NearRuin(int x, int z)
    {
        var (cx, cz) = ((int)Math.Floor(x / (double)RuinCell), (int)Math.Floor(z / (double)RuinCell));
        for (var j = cz - 1; j <= cz + 1; j++)
        for (var i = cx - 1; i <= cx + 1; i++)
        {
            var r = Noise.Hash(Seed + 90, i, 0, j);
            if (r % 100 >= 55) continue;
            var rx = i * RuinCell + 24 + (int)((r >> 7) % 80);
            var rz = j * RuinCell + 24 + (int)((r >> 17) % 80);
            if (Math.Abs(x - rx) < RuinReach + 4 && Math.Abs(z - rz) < RuinReach + 4) return true;
        }
        return false;
    }

    private void PlaceTrees(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)TreeCell);
        for (var cz = Cell(oz - TreeReach); cz <= Cell(oz + 15 + TreeReach); cz++)
        for (var cx = Cell(ox - TreeReach); cx <= Cell(ox + 15 + TreeReach); cx++)
            if (TreeIn(cx, cz) is { } tree)
                new TreeBuilder(chunk, ox, oz, tree).Build();
    }

    /// <summary>Dessine un arbre, en ne gardant que ce qui tombe dans le chunk.</summary>
    private readonly struct TreeBuilder(Chunk chunk, int ox, int oz, TreeSpot t)
    {
        private int Top => t.Ground + t.Height;

        private uint Dice(int a, int b = 0) => Noise.Hash(t.Seed, a, b, 7);

        public void Build()
        {
            switch (t.Kind)
            {
                case TreeKind.Chene: Broad(Block.Tronc, Block.Feuillage); break;
                case TreeKind.Dore: Broad(Block.Tronc, Block.FeuillageDore); break;
                case TreeKind.Bouleau: Birch(); break;
                case TreeKind.Sapin: Fir(); break;
                case TreeKind.Saule: Willow(); break;
                case TreeKind.Fleuri: Blossom(); break;
                case TreeKind.Ancien: Elder(); break;
                case TreeKind.Palmier: Palm(); break;
                default: Bush(); break;
            }
        }

        private void Broad(Block wood, Block leaves)
        {
            var thick = t.Height >= 13 ? 2 : 1;
            // Un arbre sur quatre est d'un vert plus tendre : les couronnes se détachent les unes des autres.
            if (leaves == Block.Feuillage && Dice(8) % 4 == 0) leaves = Block.FeuillageClair;
            Trunk(wood, thick, t.Height - 2);
            Roots(wood, thick, 2 + thick);
            var limbs = 3 + (int)(Dice(1) % 3);
            var turn = Dice(2) % 628 / 100.0;
            for (var i = 0; i < limbs; i++)
            {
                var angle = turn + i * Math.Tau / limbs;
                var from = t.Ground + t.Height * (50 + (int)(Dice(3, i) % 30)) / 100;
                var length = t.Height / 4 + 1 + (int)(Dice(4, i) % 3);
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * length), t.Z + (int)Math.Round(Math.Sin(angle) * length));
                var y = from + 2 + (int)(Dice(5, i) % 3);
                Limb(t.X, from, t.Z, x, y, z, wood);
                Clump(x, y + 1, z, 2.1f + t.Height / 14f, 2f, leaves);
            }
            // La cime : des bouquets à des hauteurs différentes, jamais un plateau.
            Clump(t.X, Top - 1, t.Z, 2.2f + t.Height / 11f, 2f + t.Height / 14f, leaves);
            var lobes = 3 + t.Height / 9;
            for (var i = 0; i < lobes; i++)
            {
                var angle = turn + i * 2.4;
                var out_ = 1 + (int)(Dice(6, i) % (uint)(2 + t.Height / 10));
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * out_), t.Z + (int)Math.Round(Math.Sin(angle) * out_));
                var y = Top - 2 + (int)(Dice(7, i) % (uint)(4 + t.Height / 6));
                Limb(t.X, t.Ground + t.Height - 3, t.Z, x, y - 1, z, wood);
                Clump(x, y, z, 1.6f + Dice(8, i) % 10 / 10f, 1.5f + Dice(9, i) % 8 / 10f, leaves);
            }
            // Sur le fût : des branches basses avec leur touffe, et des nœuds de l'écorce.
            for (var i = 0; i < t.Height / 6; i++)
            {
                var angle = turn + 1.3 + i * 2.4;
                var y = t.Ground + 3 + (int)(Dice(11, i) % (uint)Math.Max(1, t.Height / 2 - 2));
                var (wx, wz) = ((int)Math.Round(Math.Cos(angle) * 3), (int)Math.Round(Math.Sin(angle) * 3));
                Limb(t.X, y, t.Z, t.X + wx, y + 1, t.Z + wz, wood);
                if (Dice(12, i) % 3 != 0) Clump(t.X + wx, y + 2, t.Z + wz, 1.4f, 1f, leaves);
                Wood(t.X - Math.Sign(wx), y - 2, t.Z - Math.Sign(wz), wood);
            }
            // Les grands sujets laissent pendre des lianes.
            if (t.Height >= 14)
                for (var i = 0; i < t.Height / 2; i++)
                {
                    var angle = turn + i * 0.9;
                    var reach = 2 + (int)(Dice(13, i) % (uint)(t.Height / 5));
                    var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * reach), t.Z + (int)Math.Round(Math.Sin(angle) * reach));
                    var from = t.Ground + t.Height * 2 / 3;
                    var length = 2 + (int)(Dice(14, i) % 5);
                    for (var d = 0; d < length; d++) Leaf(x, from - d, z, Block.Liane);
                }
        }

        private void Birch()
        {
            Trunk(Block.TroncArgent, 1, t.Height);
            // Des touffes étagées, décalées : une couronne haute et légère.
            var floors = 3 + t.Height / 7;
            for (var i = 0; i < floors; i++)
            {
                var y = Top - i * 3 + 1;
                var dx = (int)(Dice(1, i) % 5) - 2;
                var dz = (int)(Dice(2, i) % 5) - 2;
                if (i == 0) (dx, dz) = (0, 0);
                else Limb(t.X, y - 1, t.Z, t.X + dx, y, t.Z + dz, Block.TroncArgent);
                Clump(t.X + dx, y, t.Z + dz, i == 0 ? 1.8f : 2.4f, 1.9f, Block.FeuillageClair);
            }
        }

        private void Fir()
        {
            var thick = t.Height >= 21 ? 2 : 1;
            Trunk(Block.TroncSombre, thick, t.Height - 4);
            Roots(Block.TroncSombre, thick, 2);
            var first = 2 + t.Height / 8;
            var turn = 0;
            for (var y = Top + 1; y >= t.Ground + first; y--, turn++)
            {
                // Des étages en dents de scie, de plus en plus larges vers le bas.
                var depth = Top + 1 - y;
                var radius = Math.Min(6.2f, 0.6f + depth * 0.3f) - (turn % 3 == 0 ? 1.8f : turn % 3 == 1 ? 0.8f : 0);
                Disc(t.X, y, t.Z, Math.Max(0.6f, radius), Block.AiguillesPin);
                // Le cœur reste plein : pas d'étage qui flotte.
                for (var dz = 0; dz < thick; dz++)
                for (var dx = 0; dx < thick; dx++)
                    Leaf(t.X + dx, y, t.Z + dz, Block.AiguillesPin);
            }
            for (var y = Top + 1; y <= Top + 3; y++) Leaf(t.X, y, t.Z, Block.AiguillesPin);
        }

        /// <summary>Un tronc court, des branches en ombrelle et de longs rameaux bien séparés : on voit à travers.</summary>
        private void Willow()
        {
            Trunk(Block.Tronc, 2, t.Height - 2);
            Roots(Block.Tronc, 2, 4);
            Clump(t.X, Top, t.Z, 2.6f + t.Height / 12f, 2.2f, Block.FeuillageClair);
            var limbs = 6 + (int)(Dice(1) % 3);
            var turn = Dice(2) % 628 / 100.0;
            for (var i = 0; i < limbs; i++)
            {
                var angle = turn + i * Math.Tau / limbs;
                var reach = 3 + t.Height / 4 + (int)(Dice(3, i) % 3);
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * reach), t.Z + (int)Math.Round(Math.Sin(angle) * reach));
                var y = Top - (int)(Dice(4, i) % 3);
                Limb(t.X, t.Ground + t.Height - 3, t.Z, x, y, z, Block.Tronc);
                Clump(x, y, z, 2.2f, 1.3f, Block.FeuillageClair);
                // Les rameaux pendent en quinconce : jamais deux côte à côte.
                for (var dz = -2; dz <= 2; dz++)
                for (var dx = -2; dx <= 2; dx++)
                {
                    if (((x + dx) & 1) != 0 || ((z + dz) & 1) != 0 || Math.Abs(dx) + Math.Abs(dz) > 3) continue;
                    var length = 2 + (int)(Dice(x + dx, z + dz) % (uint)Math.Max(2, t.Height - 4));
                    Leaf(x + dx, y, z + dz, Block.FeuillageClair);
                    for (var k = 1; k <= length; k++) Leaf(x + dx, y - k, z + dz, Block.FeuillageClair);
                }
            }
        }

        private void Blossom()
        {
            var fork = t.Ground + t.Height / 2;
            Trunk(Block.Tronc, 1, t.Height / 2);
            Roots(Block.Tronc, 1, 2);
            var turn = Dice(1) % 628 / 100.0;
            for (var i = 0; i < 3; i++)
            {
                var angle = turn + i * Math.Tau / 3;
                var length = 3 + (int)(Dice(2, i) % 3);
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * length), t.Z + (int)Math.Round(Math.Sin(angle) * length));
                var y = Top - (int)(Dice(3, i) % 3);
                Limb(t.X, fork, t.Z, x, y, z, Block.Tronc);
                Clump(x, y + 1, z, 2.7f, 1.7f, Block.FeuillageRose);
                for (var k = 0; k < 4; k++)
                {
                    int hx = x + (int)(Dice(4, i * 8 + k) % 7) - 3, hz = z + (int)(Dice(5, i * 8 + k) % 7) - 3;
                    Leaf(hx, y - 1, hz, Block.FeuillageRose);
                }
            }
            Clump(t.X, Top + 1, t.Z, 3f, 2f, Block.FeuillageRose);
        }

        /// <summary>Un géant très vieux : fût de trois blocs, contreforts, maîtresses branches et lianes.</summary>
        private void Elder()
        {
            Trunk(Block.TroncVoute, 3, t.Height - 3);
            Roots(Block.TroncVoute, 3, 7);
            for (var i = 0; i < 7; i++)
            {
                var angle = i * Math.Tau / 7 + Dice(1) % 100 / 100.0;
                var from = t.Ground + t.Height * (48 + (int)(Dice(2, i) % 34)) / 100;
                var length = 6 + (int)(Dice(3, i) % 4);
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * length), t.Z + (int)Math.Round(Math.Sin(angle) * length));
                var y = from + 3 + (int)(Dice(4, i) % 3);
                Limb(t.X, from, t.Z, x, y, z, Block.TroncVoute);
                Limb(t.X, from - 1, t.Z, x, y - 1, z, Block.TroncVoute);
                Clump(x, y + 1, z, 4.6f, 2.8f, i % 3 == 0 ? Block.FeuillageClair : Block.Feuillage);
                for (var k = 0; k < 5; k++)
                {
                    int hx = x + (int)(Dice(5, i * 8 + k) % 7) - 3, hz = z + (int)(Dice(6, i * 8 + k) % 7) - 3;
                    var length2 = 3 + (int)(Dice(7, i * 8 + k) % 8);
                    for (var d = 0; d < length2; d++) Leaf(hx, y - 2 - d, hz, Block.Liane);
                }
            }
            Clump(t.X, Top, t.Z, 7.5f, 4f, Block.Feuillage);
        }

        /// <summary>Un tronc fin et courbe, coiffé de grandes palmes qui retombent.</summary>
        private void Palm()
        {
            var (bx, bz) = ((int)(Dice(1) % 3) - 1, (int)(Dice(2) % 3) - 1);
            int x = t.X, z = t.Z;
            for (var k = -2; k <= t.Height; k++)
            {
                if (k > 0 && k % 3 == 0) (x, z) = (x + bx, z + bz);
                Wood(x, t.Ground + k, z, Block.TroncVoute);
            }
            var top = t.Ground + t.Height;
            ReadOnlySpan<(int X, int Z)> ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)];
            var leaves = Dice(3) % 3 == 0 ? Block.FeuillageVoute : Block.FeuillageClair;
            var long_ = 3 + t.Height / 4;
            for (var i = 0; i < ways.Length; i++)
            {
                var (wx, wz) = ways[i];
                var length = i < 4 ? long_ : long_ - 1;
                for (var k = 1; k <= length; k++)
                {
                    var y = top + (k < 2 ? 1 : k < length - 1 ? 0 : -(k - length + 2));
                    Leaf(x + wx * k, y, z + wz * k, leaves);
                }
            }
            Leaf(x, top + 1, z, leaves);
            Leaf(x, top + 2, z, leaves);
        }

        /// <summary>Un colosse de la jungle : contreforts, maîtresses branches à mi-hauteur et couronne inégale.</summary>
        public void Giant()
        {
            Roots(Block.TroncVoute, 3, 7);
            var limbs = 4 + (int)(Dice(1) % 3);
            var turn = Dice(2) % 628 / 100.0;
            for (var i = 0; i < limbs; i++)
            {
                var angle = turn + i * Math.Tau / limbs;
                var from = t.Ground + t.Height * (42 + (int)(Dice(3, i) % 38)) / 100;
                var length = 5 + (int)(Dice(4, i) % 4);
                var (x, z) = (t.X + (int)Math.Round(Math.Cos(angle) * length), t.Z + (int)Math.Round(Math.Sin(angle) * length));
                var y = from + 2 + (int)(Dice(5, i) % 4);
                Limb(t.X, from, t.Z, x, y, z, Block.TroncVoute);
                Limb(t.X, from - 1, t.Z, x, y - 1, z, Block.TroncVoute);
                Clump(x, y + 1, z, 3.6f, 2.2f, i % 3 == 0 ? Block.FeuillageClair : Block.FeuillageVoute);
                for (var k = 0; k < 4; k++)
                {
                    int hx = x + (int)(Dice(6, i * 8 + k) % 5) - 2, hz = z + (int)(Dice(7, i * 8 + k) % 5) - 2;
                    var drop = 2 + (int)(Dice(8, i * 8 + k) % 9);
                    for (var d = 0; d < drop; d++) Leaf(hx, y - 2 - d, hz, Block.Liane);
                }
            }
            // Au-dessus des disques de la couronne, des masses qui cassent le plat.
            for (var i = 0; i < 4; i++)
            {
                var angle = turn + i * Math.Tau / 4 + 0.7;
                Clump(t.X + (int)Math.Round(Math.Cos(angle) * 5), Top + 2 + (int)(Dice(9, i) % 3), t.Z + (int)Math.Round(Math.Sin(angle) * 5),
                    4.2f, 2.4f, i == 0 ? Block.Feuillage : Block.FeuillageVoute);
            }
            Clump(t.X, Top + 5, t.Z, 4f, 3f, Block.FeuillageVoute);
        }

        /// <summary>Un vieux pin tordu par le vent : un fût qui se penche et des plateaux d'aiguilles étagés.</summary>
        public void WindPine(int dx, int dz)
        {
            int x = t.X, z = t.Z;
            for (var k = -2; k <= t.Height; k++)
            {
                if (k > 1 && k % 3 == 0)
                {
                    // Deux blocs au coude, pour que le tronc reste d'un seul tenant.
                    Wood(x + dx, t.Ground + k - 1, z + dz, Block.TroncSombre);
                    (x, z) = (x + dx, z + dz);
                }
                Wood(x, t.Ground + k, z, Block.TroncSombre);
                if (k < 3 || k >= t.Height - 1 || k % 3 != 1) continue;
                // Une branche d'un côté puis de l'autre, qui porte son plateau.
                var side = k % 2 == 0 ? 1 : -1;
                var reach = 3 + (int)(Dice(1, k) % 3);
                var (px, pz) = (x + dz * side * reach - dx, z + dx * side * reach - dz);
                Limb(x, t.Ground + k - 1, z, px, t.Ground + k, pz, Block.TroncSombre);
                Disc(px, t.Ground + k + 1, pz, 2.6f, Block.AiguillesPin);
                Disc(px, t.Ground + k + 2, pz, 1.4f, Block.AiguillesPin);
            }
            Roots(Block.TroncSombre, 1, 3);
            Disc(x + dx, Top, z + dz, 4f, Block.AiguillesPin);
            Disc(x + dx, Top + 1, z + dz, 2.8f, Block.AiguillesPin);
            Disc(x + dx, Top + 2, z + dz, 1.2f, Block.AiguillesPin);
        }

        private void Bush()
        {
            var leaves = (t.Seed % 7) switch { 0 => Block.FeuillageRose, 1 or 2 => Block.FeuillageClair, _ => Block.Feuillage };
            if (t.Height > 2) Trunk(Block.Tronc, 1, 2);
            Clump(t.X, t.Ground + t.Height, t.Z, 1.2f + t.Height * 0.4f, 0.8f + t.Height * 0.35f, leaves);
        }

        private void Trunk(Block wood, int thick, int height)
        {
            for (var dz = 0; dz < thick; dz++)
            for (var dx = 0; dx < thick; dx++)
            for (var y = t.Ground - 3; y <= t.Ground + height; y++)
                Wood(t.X + dx - (thick - 1) / 2, y, t.Z + dz - (thick - 1) / 2, wood);
        }

        /// <summary>Des racines qui s'évasent au pied et suivent le sol.</summary>
        private void Roots(Block wood, int thick, int reach)
        {
            ReadOnlySpan<(int X, int Z)> ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)];
            var count = thick == 1 ? 3 : thick == 2 ? 6 : 8;
            for (var i = 0; i < count; i++)
            {
                var (wx, wz) = ways[(i + (int)(Dice(9) % 8)) % 8];
                var length = 1 + (int)(Dice(10, i) % (uint)reach);
                var (x, z) = (t.X + (wx > 0 ? thick / 2 : 0), t.Z + (wz > 0 ? thick / 2 : 0));
                for (var k = 1; k <= length; k++)
                {
                    // Un pas à la fois, en x puis en z : la racine reste d'un seul tenant.
                    if (wx != 0 && (wz == 0 || k % 2 == 1)) x += wx;
                    else z += wz;
                    int lx = x - ox, lz = z - oz;
                    if ((uint)lx >= 16 || (uint)lz >= 16) continue;
                    // Elle suit le sol, épaisse au pied et à fleur de terre au bout.
                    var ground = chunk.GeneratedGround(lx, lz);
                    if (Math.Abs(ground - t.Ground) > 3) continue;
                    var high = ground + (length - k) * thick / 3;
                    for (var y = ground - 1; y <= high; y++) Wood(x, y, z, wood);
                }
            }
        }

        private void Limb(int x0, int y0, int z0, int x1, int y1, int z1, Block wood)
        {
            var steps = Math.Max(Math.Abs(x1 - x0), Math.Max(Math.Abs(y1 - y0), Math.Abs(z1 - z0)));
            for (var s = 0; s <= steps; s++)
            {
                var k = steps == 0 ? 0 : (double)s / steps;
                Wood((int)Math.Round(x0 + (x1 - x0) * k), (int)Math.Round(y0 + (y1 - y0) * k), (int)Math.Round(z0 + (z1 - z0) * k), wood);
            }
        }

        /// <summary>Une masse de feuilles aux bords irréguliers.</summary>
        private void Clump(int cx, int cy, int cz, float radius, float tall, Block leaves)
        {
            int r = (int)radius + 1, h = (int)tall + 1;
            int x0 = Math.Max(cx - r, ox), x1 = Math.Min(cx + r, ox + 15);
            int z0 = Math.Max(cz - r, oz), z1 = Math.Min(cz + r, oz + 15);
            for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
            for (var y = cy - h; y <= cy + h; y++)
            {
                float dx = x - cx, dy = y - cy, dz = z - cz;
                // Le dessous est plus plat que le dessus.
                var v = dy < 0 ? dy / (tall * 0.75f) : dy / tall;
                var d = (dx * dx + dz * dz) / (radius * radius) + v * v;
                if (d <= 1.22f - Noise.Hash(t.Seed, x, y, z) % 100 / 190f) Leaf(x, y, z, leaves);
            }
        }

        private void Disc(int cx, int y, int cz, float radius, Block leaves)
        {
            var r = (int)radius + 1;
            for (var dz = -r; dz <= r; dz++)
            for (var dx = -r; dx <= r; dx++)
                if (dx * dx + dz * dz <= radius * radius + 0.8f - Noise.Hash(t.Seed, cx + dx, y, cz + dz) % 100 / 90f)
                    Leaf(cx + dx, y, cz + dz, leaves);
        }

        private void Wood(int x, int y, int z, Block wood)
        {
            x -= ox;
            z -= oz;
            if ((uint)x >= 16 || (uint)z >= 16) return;
            if (chunk.Get(x, y, z) is Block.Air or Block.HerbeLueur or Block.BleSauvage or Block.BuissonBaies or Block.Liane
                or Block.Feuillage or Block.FeuillageClair or Block.FeuillageDore or Block.FeuillageRose or Block.AiguillesPin
                or Block.Herbe or Block.Terre or Block.Sable)
                chunk.Set(x, y, z, wood);
        }

        private void Leaf(int x, int y, int z, Block leaves)
        {
            x -= ox;
            z -= oz;
            if ((uint)x < 16 && (uint)z < 16 && chunk.Get(x, y, z) is Block.Air or Block.HerbeLueur or Block.BleSauvage or Block.BuissonBaies)
                chunk.Set(x, y, z, leaves);
        }
    }
}
