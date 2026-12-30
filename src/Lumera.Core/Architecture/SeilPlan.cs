namespace Lumera.Core;

/// <summary>
/// Le sanctuaire de Séïl, Celle qui porte le vent, sur une grande île du ciel inhabitée.
/// ÉBAUCHE : une terrasse ronde au-dessus des arbres, quatre mâts et l'autel. Le monument (une couronne
/// d'îles reliées par des chaînes, avec une grande voile tournante) reste à dessiner, dans ce fichier.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class SeilPlan : ShrinePlan
    {
        private const int Radius = 10, Lift = 9;
        private static readonly Lazy<ShrineCanvas> Canvas = new(Draw);

        public override God God => God.Seil;
        public override ShrineBox Footprint => new(-Radius, Radius, -Lift - 4, 14, -Radius, Radius);
        public override ShrineBox Interior => new(-Radius, Radius, 1, 8, -Radius, Radius);
        public override (int X, int Y, int Z) Altar => (0, 2, -4);
        public override (int X, int Y, int Z) Beacon => (0, 12, -8);

        /// <summary>La grande île dont la case contient (x, z) : ni village, ni observatoire, ni nid de dragon.</summary>
        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z)
        {
            static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
            if (g.IslandIn(Cell(x), Cell(z)) is not { } island || island.Radius < 22 ||
                HasSkyVillage(island) || g.ObservatoryOn(island) is not null || g.DragonNestOn(island) is not null)
                return null;
            return (island.X, island.Top + Lift, island.Z, island.Radius);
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

        /// <summary>En plein ciel : le sol en dessous ne change pas.</summary>
        public override bool OnLand => false;

        public override ushort Cell(int x, int y, int z) => Canvas.Value[x, y, z];

        private static ShrineCanvas Draw()
        {
            var c = new ShrineCanvas(new ShrineBox(-Radius, Radius, -Lift - 4, 14, -Radius, Radius));
            c.Disc(0, 0, Radius, 1, 14, Block.Air);
            c.Disc(0, 0, Radius, 0, 0, Block.PierrePlume);
            // Un pilier central descend jusqu'à la roche de l'île.
            c.Disc(0, 0, 2, -Lift - 4, -1, Block.RocheCeleste);
            c.Disc(0, -4, 2, 1, 1, Block.PierreSculptee);
            foreach (var (x, z) in ((int, int)[])[(-7, 0), (7, 0), (0, -8), (0, 8)])
            {
                c.Fill(x, x, 1, 8, z, z, Block.TroncArgent);
                c.Set(x, 9, z, Block.Lanterne);
            }
            c.Set(0, 2, -4, Block.AutelSeil);
            return c;
        }
    }
}
