namespace Lumera.Core;

public enum ShipKind { Marchand, Peche, Pirate }

/// <summary>Un navire à l'ancre : son centre, sa nature et son équipage. Le pont est à SeaLevel + 2.</summary>
public sealed record Ship(ShipKind Kind, int X, int Z, uint Seed)
{
    public const int Deck = WorldConst.SeaLevel + 2;

    public int Half => Kind == ShipKind.Peche ? 8 : 13;
    public int Beam => Kind == ShipKind.Peche ? 3 : 5;

    /// <summary>Qui vit à bord. Les pirates n'ont pas de métier : ce sont des monstres, placés à part.</summary>
    public IReadOnlyList<Nest> Crew => Kind switch
    {
        ShipKind.Marchand => [new(X - 4, Deck, Z - 2, Job.Cuisine), new(X + 2, Deck, Z + 2, Job.Tissage), new(X + 6, Deck, Z - 1, Job.Memoire)],
        ShipKind.Peche => [new(X - 3, Deck, Z, Job.Cuisine), new(X + 3, Deck, Z, Job.Maison)],
        _ => [],
    };

    /// <summary>Les postes des écumeurs sur leur pont ; le premier est celui du capitaine.</summary>
    public IReadOnlyList<Nest> Posts => Kind == ShipKind.Pirate
        ? [new(X - 6, Deck, Z, Job.Maison), new(X - 1, Deck, Z - 2, Job.Maison), new(X + 3, Deck, Z + 2, Job.Maison), new(X + 8, Deck, Z + 1, Job.Maison)]
        : [];

    /// <summary>Ce qu'on échange à bord : au loin, on trouve ce qui est long à réunir à terre.</summary>
    public static IReadOnlyList<Recipe> Offers(ShipKind kind, Job job) => kind == ShipKind.Peche
        ? job == Job.Cuisine
            ? [new(Items.Poisson, 4, [(Items.Ble, 3)], Station.Hand), new(Items.PoissonGrille, 3, [(Items.Galette, 2)], Station.Hand)]
            : [new(Items.Filet, 1, [(Items.Duvet, 2)], Station.Hand), new((int)Block.Liane, 6, [(Items.Poisson, 2)], Station.Hand)]
        : job switch
        {
            Job.Cuisine => [new(Items.Nectar, 3, [(Items.Poisson, 3)], Station.Hand), new(Items.Ragout, 2, [(Items.Baie, 8)], Station.Hand)],
            Job.Tissage => [new(Items.Duvet, 3, [(Items.Ble, 8)], Station.Hand), new(Items.Graines, 8, [(Items.Baie, 5)], Station.Hand)],
            _ =>
            [
                new((int)Block.Cristal, 2, [(Items.PoissonGrille, 4)], Station.Hand),
                new((int)Block.Lanterne, 3, [((int)Block.Cristal, 1)], Station.Hand),
                new(Items.Rappel, 2, [(Items.Nectar, 3)], Station.Hand),
            ],
        };
}

public sealed partial class TerrainGenerator
{
    private const int ShipCell = 160, ShipReach = 20;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Ship?> _ships = new();

    /// <summary>Le navire de cette grande case de mer, ou null.</summary>
    public Ship? ShipIn(int cx, int cz) => _ships.GetOrAdd((cx, cz), cell => FindShip(cell.Item1, cell.Item2));

    private Ship? FindShip(int cx, int cz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 120, cx, 0, cz);
        if (r % 100 >= 40) return null;
        var x = cx * ShipCell + 30 + (int)((r >> 7) % 100);
        var z = cz * ShipCell + 30 + (int)((r >> 17) % 100);
        // Il lui faut de l'eau profonde de la poupe à la proue, et sur les côtés.
        for (var dx = -18; dx <= 18; dx += 6)
        for (var dz = -6; dz <= 6; dz += 6)
            if (HeightAt(x + dx, z + dz) > WorldConst.SeaLevel - 5 || IsLake(x + dx, z + dz)) return null;
        // Une aiguille de roche (ou son arche) ne doit pas traverser la coque.
        if (StackNear(x, z)) return null;
        var draw = (int)((r >> 3) % 100);
        // Pas de pirates près du départ : on a le temps d'apprendre.
        var kind = draw < 40 ? ShipKind.Marchand : draw < 75 || (long)x * x + (long)z * z < 300 * 300 ? ShipKind.Peche : ShipKind.Pirate;
        return new(kind, x, z, r);
    }

    public bool StackNear(int x, int z)
    {
        var (sx, sz) = ((int)Math.Floor(x / (double)StackCell), (int)Math.Floor(z / (double)StackCell));
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            if (StackIn(sx + dx, sz + dz) is { } s)
            {
                var east = s.Arch ? 11 : 0;
                if (x > s.X - 20 - s.Radius && x < s.X + east + 20 + s.Radius && Math.Abs(z - s.Z) < 8 + s.Radius) return true;
            }
        return false;
    }

    /// <summary>Le navire sur lequel se trouve ce point, ou null.</summary>
    public Ship? ShipAt(double x, double z)
    {
        var (cx, cz) = ((int)Math.Floor(x / ShipCell), (int)Math.Floor(z / ShipCell));
        return ShipIn(cx, cz) is { } s && Math.Abs(x - s.X) <= s.Half + 1 && Math.Abs(z - s.Z) <= s.Beam + 1 ? s : null;
    }

    public IEnumerable<Ship> ShipsAround(double x, double z, int cells)
    {
        var (cx, cz) = ((int)Math.Floor(x / ShipCell), (int)Math.Floor(z / ShipCell));
        for (var dz = -cells; dz <= cells; dz++)
        for (var dx = -cells; dx <= cells; dx++)
            if (ShipIn(cx + dx, cz + dz) is { } s) yield return s;
    }

    private void PlaceShips(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)ShipCell);
        for (var cz = Cell(oz - ShipReach); cz <= Cell(oz + 15 + ShipReach); cz++)
        for (var cx = Cell(ox - ShipReach); cx <= Cell(ox + 15 + ShipReach); cx++)
            if (ShipIn(cx, cz) is { } s && s.X + ShipReach >= ox && s.X - ShipReach <= ox + 15 &&
                s.Z + ShipReach >= oz && s.Z - ShipReach <= oz + 15)
                BuildShip(chunk, ox, oz, s);
    }

    private void BuildShip(Chunk chunk, int ox, int oz, Ship s)
    {
        // Chaque sorte a son bois et sa toile : la mer pour les marchands, les lacs pour les pêcheurs, la nuit pour les pirates.
        var family = s.Kind switch { ShipKind.Marchand => 6, ShipKind.Peche => 4, _ => 5 };
        var a = new Architect((x, y, z, b) => Put(chunk, x - ox, y, z - oz, b), family, s.X, Ship.Deck, s.Z);
        int half = s.Half, beam = s.Beam;
        // Fin aux deux bouts, large au milieu.
        int Width(int i) => (int)Math.Round(beam * (1 - Math.Pow(Math.Abs(i) / (double)(half + 0.6), 3)));

        // La coque : elle se resserre sous l'eau ; la cale reste sèche.
        for (var i = -half; i <= half; i++)
        for (var y = -4; y <= 0; y++)
        {
            var w = Width(i) - Math.Max(0, -y - 2);
            if (w < 0) continue;
            for (var z = -w; z <= w; z++)
            {
                var side = Math.Abs(z) == w || y == -4 || Math.Abs(i) == half;
                if (y == 0) a.Put(i, y, z, Math.Abs(z) == w ? "Rondin" : "Planches");
                else if (side) a.Put(i, y, z, y == -1 ? "Lambris" : "Planches");
                else a.Air(i, y, z);
            }
            if (y == -3 && i % 4 == 0 && w > 1) a.Put(i, y, 0, i % 8 == 0 ? "Caisse" : "Tonneau");
        }
        // Au-dessus du pont : rien que le navire (et le garde-corps, ouvert au milieu pour monter à bord).
        for (var i = -half; i <= half; i++)
        for (var z = -Width(i); z <= Width(i); z++)
        {
            for (var y = 1; y <= 22; y++) a.Air(i, y, z);
            if ((Math.Abs(z) == Width(i) || Math.Abs(i) == half) && Math.Abs(i) > 1) a.Put(i, 1, z, "Clôture");
        }
        // La proue et la poupe se relèvent : la silhouette d'un vrai navire.
        for (var i = -half; i <= half; i++)
        {
            if (Math.Abs(i) < half - 2) continue;
            var w = Width(i);
            foreach (var z in (int[])[-w, w])
            {
                a.Put(i, 1, z, "Planches");
                if (Math.Abs(i) >= half - 1) a.Put(i, 2, z, "Clôture");
            }
        }
        // Deux marches depuis l'eau, de chaque côté.
        foreach (var side in (int[])[-1, 1])
            for (var i = -1; i <= 1; i++)
            {
                a.Put(i, -1, side * (beam + 1), "Planches");
                a.Put(i, -2, side * (beam + 2), "Planches");
            }

        // Le château arrière et sa cabine, sur les grands navires.
        if (s.Kind != ShipKind.Peche)
        {
            for (var i = -half + 1; i <= -half + 5; i++)
            for (var z = -Width(i) + 1; z <= Width(i) - 1; z++)
            {
                var wall = i == -half + 1 || i == -half + 5 || Math.Abs(z) == Width(i) - 1;
                var door = i == -half + 5 && z == 0;
                for (var y = 1; y <= 3; y++)
                    if (wall && !(door && y < 3)) a.Put(i, y, z, y == 2 && (z + i) % 2 == 0 && !door ? "Vitre" : "Lambris");
                    else a.Air(i, y, z);
                a.Put(i, 4, z, "Planches");
                if (wall) a.Put(i, 5, z, "Clôture");
            }
            a.Put(-half + 3, 3, 0, "Lanterne suspendue");
            a.Put(-half + 2, 1, 0, "Table");
            a.Put(-half + 2, 1, 1, "Tonneau");
            // Le butin des écumeurs, au fond de leur cabine.
            if (s.Kind == ShipKind.Pirate)
                Treasure(chunk, ox, oz, s.X - half + 2, Ship.Deck + 1, s.Z - 1,
                    ((int)Block.Lunargent, 6), ((int)Block.Cristal, 5), (Items.Rappel, 3), (Items.PoissonGrille, 6));
        }

        // La proue : un beaupré et son fanal.
        for (var k = 1; k <= 4; k++) a.Put(half + k, 1 + k / 2, 0, "Rondin");
        a.Put(half + 4, 4, 0, "Grappe de cristaux");

        // Les mâts, leurs vergues et leurs voiles gonflées par le vent.
        (int At, int Tall)[] masts = s.Kind == ShipKind.Peche ? [(0, 11)] : [(-3, 19), (6, 15)];
        foreach (var (at, tall) in masts)
        {
            var span = beam + (tall > 12 ? 1 : 0);
            for (var y = tall - 2; y >= 5; y--)
            {
                // La toile se rétrécit vers le haut et le bas ; chez les pirates, elle est en lambeaux.
                var w = y > tall - 4 ? span - 2 : y < 7 ? span - 1 : span;
                var bulge = y > 6 && y < tall - 3 ? 1 : 0;
                for (var z = -w; z <= w; z++)
                {
                    if (s.Kind == ShipKind.Pirate && Noise.Hash(Seed + 121, s.X + at, y, s.Z + z) % 7 == 0) continue;
                    var stripe = s.Kind == ShipKind.Marchand && (z + span) % 4 == 0 || s.Kind == ShipKind.Pirate && Math.Abs(z) + Math.Abs(y - tall / 2 - 2) < 3;
                    a.Put(at + 1 + (Math.Abs(z) < w - 1 ? bulge : 0), y, z, stripe ? "Étoffe brodée" : "Étoffe");
                }
            }
            for (var y = 1; y <= tall; y++) a.Put(at, y, 0, "Rondin");
            for (var z = -span; z <= span; z++) a.Put(at, tall - 1, z, "Poutre", 1);
            foreach (var z in (int[])[-span, span]) a.Put(at, tall - 2, z, "Lanterne suspendue");
            a.Put(at, tall + 1, 0, s.Kind == ShipKind.Pirate ? "Brasero" : "Grappe de cristaux");
        }

        // Ce qui traîne sur le pont.
        if (s.Kind == ShipKind.Peche)
        {
            for (var i = 3; i <= 6; i++) a.Put(i, 2, -Width(i), "Treillis");
            a.Put(5, 1, 1, "Tonneau");
            a.Put(-6, 1, 0, "Caisse");
            a.Put(-5, 1, 1, "Tonneau");
        }
        else
        {
            a.Put(9, 1, -1, "Caisse");
            a.Put(9, 1, 0, "Caisse");
            a.Put(9, 2, 0, "Tonneau");
            a.Put(1, 1, -beam + 1, "Tonneau");
            if (s.Kind == ShipKind.Marchand)
                for (var i = 1; i <= 4; i++)
                for (var z = 3; z <= 4; z++) a.Put(i, 3, z, "Tapis");
        }
    }
}
