namespace Lumera.Core;

/// <summary>
/// Le sanctuaire d'Yshael, la Renarde aux neuf lanternes, dans la jungle des Kitsas.
/// ÉBAUCHE : une estrade de bois, neuf lanternes et l'autel. Le monument (un arbre creux géant,
/// neuf paliers de lanternes, des ponts de branches) reste à dessiner, dans ce fichier.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class YshaelPlan : ShrinePlan
    {
        private const int Half = 9;
        private static readonly Lazy<ShrineCanvas> Canvas = new(Draw);

        public override God God => God.Yshael;
        public override ShrineBox Footprint => new(-Half - 3, Half + 3, -1, 12, -Half - 3, Half + 3);
        public override ShrineBox Interior => new(-Half, Half, 1, 8, -Half, Half);
        public override (int X, int Y, int Z) Altar => (0, 2, -4);
        public override (int X, int Y, int Z) Beacon => (0, 11, -Half);

        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z)
        {
            var ground = g.NaturalHeight(x, z);
            if (ground <= WorldConst.SeaLevel + 3 || ground > 236 || !g.IsJungle(x, z, ground)) return null;
            int low = ground, high = ground;
            for (var dz = -12; dz <= 12; dz += 8)
            for (var dx = -12; dx <= 12; dx += 8)
            {
                var h = g.NaturalHeight(x + dx, z + dz);
                (low, high) = (Math.Min(low, h), Math.Max(high, h));
                if (!g.IsJungle(x + dx, z + dz, h)) return null;
            }
            // Le plus plat possible ; le dallage au plus haut du sol, les fondations font le reste.
            return high - low > 6 ? null : (x, high, z, -(high - low));
        }

        // Les Kitsas vivent tout près : un village n'a pas besoin d'être aussi loin qu'ailleurs.
        public override bool Accepts(TerrainGenerator g, int x, int ground, int z) => g.ShrineAlone(x, z, 90, 90, 50);

        public override double GoodEnough => -3;

        public override ushort Cell(int x, int y, int z) => Canvas.Value[x, y, z];

        public override Block? Foundation(int x, int y, int z) => Block.TroncVoute;

        // Les arbres colossaux se tiennent à distance.
        public override bool KeepsClear(int x, int z) => Footprint.Covers(x, z, 10);

        private static ShrineCanvas Draw()
        {
            var c = new ShrineCanvas(new ShrineBox(-Half - 3, Half + 3, -1, 12, -Half - 3, Half + 3));
            c.Fill(-Half, Half, 1, 12, -Half, Half, Block.Air);
            c.Fill(-Half, Half, 0, 0, -Half, Half, Block.Planches);
            // Une marche tout autour, puis l'estrade de l'autel.
            c.Fill(-Half - 1, Half + 1, -1, -1, -Half - 1, Half + 1, Block.TroncVoute);
            c.Fill(-2, 2, 1, 1, -6, -2, Block.TroncVoute);
            // Neuf lanternes sur leurs mâts.
            foreach (var (x, z) in ((int, int)[])[(-7, 7), (7, 7), (-7, 2), (7, 2), (-7, -3), (7, -3), (-7, -7), (7, -7), (0, -8)])
            {
                c.Fill(x, x, 1, 3, z, z, Block.TroncVoute);
                c.Set(x, 4, z, Block.Lanterne);
            }
            c.Set(0, 2, -4, Block.AutelYshael);
            return c;
        }
    }
}
