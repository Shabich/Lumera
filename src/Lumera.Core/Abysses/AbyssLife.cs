namespace Lumera.Core;

/// <summary>La vie des abysses : chaque contrée et les épaves ont leurs habitants.</summary>
public sealed partial class Wildlife
{
    /// <summary>Habitants des fonds au plus autour d'un joueur.</summary>
    public const int AbyssPerPlayer = 16;

    private static readonly IReadOnlyDictionary<SeaZone, Species[]> Dwellers = new Dictionary<SeaZone, Species[]>
    {
        [SeaZone.Corail] = [Species.Nudibranche, Species.Nudibranche, Species.NautileSpirale, Species.BernardCitadelle, Species.OursinAstre, Species.DragonVarech, Species.Lampyre],
        [SeaZone.Varech] = [Species.DragonVarech, Species.DragonVarech, Species.NautileSpirale, Species.MeduseCathedrale, Species.AnguilleFoudre, Species.Lampyre],
        [SeaZone.Coquilles] = [Species.Benitier, Species.Benitier, Species.BernardCitadelle, Species.Nudibranche, Species.NautileSpirale, Species.OursinAstre, Species.RaieConstellation],
        [SeaZone.Jardins] = [Species.MeduseCathedrale, Species.NautileSpirale, Species.Nudibranche, Species.BernardCitadelle, Species.CalmarEncre, Species.RaieConstellation, Species.Lampyre, Species.ChapeletGouffres],
        [SeaZone.Fosse] = [Species.VerCheminee, Species.VerCheminee, Species.CalmarEncre, Species.AnguilleFoudre, Species.MeduseCathedrale, Species.OursinAstre, Species.BaudroieLanterne, Species.BaudroieLanterne, Species.ChapeletGouffres, Species.Lampyre],
    };

    /// <summary>Les contrées des fonds où vit cette espèce.</summary>
    public static IEnumerable<SeaZone> ZonesOf(Species s) => Dwellers.Where(d => d.Value.Contains(s)).Select(d => d.Key);

    private void SummonAbyss(World world, Presence near)
    {
        var generator = world.Generator;
        if (_creatures.Count(c => Homes.TryGetValue(c.Species, out var h) && h.Land == Land.Abyss && Distance2(c, near) < 56 * 56) >= generator.Options.Crowd(AbyssPerPlayer))
            return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 12 + random.NextDouble() * 26;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z);
        var zone = generator.DwellingZoneAt(bx, bz);
        if (zone == SeaZone.Aucune) return;
        var choices = Dwellers[zone];
        var species = choices[random.Next(choices.Length)];
        // Le scaphandre garde les épaves ; un monde sans épaves le voit errer au fond.
        if (generator.Relief < TerrainGenerator.SeaRelief ? random.Next(8) == 0
            : random.Next(3) == 0 && generator.WreckIn((int)Math.Floor(bx / 104.0), (int)Math.Floor(bz / 104.0)) is { } wreck &&
              Math.Abs(wreck.X - bx) < 30 && Math.Abs(wreck.Z - bz) < 30)
            species = Species.Scaphandrier;
        var home = Homes[species];
        var alive = _creatures.Count(c => c.Species == species && Distance2(c, near) < 56 * 56);
        if (alive >= home.Group || home.Rare && random.Next(3) != 0) return;
        for (var i = random.Next(1, home.Group - alive + 1); i > 0; i--)
        {
            double px = x + random.NextDouble() * 8 - 4, pz = z + random.NextDouble() * 8 - 4;
            if (Place(world, near, home, px, pz) is not { } y) continue;
            var beast = Add(species, px, y, pz);
            (beast.AnchorX, beast.AnchorY, beast.AnchorZ) = (px, y, pz);
            beast.Yaw = random.NextSingle() * MathF.Tau;
            beast.Anim = home.Way == Motion.Swim ? Anim.Marche : Anim.Repos;
        }
    }
}
