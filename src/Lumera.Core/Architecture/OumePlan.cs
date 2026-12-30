namespace Lumera.Core;

/// <summary>
/// Le sanctuaire d'Oumé, la Mère des eaux calmes, au milieu des lacs des Nélis.
/// ÉBAUCHE : une terrasse ronde au ras de l'eau, quatre lampes et l'autel. Le monument (une coupole
/// à demi noyée, des cascades, une statue qui sort du lac) reste à dessiner, dans ce fichier.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class OumePlan : ShrinePlan
    {
        private const int Radius = 11;
        private static readonly Lazy<ShrineCanvas> Canvas = new(Draw);

        public override God God => God.Oume;
        public override ShrineBox Footprint => new(-Radius, Radius, -1, 10, -Radius, Radius);
        public override ShrineBox Interior => new(-Radius, Radius, 1, 6, -Radius, Radius);
        public override (int X, int Y, int Z) Altar => (0, 2, -4);
        public override (int X, int Y, int Z) Beacon => (0, 6, -8);

        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z)
        {
            if (g.Lake(x, z) < 0.8) return null;
            var water = 0;
            for (var dz = -24; dz <= 24; dz += 12)
            for (var dx = -24; dx <= 24; dx += 12)
            {
                if (g.Lake(x + dx, z + dz) < 0.6) return null;
                if (g.NaturalHeight(x + dx, z + dz) < WorldConst.SeaLevel) water++;
            }
            // Le plus d'eau libre possible ; le dallage un bloc au-dessus de la surface.
            return (x, WorldConst.SeaLevel + 1, z, water);
        }

        public override bool Accepts(TerrainGenerator g, int x, int ground, int z) => g.ShrineAlone(x, z, 110, 100, 60);

        public override double GoodEnough => 22;

        public override ushort Cell(int x, int y, int z) => Canvas.Value[x, y, z];

        public override Block? Foundation(int x, int y, int z) => Block.PierreMoussue;

        private static ShrineCanvas Draw()
        {
            var c = new ShrineCanvas(new ShrineBox(-Radius, Radius, -1, 10, -Radius, Radius));
            c.Disc(0, 0, Radius, -1, -1, Block.PierreMoussue);
            c.Disc(0, 0, Radius - 1, 0, 0, Block.PierreSculptee);
            c.Disc(0, 0, Radius - 1, 1, 8, Block.Air);
            c.Disc(0, -4, 2, 1, 1, Block.PierreSculptee);
            foreach (var (x, z) in ((int, int)[])[(-7, 0), (7, 0), (0, -8), (0, 8)])
            {
                c.Fill(x, x, 1, 3, z, z, Block.PierreSculptee);
                c.Set(x, 4, z, Block.Lanterne);
            }
            c.Set(0, 2, -4, Block.AutelOume);
            return c;
        }
    }
}
