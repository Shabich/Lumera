namespace Lumera.Core;

/// <summary>
/// Le sanctuaire d'Oumé, la Mère des eaux calmes, au milieu des lacs des Nélis : une coupole à demi noyée,
/// la grande Mère qui sort du lac et verse l'eau de sa vasque, des terrasses de lotus, des salles sous l'eau.
/// Ce fichier le relie au monde (emplacement, lac, berges) ; le monument est dessiné par <see cref="OumeDrawing"/>.
/// </summary>
public sealed partial class TerrainGenerator
{
    internal sealed class OumePlan : ShrinePlan
    {
        /// <summary>Le fond du bassin, sous le dallage (l'eau affleure à -1).</summary>
        internal const int Bed = -15;
        /// <summary>Jusqu'où la berge est remodelée autour du bassin.</summary>
        private const int Shore = 30;
        private const int ZoneX = 96, ZoneNorth = -116, ZoneSouth = 124;
        /// <summary>Le ponton de bois prolonge l'allée jusqu'à la terre, pas plus loin que là.</summary>
        private const int DockEnd = 118;

        public override God God => God.Oume;
        public override ShrineBox Footprint => new(OumeDrawing.MinX, OumeDrawing.MaxX, OumeDrawing.MinY, OumeDrawing.MaxY, OumeDrawing.MinZ, OumeDrawing.MaxZ);
        public override ShrineBox Interior => new(-17, 17, -10, 18, -17, 17);
        public override (int X, int Y, int Z) Altar => (0, 2, 0);
        public override (int X, int Y, int Z) Beacon => (0, 52, OumeDrawing.StatueZ);

        public override (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z)
        {
            if (g.Lake(x, z) < 0.8) return null;
            for (var dz = -24; dz <= 24; dz += 24)
            for (var dx = -24; dx <= 24; dx += 24)
                if (g.Lake(x + dx, z + dz) < 0.6) return null;
            // Le plus d'eau libre possible autour, sans colline qui écraserait la statue.
            var water = 0;
            for (var dz = -64; dz <= 64; dz += 32)
            for (var dx = -64; dx <= 64; dx += 32)
            {
                var h = g.NaturalHeight(x + dx, z + dz);
                if (h > WorldConst.SeaLevel + 9) return null;
                if (h < WorldConst.SeaLevel) water++;
            }
            // Ni grande muraille de roche à l'horizon proche : la Mère doit dominer le paysage.
            for (var dz = -160; dz <= 160; dz += 40)
            for (var dx = -160; dx <= 160; dx += 40)
                if (g.NaturalHeight(x + dx, z + dz) > WorldConst.SeaLevel + 34) return null;
            // Le dallage un bloc au-dessus de la surface.
            return (x, WorldConst.SeaLevel + 1, z, water);
        }

        public override bool Accepts(TerrainGenerator g, int x, int ground, int z) => g.ShrineAlone(x, z, 130, 110, 70);

        public override double GoodEnough => 20;

        public override ushort Cell(int x, int y, int z) => OumeDrawing.Instance[x, y, z];

        // Sous les ouvrages pleins seulement : les passerelles restent sur pilotis.
        public override Block? Foundation(int x, int y, int z) => OumeDrawing.Massive(x, z) ? Block.PierreMoussue : null;

        public override IEnumerable<(int X, int Y, int Z, (int Item, int Count)[] Loot)> Chests => OumeDrawing.Chests;

        /// <summary>Le demi-jour sous la coupole et la nuit des salles sous le lac.</summary>
        public override int Shade(int x, int z, int terrain, int ground) =>
            OumeDrawing.Roofed(x, z) ? Math.Max(terrain, ground + 8) : terrain;

        public override bool ShapesLand => true;
        public override ShrineBox Zone => new(-ZoneX, ZoneX, OumeDrawing.MinY, OumeDrawing.MaxY, ZoneNorth, ZoneSouth);

        /// <summary>De combien de blocs cette colonne est hors du bassin (0 : dedans). Le bord ondule un peu.</summary>
        private static double Out(long seed, Shrine s, int x, int z)
        {
            // Un rectangle aux coins très arrondis, qui contient tout le monument.
            double ox = Math.Max(0, Math.Abs(x) - 30), oz = Math.Max(0, Math.Max(-48 - z, z - 40));
            var d = Math.Sqrt(ox * ox + oz * oz) - 22;
            d += (Noise.Value2(seed + 330, s.X + x, s.Z + z, 17) - 32768) / 3600.0;
            return Math.Max(0, d);
        }

        public override int Land(TerrainGenerator g, Shrine s, int x, int z, int natural)
        {
            var d = Out(g.Seed, s, x, z);
            if (d >= Shore) return natural;
            var t = d / Shore;
            // La berge descend en pente douce : une large marge peu profonde, puis le creux.
            var bed = s.Ground + Bed;
            return (int)Math.Round(bed + (natural - bed) * t * t * (3 - 2 * t));
        }

        public override void Dress(TerrainGenerator g, Shrine s, Chunk chunk, int ox, int oz, int[] ground)
        {
            const int sea = WorldConst.SeaLevel;
            var post = OumeDrawing.K(OumeDrawing.Lacs, "Poteau");
            var deck = OumeDrawing.K(OumeDrawing.Lacs, "Planches");
            var rail = OumeDrawing.K(OumeDrawing.Lacs, "Clôture");
            var lamp = OumeDrawing.K(OumeDrawing.Lacs, "Lanterne suspendue");
            var rock = Kit.Find(OumeDrawing.Lacs, "Rocher").First;
            var reeds = Kit.Find(OumeDrawing.Lacs, "Touffe").First;
            var bloom = Kit.Find(OumeDrawing.Lacs, "Haute fleur").First;

            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int wx = ox + x, wz = oz + z, lx = wx - s.X, lz = wz - s.Z, h = ground[z * 16 + x];
                var d = Out(g.Seed, s, lx, lz);
                var r = (int)(Noise.Hash(g.Seed + 331, wx, 0, wz) % 1000);
                // Ni récif ni banc d'algues contre les fenêtres : l'eau du bassin est claire.
                if (d < 8 && h < sea)
                {
                    for (var y = h + 1; y <= sea; y++) chunk.Set(x, y, z, Block.Eau);
                    chunk.Set(x, h, z, r < 60 ? Block.Sable : Block.Vase);
                    if (r is >= 100 and < 125)
                        for (var y = h + 1; y <= h + 1 + r % 3; y++) chunk.Set(x, y, z, Block.Algue);
                }
                if (d < Shore && d > 0)
                {
                    // Le fond de vase, une grève de sable, puis des roseaux et des fleurs.
                    if (h < sea - 1) chunk.Set(x, h, z, r < 70 ? Block.Sable : Block.Vase);
                    else if (h <= sea + 1) chunk.Set(x, h, z, r < 450 ? Block.Sable : Block.Herbe);
                    if (h < sea - 4 && r % 31 == 0)
                        for (var y = h + 1; y <= h + 1 + r % 4; y++) chunk.Set(x, y, z, Block.Algue);
                    else if (h == sea - 1 && r < 180) { chunk.Set(x, h, z, Block.Vase); chunk.Set(x, h + 1, z, Block.Eau); }
                    else if (h == sea && r < 300) chunk.Set(x, h + 1, z, Block.Roseau);
                    else if (h > sea && r < 60) chunk.Set(x, h + 1, z, r < 20 ? bloom : r < 30 ? Block.HerbeLueur : reeds);
                    else if (h is >= sea - 2 and <= sea + 2 && r > 990) chunk.Set(x, h + 1, z, (Block)((int)rock + (r & 3)));
                }

                // Le ponton : de la fin de l'allée de pierre jusqu'à la première terre.
                if (Math.Abs(lx) > 2 || lz <= OumeDrawing.MaxZ || lz > DockEnd) continue;
                if (Enumerable.Range(OumeDrawing.MaxZ, lz - OumeDrawing.MaxZ).Any(k => g.HeightAt(s.X, s.Z + k) >= sea)) continue;
                chunk.Set(x, sea + 1, z, deck);
                for (var y = sea + 2; y <= sea + 4; y++) chunk.Set(x, y, z, Block.Air);
                if (Math.Abs(lx) != 2) continue;
                if (lz % 5 == 0)
                {
                    for (var y = h + 1; y <= sea; y++) chunk.Set(x, y, z, post);
                    chunk.Set(x, sea + 2, z, post);
                    chunk.Set(x, sea + 3, z, lz % 10 == 0 ? Block.Lanterne : lamp);
                }
                else chunk.Set(x, sea + 2, z, rail);
            }
        }

        /// <summary>Le bassin, ses berges proches et le ponton.</summary>
        public override bool KeepsClear(int x, int z)
        {
            double ox = Math.Max(0, Math.Abs(x) - 30), oz = Math.Max(0, Math.Max(-48 - z, z - 40));
            return ox * ox + oz * oz <= 36 * 36 || Math.Abs(x) <= 7 && z > 0 && z <= DockEnd;
        }

        /// <summary>Une trouée au sud pour voir la coupole et la Mère.</summary>
        public override bool View(int x, int z, int extra) =>
            z > OumeDrawing.MaxZ && z < 160 + extra * 3 && Math.Abs(x) < 24 + extra + (z - OumeDrawing.MaxZ) / 5;
    }
}
