namespace Lumera.Core;

/// <summary>
/// Le sanctuaire d'Yshael, la Renarde aux neuf lanternes, dans la jungle des Kitsas : un arbre creux géant
/// à neuf niveaux, neuf grandes lanternes au bout de ses branches, des ponts de branches et, au-dessus de
/// la porte, la grande renarde assise à neuf queues.
/// Le dessin est dans <see cref="YshaelDrawing"/>, le paysage (racines, sol, allée) dans YshaelLand.cs.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class YshaelPlan : ShrinePlan
    {
        private static ShrineBox Box => YshaelDrawing.Box;

        public override God God => God.Yshael;
        public override ShrineBox Footprint => Box;
        public override ShrineBox Interior => new(-17, 17, 1, 71, -17, 17);
        public override (int X, int Y, int Z) Altar => (0, YshaelDrawing.AltarY, YshaelDrawing.AltarZ);
        public override (int X, int Y, int Z) Beacon => (0, YshaelDrawing.BeaconY, 0);

        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z) => g.YshaelGround(x, z);

        // Les Kitsas vivent tout près : un village n'a pas besoin d'être aussi loin qu'ailleurs.
        public override bool Accepts(TerrainGenerator g, int x, int ground, int z) =>
            g.ShrineAlone(x, z, 110, 100, 60) && g.YshaelOpenSky(x, ground, z);

        public override double GoodEnough => -5;

        public override ushort Cell(int x, int y, int z) => YshaelDrawing.Canvas[x, y, z];

        public override Block? Foundation(int x, int y, int z) => y >= -2 ? Block.TroncVoute : Block.RacineAncienne;

        public override IEnumerable<(int X, int Y, int Z, (int Item, int Count)[] Loot)> Chests => YshaelDrawing.Chests;

        public override int Shade(int x, int z, int terrain, int ground) =>
            YshaelDrawing.Roof(x, z) is > 0 and var roof ? Math.Max(terrain, ground + roof) : terrain;

        // ----- Le paysage -----

        public override bool ShapesLand => true;
        public override ShrineBox Zone => new(-YshaelReach, YshaelReach, Box.MinY, Box.MaxY, -YshaelReach, YshaelSouth);
        public override int Land(TerrainGenerator g, Shrine s, int x, int z, int natural) => g.YshaelLand(s, x, z, natural);

        public override void Dress(TerrainGenerator g, Shrine s, Chunk chunk, int ox, int oz, int[] ground) =>
            g.DressYshael(s, chunk, ox, oz, ground);

        // Les arbres colossaux se tiennent à distance : rien ne traverse les branches ni l'allée.
        public override bool KeepsClear(int x, int z) =>
            x * x + z * z <= 60 * 60 || z > 0 && z <= YshaelSouth && Math.Abs(x) <= 9;

        /// <summary>La trouée de l'allée : la renarde se voit de loin par le sud.</summary>
        public override bool View(int x, int z, int extra) =>
            z > 30 && z < 130 + extra * 3 && Math.Abs(x) < 16 + extra + (z - 30) / 5;
    }
}
