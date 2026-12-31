using System.Collections.Concurrent;
using System.Text.Json;
using Lumera.Core;
using Microsoft.AspNetCore.ResponseCompression;

// Galerie locale : tout ce que le jeu contient, avec les notes du joueur.
// « --archive » garde une copie des textures de la version actuelle, pour comparer plus tard.
var root = FindRoot();
var history = Path.Combine(root, "gallery", "history");

if (args.Contains("--archive"))
{
    var folder = Path.Combine(history, GameInfo.Version);
    Directory.CreateDirectory(folder);
    foreach (var tile in Textures.All)
        File.WriteAllBytes(Path.Combine(folder, $"{Textures.NameOf(tile)}.png"), Png.Encode(Textures.Draw(tile).Color));
    Console.WriteLine($"Textures archivées dans {folder}");
    return;
}

// Un autre port peut être choisi pour essayer une nouvelle galerie sans fermer l'ancienne.
var port = int.TryParse(Environment.GetEnvironmentVariable("LUMERA_GALERIE_PORT"), out var chosen) ? chosen : 5080;
var address = $"http://127.0.0.1:{port}";
var notesPath = Path.Combine(root, "notes", "notes.json");
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
var compact = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var gate = new object();

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args });
builder.WebHost.UseUrls(address); // uniquement cet ordinateur
// Les listes et les formes d'animaux sont compressées : environ sept fois plus légères.
builder.Services.AddResponseCompression(o => o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml"]));
builder.Logging.SetMinimumLevel(LogLevel.Warning);
var app = builder.Build();

// Refuse les requêtes qui ne visent pas cette adresse (protège contre un site web piégé).
app.Use(async (context, next) =>
{
    var request = context.Request;
    var origin = request.Headers.Origin.ToString();
    var local = request.Host.Host is "127.0.0.1" or "localhost";
    var sameOrigin = origin == "" || origin == $"http://{request.Host}";
    if (!local || !sameOrigin)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

app.UseResponseCompression();

// Ce que le jeu dessine ne change pas tant que la galerie tourne : on le calcule une fois,
// et le navigateur garde sa copie jusqu'au prochain redémarrage.
var ready = new ConcurrentDictionary<string, byte[]>();
var stamp = new Microsoft.Net.Http.Headers.EntityTagHeaderValue($"\"{Guid.NewGuid():N}\"");
IResult Cached(HttpContext context, string key, string type, Func<byte[]> make)
{
    context.Response.Headers.CacheControl = "no-cache"; // toujours vérifier, mais ne renvoyer que si besoin
    return Results.Bytes(ready.GetOrAdd(key, _ => make()), type, entityTag: stamp);
}

Dictionary<string, Note> ReadNotes() => File.Exists(notesPath)
    ? JsonSerializer.Deserialize<Dictionary<string, Note>>(File.ReadAllText(notesPath), json) ?? []
    : [];

app.MapGet("/", () => Results.File(Path.Combine(root, "gallery", "index.html"), "text/html; charset=utf-8"));

var catalogue = new Lazy<JsonElement>(() =>
{
    var versions = Directory.Exists(history)
        ? Directory.GetDirectories(history).Select(d => Path.GetFileName(d)!)
            .OrderBy(d => System.Version.TryParse(d, out var v) ? v : new System.Version()).ToArray()
        : [];
    object[] Older(Tile tile)
    {
        var current = Png.Encode(Textures.Draw(tile).Color);
        return versions
            .Select(v => (v, path: Path.Combine(history, v, $"{Textures.NameOf(tile)}.png")))
            .Where(x => File.Exists(x.path) && !File.ReadAllBytes(x.path).SequenceEqual(current))
            // Une même image gardée sur plusieurs versions n'est montrée qu'une fois.
            .GroupBy(x => Convert.ToBase64String(File.ReadAllBytes(x.path)))
            .Select(g => (object)new
            {
                version = g.Count() == 1 ? g.First().v : $"{g.First().v} à {g.Last().v}",
                url = $"/history/{g.Last().v}/{Textures.NameOf(tile)}.png",
            })
            .ToArray();
    }

    // La plante-mâchoire est un modèle articulé, pas un bloc plat : on la montre comme en jeu.
    var chomper = Blocks.Get(Block.PlanteMachoire);
    var plant = new
    {
        id = $"bloc:{chomper.Id}", kind = BlockShelf(chomper), name = chomper.Name, role = chomper.Role, version = GameInfo.Version,
        shape = "Creature", url = "/api/plante", top = "", side = "", bottom = "", older = Array.Empty<object>(),
    };
    var blocks = Blocks.List.Where(b => b.Id != Block.Air && b.Id != Block.PlanteMachoire && b.Family is null && !Fluids.IsFlow(b.Id) &&
        // Un seul exemplaire par objet : pas les orientations, les réglages ni les couleurs de pont.
        b.Id == b.Item && b.Id is not (Block.EscalierEst or Block.EscalierSud or Block.EscalierOuest) &&
        (!Resonance.Is(b.Id) || b.Id == Block.PontDeLumiere || Resonance.Read(b.Id).Kind != Echo.Pont)).Select(b => new
    {
        id = $"bloc:{b.Id}", kind = Resonance.Is(b.Id) ? "Résonance" : BlockShelf(b), name = b.Name, role = b.Role, version = GameInfo.Version,
        // Les appareils d'écho ont des volumes à deux textures : on montre leur icône et leur forme.
        shape = Resonance.Is(b.Id) ? "Icon" : b.Shape.ToString(), full = b.Shape.ToString(), icon = $"/icon/{(int)b.Id}.png",
        // Coffre et four : la face avant est différente des flancs.
        front = b.FrontFace >= 0 ? $"/texture/{b.Front}.png" : null,
        back = b.Around is { } a ? $"/texture/{a[0]}.png" : null,
        right = b.Around is { } r ? $"/texture/{r[1]}.png" : null,
        left = b.Around is { } l ? $"/texture/{l[2]}.png" : null,
        top = $"/texture/{b.Top}.png", side = $"/texture/{b.Side}.png", bottom = $"/texture/{b.Bottom}.png",
        boxes = Blocks.BoxesOf(b.Id).Select(x => new[] { x.X0, x.Y0, x.Z0, x.X1, x.Y1, x.Z1 }),
        older = Older(b.Side),
    });
    // Le catalogue de construction : une rubrique par famille ; l'icône dans la carte, le volume en grand.
    var building = Blocks.List.Where(b => b.Family is not null && b.Id == b.Item).Select(b => new
    {
        id = $"bloc:{(int)b.Id}",
        // Les portes et les échelles ont leur rubrique : au milieu d'une centaine de blocs, on ne les voyait pas.
        kind = b.Climbable || Kit.DoorHalf(b.Id) is not null ? "Portes et échelles" : $"Construction : {b.Family!.Stone}", name = b.Name, role = b.Role, version = GameInfo.Version,
        shape = "Icon", full = b.Shape.ToString(), icon = $"/icon/{(int)b.Id}.png",
        top = $"/texture/{(int)b.Top}.png", side = $"/texture/{(int)b.Side}.png", bottom = $"/texture/{(int)b.Bottom}.png",
        boxes = (Kit.WholeDoor(b.Id) ?? Blocks.BoxesOf(b.Id)).Select(x => new[] { x.X0, x.Y0, x.Z0, x.X1, x.Y1, x.Z1 }),
        older = Array.Empty<object>(),
    });
    var textures = Textures.All.Select(t => new
    {
        id = $"texture:{t}", kind = "Textures", name = Textures.NameOf(t), role = "Texture 32×32.", version = GameInfo.Version,
        shape = "Flat", top = $"/texture/{t}.png", side = $"/texture/{t}.png", bottom = $"/texture/{t}.png",
        older = Older(t),
    });
    // Ce qui se porte est montré en 3D sur un veilleur, les tenues complètes en tête de rubrique.
    var objects = Parures.Sets().Concat(Items.List.Where(i => i.Id >= 1000 && i.Id < Kit.FirstId).Select(i => Parures.Of(i.Id) is { } worn
        ? Parures.Card($"objet:{i.Id}", i.Name, $"{i.Role} {Recipe(i.Id)}", worn, $"/sac/{i.Id}.png") : (object)new
    {
        id = $"objet:{i.Id}", kind = Shelf(i), name = i.Name, role = $"{i.Role} {Recipe(i.Id)}", version = GameInfo.Version,
        shape = "Flat", top = $"/texture/{i.Icon}.png", side = $"/texture/{i.Icon}.png", bottom = $"/texture/{i.Icon}.png",
        older = Older(i.Icon),
    }));
    // Des rubriques pour s'y retrouver : armes, armures et parures, outils, puis le reste.
    static string Shelf(ItemInfo i) =>
        i.Id is >= 1100 and < 1150 || i.Tool is ToolKind.Sword or ToolKind.Weapon or ToolKind.Ranged or ToolKind.Shield ? "Armes"
        : Gear.Families.Concat(Gear.Armors).Any(f => f.Contains(i.Id)) ? "Armures et parures"
        : i.Tool != ToolKind.None ? "Outils"
        : "Objets";
    static string Recipe(int item) => Recipes.List.FirstOrDefault(r => r.Result == item) is { } r
        ? "Recette : " + string.Join(", ", r.Needs.Select(n => $"{n.Count} {Items.Get(n.Item).Name}")) +
          (r.Station switch { Station.Workbench => " (à l'établi).", Station.Furnace => " (au four).", _ => "." })
        : "";
    // Les blocs rangés par famille, pour les retrouver d'un coup d'œil.
    static string BlockShelf(BlockInfo b)
    {
        var n = b.Id.ToString();
        bool Has(params string[] parts) => parts.Any(n.Contains);
        if ((int)b.Id is >= 300 and < 468) return "Blocs teints";
        if (Has("Autel")) return "Autels";
        if (Has("Corail", "Algue", "HerbeMarine", "EtoileDeMer", "Coquillage", "Recif", "Nenuphar", "Roseau")) return "Mer et lacs";
        if (Has("Lanterne", "Lueur", "Torche", "FeuDeCamp") && !Has("HerbeLueur", "MousseLueur", "ChapeauLueur")) return "Lumières";
        if (Has("Tronc", "Feuillage", "Liane", "Aiguilles", "RacineAncienne", "MousseLueur", "ChapeauLueur") || n == "Mousse") return "Arbres et feuillages";
        if (b.Shape == Shape.Cross || Has("Pousse", "Ble")) return "Plantes et champignons";
        if (Has("Lunargent", "AmbreBraise", "Cristal", "PierrePlume", "OsFossile", "CoeurDuMonde")) return "Minerais et trésors";
        if (Has("Etabli", "Four", "Coffre", "Table", "Chaise", "Lit", "Porte", "Tonneau", "Panneau", "Cadre", "Echafaudage", "Gateau") ||
            (int)b.Id == 240) return "Meubles et machines";
        if (Has("Planches", "Dalle", "Escalier", "Verre", "PierreSculptee", "Glyphe", "PierreMoussue")) return "Matériaux de construction";
        return "Sols et roches";
    }
    static string Hex(int color) => $"#{color:x6}";
    // La variante 0 garde l'identifiant de l'espèce : les notes déjà écrites restent en place.
    var creatures = Creatures.Models.SelectMany(m => Enumerable.Range(0, Creatures.Variants(m.Species)).Select(v => (object)new
    {
        id = v == 0 ? $"creature:{m.Species}" : $"creature:{m.Species}:{v}",
        // Deux rubriques : ceux qui attaquent en survie (les boss compris), et les autres.
        kind = Wildlife.IsMonster(m.Species) || Wildlife.IsBossRank(m.Species) || Creatures.IsLegend(m.Species) ? "Monstres" : "Créatures pacifiques",
        name = Creatures.Variants(m.Species) == 1 ? m.Name
            : m.Species == Species.FeeDragon ? $"{m.Name} : {FairyPalette.All[v].Name}" : $"{m.Name} {v + 1}",
        role = m.Species == Species.FeeDragon ? $"{m.Role} {FairyPalette.All[v].Role}" : Creatures.Get(m.Species, v).Role, version = GameInfo.Version,
        shape = "Creature", top = "", side = "", bottom = "", older = Array.Empty<object>(), species = m.Species.ToString(), variant = v,
        stats = CreatureSheet.Of(m.Species).Lines(),
        // La forme d'avant tes commentaires, gardée sur cet ordinateur pour comparer.
        before = v == 0 && File.Exists(Path.Combine(root, "gallery", "anciennes", $"{m.Species}.json")) ? $"/anciennes/{m.Species}.json" : null,
    }));
    var sounds = Enum.GetValues<Sound>().Select(sound => new
    {
        id = $"son:{sound}", kind = "Sons", name = Sounds.Name(sound),
        role = sound == Sound.Carillon ? "Joué quand deux mondes se mêlent." : Sounds.Loops(sound) ? "Ambiance, en boucle." : "Son du jeu.",
        version = GameInfo.Version, shape = "Sound", top = "", side = $"/sound/{sound}.wav", bottom = "", older = Array.Empty<object>(),
    });
    return JsonSerializer.SerializeToElement(creatures.Concat<object>([plant]).Concat(blocks).Concat(building).Concat(objects).Concat(textures).Concat(sounds).ToArray(), compact);
});

// Les monuments se comptent en arrière-plan : la galerie s'ouvre sans attendre.
var cache = Path.Combine(root, "gallery", "cache");
var survey = Task.Run(() => MonumentSurvey.LoadOrMeasure(cache));

app.MapGet("/api/monuments", () =>
{
    if (survey.IsFaulted)
    {
        Console.Error.WriteLine(survey.Exception);
        return Results.Json(new { ready = false, message = "Le comptage des monuments a échoué : voir le terminal de la galerie." }, compact);
    }
    if (!survey.IsCompletedSuccessfully) return Results.Json(new { ready = false, message = MonumentSurvey.Progress }, compact);
    var result = survey.Result;
    var photos = ViewFiles();
    var items = result.Monuments.Select(m => new
    {
        id = $"monument:{m.Name}", kind = "Monuments", name = m.Name, role = m.Role, version = GameInfo.Version,
        shape = "Monument", side = m.Image is null ? "" : $"/monument/{m.Image}?k={result.Key}", older = Array.Empty<object>(),
        photo = m.View is not null && photos.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == m.View) is { } f
            ? $"/vue/{Uri.EscapeDataString(f)}" : null,
        m.Biomes, m.Width, m.Depth, m.Height, m.Below, m.Sizes, m.Neighbour, m.FromStart, m.Cut,
    });
    return Results.Json(new { ready = true, result.Seeds, result.TotalKm2, items }, compact);
});

app.MapGet("/monument/{name}.png", (string name) =>
    Enum.TryParse<MonumentKind>(name, out var kind) && Enum.IsDefined(kind) && File.Exists(Path.Combine(cache, $"{kind}.png"))
        ? Results.File(Path.Combine(cache, $"{kind}.png"), "image/png")
        : Results.NotFound());

app.MapGet("/api/items", () =>
{
    // Les vues sont relues à chaque fois : les photos peuvent être reprises sans redémarrer.
    var items = Views().Concat(catalogue.Value.EnumerateArray().Cast<object>()).ToArray();
    lock (gate)
        return Results.Json(new { items, notes = ReadNotes() }, compact);
});

app.MapGet("/vue/{file}", (string file) =>
{
    // Seules les images présentes dans le dossier vues/ sont servies.
    if (!ViewFiles().Contains(file)) return Results.NotFound();
    var path = Path.Combine(root, "vues", file);
    var type = file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
    return Results.File(path, type, lastModified: File.GetLastWriteTimeUtc(path));
});

// La forme d'un animal est lourde : elle n'est envoyée que lorsqu'on le regarde.
app.MapGet("/anciennes/{name}.json", (string name) =>
{
    if (!Enum.TryParse<Species>(name, out var species) || !Enum.IsDefined(species)) return Results.NotFound();
    var path = Path.Combine(root, "gallery", "anciennes", $"{species}.json");
    return File.Exists(path) ? Results.File(path, "application/json") : Results.NotFound();
});

// « vignette » : une seule pose au repos, pour les cartes ; les animations viennent au survol.
app.MapGet("/api/creature/{name}", (HttpContext context, string name, int? v, int? vignette, int? porte) =>
{
    if (!Enum.TryParse<Species>(name, out var species) || !Enum.IsDefined(species)) return Results.NotFound();
    var variant = v ?? 0;
    if (variant < 0 || variant >= Creatures.Variants(species)) return Results.NotFound();
    var still = vignette == 1;
    // « porte » : les parures d'un veilleur.
    var worn = species == Species.Veilleur ? Worn.From(porte ?? 0) : default;
    return Cached(context, $"creature:{species}:{variant}:{still}:{worn.Code}", "application/json", () =>
    {
    var m = worn.Code != 0 ? Creatures.Dressed(variant, worn) : Creatures.Get(species, variant);
    return JsonSerializer.SerializeToUtf8Bytes(new
    {
        parents = m.Pivots.Keys.Where(l => Creatures.Parent(l) is not null).ToDictionary(l => l.ToString(), l => Creatures.Parent(l).ToString()),
        pivots = m.Pivots.ToDictionary(p => p.Key.ToString(), p => new[] { p.Value.X, p.Value.Y, p.Value.Z }),
        // Pour chaque membre : 9 nombres par triangle, sa couleur et s'il luit.
        meshes = m.Triangles.GroupBy(t => t.Limb).ToDictionary(g => g.Key.ToString(), g => g.Select(t => new object[]
        {
            new[] { t.A.X, t.A.Y, t.A.Z, t.B.X, t.B.Y, t.B.Z, t.C.X, t.C.Y, t.C.Z }.Select(v => MathF.Round(v, 3)).ToArray(),
            t.Color, t.Glow ? 1 : 0,
        }).ToArray()),
        // 4 secondes de chaque animation, 20 images par seconde.
        anims = (still ? [Anim.Repos] : Enum.GetValues<Anim>().Where(a => a != Anim.Riposte || Wildlife.Ripostes.ContainsKey(species))).ToDictionary(a => a.ToString(), a => Enumerable.Range(0, still ? 1 : 80).Select(i => new
        {
            lift = Creatures.Lift(m.Species, a, i / 20.0),
            hidden = m.Pivots.Keys.Where(l => !Creatures.Visible(m.Species, l, a)).Select(l => l.ToString()),
            limbs = m.Pivots.Keys.ToDictionary(l => l.ToString(), l =>
            {
                var pose = Creatures.Pose(m.Species, l, a, i / 20.0);
                return new[] { pose.Pitch, pose.Yaw, pose.Roll };
            }),
        }).ToArray()),
    }, compact);
    });
});

// La plante a ses propres morceaux (tiges, têtes, mâchoires) : envoyés une fois, puis leur pose à chaque image.
app.MapGet("/api/plante", (HttpContext context) => Cached(context, "plante", "application/json", () =>
{
    const int Frames = 80;
    var moods = new (string Name, Func<int, PlantMood> At)[]
    {
        ("Repos", i => new PlantMood(i / 20f, 0, 0, -1)),
        ("Aux aguets", i => new PlantMood(i / 20f, 1, MathF.Sin(i * MathF.Tau / Frames) * 0.9f, -1)),
        ("Claque", i => new PlantMood(i / 20f, 1, 0, i / 20f % SnapPlant.SnapEvery)),
    };
    var parts = SnapPlant.Parts;
    // La première pièce d'une tige est portée par un axe qui lui donne son orientation.
    var roots = parts.Select((part, i) => (part, i)).Where(x => x.part.Parent < 0 && x.part.Role != PlantRole.Base).ToList();
    var parents = parts.Select((part, i) => (part, i)).Where(x => x.part.Parent >= 0).ToDictionary(x => $"p{x.i}", x => $"p{x.part.Parent}");
    foreach (var (_, i) in roots) parents[$"p{i}"] = $"t{i}";
    var zero = new float[3];
    var pivots = parts.Select((part, i) => (Key: $"p{i}", At: new[] { part.Pivot.X, part.Pivot.Y, part.Pivot.Z })).ToDictionary(x => x.Key, x => x.At);
    foreach (var (_, i) in roots) pivots[$"t{i}"] = zero;
    return JsonSerializer.SerializeToUtf8Bytes(new
    {
        parents,
        pivots,
        meshes = parts.Select((part, i) => (Key: $"p{i}", part.Tris)).Where(x => x.Tris.Count > 0).ToDictionary(x => x.Key, x => x.Tris.Select(t => new object[]
        {
            new[] { t.A.X, t.A.Y, t.A.Z, t.B.X, t.B.Y, t.B.Z, t.C.X, t.C.Y, t.C.Z }.Select(v => MathF.Round(v, 3)).ToArray(),
            t.Color, t.Glow ? 1 : 0,
        }).ToArray()),
        anims = moods.ToDictionary(m => m.Name, m => Enumerable.Range(0, Frames).Select(f =>
        {
            var limbs = parts.Select((part, i) =>
            {
                var turn = part.Role == PlantRole.Base ? default : SnapPlant.Pose(part, m.At(f));
                return (Key: $"p{i}", Turn: new[] { turn.X, turn.Y, turn.Z });
            }).ToDictionary(x => x.Key, x => x.Turn);
            foreach (var (part, i) in roots) limbs[$"t{i}"] = [0, part.Turn, 0];
            return new { lift = 0, hidden = Array.Empty<string>(), limbs };
        }).ToArray()),
    }, compact);
}));

app.MapGet("/texture/{name}.png", (HttpContext context, string name) =>
    Enum.TryParse<Tile>(name, out var tile) && Textures.All.Contains(tile)
        ? Cached(context, $"texture:{tile}", "image/png", () => Png.Encode(Textures.Draw(tile).Color))
        : Results.NotFound());

app.MapGet("/icon/{id:int}.png", (HttpContext context, int id) =>
    id is > 0 and <= ushort.MaxValue && Blocks.IsKnown((ushort)id)
        ? Cached(context, $"icone:{id}", "image/png", () => Png.Encode(Kit.Icon((Block)id)))
        : Results.NotFound());

// L'icône en volume d'une pièce portée, telle que le jeu la montre dans le sac.
app.MapGet("/sac/{id:int}.png", (HttpContext context, int id) =>
    ItemIcons.Has(id)
        ? Cached(context, $"sac:{id}", "image/png", () => Png.Encode(ItemIcons.Side, ItemIcons.Side, ItemIcons.Rgba(id)))
        : Results.NotFound());

app.MapGet("/sound/{name}.wav", (HttpContext context, string name) =>
    Enum.TryParse<Sound>(name, out var sound) && Enum.IsDefined(sound)
        ? Cached(context, $"son:{sound}", "audio/wav", () => Sounds.Wav(Sounds.Make(sound)))
        : Results.NotFound());

app.MapGet("/history/{version}/{name}.png", (string version, string name) =>
{
    // Seuls les noms de textures connus sont acceptés.
    if (!System.Version.TryParse(version, out var v) || !Textures.All.Any(t => Textures.NameOf(t) == name))
        return Results.NotFound();
    var path = Path.Combine(history, v.ToString(), $"{name}.png");
    return File.Exists(path) ? Results.File(path, "image/png") : Results.NotFound();
});

// Le corps doit être du JSON : un formulaire d'un autre site ne peut pas l'envoyer.
app.MapPost("/api/notes", (NoteRequest request) =>
{
    if (request.Id is not { Length: > 0 and < 100 } || request.Text is null or { Length: > 4000 } ||
        request.Status is not ("" or "validé" or "à revoir"))
        return Results.BadRequest();
    lock (gate)
    {
        var notes = ReadNotes();
        var reply = notes.TryGetValue(request.Id, out var old) ? old.Reply : "";
        notes[request.Id] = new Note(request.Text, request.Status, DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm"), reply);
        Directory.CreateDirectory(Path.GetDirectoryName(notesPath)!);
        File.WriteAllText(notesPath, JsonSerializer.Serialize(notes, json));
    }
    return Results.Ok();
});

Console.WriteLine($"Galerie ouverte : {address}   (Ctrl+C pour arrêter)");
app.Run();

// Toute image posée dans le dossier vues/ est une capture à montrer.
string[] ViewFiles()
{
    var folder = Path.Combine(root, "vues");
    return Directory.Exists(folder)
        ? Directory.GetFiles(folder).Select(f => Path.GetFileName(f))
            .Where(f => f.Length < 90 && Path.GetExtension(f).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png")
            .Order().ToArray()
        : [];
}

// vues.json donne un titre et une description aux photos de tools/vues.sh, et leur ordre.
View[] ReadViews()
{
    var list = Path.Combine(root, "vues", "vues.json");
    if (!File.Exists(list)) return [];
    try { return JsonSerializer.Deserialize<View[]>(File.ReadAllText(list), compact) ?? []; }
    catch (JsonException) { return []; } // liste en cours d'écriture
}

IEnumerable<object> Views()
{
    var described = ReadViews();
    var order = described.Select(v => v.Fichier).ToList();
    return ViewFiles()
        .OrderBy(f => order.IndexOf(f) is var i && i < 0 ? int.MaxValue : i)
        .Select(file =>
        {
            var view = described.FirstOrDefault(v => v.Fichier == file);
            var taken = File.GetLastWriteTime(Path.Combine(root, "vues", file));
            var name = file.EndsWith(".jpg") ? Path.GetFileNameWithoutExtension(file) : file;
            return (object)new
            {
                id = $"vue:{name}", kind = "Vues", name = view?.Titre ?? Path.GetFileNameWithoutExtension(file),
                role = view?.Texte ?? "Capture d'écran.", version = $"du {taken:yyyy-MM-dd HH:mm}",
                shape = "Photo", side = $"/vue/{Uri.EscapeDataString(file)}?t={taken.Ticks}", older = Array.Empty<object>(),
                // Le biome (ou le genre de lieu) : le sous-menu de l'onglet Vues.
                group = view?.Rubrique ?? "Autres captures",
            };
        });
}

static string FindRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "UNIVERS.md"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Lance la galerie depuis le dossier du projet.");
}

public sealed record Note(string Text, string Status, string Date, string Reply);

public sealed record View(string Fichier, string Titre, string Texte, string? Rubrique = null);

public sealed record NoteRequest(string Id, string Text, string Status);
