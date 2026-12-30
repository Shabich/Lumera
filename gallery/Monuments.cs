using System.Collections.Concurrent;
using System.Text.Json;
using Lumera.Core;

/// <summary>La fréquence d'un monument dans un biome, comptée dans des mondes d'essai.</summary>
public sealed record BiomeCount(string Biome, int Count, double AreaKm2);

public sealed record Monument(
    string Name, string Role, List<BiomeCount> Biomes, int Width, int Depth, int Height, int Below, string Sizes,
    double? Neighbour, double? FromStart, string? Image, string? View, bool Cut);

public sealed record Survey(string Key, int Seeds, double TotalKm2, List<Monument> Monuments);

/// <summary>
/// Les monuments : on les compte dans plusieurs mondes, on les mesure bloc par bloc et on les dessine.
/// Le calcul est long : son résultat est gardé dans gallery/cache/ tant que le jeu ne change pas.
/// </summary>
public static class MonumentSurvey
{
    private static readonly long[] Seeds = [1001, 2002, 3003, 4004];
    /// <summary>Chaque monde d'essai : un carré de 2 × Half blocs de côté autour du départ.</summary>
    private const int Half = 6144, AreaStep = 32, Samples = 5;
    public const string Sky = "Ciel (îles)", Under = "Sous terre";
    public static volatile string Progress = "Préparation…";

    private static readonly Dictionary<Surface, string> Lands = new()
    {
        [Surface.Pres] = "Prés et forêts", [Surface.Jungle] = "Jungle-Cathédrale", [Surface.Canyon] = "Canyons",
        [Surface.Brume] = "Pics de brume", [Surface.Lac] = "Lacs miroirs", [Surface.Mer] = "Mer",
    };

    // Nom, description, photo de vues/ qui le montre.
    private static readonly Dictionary<MonumentKind, (string Name, string Role, string? View)> About = new()
    {
        [MonumentKind.VillageKitsa] = ("Village kitsa", "Des pavillons perchés autour d'un arbre colossal, reliés par des passerelles.", "village-kitsa"),
        [MonumentKind.VillageNeli] = ("Village nélis", "Des maisons sur pilotis reliées à un ponton, au milieu des lacs.", "village-neli"),
        [MonumentKind.VillageOrune] = ("Village orune", "Les halles des géants autour d'une place, dans une haute vallée.", "village-orune"),
        [MonumentKind.VillageAiran] = ("Village aïran", "Une terrasse, des tours à voiles et un port, sur une grande île du ciel.", "village-airan"),
        [MonumentKind.SanctuaireDorrun] = ("Sanctuaire de Dorrun", "La montagne du Dormeur de pierre : le géant assis, son parvis et la salle de l'autel.", "sanctuaire-dorrun"),
        [MonumentKind.SanctuaireYshael] = ("Sanctuaire d'Yshael", "L'arbre creux aux neuf lanternes et sa renarde à neuf queues.", "sanctuaire-yshael"),
        [MonumentKind.SanctuaireOume] = ("Sanctuaire d'Oumé", "La coupole à demi noyée et la Mère des eaux, sur un lac.", "sanctuaire-oume"),
        [MonumentKind.SanctuaireSeil] = ("Sanctuaire de Séïl", "La couronne d'îles volantes, la déesse ailée et sa roue à voiles.", "sanctuaire-seil"),
        [MonumentKind.ArbreMonde] = ("Arbre-Monde", "L'arbre unique du monde, avec son escalier et son sanctuaire du cœur.", "arbre-monde"),
        [MonumentKind.Cimetiere] = ("Cimetière de baleines célestes", "Trois squelettes immenses, leurs crânes et leur mémorial.", "cimetiere-baleines"),
        [MonumentKind.Temple] = ("Temple des Veilleurs", "Un temple à degrés repris par la jungle.", "temple"),
        [MonumentKind.Colosse] = ("Colosse du Veilleur endormi", "Une tête géante aux yeux clos, son anneau brisé et ses mains, au-dessus d'un parvis flottant.", "ruine-des-veilleurs"),
        [MonumentKind.CiteEngloutie] = ("Cité engloutie", "Un parvis, une colonnade et une rotonde au fond de la mer.", "cite-engloutie"),
        [MonumentKind.Observatoire] = ("Observatoire brisé", "La coupole des astronomes et sa sphère armillaire, sur une grande île.", "observatoire"),
        [MonumentKind.NidDragons] = ("Nid de dragons", "Une couronne de racines, des œufs et un coffre, au sommet d'une île sauvage.", "nid-dragons"),
        [MonumentKind.Mine] = ("Mine abandonnée", "Un carrefour et quatre galeries boisées, avec filons et coffres.", "mine"),
        [MonumentKind.Bibliotheque] = ("Bibliothèque des Veilleurs", "Une grande salle de rayonnages sur deux étages.", "bibliotheque"),
        [MonumentKind.SanctuaireCristal] = ("Sanctuaire de cristal", "Un dôme de cristaux au milieu d'un lac immobile.", "sanctuaire-cristal"),
        [MonumentKind.NidGuivre] = ("Nid de guivre", "La tanière d'une guivre : ses œufs, des os et son butin.", "nid-guivre"),
        [MonumentKind.Autel] = ("Autel des Veilleurs", "Un bloc de bénédiction posé sur la terre ferme.", null),
        [MonumentKind.NavireMarchand] = ("Navire marchand", "Un deux-mâts qui fait sa ronde en mer, avec son équipage.", "navire-marchand"),
        [MonumentKind.BarquePeche] = ("Barque de pêche", "Une petite barque à un mât.", "barque-de-peche"),
        [MonumentKind.NaviresPirate] = ("Navire des écumeurs", "Voiles en lambeaux et coffre au butin dans la cabine.", "navire-pirate"),
        [MonumentKind.StationAbysses] = ("Station des fonds et son phare", "Un dôme de verre au fond de la mer, sa tour d'accès, son quai et ses galeries d'air vers les stations voisines.", "station"),
        [MonumentKind.RefugeBulles] = ("Refuge à bulles", "Une petite cloche d'air ; on y entre en traversant le voile.", "refuge"),
        [MonumentKind.Galion] = ("Épave : galion brisé", "Coupé en deux, sa cargaison et ses coffres répandus.", "galion"),
        [MonumentKind.Barque] = ("Épave : barque retournée", "La quille en l'air, sa prise à côté.", "epave-barque"),
        [MonumentKind.GrandMat] = ("Épave : le grand mât", "Son mât crève encore la surface.", "grand-mat"),
        [MonumentKind.VoilierDuCiel] = ("Épave : voilier du ciel", "Un navire aïran tombé des nuages, nageoires de toile et ballon crevé.", "voilier-du-ciel"),
        [MonumentKind.Nef] = ("Épave : nef couchée", "Une grande marchande sur le flanc, cales ouvertes.", "nef"),
        [MonumentKind.Portique] = ("Portique des lacs", "Deux piliers, un linteau et une lanterne qui sortent de l'eau.", null),
        [MonumentKind.Borne] = ("Borne à lanterne", "Un fût de pierre et sa lanterne, dans les lacs.", null),
    };

    public static Survey LoadOrMeasure(string folder)
    {
        var key = $"{typeof(TerrainGenerator).Assembly.ManifestModule.ModuleVersionId:N}-{typeof(MonumentSurvey).Assembly.ManifestModule.ModuleVersionId:N}";
        var file = Path.Combine(folder, "monuments.json");
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        try
        {
            if (File.Exists(file) && JsonSerializer.Deserialize<Survey>(File.ReadAllText(file), options) is { } kept && kept.Key == key)
                return kept;
        }
        catch (Exception e) when (e is JsonException or IOException) { } // cache abîmé : on recompte
        Directory.CreateDirectory(folder);
        var survey = Measure(key, folder);
        File.WriteAllText(file, JsonSerializer.Serialize(survey, options));
        return survey;
    }

    private sealed record World(TerrainGenerator Generator, List<MonumentSite> Sites, Dictionary<Surface, int> Area);

    private static Survey Measure(string key, string folder)
    {
        var done = 0;
        var worlds = new World[Seeds.Length];
        Progress = $"Comptage des monuments : 0 monde sur {Seeds.Length}…";
        Parallel.For(0, Seeds.Length, i =>
        {
            // Le relief des nouveaux mondes.
            var generator = new TerrainGenerator(Seeds[i], TerrainGenerator.SeaRelief);
            var sites = generator.MonumentSites(-Half, -Half, Half, Half).ToList();
            var area = Enum.GetValues<Surface>().ToDictionary(s => s, _ => 0);
            for (var z = -Half + AreaStep / 2; z < Half; z += AreaStep)
            for (var x = -Half + AreaStep / 2; x < Half; x += AreaStep)
                area[generator.SurfaceAt(x, z)]++;
            worlds[i] = new(generator, sites, area);
            Progress = $"Comptage des monuments : {Interlocked.Increment(ref done)} monde(s) sur {Seeds.Length}…";
        });

        const double SampleKm2 = AreaStep * AreaStep / 1e6;
        var total = Seeds.Length * Math.Pow(2 * Half / 1000.0, 2);
        var areas = Lands.ToDictionary(l => l.Value, l => worlds.Sum(w => w.Area[l.Key]) * SampleKm2);
        areas[Sky] = total;
        areas[Under] = total - areas[Lands[Surface.Mer]] - areas[Lands[Surface.Lac]];

        var monuments = new List<Monument>();
        foreach (var kind in Enum.GetValues<MonumentKind>())
        {
            var (name, role, view) = About[kind];
            Progress = $"Mesure et dessin : {name}…";
            var found = worlds.SelectMany(w => w.Sites.Where(s => s.Kind == kind).Select(s => (World: w, Site: s))).ToList();
            var biomes = found.GroupBy(f => BiomeOf(f.World.Generator, f.Site))
                .Select(g => new BiomeCount(g.Key, g.Count(), Math.Round(areas[g.Key], 1)))
                .OrderByDescending(b => b.Count).ToList();

            // Quelques exemplaires mesurés bloc par bloc, pris dans des mondes différents.
            var measured = found.GroupBy(f => f.World).SelectMany(g => g.Take(Samples).Select((f, i) => (f, i)))
                .OrderBy(x => x.i).Take(Samples).Select(x =>
                {
                    var blocks = x.f.World.Generator.Blueprint(x.f.Site);
                    return (x.f.Site, Blocks: blocks, Size: SizeOf(blocks));
                }).Where(m => m.Blocks.Count > 0).OrderBy(m => (long)m.Size.W * m.Size.D * m.Size.H).ToList();

            int width = 0, depth = 0, height = 0, below = 0;
            string sizes = "", image = "";
            var cut = kind is MonumentKind.Mine or MonumentKind.Bibliotheque or MonumentKind.SanctuaireCristal or MonumentKind.NidGuivre;
            if (measured.Count > 0)
            {
                var middle = measured[measured.Count / 2];
                (width, depth, height) = (middle.Size.W, middle.Size.D, middle.Size.H);
                // Ce qui s'enfonce sous le sol (fondations, salles et puits).
                if (middle.Site.Ship is null) below = Math.Max(0, middle.Site.Ground - middle.Size.MinY);
                string Range(Func<(int W, int D, int H, int MinY), int> of)
                {
                    var (low, high) = (measured.Min(m => of(m.Size)), measured.Max(m => of(m.Size)));
                    return low == high ? $"{low}" : $"{low} à {high}";
                }
                sizes = $"{measured.Count} exemplaire(s) mesuré(s) : largeur {Range(s => s.W)}, profondeur {Range(s => s.D)}, hauteur {Range(s => s.H)}.";
                image = $"{kind}.png";
                File.WriteAllBytes(Path.Combine(folder, image), Isometric.Draw(middle.Blocks, cut));
            }

            // La distance au plus proche monument du même genre, en moyenne.
            var gaps = worlds.SelectMany(w =>
            {
                var same = w.Sites.Where(s => s.Kind == kind).ToArray();
                return same.Length < 2 ? [] : same.Select(a => same.Where(b => b != a).Min(b => Math.Sqrt(Square(a.X - b.X) + Square(a.Z - b.Z))));
            }).ToList();
            var unique = kind == MonumentKind.ArbreMonde;
            double? fromStart = unique ? Math.Round(worlds.Average(w => Math.Sqrt(Square(w.Generator.WorldTree.X) + Square(w.Generator.WorldTree.Z)))) : null;
            monuments.Add(new(name, role, biomes, width, depth, height, below, sizes,
                unique || gaps.Count == 0 ? null : Math.Round(gaps.Average()), fromStart,
                image == "" ? null : image, view, cut));
        }
        return new(key, Seeds.Length, Math.Round(total), monuments);
    }

    private static double Square(double a) => a * a;

    private static string BiomeOf(TerrainGenerator generator, MonumentSite site) => site.Kind switch
    {
        MonumentKind.VillageAiran or MonumentKind.Observatoire or MonumentKind.NidDragons => Sky,
        MonumentKind.Mine or MonumentKind.Bibliotheque or MonumentKind.SanctuaireCristal or MonumentKind.NidGuivre => Under,
        MonumentKind.NavireMarchand or MonumentKind.BarquePeche or MonumentKind.NaviresPirate or MonumentKind.CiteEngloutie or >= MonumentKind.StationAbysses => Lands[Surface.Mer],
        MonumentKind.VillageNeli or MonumentKind.Portique or MonumentKind.Borne => Lands[Surface.Lac],
        _ => Lands[generator.SurfaceAt(site.X, site.Z)],
    };

    private static (int W, int D, int H, int MinY) SizeOf(Dictionary<BlockPos, Block> blocks)
    {
        if (blocks.Count == 0) return default;
        int x0 = blocks.Keys.Min(p => p.X), x1 = blocks.Keys.Max(p => p.X), y0 = blocks.Keys.Min(p => p.Y),
            y1 = blocks.Keys.Max(p => p.Y), z0 = blocks.Keys.Min(p => p.Z), z1 = blocks.Keys.Max(p => p.Z);
        return (x1 - x0 + 1, z1 - z0 + 1, y1 - y0 + 1, y0);
    }
}

/// <summary>Un dessin en biais (le sud-est devant), fait à partir des blocs générés.</summary>
public static class Isometric
{
    private const int Wide = 900, Tall = 700;
    private static readonly ConcurrentDictionary<Block, (int Top, int Side)> Colors = new();

    public static byte[] Draw(Dictionary<BlockPos, Block> blocks, bool cut)
    {
        // Les lieux enfouis : on retire le plafond (et le puits) pour voir l'intérieur.
        if (cut)
        {
            var roof = blocks.Keys.Min(p => p.Y) + 5;
            blocks = blocks.Where(b => b.Key.Y <= roof).ToDictionary();
        }
        // La position à l'écran, en unités d'un demi-bloc de large.
        static (double X, double Y) Screen(double x, double y, double z) => (x - z, (x + z) * 0.5 - y);
        double left = double.MaxValue, right = double.MinValue, top = double.MaxValue, bottom = double.MinValue;
        foreach (var p in blocks.Keys)
        {
            var (sx, sy) = Screen(p.X, p.Y, p.Z);
            (left, right, top, bottom) = (Math.Min(left, sx - 1), Math.Max(right, sx + 1), Math.Min(top, sy - 1), Math.Max(bottom, sy + 1));
        }
        var scale = Math.Min(14, Math.Min((Wide - 8) / (right - left), (Tall - 8) / (bottom - top)));
        int width = Math.Max(1, (int)Math.Ceiling((right - left) * scale) + 4), height = Math.Max(1, (int)Math.Ceiling((bottom - top) * scale) + 4);
        var pixels = new byte[width * height * 4];

        void Face((double X, double Y, double Z)[] corners, int color, double shade)
        {
            var points = corners.Select(c =>
            {
                var (sx, sy) = Screen(c.X, c.Y, c.Z);
                return (X: (sx - left) * scale + 2, Y: (sy - top) * scale + 2);
            }).ToArray();
            var y0 = Math.Max(0, (int)Math.Floor(points.Min(p => p.Y)));
            var y1 = Math.Min(height - 1, (int)Math.Ceiling(points.Max(p => p.Y)));
            for (var y = y0; y <= y1; y++)
            {
                double from = double.MaxValue, to = double.MinValue;
                for (var i = 0; i < 4; i++)
                {
                    var (a, b) = (points[i], points[(i + 1) % 4]);
                    var line = y + 0.5;
                    if ((a.Y <= line) == (b.Y <= line)) continue;
                    var x = a.X + (line - a.Y) / (b.Y - a.Y) * (b.X - a.X);
                    (from, to) = (Math.Min(from, x), Math.Max(to, x));
                }
                // Les faces se recouvrent d'un demi-pixel : pas de trous entre les blocs.
                for (var x = Math.Max(0, (int)Math.Floor(from)); x <= Math.Min(width - 1, (int)Math.Ceiling(to) - 1); x++)
                {
                    var i = (y * width + x) * 4;
                    pixels[i] = (byte)Math.Min(255, ((color >> 16) & 255) * shade);
                    pixels[i + 1] = (byte)Math.Min(255, ((color >> 8) & 255) * shade);
                    pixels[i + 2] = (byte)Math.Min(255, (color & 255) * shade);
                    pixels[i + 3] = 255;
                }
            }
        }

        // Du plus loin au plus proche : ce qui est devant recouvre le reste.
        foreach (var (p, block) in blocks.OrderBy(b => b.Key.X + b.Key.Z + b.Key.Y).ThenBy(b => b.Key.Y))
        {
            bool Hidden(int dx, int dy, int dz) =>
                blocks.TryGetValue(new(p.X + dx, p.Y + dy, p.Z + dz), out var other) && Blocks.Get(other).Shape == Blocks.Get(Block.Pierre).Shape;
            var (upper, side) = Colors.GetOrAdd(block, b =>
                (Textures.Average(Textures.Draw(Blocks.Get(b).Top).Color), Textures.Average(Textures.Draw(Blocks.Get(b).Side).Color)));
            // Les dalles, escaliers et autres formes sont dessinés avec leurs vrais volumes ; les plantes
            // en croix, plus étroites qu'un bloc.
            var info = Blocks.Get(block);
            var full = info.Shape == Blocks.Get(Block.Pierre).Shape;
            if (info.Shapes is { } boxes)
            {
                foreach (var b in boxes.OrderBy(b => b.Y0).ThenBy(b => b.X0 + b.Z0))
                {
                    double bx0 = p.X - 0.5 + b.X0, bx1 = p.X - 0.5 + b.X1, bz0 = p.Z - 0.5 + b.Z0, bz1 = p.Z - 0.5 + b.Z1,
                        by0 = p.Y + b.Y0, by1 = p.Y + b.Y1;
                    Face([(bx0, by1, bz0), (bx1, by1, bz0), (bx1, by1, bz1), (bx0, by1, bz1)], upper, 1.08);
                    Face([(bx0, by0, bz1), (bx1, by0, bz1), (bx1, by1, bz1), (bx0, by1, bz1)], side, 0.82);
                    Face([(bx1, by0, bz0), (bx1, by0, bz1), (bx1, by1, bz1), (bx1, by1, bz0)], side, 0.62);
                }
                continue;
            }
            double e = full ? 0 : 0.22, h = full ? 1 : 0.65;
            double x0 = p.X + e - 0.5, x1 = p.X + 0.5 - e, z0 = p.Z + e - 0.5, z1 = p.Z + 0.5 - e, y0 = p.Y, y1 = p.Y + h;
            if (!full || !Hidden(0, 1, 0)) Face([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], upper, 1.08);
            if (!full || !Hidden(0, 0, 1)) Face([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], side, 0.82);
            if (!full || !Hidden(1, 0, 0)) Face([(x1, y0, z0), (x1, y0, z1), (x1, y1, z1), (x1, y1, z0)], side, 0.62);
        }
        return Png.Encode(width, height, pixels);
    }
}
