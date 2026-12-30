namespace Lumera.Core;

/// <summary>
/// Le sanctuaire de Dorrun vu par le monde : son emplacement, dans les hautes vallées, et son paysage.
/// Le monument lui-même est dessiné par <see cref="DorrunPlan"/>, le terrain par ShrineLand.cs.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class DorrunSite : ShrinePlan
    {
        public override God God => God.Dorrun;
        public override ShrineBox Footprint => new(DorrunPlan.MinX, DorrunPlan.MaxX, DorrunPlan.MinY, DorrunPlan.MaxY, DorrunPlan.MinZ, DorrunPlan.MaxZ);
        public override ShrineBox Interior => new(-33, 33, -9, 27, -70, -16);
        public override (int X, int Y, int Z) Altar => (DorrunPlan.AltarX, DorrunPlan.AltarY, DorrunPlan.AltarZ);
        public override (int X, int Y, int Z) Beacon => (0, DorrunPlan.SummitY, DorrunPlan.SummitZ);

        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z) =>
            g.DorrunGround(x, z) is var (ground, score) ? (x, ground, z, score) : null;

        public override bool Accepts(TerrainGenerator g, int x, int ground, int z) => g.OpenSky(x, ground, z) && g.ShrineAlone(x, z);

        /// <summary>Une vraie montagne derrière et un parvis presque plat : inutile de chercher plus.</summary>
        public override double GoodEnough => 14;

        public override ushort Cell(int x, int y, int z) => DorrunPlan.Instance[x, y, z];

        public override Block? Foundation(int x, int y, int z) => DorrunPlan.Rock(x, y, z);

        public override IEnumerable<(int X, int Y, int Z, (int Item, int Count)[] Loot)> Chests => DorrunPlan.Chests;

        public override void Column(Chunk chunk, int x, int z, int lx, int lz, int terrain, int ground)
        {
            // Le puits de lumière perce la montagne jusqu'au jour, couvert d'une verrière.
            if (!DorrunPlan.Instance.IsShaft(lx, lz)) return;
            for (var y = ground + 20; y < terrain; y++) chunk.Set(x, y, z, Block.Air);
            if (terrain > ground + 26) chunk.Set(x, terrain, z, Block.Verre);
        }

        // Sous la montagne, le jour n'entre pas : les lampes font la lumière.
        public override int Shade(int x, int z, int terrain, int ground) => DorrunPlan.Instance.Shade(x, z, terrain, ground);

        public override bool ShapesLand => true;
        public override ShrineBox Zone => new(-LandX, LandX, DorrunPlan.MinY, DorrunPlan.MaxY, LandNorth, LandSouth);

        public override int Land(TerrainGenerator g, Shrine s, int x, int z, int natural) => g.ShrineLand(s, x, z, natural);

        public override void Dress(TerrainGenerator g, Shrine s, Chunk chunk, int ox, int oz, int[] ground) =>
            g.DressShrineLand(s, chunk, ox, oz, ground);

        /// <summary>Le parvis, l'allée, le sommet et le puits de lumière.</summary>
        public override bool KeepsClear(int x, int z)
        {
            var a = Math.Abs(x);
            return a <= 50 && z is >= -24 and <= 64 || a <= 9 && z > 0 && z <= LandSouth
                || a <= 10 && Math.Abs(z - DorrunPlan.SummitZ) <= 10 || a <= 5 && Math.Abs(z + 63) <= 5;
        }

        /// <summary>La longue trouée devant le parvis : aucun arbre ne cache le géant à qui arrive par le sud.</summary>
        public override bool View(int x, int z, int extra) =>
            z > DorrunPlan.MaxZ && z < 150 + extra * 3 && Math.Abs(x) < 22 + extra + (z - DorrunPlan.MaxZ) / 5;

        public override int Slope(TerrainGenerator g, Shrine s, int x, int z, int ground)
        {
            if (Math.Abs(x - s.X) > LandX || z - s.Z < LandNorth || z - s.Z > LandSouth) return 0;
            var steep = Math.Max(Math.Max(Math.Abs(g.HeightAt(x + 2, z) - ground), Math.Abs(g.HeightAt(x - 2, z) - ground)),
                Math.Max(Math.Abs(g.HeightAt(x, z + 2) - ground), Math.Abs(g.HeightAt(x, z - 2) - ground)));
            return steep > 6 ? 2 : 1;
        }
    }

    /// <summary>
    /// La hauteur du parvis si le terrain s'y prête (sec, sans ravin ni brume) et l'intérêt du lieu :
    /// mieux vaut un relief qui monte déjà derrière et un devant peu accidenté.
    /// </summary>
    private (int Ground, double Score)? DorrunGround(int x, int z)
    {
        // Le devant d'abord, là où l'on marche : on rejette vite la plupart des essais.
        int sum = 0, low = int.MaxValue, high = int.MinValue, count = 0;
        for (var dz = 10; dz <= 46; dz += 18)
        for (var dx = -28; dx <= 28; dx += 14)
        {
            var h = NaturalHeight(x + dx, z + dz);
            (sum, low, high, count) = (sum + h, Math.Min(low, h), Math.Max(high, h), count + 1);
            if (high - low > 30) return null;
        }
        var ground = sum / count;
        // Le sommet (105 blocs au-dessus) reste sous les îles du ciel.
        if (ground is < 195 or > 222) return null;
        if (low < ground - 17 || high > ground + 17) return null;
        double behind = 0, rough = 0;
        int far = 0, near = 0;
        for (var dz = -88; dz <= 108; dz += 14)
        for (var dx = -70; dx <= 70; dx += 14)
        {
            int px = x + dx, pz = z + dz, h = NaturalHeight(px, pz), rel = h - ground;
            var court = dz >= -16 && dz <= DorrunPlan.MaxZ && Math.Abs(dx) <= 48;
            if (rel > 66 || court && rel is < -24 or > 38 || Math.Abs(dx) <= 48 && dz >= -60 && dz <= DorrunPlan.MaxZ && rel < -36) return null;
            // L'eau, les canyons, la brume et la jungle : seulement là où l'on bâtit.
            if (Math.Abs(dx) <= 56 && dz >= -74 && dz <= 66 &&
                (h <= WorldConst.SeaLevel + 1 || Canyon(px, pz) > 0.3 || Mist(px, pz) > 0.3 || Lake(px, pz) > 0.3 || IsJungle(px, pz)))
                return null;
            if (dz < -30) (behind, far) = (behind + rel, far + 1);
            else if (court) (rough, near) = (rough + Math.Abs(rel), near + 1);
        }
        return (ground, behind / far - 1.5 * rough / near);
    }

    /// <summary>Aucune île du ciel au-dessus des pics.</summary>
    private bool OpenSky(int x, int ground, int z)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(z - 140); cz <= Cell(z + 120); cz++)
        for (var cx = Cell(x - 120); cx <= Cell(x + 120); cx++)
            if (IslandIn(cx, cz) is { } i && i.Top - i.Depth - 10 < ground + DorrunPlan.MaxY + 4 &&
                Math.Abs(i.X - x) < i.Radius + 66 && Math.Abs(i.Z - z) < i.Radius + 78)
                return false;
        return true;
    }
}
