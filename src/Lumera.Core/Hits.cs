namespace Lumera.Core;

/// <summary>De quelle famille est une créature, pour son cri quand on la frappe.</summary>
public enum HurtFamily { Menue, Bete, Grande, Oiseau, Reptile, Aquatique, Insecte, Pierre, Esprit, Personne }

/// <summary>La façon de tomber : sur le flanc, en chute depuis les airs, ventre en l'air, en s'évaporant, ou (les géants) en s'affaissant sur place.</summary>
public enum Fall { Side, Drop, BellyUp, Wisp, Slump }

/// <summary>
/// Un coup qui a porté, à montrer chez chacun : où était la créature, vers où elle est repoussée
/// (Dx, Dz), si elle en est morte, et qui a frappé (-1 : personne).
/// </summary>
public readonly record struct Blow(int Id, Species Species, float X, float Y, float Z, float Yaw, float Dx, float Dz, bool Died, bool Young, int By);

/// <summary>La posture d'une créature morte à un instant donné.</summary>
public readonly record struct Corpse(float Roll, float Pitch, float Side, float Lift, float Fade, float Shrink);

/// <summary>Les règles des coups reçus par les créatures : recul, famille, chute.</summary>
public static class Hits
{
    /// <summary>Durée du recul, puis du spectacle de la mort (en secondes).</summary>
    public const double ReelSeconds = 0.22, DeathSeconds = 2.3, FadeFrom = 1.5;

    /// <summary>De combien de blocs un coup la repousse : les petites volent loin, les géantes bougent à peine.</summary>
    public static double Reel(Species s)
    {
        var half = Wildlife.Hitbox(s).Half;
        var far = Math.Clamp(0.45 / half, 0.15, 0.9);
        var armored = Wildlife.Monsters.TryGetValue(s, out var menace) && menace.Armored
            || Wildlife.Ripostes.TryGetValue(s, out menace) && menace.Armored;
        return armored ? far * 0.6 : far;
    }

    public static HurtFamily Family(Species s) => s switch
    {
        Species.Veilleur or Species.Kitsa or Species.Neli or Species.Orune or Species.Airan or Species.Martelin
            or Species.Ecumeur or Species.CapitaineEcumeur => HurtFamily.Personne,
        Species.Pelotin or Species.Balancin or Species.Fouisseur or Species.Mousseron or Species.LievrePissenlit
            or Species.EcureuilPlaneur or Species.GrenouilleCloche or Species.FennecEcho or Species.LoutrePerle
            or Species.Axolotl or Species.Ballonneau or Species.TaupeGeode or Species.ChauveSouris => HurtFamily.Menue,
        Species.HibouEcorce or Species.ToucanLanterne or Species.VautourVoile or Species.AigleTonnerre or Species.CygneLune
            or Species.HeronRoseau or Species.ColibriPrisme or Species.Phenix or Species.Plumet or Species.HarpieOrage => HurtFamily.Oiseau,
        Species.FeeDragon or Species.Drake or Species.Basilic or Species.Dragon or Species.LezardCristal or Species.SerpentPlumes
            or Species.SalamandreBrume or Species.GuivreCavernes or Species.HydreRoseaux => HurtFamily.Reptile,
        Species.Orque or Species.Carpe or Species.Meduse or Species.Etincelle or Species.Hippocampe or Species.Aiguillette
            or Species.Requin or Species.RaieManteau or Species.PieuvrePeintre or Species.MureneRuban or Species.TortueMarine
            or Species.DauphinComete or Species.PoissonAbysses or Species.MeduseCathedrale or Species.NautileSpirale or Species.DragonVarech
            or Species.Nudibranche or Species.CalmarEncre or Species.AnguilleFoudre or Species.VerCheminee
            or Species.BaudroieLanterne or Species.ChapeletGouffres or Species.RaieConstellation or Species.Lampyre => HurtFamily.Aquatique,
        Species.PapillonVitrail or Species.Libellule or Species.ScorpionAmbre or Species.AraigneeTisseuse or Species.Crabe
            or Species.HomardForteresse or Species.VerSables or Species.BernardCitadelle or Species.OursinAstre => HurtFamily.Insecte,
        Species.Golem or Species.GolemMontagne or Species.Benitier or Species.Scaphandrier => HurtFamily.Pierre,
        Species.FeuFollet or Species.Songecreux or Species.Chuchoteur or Species.Pantin or Species.MangeReves
            or Species.BrameNuit or Species.MainRampante => HurtFamily.Esprit,
        Species.Baleine or Species.Colosse or Species.Leviathan or Species.LeviathanNuages or Species.TortueMontagne
            or Species.OursRuche or Species.GorilleMousse or Species.YetiDoux or Species.RaieNuages => HurtFamily.Grande,
        _ => HurtFamily.Bete,
    };

    /// <summary>Comment elle tombe, selon l'endroit où elle meurt.</summary>
    public static Fall FallOf(Species s, bool inWater, bool airborne) =>
        s is Species.FeuFollet or Species.Chuchoteur ? Fall.Wisp
        // La baleine est grande comme une colline : elle ne bascule pas, même en plein ciel.
        : s == Species.Baleine ? Fall.Slump
        : inWater ? Fall.BellyUp
        : airborne ? Fall.Drop
        // Couché sur le flanc, un corps aussi large balaierait tout autour de lui.
        : s is Species.Dragon or Species.Tortue or Species.TortueMontagne or Species.RaieNuages or Species.HomardForteresse
            or Species.Leviathan or Species.GolemMontagne
            or Species.GuivreCavernes or Species.HydreRoseaux or Species.LeviathanNuages ? Fall.Slump
        : Fall.Side;

    /// <summary>
    /// La posture après <paramref name="t"/> secondes. <paramref name="sign"/> (-1 ou 1) : de quel côté elle
    /// bascule ; half et top : sa demi-largeur et sa hauteur. Le corps tourne autour de son milieu, pas
    /// de ses pieds : il ne traverse pas le sol.
    /// </summary>
    public static Corpse Pose(Fall fall, double t, float sign, float half, float top)
    {
        var fade = (float)Math.Clamp((t - FadeFrom) / (DeathSeconds - FadeFrom), 0, 1);
        var shrink = 1 - 0.3f * fade;
        var middle = top * 0.45f;
        if (fall == Fall.Wisp)
        {
            var rise = Smooth(t / DeathSeconds);
            return new(sign * 0.4f * rise, 0.5f * rise, 0, 0.6f * rise, Smooth((t - 0.5) / (DeathSeconds - 0.5)), 1 - 0.7f * rise);
        }
        if (fall == Fall.Slump)
        {
            var sag = Smooth((t - 0.1) / 0.9);
            return new(sign * 0.12f * sag, -0.1f * sag, 0, -top * 0.2f * sag, fade, 1 - 0.15f * fade);
        }
        if (fall == Fall.BellyUp)
        {
            var turn = sign * MathF.PI * Smooth(t / 0.9);
            return new(turn, 0, middle * MathF.Sin(turn), middle * (1 - MathF.Cos(turn)), fade, shrink);
        }
        // Elle chancelle, bascule de plus en plus vite, rebondit à peine, puis ne bouge plus.
        var p = (float)Math.Clamp((t - 0.1) / 0.5, 0, 1);
        var down = p * p;
        var bounce = t is > 0.6 and < 0.85 ? 0.14f * MathF.Sin((float)((t - 0.6) / 0.25) * MathF.PI) : 0;
        var roll = sign * (MathF.PI / 2 * down - bounce);
        var rest = Math.Min(half, middle) * 0.9f;
        return new(roll, 0, middle * MathF.Sin(roll), middle * (1 - MathF.Cos(roll)) - (middle - rest) * down, fade, shrink);
    }

    private static float Smooth(double x)
    {
        var c = (float)Math.Clamp(x, 0, 1);
        return c * c * (3 - 2 * c);
    }
}

public sealed partial class Creature
{
    /// <summary>Secondes de recul qui restent, et le recul entier à parcourir (en blocs).</summary>
    internal double Reeling, ReelX, ReelZ;
}

public sealed partial class Wildlife
{
    private readonly List<Blow> _blows = [];
    private World? _lastWorld;

    /// <summary>Les coups qui ont porté depuis le dernier appel.</summary>
    public List<Blow> TakeBlows()
    {
        var taken = _blows.ToList();
        _blows.Clear();
        return taken;
    }

    /// <summary>Lance le recul (à l'opposé de qui frappe) et note le coup.</summary>
    private void Struck(Creature c, Presence? by, bool died, double knock = 1)
    {
        double dx = 0, dz = 0;
        if (by is { } from)
        {
            (dx, dz) = (c.X - from.X, c.Z - from.Z);
            var far = Math.Sqrt(dx * dx + dz * dz);
            // Frappée d'en plein dessus : elle recule du côté où elle ne regarde pas.
            (dx, dz) = far < 0.05 ? (Math.Sin(c.Yaw), Math.Cos(c.Yaw)) : (dx / far, dz / far);
            // Négatif : le fouet tire vers soi, sans jamais amener la créature sur le joueur.
            var length = knock >= 0 ? Hits.Reel(c.Species) * knock : -Math.Min(Math.Max(0, far - 1.6), Hits.Reel(c.Species) * 4 * -knock);
            (c.Reeling, c.ReelX, c.ReelZ) = (Hits.ReelSeconds, dx * length, dz * length);
        }
        // Morte, elle ne sera plus mise à jour : son dernier recul se fait tout de suite.
        if (died && _lastWorld is { } world)
            while (c.Reeling > 0) Reel(world, c, Hits.ReelSeconds / 6);
        if (_blows.Count >= 64) _blows.RemoveAt(0);
        _blows.Add(new(c.Id, c.Species, (float)c.X, (float)c.Y, (float)c.Z, c.Yaw, (float)dx, (float)dz, died, c.Young, by?.Id ?? -1));
    }

    /// <summary>Un bout du recul : vif au début, doux à la fin.</summary>
    private static void Reel(World world, Creature c, double dt)
    {
        static double Ease(double left) => 1 - Math.Pow(left / Hits.ReelSeconds, 2);
        var after = Math.Max(0, c.Reeling - dt);
        var part = Ease(after) - Ease(c.Reeling);
        c.Reeling = after < 1e-9 ? 0 : after;
        Shift(world, c, c.ReelX * part, c.ReelZ * part);
    }

    /// <summary>Pousse une créature sans jamais lui faire traverser un mur ni tomber d'une île.</summary>
    private static void Shift(World world, Creature c, double dx, double dz)
    {
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length <= 0) return;
        if (c.Aboard is { } ship)
        {
            var pose = ship.PoseAt(world.SailTime);
            var (u0, v0) = pose.Local(c.X, c.Z);
            var (u1, v1) = pose.Local(c.X + dx, c.Z + dz);
            Pace(ship, c, u1 - u0, v1 - v0);
            (c.X, c.Z) = pose.World(c.DeckU, c.DeckV);
            return;
        }
        var wet = Water(world, c.X, c.Y + 0.3, c.Z);
        if (!wet && world.Peek(Cell(c.X, c.Y - 0.2, c.Z)) is { } floor && Blocks.IsSolid(floor))
        {
            var (x, y, z) = (c.X, c.Y, c.Z);
            // Debout : pas de marche à gravir, ni de chute de plus d'un bloc.
            if (Step(world, c, dx, dz, climb: 0) && y - c.Y > 1.01) (c.X, c.Y, c.Z) = (x, y, z);
            return;
        }
        // Dans l'eau ou dans les airs : la place doit être libre un peu plus loin que le corps.
        double ax = c.X + dx + dx / length * 0.4, az = c.Z + dz + dz / length * 0.4;
        bool Open(double x, double z) => wet ? Water(world, x, c.Y + 0.3, z) : world.Peek(Cell(x, c.Y + 0.3, z)) == Block.Air;
        if (!Open(ax, az) || !Open(c.X + dx, c.Z + dz)) return;
        (c.X, c.Z) = (c.X + dx, c.Z + dz);
    }
}
