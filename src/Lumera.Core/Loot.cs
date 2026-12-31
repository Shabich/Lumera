namespace Lumera.Core;

/// <summary>Une ligne d'une table de butin : une chance sur 1, puis une quantité au hasard.</summary>
public readonly record struct Loot(int Item, double Chance, int Min = 1, int Max = 1);

/// <summary>Une créature qui n'est pas un monstre : combien de coups elle encaisse, et ce qu'elle laisse.</summary>
public sealed record Prey(int Health, params Loot[] Drops);

/// <summary>Toutes les créatures peuvent être vaincues : leur vie et leur butin.</summary>
public sealed partial class Wildlife
{
    private static Loot Meat(int min, int max) => new(Items.ViandeCrue, 0.85, min, max);
    private static Loot Hide(double chance, int min = 1, int max = 1) => new(Items.Cuir, chance, min, max);
    private static Loot Feather(int min, int max) => new(Items.Plume, 0.85, min, max);
    private static Loot Scale(int min, int max) => new(Items.Ecailles, 0.75, min, max);
    private static Loot Fang(double chance, int max = 1) => new(Items.Croc, chance, 1, max);
    private static Loot Down(double chance, int min, int max) => new(Items.Duvet, chance, min, max);
    private static Loot Gem(Block block, double chance, int min = 1, int max = 1) => new((int)block, chance, min, max);
    private static Loot Of(int item, double chance, int min = 1, int max = 1) => new(item, chance, min, max);

    // Les grandes familles de bêtes.
    private static Prey Game(int health, int meat, double hide, params Loot[] more) => new(health, [Meat(1, meat), Hide(hide), .. more]);
    private static Prey Bird(int health, int meat, int feathers, params Loot[] more) => new(health, [Meat(1, meat), Feather(1, feathers), .. more]);
    private static Prey Reptile(int health, int meat, int scales, params Loot[] more) => new(health, [Meat(1, meat), Scale(1, scales), .. more]);
    private static Prey Fishy(int health, params Loot[] more) => new(health, [Of(Items.Poisson, 0.8), .. more]);

    // Les gens ne laissent que ce qu'ils avaient dans les poches.
    private static Prey Folk(int health, params Loot[] more) => new(health, [Of(Items.Galette, 0.6, 1, 2), Of(Items.Graines, 0.4, 1, 3), .. more]);
    private static Prey Boss(int health, params Loot[] more) => new(health, [Gem(Block.Cristal, 1, 4, 8), Gem(Block.Lunargent, 0.6, 2, 4), .. more]);

    public static readonly IReadOnlyDictionary<Species, Prey> Preys = new Dictionary<Species, Prey>
    {
        // Les prés.
        [Species.CerfLanterne] = Game(16, 3, 0.8, Gem(Block.Lunargent, 0.08)),
        [Species.Pelotin] = new(8, Down(0.9, 1, 3), Meat(1, 1)),
        [Species.Balancin] = Game(6, 1, 0.4, Of(Items.Nectar, 0.25)),
        [Species.Fouisseur] = Game(8, 1, 0.6, Gem(Block.AmbreBraise, 0.15)),
        [Species.Cabri] = Game(14, 2, 0.6, Fang(0.3)),
        [Species.Mousseron] = new(4, Gem(Block.ChampignonPhare, 0.7, 1, 2), Meat(1, 1)),
        [Species.RenardBraise] = Game(10, 1, 0.7, Fang(0.3)),
        [Species.HibouEcorce] = Bird(7, 1, 3),
        [Species.LievrePissenlit] = Game(5, 1, 0.5, Down(0.4, 1, 1)),
        [Species.OursRuche] = Game(45, 4, 0.9, Of(Items.Nectar, 0.6, 1, 2), Fang(0.5, 2)),
        [Species.CerfCerisier] = Game(18, 3, 0.8, Of(Items.Baie, 0.5, 1, 3)),
        [Species.EcureuilPlaneur] = Game(4, 1, 0.4, Of(Items.Graines, 0.5, 1, 2)),
        [Species.PapillonVitrail] = new(2, Gem(Block.Cristal, 0.1), Down(0.5, 1, 1)),
        [Species.Tortue] = Reptile(40, 3, 3, Of(Items.Baie, 0.5, 1, 3)),
        [Species.TortueMontagne] = Reptile(200, 6, 6, Gem(Block.Cristal, 0.6, 1, 4)),
        [Species.Golem] = new(60, Gem(Block.Mousse, 0.9, 2, 5), Of(Items.Graines, 0.7, 1, 4), Gem(Block.Cristal, 0.2)),

        // La jungle.
        [Species.ParesseuxJardin] = Game(14, 2, 0.6, Of(Items.Baie, 0.7, 1, 3)),
        [Species.GrenouilleCloche] = new(4, Meat(1, 1), Gem(Block.Cristal, 0.05)),
        [Species.ToucanLanterne] = Bird(6, 1, 3),
        [Species.SerpentPlumes] = Reptile(20, 2, 2, Feather(1, 2), Fang(0.4)),

        // Les canyons.
        [Species.LezardCristal] = Reptile(8, 1, 2, Gem(Block.Cristal, 0.25)),
        [Species.VautourVoile] = Bird(12, 1, 4),
        [Species.BelierRoc] = Game(22, 3, 0.7, Fang(0.5)),
        [Species.FennecEcho] = Game(8, 1, 0.6),

        // Les pics de brume.
        [Species.YetiDoux] = Game(45, 3, 0.8, Down(0.7, 2, 4), Gem(Block.Lunargent, 0.3, 1, 2)),
        [Species.ChevreNuage] = Game(14, 2, 0.5, Down(0.8, 1, 3)),
        [Species.AigleTonnerre] = Bird(26, 2, 5, Fang(0.3)),
        [Species.SalamandreBrume] = Reptile(8, 1, 2),

        // Les lacs.
        [Species.CygneLune] = Bird(12, 2, 4, Down(0.3, 1, 2)),
        [Species.LoutrePerle] = Game(10, 1, 0.7, Gem(Block.Coquillage, 0.2)),
        [Species.Libellule] = new(2, Scale(1, 1)),
        [Species.Axolotl] = new(5, Meat(1, 1), Gem(Block.Coquillage, 0.1)),
        [Species.HeronRoseau] = Bird(10, 1, 3, Of(Items.Poisson, 0.3)),
        [Species.Carpe] = Fishy(4, Scale(1, 1)),

        // La mer.
        [Species.Etincelle] = Fishy(2),
        [Species.Aiguillette] = Fishy(2),
        [Species.Hippocampe] = new(3, Scale(1, 1), Gem(Block.Coquillage, 0.2)),
        [Species.Crabe] = new(7, Meat(1, 1), Gem(Block.Coquillage, 0.4)),
        [Species.Requin] = Fishy(32, Meat(2, 4), Hide(0.6), Fang(0.8, 3)),
        [Species.Meduse] = new(6, Of(Items.Nectar, 0.5), Gem(Block.Cristal, 0.05)),
        [Species.Orque] = new(55, Meat(3, 6), Hide(0.8, 1, 2), Fang(0.6, 2)),
        [Species.RaieManteau] = Fishy(28, Hide(0.7), Meat(1, 3)),
        [Species.PieuvrePeintre] = new(16, Meat(1, 2), Gem(Block.Coquillage, 0.3)),
        [Species.TortueMarine] = Reptile(30, 2, 4, Gem(Block.Coquillage, 0.5)),
        [Species.DauphinComete] = Fishy(22, Meat(1, 3), Hide(0.5)),

        // Les abysses.
        [Species.MeduseCathedrale] = new(40, Of(Items.Nectar, 0.8, 1, 3), Of(Abysses.Perle, 0.3)),
        [Species.NautileSpirale] = new(14, Of(Abysses.Perle, 0.25), Gem(Block.Nacre, 0.8, 1, 3)),
        [Species.DragonVarech] = new(20, Scale(1, 3), Gem(Block.FrondeVarech, 0.8, 1, 4)),
        [Species.Nudibranche] = new(5, Of(Items.Pigment + 8, 0.7, 1, 2), Of(Items.Pigment + 4, 0.7, 1, 2)),
        [Species.BernardCitadelle] = new(50, Meat(1, 3), Gem(Block.Nacre, 0.7, 2, 5), Of(Abysses.Doublon, 0.6, 1, 4)),

        [Species.RaieConstellation] = new(45, Of(Abysses.Perle, 0.5), Scale(2, 4)),
        [Species.Lampyre] = Fishy(2),

        // Le ciel.
        [Species.Plumet] = Bird(3, 1, 2),
        [Species.RaieNuages] = Game(30, 3, 0.7, Down(0.5, 1, 3)),
        [Species.ColibriPrisme] = new(2, Feather(1, 2), Gem(Block.Cristal, 0.1)),
        [Species.LionAile] = Game(36, 3, 0.9, Feather(1, 4), Fang(0.6, 2)),
        [Species.Ballonneau] = new(6, Down(0.8, 1, 2)),
        [Species.Phenix] = new(50, Feather(3, 6), Gem(Block.AmbreBraise, 0.9, 1, 3)),
        [Species.Baleine] = new(220, Meat(8, 16), Hide(0.9, 3, 6), Gem(Block.Lunargent, 0.7, 2, 5), Gem(Block.Cristal, 0.5, 2, 6)),

        // Les dragons.
        [Species.FeeDragon] = Reptile(40, 2, 3, Feather(1, 3), Gem(Block.Cristal, 0.3)),
        [Species.Drake] = Reptile(42, 3, 4, Hide(0.5), Fang(0.5, 2)),
        [Species.Basilic] = Reptile(48, 3, 5, Fang(0.6, 2)),
        [Species.Dragon] = new(130, Of(Items.Ecaille, 0.6, 1, 2), Scale(3, 8), Meat(4, 8), Fang(0.8, 3)),

        // Sous terre.
        [Species.TaupeGeode] = Game(8, 1, 0.6, Gem(Block.Cristal, 0.5, 1, 2)),
        [Species.FeuFollet] = new(5, Gem(Block.Cristal, 0.35), Gem(Block.AmbreBraise, 0.25)),

        // Les peuples.
        [Species.Veilleur] = Folk(20),
        [Species.Kitsa] = Folk(20, Of(Items.Baie, 0.5, 1, 3)),
        [Species.Neli] = Folk(20, Of(Items.Poisson, 0.5, 1, 2)),
        [Species.Orune] = Folk(30, Of(Items.Ble, 0.6, 1, 4)),
        [Species.Airan] = Folk(20, Feather(1, 2)),
        [Species.Martelin] = Folk(30),

        // Les boss : chacun laisse à coup sûr une pièce d'équipement.
        [Species.GolemMontagne] = Boss(300, Gem(Block.Pierre, 1, 4, 10)),
        [Species.FeeDragonAncestrale] = Boss(140, Of(Items.TalismanLunargent, 1), Feather(10, 20), Scale(8, 14)),
        [Species.DrakeAncestral] = Boss(150, Of(Items.TalismanAmbre, 1), Scale(10, 18), Fang(1, 6)),
        [Species.BasilicAncestral] = Boss(170, Of(Items.TalismanAmbre, 1), Gem(Block.Cristal, 1, 8, 14), Scale(8, 14)),
        [Species.OrqueAncestrale] = Boss(150, Of(Items.TalismanLunargent, 1), Meat(8, 14), Fang(1, 5)),
        [Species.GuivreCavernes] = Boss(80, Of(Items.BottesCarmine, 1), Scale(4, 8), Fang(1, 3)),
        [Species.HarpieOrage] = Boss(70, Of(Items.CapeCristal, 1), Feather(5, 10)),
        [Species.LeviathanNuages] = Boss(100, Of(Items.CapeCarmine, 1), Hide(1, 3, 6), Meat(6, 12)),
        [Species.HydreRoseaux] = Boss(80, Of(Items.TalismanAmbre, 1), Scale(4, 8), Meat(4, 8)),
        [Species.Leviathan] = Boss(90, Of(Items.TalismanLunargent, 1), Meat(6, 10), Scale(4, 8), Fang(1, 4)),
    };

    /// <summary>Ce que les monstres laissent en plus de leur objet habituel.</summary>
    private static readonly IReadOnlyDictionary<Species, Loot[]> Extras = new Dictionary<Species, Loot[]>
    {
        [Species.Rodeur] = [Fang(0.2)],
        [Species.Ecumeur] = [Of(Items.Galette, 0.3), Hide(0.2), Of(Arms.Fleche, 0.5, 2, 6)],
        [Species.CapitaineEcumeur] = [Gem(Block.Lunargent, 0.8, 1, 3), Of(Items.Rappel, 0.3), Of(Arms.PotBraise, 0.6, 2, 4)],
        [Species.BrameNuit] = [Hide(0.4), Fang(0.3)],
        [Species.ChauveSouris] = [Fang(0.2)],
        [Species.AraigneeTisseuse] = [Fang(0.3)],
        [Species.ScorpionAmbre] = [Scale(1, 2)],
        [Species.VerSables] = [Meat(1, 2)],
        [Species.LoupGivre] = [Hide(0.6), Meat(1, 2), Fang(0.5, 2)],
        [Species.PanthereLiane] = [Hide(0.7), Meat(1, 2), Fang(0.5, 2)],
        [Species.GorilleMousse] = [Hide(0.5), Meat(1, 3)],
        [Species.HomardForteresse] = [Meat(1, 3), Scale(1, 3)],
        [Species.MureneRuban] = [Scale(1, 2), Fang(0.3)],
        [Species.PoissonAbysses] = [Of(Items.Poisson, 0.5)],
        [Species.Benitier] = [Gem(Block.Nacre, 0.8, 1, 3)],
        [Species.Scaphandrier] = [Of(Abysses.Doublon, 0.8, 1, 4), Of(Abysses.Perle, 0.3)],
        [Species.CalmarEncre] = [Of(Items.Poisson, 0.4)],
        [Species.AnguilleFoudre] = [Meat(1, 2)],
        [Species.VerCheminee] = [Gem(Block.VersTubes, 0.5, 1, 2)],
        [Species.BaudroieLanterne] = [Meat(1, 3), Of(Abysses.Perle, 0.4)],
        [Species.ChapeletGouffres] = [Of(Items.Nectar, 0.6, 1, 2)],
    };

    public static int Health(Species s) => Monsters.TryGetValue(s, out var menace) ? menace.Health : Preys[s].Health;

    /// <summary>Tout ce que cette espèce peut laisser. Pour un monstre : son objet habituel, puis ses suppléments.</summary>
    public static IReadOnlyList<Loot> Table(Species s) =>
        Monsters.TryGetValue(s, out var menace)
            ? [new Loot(menace.Drop, 0.8, (menace.Count + 1) / 2, menace.Count), .. Extras.GetValueOrDefault(s, [])]
            : Preys[s].Drops;

    /// <summary>Tire le butin au sort : chaque ligne a sa chance, puis sa quantité.</summary>
    public static (int Item, int Count)[] Roll(Species s, Random dice, int looting = 0)
    {
        var won = new List<(int Item, int Count)>();
        foreach (var loot in Table(s))
        {
            // « Butin généreux » : plus de chances, et jusqu'à « looting » objets de plus.
            if (dice.NextDouble() >= loot.Chance * (1 + 0.2 * looting)) continue;
            var count = dice.Next(loot.Min, loot.Max + 1);
            if (looting > 0) count += dice.Next(looting + 1);
            var same = won.FindIndex(w => w.Item == loot.Item);
            if (same < 0) won.Add((loot.Item, count));
            else won[same] = (loot.Item, won[same].Count + count);
        }
        return [.. won];
    }

    /// <summary>La place que prend une créature quand on la vise : un demi-côté, et de Bottom à Top au-dessus de ses pieds.</summary>
    public static (float Half, float Bottom, float Top) Hitbox(Species s) => Hitboxes.GetOrAdd(s, key =>
    {
        // On ne vise pas une montagne : ni coups ni flèches, et l'on pose ses blocs depuis son dos.
        if (key == Species.GolemMontagne) return (0, 0, 0);
        var body = Creatures.Get(key).Triangles.Where(t => t.Limb == Limb.Body)
            .SelectMany(t => (System.Numerics.Vector3[])[t.A, t.B, t.C]).ToList();
        if (body.Count == 0) return (0.45f, 0, 1.8f);
        var half = Math.Min(body.Max(p => p.X) - body.Min(p => p.X), body.Max(p => p.Z) - body.Min(p => p.Z)) / 2;
        var all = Creatures.Get(key).Triangles;
        var bottom = Math.Clamp(body.Min(p => p.Y) - 0.6f, -1, 0);
        // La tortue-montagne est si grande qu'on la vise jusqu'au bord de sa carapace.
        var colossus = Colossi.Tramples(key) || Creatures.IsLegend(key);
        // Le grand dragon : on le vise des pattes jusqu'au haut du dos, et au cou.
        var great = key == Species.Dragon;
        var top = Math.Clamp(all.Max(t => Math.Max(t.A.Y, Math.Max(t.B.Y, t.C.Y))), 0.8f, great ? 17 : colossus ? 7.5f : 5);
        return (Math.Clamp(half, 0.45f, great ? 5.5f : colossus ? WidestColossus : 3), great ? 0 : bottom, top);
    });

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Species, (float Half, float Bottom, float Top)> Hitboxes = new();
}
