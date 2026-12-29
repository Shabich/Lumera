namespace Lumera.Core;

/// <summary>Le pays d'une créature du bestiaire.</summary>
public enum Land { Meadow, Jungle, Canyon, Mist, Lake, Sea, Sky, Cave }

/// <summary>Sa façon de se déplacer : à pied, à la surface d'un lac, entre deux eaux, au fond, ou en l'air.</summary>
public enum Motion { Walk, Float, Swim, Seabed, Fly }

/// <summary>Où vit une créature. Rare : on n'en croise qu'une, de temps en temps.</summary>
public readonly record struct Habitat(Land Land, Motion Way, int Group = 1, bool Rare = false, double Height = 0);

/// <summary>Les créatures du bestiaire dans le monde : apparition par pays, et petite vie.</summary>
public sealed partial class Wildlife
{
    /// <summary>Créatures du bestiaire au plus autour d'un joueur.</summary>
    public const int BeastsPerPlayer = 10;

    // Le léviathan n'y est pas : c'est un boss, il viendra avec son combat.
    public static readonly IReadOnlyDictionary<Species, Habitat> Homes = new Dictionary<Species, Habitat>
    {
        [Species.Mousseron] = new(Land.Meadow, Motion.Walk, 3),
        [Species.RenardBraise] = new(Land.Meadow, Motion.Walk, 2),
        [Species.HibouEcorce] = new(Land.Meadow, Motion.Walk),
        [Species.LievrePissenlit] = new(Land.Meadow, Motion.Walk, 3),
        [Species.OursRuche] = new(Land.Meadow, Motion.Walk, Rare: true),
        [Species.CerfCerisier] = new(Land.Meadow, Motion.Walk, 2),
        [Species.EcureuilPlaneur] = new(Land.Meadow, Motion.Walk, 2),
        [Species.PapillonVitrail] = new(Land.Meadow, Motion.Fly, 3, Height: 2.5),
        [Species.TortueMontagne] = new(Land.Meadow, Motion.Walk, Rare: true),
        [Species.PanthereLiane] = new(Land.Jungle, Motion.Walk),
        [Species.ParesseuxJardin] = new(Land.Jungle, Motion.Walk),
        [Species.GrenouilleCloche] = new(Land.Jungle, Motion.Walk, 3),
        [Species.ToucanLanterne] = new(Land.Jungle, Motion.Fly, 2, Height: 7),
        [Species.SerpentPlumes] = new(Land.Jungle, Motion.Fly, Height: 3),
        [Species.GorilleMousse] = new(Land.Jungle, Motion.Walk, Rare: true),
        [Species.LezardCristal] = new(Land.Canyon, Motion.Walk, 2),
        [Species.ScorpionAmbre] = new(Land.Canyon, Motion.Walk),
        [Species.VautourVoile] = new(Land.Canyon, Motion.Fly, 2, Height: 18),
        [Species.BelierRoc] = new(Land.Canyon, Motion.Walk, 2),
        [Species.VerSables] = new(Land.Canyon, Motion.Walk),
        [Species.FennecEcho] = new(Land.Canyon, Motion.Walk, 2),
        [Species.YetiDoux] = new(Land.Mist, Motion.Walk, Rare: true),
        [Species.ChevreNuage] = new(Land.Mist, Motion.Walk, 3),
        [Species.AigleTonnerre] = new(Land.Mist, Motion.Fly, Height: 16),
        [Species.LoupGivre] = new(Land.Mist, Motion.Walk, 3),
        [Species.SalamandreBrume] = new(Land.Mist, Motion.Walk, 2),
        [Species.CygneLune] = new(Land.Lake, Motion.Float, 2),
        [Species.LoutrePerle] = new(Land.Lake, Motion.Float, 2),
        [Species.Libellule] = new(Land.Lake, Motion.Fly, 3, Height: 2),
        [Species.Axolotl] = new(Land.Lake, Motion.Seabed, 2),
        [Species.HeronRoseau] = new(Land.Lake, Motion.Float),
        [Species.RaieManteau] = new(Land.Sea, Motion.Swim),
        [Species.PieuvrePeintre] = new(Land.Sea, Motion.Seabed, 2),
        [Species.MureneRuban] = new(Land.Sea, Motion.Swim),
        [Species.TortueMarine] = new(Land.Sea, Motion.Swim, 2),
        [Species.DauphinComete] = new(Land.Sea, Motion.Swim, 3, Height: 1),
        [Species.PoissonAbysses] = new(Land.Sea, Motion.Swim, 2, Height: -1),
        [Species.HomardForteresse] = new(Land.Sea, Motion.Seabed, Rare: true),
        [Species.RaieNuages] = new(Land.Sky, Motion.Fly, Height: 30),
        [Species.ColibriPrisme] = new(Land.Sky, Motion.Fly, 3, Height: 6),
        [Species.LionAile] = new(Land.Sky, Motion.Fly, Height: 20),
        [Species.Ballonneau] = new(Land.Sky, Motion.Fly, 3, Height: 14),
        [Species.Phenix] = new(Land.Sky, Motion.Fly, Rare: true, Height: 26),
        [Species.ChauveSouris] = new(Land.Cave, Motion.Fly, 4, Height: 3),
        [Species.TaupeGeode] = new(Land.Cave, Motion.Walk),
        [Species.AraigneeTisseuse] = new(Land.Cave, Motion.Walk),
        [Species.FeuFollet] = new(Land.Cave, Motion.Fly, 2, Height: 2),
    };

    private Land LandAt(World world, int x, int z)
    {
        var g = world.Generator;
        var ground = g.HeightAt(x, z);
        if (g.IsLake(x, z)) return Land.Lake;
        if (ground <= WorldConst.SeaLevel - 3) return Land.Sea;
        if (g.IsCanyon(x, z)) return Land.Canyon;
        if (g.IsMist(x, z)) return Land.Mist;
        return g.IsJungle(x, z) ? Land.Jungle : Land.Meadow;
    }

    /// <summary>Essaie de faire apparaître une famille près d'un joueur, selon le pays où tombe le tirage.</summary>
    private void SummonBeasts(World world, Presence near, bool night)
    {
        if (_creatures.Count(c => Homes.ContainsKey(c.Species) && Distance2(c, near) < 56 * 56) >= BeastsPerPlayer) return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 16 + random.NextDouble() * 26;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z);
        var land = IsDeep(world, near) ? Land.Cave
            // De jour comme de nuit, une fois sur cinq, on lève les yeux : la faune du ciel.
            : random.Next(5) == 0 ? Land.Sky
            : LandAt(world, bx, bz);

        var choices = Homes.Where(h => h.Value.Land == land &&
            (!h.Value.Rare || random.Next(8) == 0 && !_creatures.Any(c => c.Species == h.Key)) &&
            _creatures.Count(c => c.Species == h.Key && Distance2(c, near) < 56 * 56) < h.Value.Group).ToList();
        // La nuit, les feux-follets sortent aussi des grottes.
        if (night && land == Land.Meadow && random.Next(6) == 0) choices = [new(Species.FeuFollet, Homes[Species.FeuFollet])];
        if (choices.Count == 0) return;
        var (species, home) = choices[random.Next(choices.Count)];

        for (var i = random.Next(1, home.Group + 1); i > 0; i--)
        {
            double px = x + random.NextDouble() * 6 - 3, pz = z + random.NextDouble() * 6 - 3;
            if (Place(world, near, home, px, pz) is not { } y) continue;
            var beast = Add(species, px, y, pz);
            (beast.AnchorX, beast.AnchorY, beast.AnchorZ) = (px, y, pz);
            beast.Anim = home.Way switch { Motion.Fly => Anim.Vol, Motion.Swim or Motion.Float => Anim.Marche, _ => Anim.Repos };
        }
    }

    /// <summary>La hauteur où poser la créature à cet endroit, ou null s'il ne lui convient pas.</summary>
    private double? Place(World world, Presence near, Habitat home, double x, double z)
    {
        int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z), ground = world.Generator.HeightAt(bx, bz);
        if (home.Land == Land.Cave)
        {
            // Sous terre, on cherche un sol libre près de la hauteur du joueur.
            for (var y = (int)near.Y + 4; y > (int)near.Y - 8; y--)
                if (world.Peek(new BlockPos(bx, y - 1, bz)) is { } floor && Blocks.IsSolid(floor) && Free(world, bx, y, bz))
                    return home.Way == Motion.Fly ? (Free(world, bx, y + (int)home.Height, bz) ? y + home.Height : y) : y;
            return null;
        }
        var depth = WorldConst.SeaLevel - ground;
        switch (home.Way)
        {
            case Motion.Walk:
                return world.Peek(new BlockPos(bx, ground, bz)) is { } soil && Blocks.IsSolid(soil) && Free(world, bx, ground + 1, bz)
                    ? ground + 1 : null;
            case Motion.Float:
                return depth >= 0 && Water(world, x, WorldConst.SeaLevel, z) ? WorldConst.SeaLevel + 0.6 : null;
            case Motion.Seabed:
                return depth >= 2 && Water(world, x, ground + 1.5, z) ? ground + 1 : null;
            case Motion.Swim:
                if (depth < (home.Height < 0 ? 10 : 5)) return null;
                // Les dauphins restent près de la surface, les poissons des abysses près du fond.
                var sea = home.Height > 0 ? WorldConst.SeaLevel - 1.5
                    : home.Height < 0 ? ground + 3 : ground + 2 + random.NextDouble() * (depth - 4);
                return Water(world, x, sea, z) ? sea : null;
            default:
                var air = Math.Max(ground, WorldConst.SeaLevel) + 1 + home.Height;
                return world.Peek(Cell(x, air, z)) == Block.Air ? air : null;
        }
    }

    /// <summary>Flâner, regarder le veilleur, fuir s'il arrive en courant ; les fonds, l'eau et le ciel ont leurs règles.</summary>
    private void Roam(World world, Creature c, Habitat home, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var model = Creatures.Get(c.Species);
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        var towards = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));
        c.Timer -= dt;

        // Le ver dort sous le sable et jaillit quand on approche.
        if (c.Species == Species.VerSables)
        {
            var was = c.Anim;
            c.Anim = distance > 10 ? Anim.Sommeil : distance > 4 ? Anim.Repos : Anim.Curieux;
            if (was == Anim.Sommeil) c.Yaw = towards;
            return;
        }

        var scared = home.Way == Motion.Walk && !home.Rare && distance < 5 && _players[nearest.Id].Speed > 5.2;
        if (scared) (c.Anim, c.Yaw, c.Timer) = (Anim.Fuite, towards + MathF.PI, 1.5);
        else if (c.Timer <= 0)
        {
            var roll = random.Next(10);
            c.Anim = home.Way switch
            {
                Motion.Fly => Anim.Vol,
                Motion.Swim => Anim.Marche,
                _ when night && roll < 5 && home.Land != Land.Cave => Anim.Sommeil,
                _ when distance < 6 && roll < 6 => Anim.Curieux,
                _ => roll < 5 ? Anim.Marche : Anim.Repos,
            };
            c.Yaw = c.Anim == Anim.Curieux ? towards : random.NextSingle() * MathF.Tau;
            c.Timer = 2 + random.NextDouble() * 5;
        }
        if (c.Anim is not (Anim.Marche or Anim.Fuite or Anim.Vol)) return;

        var speed = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt;
        double dx = -Math.Sin(c.Yaw) * speed, dz = -Math.Cos(c.Yaw) * speed;
        double x = c.X + dx, z = c.Z + dz;
        // Ceux qui volent et nagent ne s'éloignent pas de chez eux.
        if (home.Way is Motion.Fly or Motion.Swim or Motion.Float &&
            (x - c.AnchorX) * (x - c.AnchorX) + (z - c.AnchorZ) * (z - c.AnchorZ) > 18 * 18)
            c.Yaw = (float)Math.Atan2(-(c.AnchorX - c.X), -(c.AnchorZ - c.Z));

        var free = true;
        switch (home.Way)
        {
            case Motion.Walk:
                free = Step(world, c, dx, dz);
                break;
            case Motion.Seabed:
                var bed = world.Generator.HeightAt((int)Math.Floor(x), (int)Math.Floor(z));
                free = Math.Abs(bed + 1 - c.Y) <= 1.5 && Water(world, x, bed + 1.5, z);
                if (free) (c.X, c.Y, c.Z) = (x, bed + 1, z);
                break;
            default:
                var y = c.AnchorY + Math.Sin((c.X + c.Z) * 0.25 + c.Id) * (home.Way == Motion.Float ? 0 : home.Way == Motion.Fly ? 0.8 : 0.4);
                var there = world.Peek(Cell(x, y, z));
                // Le nez un peu devant : on ne fonce ni dans la roche ni hors de l'eau.
                double fx = x - Math.Sin(c.Yaw) * 1.2, fz = z - Math.Cos(c.Yaw) * 1.2;
                free = home.Way switch
                {
                    Motion.Fly => there == Block.Air && world.Peek(Cell(fx, y, fz)) == Block.Air,
                    Motion.Float => Water(world, fx, WorldConst.SeaLevel, fz),
                    _ => Water(world, x, y, z) && Water(world, fx, y, fz),
                };
                if (free) (c.X, c.Y, c.Z) = (x, y, z);
                break;
        }
        if (!free) (c.Yaw, c.Timer) = (c.Yaw + 2.4f, 1.5);
    }
}
