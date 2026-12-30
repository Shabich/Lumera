namespace Lumera.Core;

/// <summary>
/// Le sanctuaire de Séïl, Celle qui porte le vent : une couronne d'îles reliées par des ponts et des chaînes
/// autour du grand sanctuaire, posé sur une île du ciel inhabitée. Le monument est dessiné par
/// <see cref="SeilDesign"/> ; ici, son emplacement et « l'échelle du vent », la longue liane qui descend
/// jusqu'au sol (on peut donc venir sans cape).
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class SeilPlan : ShrinePlan
    {
        /// <summary>Le dallage du sanctuaire, au-dessus du sommet de l'île (les arbres passent dessous).</summary>
        private const int Lift = SeilDesign.Lift;
        /// <summary>Le pied de l'échelle du vent, au sud du sanctuaire.</summary>
        public const int LadderX = 0, LadderZ = SeilDesign.LadderZ;
        private const int Flat = 6, Blend = 13;

        public override God God => God.Seil;

        public override ShrineBox Footprint => new(SeilDesign.MinX, SeilDesign.MaxX, SeilDesign.MinY, SeilDesign.MaxY, SeilDesign.MinZ, SeilDesign.MaxZ);
        public override ShrineBox Interior => new(-11, 11, SeilDesign.CryptFloor, 10, -17, 5);
        public override (int X, int Y, int Z) Altar => SeilDesign.Altar;
        public override (int X, int Y, int Z) Beacon => (0, SeilDesign.WheelY + SeilDesign.WheelRadius + 3, SeilDesign.WheelZ);

        /// <summary>La grande île dont la case contient (x, z) : ni village, ni observatoire, ni nid de dragon.</summary>
        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z)
        {
            static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
            var (cx, cz) = (Cell(x), Cell(z));
            if (g.IslandIn(cx, cz) is not { } island || island.Radius < 22 || island.Top + Lift + SeilDesign.MaxY >= WorldConst.Height ||
                HasSkyVillage(island) || g.ObservatoryOn(island) is not null || g.DragonNestOn(island) is not null)
                return null;
            // Mieux vaut un ciel dégagé : les voisines trop proches traverseraient la couronne.
            var crowd = 0;
            for (var dz = -1; dz <= 1; dz++)
            for (var dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dz != 0) && g.IslandIn(cx + dx, cz + dz) is { } other &&
                    (long)(other.X - island.X) * (other.X - island.X) + (long)(other.Z - island.Z) * (other.Z - island.Z) <
                    (long)(other.Radius + 52) * (other.Radius + 52))
                    crowd++;
            return (island.X, island.Top + Lift, island.Z, island.Radius - 9 * crowd);
        }

        public override bool Accepts(TerrainGenerator g, int x, int ground, int z)
        {
            static int Cell(int a) => (int)Math.Floor(a / (double)VillageCell);
            for (var vz = Cell(z - 200); vz <= Cell(z + 200); vz++)
            for (var vx = Cell(x - 200); vx <= Cell(x + 200); vx++)
                if (g.VillageIn(vx, vz) is { People: People.Airan } v && Math.Abs(v.X - x) < 130 && Math.Abs(v.Z - z) < 130)
                    return false;
            return true;
        }

        public override double GoodEnough => 30;

        public override ushort Cell(int x, int y, int z) => SeilDesign.Instance[x, y, z];

        public override IEnumerable<(int X, int Y, int Z, (int Item, int Count)[] Loot)> Chests => SeilDesign.Chests;

        // ----- Le pied de l'échelle -----

        public override bool ShapesLand => true;

        public override ShrineBox Zone => new(LadderX - Blend, LadderX + Blend, SeilDesign.MinY, SeilDesign.MaxY, LadderZ - Blend, LadderZ + Blend);

        /// <summary>Une petite esplanade : le sol s'aplanit autour du pied de l'échelle (au-dessus de l'eau).</summary>
        public override int Land(TerrainGenerator g, Shrine s, int x, int z, int natural)
        {
            int dx = x - LadderX, dz = z - LadderZ;
            var d2 = dx * dx + dz * dz;
            if (d2 > Blend * Blend) return natural;
            var level = Math.Max(g.NaturalHeight(s.X + LadderX, s.Z + LadderZ), WorldConst.SeaLevel + 1);
            if (d2 <= Flat * Flat) return level;
            var t = (Math.Sqrt(d2) - Flat) / (Blend - Flat);
            return (int)Math.Round(level + (natural - level) * t);
        }

        public override bool KeepsClear(int x, int z) => Math.Abs(x - LadderX) <= 11 && Math.Abs(z - LadderZ) <= 11;

        public override void Column(Chunk chunk, int x, int z, int lx, int lz, int terrain, int ground) =>
            SeilDesign.Ascent(chunk, x, z, lx, lz, terrain, ground);
    }
}
