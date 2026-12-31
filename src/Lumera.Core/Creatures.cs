using System.Numerics;

namespace Lumera.Core;

public enum Species { CerfLanterne, Pelotin, Veilleur, FeeDragon, Drake, Balancin, Fouisseur, Rodeur, Kitsa, Orque, Basilic, Cabri, Dragon, Carpe, Neli, Meduse, Tortue, Golem, Baleine, Colosse, Etincelle, Hippocampe, Plumet, Orune, Airan, Aiguillette, Requin, Crabe,
    Mousseron, RenardBraise, HibouEcorce, LievrePissenlit, OursRuche, CerfCerisier, EcureuilPlaneur, PapillonVitrail,
    PanthereLiane, ParesseuxJardin, GrenouilleCloche, ToucanLanterne, SerpentPlumes, GorilleMousse,
    LezardCristal, ScorpionAmbre, VautourVoile, BelierRoc, VerSables, FennecEcho,
    YetiDoux, ChevreNuage, AigleTonnerre, LoupGivre, SalamandreBrume,
    CygneLune, LoutrePerle, Libellule, Axolotl, HeronRoseau,
    RaieManteau, PieuvrePeintre, MureneRuban, TortueMarine, DauphinComete, PoissonAbysses, HomardForteresse, Leviathan,
    RaieNuages, ColibriPrisme, LionAile, Ballonneau, Phenix,
    ChauveSouris, TaupeGeode, AraigneeTisseuse, FeuFollet, TortueMontagne,
    GolemMontagne, GuivreCavernes, HarpieOrage, LeviathanNuages, HydreRoseaux,
    Songecreux, Chuchoteur, Pantin, MangeReves, BrameNuit, MainRampante,
    Ecumeur, CapitaineEcumeur,
    // Les abysses (Bestiary/Abysses.cs).
    MeduseCathedrale, NautileSpirale, DragonVarech, Benitier, Nudibranche, BernardCitadelle, OursinAstre, CalmarEncre, AnguilleFoudre, Scaphandrier, VerCheminee,
    BaudroieLanterne, ChapeletGouffres, RaieConstellation, Lampyre,
    // Le petit peuple des forges (Dwarves/Martelins.cs).
    Martelin,
    // Les légendaires (Bestiary/Legends.cs).
    FeeDragonAncestrale, DrakeAncestral, BasilicAncestral, OrqueAncestrale }

public enum Limb { Body, Head, ArmL, ArmR, LegFL, LegFR, LegBL, LegBR, Tail, WingL, WingR, Neck2, Neck3, Skull, Tail2, Tail3, Tail4, Tail5, Tail6, Tail7, Tail8, Tail9, KneeFL, KneeFR, KneeBL, KneeBR, PawFL, PawFR, PawBL, PawBR, WingTipL, WingTipR, Jaw, HandL, HandR, FingerAL, FingerAR, FingerBL, FingerBR }

public enum Anim { Repos, Marche, Fuite, Sommeil, Curieux, Vol, Riposte, Travail }

/// <summary>Un animal ou un personnage. Le modèle regarde vers -Z, les pieds à la hauteur 0.</summary>
public sealed record CreatureModel(
    Species Species, string Name, string Role, float Walk, float Run,
    IReadOnlyDictionary<Limb, Vector3> Pivots)
{
    /// <summary>Tout le modèle : des volumes et des voiles aux textures en pixels, en triangles.</summary>
    public IReadOnlyList<Tri> Triangles { get; init; } = [];

    // Ce qui suit est facultatif : chaque créature du bestiaire règle ici ses propres gestes.

    /// <summary>Gestes propres à l'espèce ; null pour un membre qui suit les gestes communs.</summary>
    public Func<Limb, Anim, float, LimbPose?>? Moves { get; init; }
    /// <summary>Hauteur propre du corps entier ; null pour la hauteur commune.</summary>
    public Func<Anim, float, float?>? Bob { get; init; }
    /// <summary>Membres cachés selon l'animation (ailes repliées et déployées).</summary>
    public Func<Limb, Anim, bool>? Shows { get; init; }
    /// <summary>De combien le corps s'abaisse pour dormir (valeur négative).</summary>
    public float SleepLift { get; init; } = -0.3f;
    /// <summary>Appuis des pattes à genoux ; null pour des pattes simples.</summary>
    internal Creatures.Rig? Legs { get; init; }
    /// <summary>Les volumes qu'on ne traverse pas (la baleine céleste et la tortue-montagne).</summary>
    internal IReadOnlyList<GiantDeck.Solid> Solids { get; init; } = [];
    /// <summary>Les grilles de cubes d'un géant sculpté (le golem-montagne).</summary>
    internal IReadOnlyList<VoxelGrid> Grids { get; init; } = [];
}

/// <summary>Rotation d'un membre : Pitch positif lève la tête ou avance un pied ; Roll bat des ailes.</summary>
public readonly record struct LimbPose(float Pitch, float Yaw, float Roll = 0);

/// <summary>Les modèles et leurs animations. Le jeu et la galerie lisent la même chose.</summary>
public static partial class Creatures
{
    public static readonly IReadOnlyList<CreatureModel> Models = [Deer(), Pelotin(), Watcher(), FairyDragon(), Drake(), Swinger(), Digger(), Prowler(), Kitsune(), Orca(), Basilisk(), Goat(), GreatDragon(), Koi(), Fisher(), Jellyfish(), Turtle(), MossGolem(), SkyWhale(), Colossus(), Sparkfish(), Seahorse(), Puffbird(), Giant(), SkyFolk(), Needlefish(), Shark(), Crab(),
        .. MeadowBeasts(), .. RainforestBeasts(), .. AmberBeasts(), .. SummitsBeasts(), .. MirrorsBeasts(), .. DeepsBeasts(), .. HeightsBeasts(), .. NightBeasts(), .. BossBeasts(), .. NightmareBeasts(), .. PirateBeasts(), .. AbyssBeasts(), .. DwarfBeasts(), .. LegendBeasts()];

    public static CreatureModel Get(Species s) => Models[(int)s];

    /// <summary>Combien d'apparences a cette espèce. Elles bougent toutes de la même façon.</summary>
    public static int Variants(Species s) => s switch { Species.Veilleur => Looks.Length, Species.Kitsa => Foxes.Length, Species.Neli => 3, Species.Orune => 2, Species.Airan => 2, Species.ParesseuxJardin => Nesters.Length, Species.FeeDragon => FairyPalette.All.Count, Species.Martelin => Martelins.Looks, _ => 1 };

    /// <summary>L'apparence d'une bête d'après son numéro : la même chez l'hôte et chez les invités.</summary>
    public static int LookOf(Species s, int id) => Math.Abs(id % Variants(s));

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Species, int), CreatureModel> Others = new();

    public static CreatureModel Get(Species s, int variant)
    {
        // Un Veilleur composé par un joueur a son propre numéro, hors de la liste des modèles.
        var v = s == Species.Veilleur && Skin.From(variant) is not null ? variant : Math.Abs(variant % Variants(s));
        if (v == 0) return Get(s);
        return Others.GetOrAdd((s, v), key => key.Item1 switch
        {
            Species.Veilleur => Watcher(key.Item2), Species.Kitsa => Kitsune(key.Item2), Species.Orune => Giant(key.Item2), Species.Airan => SkyFolk(key.Item2), Species.ParesseuxJardin => ParesseuxJardinModel(key.Item2), Species.Martelin => Martelin(key.Item2), Species.FeeDragon => FairyDragon(FairyPalette.All[key.Item2].Colors), _ => Fisher(key.Item2),
        });
    }

    /// <summary>Les créatures du bestiaire (après le crabe) portent leurs gestes avec leur modèle.</summary>
    private static CreatureModel? Extra(Species s) => s > Species.Crabe ? Models[(int)s] : null;

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>
    /// Celles qui nagent ou flottent sans pattes font le même geste en avançant et à l'arrêt :
    /// au repos, il est seulement plus lent, et l'on voit la différence.
    /// </summary>
    private static double Calm(Species s, Anim anim, double t) => anim == Anim.Repos && s is Species.Carpe or Species.Meduse or
        Species.Baleine or Species.Etincelle or Species.Hippocampe or Species.Aiguillette or Species.Requin or
        Species.MeduseCathedrale or Species.NautileSpirale or Species.DragonVarech or Species.Benitier or Species.Nudibranche or
        Species.OursinAstre or Species.CalmarEncre or Species.AnguilleFoudre or Species.VerCheminee or Species.BaudroieLanterne or
        Species.ChapeletGouffres or Species.RaieConstellation or Species.Lampyre ? t * 0.55 : t;

    /// <summary>Hauteur du modèle entier : respiration, bonds, couché pour dormir.</summary>
    public static float Lift(Species s, Anim anim, double t)
    {
        t = Calm(s, anim, t);
        if (Attacking(s, anim) && AttackLift(s, (float)t) is { } leap) return leap;
        if (anim == Anim.Riposte) anim = Anim.Curieux; // la même posture d'attaque
        var f = (float)t;
        if (Extra(s) is { } own)
        {
            if (own.Bob?.Invoke(anim, f) is { } lift) return lift;
            if (anim == Anim.Sommeil) return own.SleepLift + MathF.Sin(f * 1.2f) * 0.012f;
        }
        return anim switch
        {
            Anim.Sommeil => s switch
                {
                    Species.CerfLanterne => -0.66f, Species.Pelotin => -0.18f, Species.FeeDragon => -0.56f * FairySize,
                    Species.Drake => -0.46f, Species.Balancin => -0.3f, Species.Fouisseur => -0.16f, Species.Rodeur => -0.4f, Species.Kitsa => -0.3f, Species.Orque => -0.08f, Species.Basilic => -0.4f, Species.Cabri => -0.55f, Species.Dragon => -5.2f, Species.Carpe => -0.04f, Species.Neli => -0.42f, Species.Orune => -0.8f, Species.Airan => -0.45f, Species.Meduse => -0.3f, Species.Tortue => -0.22f, Species.Golem => -0.55f, Species.Baleine or Species.Etincelle or Species.Hippocampe or Species.Plumet or Species.Aiguillette or Species.Requin or Species.Crabe => 0, Species.Colosse => -0.96f, _ => -0.6f,
                }
                            + MathF.Sin(f * 1.2f) * 0.012f,
            _ when s == Species.Meduse => MathF.Sin(f * 1.3f) * 0.16f,
            // La baleine ne tressaute pas : on marche dessus.
            _ when s == Species.Baleine => 0,
            // Le grand dragon respire lentement, et monte à chaque battement d'aile.
            Anim.Vol or Anim.Fuite when s == Species.Dragon => MathF.Sin(f * MathF.PI - 1.4f) * 0.8f,
            Anim.Marche when s == Species.Dragon => -0.4f + MathF.Sin(f * Step / 3 * 2) * 0.15f,
            _ when s == Species.Dragon => MathF.Sin(f * MathF.PI / 2) * 0.1f,
            // Le grand corps monte et descend au rythme lent de ses ailes.
            Anim.Vol when s == Species.FeeDragon => MathF.Sin(f * MathF.PI - 1.2f) * 0.22f,
            Anim.Vol => MathF.Sin(f * 9) * 0.07f,
            Anim.Marche when s == Species.Pelotin => MathF.Abs(MathF.Sin(f * 6)) * 0.14f,
            Anim.Fuite when s == Species.Pelotin => MathF.Abs(MathF.Sin(f * 10)) * 0.3f,
            // Les dragons articulés s'abaissent un peu et suit le rythme de ses pas.
            Anim.Marche when Walks(s) => -0.035f + MathF.Sin(f * Step * 2) * 0.014f,
            Anim.Marche => MathF.Abs(MathF.Sin(f * 6)) * 0.03f,
            Anim.Fuite => MathF.Abs(MathF.Sin(f * 11)) * 0.18f,
            _ => MathF.Sin(f * 2) * 0.012f,
        };
    }

    /// <summary>
    /// La vouivre a deux jeux d'ailes : repliées, elles servent de pattes avant ; déployées, elles volent.
    /// </summary>
    public static bool Visible(Species s, Limb limb, Anim anim)
    {
        if (anim == Anim.Riposte) anim = Anim.Curieux; // la même posture d'attaque
        if (Extra(s)?.Shows is { } shows) return shows(limb, anim);
        var flying = anim is Anim.Vol or Anim.Fuite;
        // Les membranes du drake ne sortent que pour planer.
        if (s == Species.Drake) return flying || limb is not (Limb.WingL or Limb.WingR);
        if (s != Species.FeeDragon) return true;
        return limb switch
        {
            Limb.WingL or Limb.WingR or Limb.WingTipL or Limb.WingTipR => flying,
            Limb.LegFL or Limb.LegFR or Limb.KneeFL or Limb.KneeFR or Limb.PawFL or Limb.PawFR => !flying,
            _ => true,
        };
    }

    /// <summary>
    /// Le membre qui en porte un autre : le cou et la queue de la fée-dragon sont des chaînes,
    /// où chaque articulation entraîne les suivantes. Null pour un membre posé sur le corps.
    /// </summary>
    public static Limb? Parent(Limb limb) => limb switch
    {
        Limb.Neck2 => Limb.Head, Limb.Neck3 => Limb.Neck2, Limb.Skull => Limb.Neck3, Limb.Tail2 => Limb.Tail,
        >= Limb.Tail3 and <= Limb.Tail9 => limb - 1,
        Limb.WingTipL => Limb.WingL, Limb.WingTipR => Limb.WingR, Limb.Jaw => Limb.Skull,
        Limb.HandL => Limb.WingTipL, Limb.HandR => Limb.WingTipR, Limb.FingerAL or Limb.FingerBL => Limb.HandL, Limb.FingerAR or Limb.FingerBR => Limb.HandR, Limb.KneeFL => Limb.LegFL, Limb.KneeFR => Limb.LegFR, Limb.KneeBL => Limb.LegBL, Limb.KneeBR => Limb.LegBR,
        >= Limb.PawFL and <= Limb.PawBR => limb - 4, _ => null,
    };

    /// <summary>Les dragons dont le cou, la queue et les pattes sont articulés.</summary>
    public static bool Jointed(Species s) => s is Species.FeeDragon or Species.Drake or Species.Basilic or Species.Orque or Species.Dragon;

    /// <summary>Les bêtes dont les pattes ont des genoux et des pieds qui se posent.</summary>
    public static bool Walks(Species s) => (Jointed(s) && s != Species.Orque) || s is Species.CerfLanterne or Species.Cabri or Species.Rodeur or Species.Colosse
        || Extra(s)?.Legs is not null;

    /// <summary>
    /// La cadence des pas des dragons articulés (radians par seconde) : un cycle et demi par seconde,
    /// pour que l'animation de 4 secondes de la galerie boucle sans saut.
    /// </summary>
    private const float Step = MathF.Tau * 1.5f;

    /// <summary>
    /// Les appuis d'un dragon, vus de profil (z, y) : épaule, coude et poignet devant ; hanche, genou
    /// et cheville derrière. Speed est sa vitesse de marche, Lift la hauteur gardée par le pied levé.
    /// </summary>
    internal sealed record Rig(System.Numerics.Vector2 Shoulder, System.Numerics.Vector2 Elbow, System.Numerics.Vector2 Wrist,
        System.Numerics.Vector2 Hip, System.Numerics.Vector2 Knee, System.Numerics.Vector2 Ankle, float Speed);

    // Des propriétés : la liste des modèles est construite avant les champs déclarés plus bas.
    /// <summary>La fée-dragon s'appuie sur ses ailes repliées.</summary>
    internal static Rig FairyDesign => new(new(-0.24f, 1.08f), new(0.03f, 0.82f), new(-0.45f, 0.11f), new(0.34f, 0.93f), new(0.16f, 0.6f), new(0.455f, 0.3f), 1.4f);

    /// <summary>La taille de la fée-dragon par rapport à son dessin : trois fois un veilleur.</summary>
    public const float FairySize = 2.6f;

    private static Rig FairyRig => FairyDesign is var d
        ? new(d.Shoulder * FairySize, d.Elbow * FairySize, d.Wrist * FairySize, d.Hip * FairySize, d.Knee * FairySize, d.Ankle * FairySize, d.Speed * 2)
        : d;

    internal static Rig DrakeRig => new(new(-0.36f, 0.86f), new(-0.2f, 0.52f), new(-0.48f, 0.17f), new(0.44f, 0.84f), new(0.24f, 0.5f), new(0.56f, 0.28f), 1.3f);

    /// <summary>Le basilic marche lourdement, les pattes écartées.</summary>
    internal static Rig BasiliskRig => new(new(-0.48f, 1.0f), new(-0.34f, 0.6f), new(-0.55f, 0.22f), new(0.46f, 0.9f), new(0.28f, 0.56f), new(0.6f, 0.27f), 1f);

    internal static Rig DeerRig => new(new(-0.32f, 0.9f), new(-0.26f, 0.5f), new(-0.34f, 0.14f), new(0.32f, 0.92f), new(0.21f, 0.58f), new(0.42f, 0.29f), 1.1f);
    internal static Rig GoatRig => new(new(-0.27f, 0.68f), new(-0.22f, 0.39f), new(-0.29f, 0.13f), new(0.27f, 0.7f), new(0.17f, 0.45f), new(0.36f, 0.24f), 0.9f);
    internal static Rig ProwlerRig => new(new(-0.26f, 0.74f), new(-0.18f, 0.42f), new(-0.33f, 0.14f), new(0.3f, 0.74f), new(0.14f, 0.46f), new(0.43f, 0.24f), 1.2f);

    private static Rig ColossusRig => ProwlerRig is var d
        ? new(d.Shoulder * ColossusSize, d.Elbow * ColossusSize, d.Wrist * ColossusSize, d.Hip * ColossusSize, d.Knee * ColossusSize, d.Ankle * ColossusSize, d.Speed * 1.3f)
        : d;

    /// <summary>Les appuis du grand dragon, déjà en blocs.</summary>
    internal static Rig GreatDesign => new(new(-4.5f, 11), new(-2.2f, 6.4f), new(-5, 2), new(5.5f, 11.2f), new(3, 6.8f), new(7, 2.6f), 4);

    /// <summary>La marche : arrière gauche, avant gauche, arrière droit, avant droit, à un quart de pas d'écart.</summary>
    private static LimbPose? DragonLegs(Species s, Limb limb, Anim anim, float f)
    {
        var (index, part) = limb switch
        {
            >= Limb.LegFL and <= Limb.LegBR => (limb - Limb.LegFL, 0),
            >= Limb.KneeFL and <= Limb.KneeBR => (limb - Limb.KneeFL, 1),
            >= Limb.PawFL and <= Limb.PawBR => (limb - Limb.PawFL, 2),
            _ => (-1, 0),
        };
        if (index < 0) return null;
        var rig = Extra(s)?.Legs ?? s switch
        {
            Species.FeeDragon => FairyRig, Species.Basilic => BasiliskRig, Species.CerfLanterne => DeerRig,
            Species.Cabri => GoatRig, Species.Rodeur => ProwlerRig, Species.Colosse => ColossusRig, Species.Dragon => GreatDesign, _ => DrakeRig,
        };
        // Avant gauche et avant droit d'abord, puis les deux pattes arrière.
        var front = index < 2;
        var (root, joint, end) = front ? (rig.Shoulder, rig.Elbow, rig.Wrist) : (rig.Hip, rig.Knee, rig.Ankle);
        // Couché, le drake garde les pieds au sol et plie les pattes. La fée-dragon a sa propre pose.
        var folding = anim == Anim.Sommeil && s is Species.Drake or Species.Basilic or Species.Dragon;
        // Le cerf, le cabri et le rôdeur se couchent les pattes repliées sous eux.
        if (anim == Anim.Sommeil && (s is Species.CerfLanterne or Species.Cabri or Species.Rodeur or Species.Colosse || Extra(s)?.Legs is not null))
        {
            var bend = front ? -1.35f : 1.35f;
            return new(part == 0 ? bend : part == 1 ? -2.05f * bend : 1.05f * bend, 0);
        }
        if (anim != Anim.Marche && !folding) return part == 0 ? null : default(LimbPose);
        var (back, up) = (0f, 0f);
        // Un géant lève les pattes à la mesure de sa taille.
        var size = s == Species.FeeDragon ? FairySize : s == Species.Dragon ? 9 : s == Species.Colosse ? ColossusSize : 1;
        if (anim == Anim.Marche)
        {
            // Un géant marche à pas lents.
            var cadence = s == Species.Dragon ? Step / 3 : Step;
            var phase = f * cadence / MathF.Tau + index switch { 0 => 0.75f, 1 => 0.25f, 2 => 0f, _ => 0.5f };
            // Le pied posé recule à la vitesse à laquelle le corps avance.
            (back, up) = Gait.Foot(phase, rig.Speed * Gait.Stance / (cadence / MathF.Tau), (front ? 0.17f : 0.14f) * size);
        }
        // Le corps monte et descend : la cible compense pour que le pied reste au sol.
        var target = end + new System.Numerics.Vector2(back, up - Lift(s, anim, f));
        var (upper, lower) = Gait.Reach(root, joint, end, target);
        if (part == 0) return new(upper, 0);
        if (part == 1) return new(lower, 0);
        // La main et le pied restent à plat ; ils se laissent pendre un peu quand ils sont en l'air.
        return new(-(upper + lower) - up / size * (front ? 1.2f : 2.6f), 0);
    }

    /// <summary>Le cou et la queue des dragons articulés, articulation par articulation.</summary>
    private static LimbPose? DragonSpine(Species s, Limb limb, Anim anim, float f)
    {
        var flying = anim is Anim.Vol or Anim.Fuite;
        // Le basilic a le cou court : sa tête bouge d'un bloc.
        var neck = s is Species.Basilic or Species.Orque ? -1 : limb switch { Limb.Head => 0, Limb.Neck2 => 1, Limb.Neck3 => 2, Limb.Skull => 3, _ => -1 };
        if (neck >= 0)
        {
            // Le drake porte déjà sa tête en avant : il bouge peu son cou court.
            if (s == Species.Drake && anim is Anim.Vol or Anim.Fuite or Anim.Sommeil)
                return anim == Anim.Sommeil
                    ? new((neck switch { 0 => -0.3f, 1 => -0.22f, 2 => -0.05f, _ => 0.55f }) + MathF.Sin(f * 1.2f) * 0.02f, neck == 3 ? 0.15f : 0.2f)
                    : new((neck == 0 ? 0.06f : 0) + MathF.Sin(f * 4 - neck * 0.9f) * 0.03f, MathF.Sin(f * 1.3f - neck * 0.5f) * 0.05f);
            // En vol, le cou s'allonge vers l'avant et la tête reste à l'horizontale.
            if (flying)
                return new((neck switch { 0 => -0.46f, 1 => -0.55f, 2 => -0.04f, _ => 0.98f }) + MathF.Sin(f * 4 - neck * 0.9f) * 0.05f,
                    MathF.Sin(f * 1.3f - neck * 0.5f) * 0.06f);
            return anim switch
            {
                // Le cou se love et la tête se pose près du sol.
                Anim.Sommeil => new((neck switch { 0 => -0.75f, 1 => -0.85f, 2 => -0.45f, _ => 1.55f }) + MathF.Sin(f * 1.2f) * 0.025f,
                    neck == 3 ? 0.2f : 0.28f),
                // Une onde remonte le cou à chaque pas, la tête la compense.
                Anim.Marche => new(MathF.Sin(f * Step * 2 - neck * 0.9f) * (neck == 3 ? -0.05f : 0.045f) - (neck == 0 ? 0.08f : 0), MathF.Sin(f * Step - neck * 0.6f) * 0.06f),
                // Il tend le cou et penche la tête, comme un oiseau qui observe.
                Anim.Curieux => new((neck switch { 0 => -0.22f, 1 => -0.12f, 2 => 0.1f, _ => 0.2f }) + MathF.Sin(f * 2.4f - neck) * 0.09f,
                    MathF.Sin(f * 1.7f - neck * 0.4f) * 0.16f, neck == 3 ? MathF.Sin(f * 1.1f) * 0.35f : 0),
                // Au repos, il respire et regarde lentement autour de lui.
                _ => new(MathF.Sin(f * 1.6f - neck * 0.8f) * 0.07f, MathF.Sin(f * 0.6f - neck * 0.35f) * 0.19f,
                    neck == 3 ? MathF.Sin(f * 0.45f) * 0.12f : 0),
            };
        }

        var tail = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
        if (tail < 0) return null;
        if (s == Species.Basilic)
            return new(0, MathF.Sin(f * (anim == Anim.Marche ? Step : 1.8f) - tail * 0.6f) * (anim == Anim.Sommeil ? 0.02f : 0.09f) + (anim == Anim.Sommeil ? 0.14f : 0));
        if (s == Species.Orque)
        {
            // Une queue de serpent de mer ondule de haut en bas.
            var beat = anim switch { Anim.Fuite => 9f, Anim.Marche or Anim.Vol => 5f, Anim.Sommeil => 1f, _ => 2f };
            return new(MathF.Sin(f * beat - tail * 0.75f) * (tail == 0 ? 0.08f : 0.13f), 0);
        }
        // La queue relevée du drake se déroule en vol.
        if (s == Species.Drake && flying)
            return new((tail >= 2 ? 0.2f : -0.06f) + MathF.Sin(f * 4 - tail * 0.7f) * 0.05f, MathF.Sin(f * 2.5f - tail * 0.5f) * 0.06f);
        // La courbure de chaque articulation : en vol, on la défait presque entièrement.
        ReadOnlySpan<float> curl = [0, 0.5f, 0.63f, 0.77f, 0.82f, 0.91f, 1.08f, 1.12f, 1.43f];
        var wave = MathF.Sin(f * (flying ? 4 : 2) - tail * 0.7f);
        if (flying) return new(curl[tail] * 0.93f + wave * 0.07f - (tail == 0 ? 0.3f : 0), MathF.Sin(f * 2.5f - tail * 0.5f) * 0.06f);
        return new(wave * 0.03f, anim == Anim.Sommeil ? 0.12f : MathF.Sin(f * (anim == Anim.Marche ? Step : 2.2f) - tail * 0.6f) * 0.07f);
    }

    public static LimbPose Pose(Species s, Limb limb, Anim anim, double t)
    {
        t = Calm(s, anim, t);
        if (Attacking(s, anim) && Attack(s, limb, (float)t) is { } strike) return strike;
        if (anim == Anim.Riposte) anim = Anim.Curieux; // la même posture d'attaque
        var f = (float)t;
        if (s == Species.Veilleur && WatcherPose(limb, anim, f) is { } worn) return worn;
        if (Extra(s)?.Moves?.Invoke(limb, anim, f) is { } move) return move;
        if (s == Species.Dragon && GreatPose(limb, anim, f) is { } great) return great;
        if (Jointed(s) && DragonSpine(s, limb, anim, f) is { } spine) return spine;
        if (Walks(s) && DragonLegs(s, limb, anim, f) is { } step) return step;
        var leg = limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR;
        var front = limb is Limb.LegFL or Limb.LegFR;
        // Les pattes en diagonale avancent ensemble.
        var diagonal = limb is Limb.LegFL or Limb.LegBR ? 1f : -1f;
        var arm = limb == Limb.ArmL ? -1f : limb == Limb.ArmR ? 1f : 0;
        var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
        if (s == Species.Meduse)
        {
            // Les filaments ondulent l'un après l'autre.
            var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, Limb.Tail4 => 3, _ => -1 };
            return k < 0 ? default : new(MathF.Sin(f * 1.7f + k * 1.4f) * 0.22f, 0, MathF.Cos(f * 1.3f + k * 2.1f) * 0.18f);
        }
        if (s == Species.Baleine)
        {
            // Une grande onde lente, de haut en bas, et les nageoires qui rament.
            if (wing != 0) return new(0, 0, wing * (-0.08f + MathF.Sin(f * 0.6f) * 0.2f));
            return limb == Limb.Tail ? new(MathF.Sin(f * 0.6f + 1) * 0.05f, 0)
                : limb == Limb.Tail2 ? new(MathF.Sin(f * 0.6f + 1.4f) * 0.09f, 0) : default;
        }
        if (s == Species.Etincelle)
            return limb == Limb.Tail ? new(0, MathF.Sin(f * (anim == Anim.Fuite ? 24 : 13)) * 0.55f) : default;
        if (s == Species.Plumet)
            return limb is Limb.WingL or Limb.WingR
                ? new(0, 0, (limb == Limb.WingL ? -1 : 1) * MathF.Sin(f * (anim == Anim.Fuite ? 22 : 11)) * 0.7f) : default;
        if (s == Species.Hippocampe)
            return limb == Limb.Tail ? new(MathF.Sin(f * 1.6f) * 0.3f, 0)
                : limb == Limb.WingL ? new(0, MathF.Sin(f * 14) * 0.35f) : default;
        if (s is Species.Aiguillette or Species.Requin)
        {
            var sway = s == Species.Requin ? anim == Anim.Fuite ? 9f : 3.5f : anim == Anim.Fuite ? 24f : 12f;
            var wide = s == Species.Requin ? 0.4f : 0.55f;
            return limb == Limb.Tail ? new(0, MathF.Sin(f * sway) * wide)
                : limb == Limb.Head ? new(0, MathF.Sin(f * sway + 2.4f) * 0.07f) : default;
        }
        if (s == Species.Crabe)
        {
            var trot = anim == Anim.Fuite ? 18f : 9f;
            var still = anim is Anim.Curieux or Anim.Repos or Anim.Sommeil;
            if (limb is Limb.ArmL or Limb.ArmR)
                return anim switch
                {
                    Anim.Curieux => new(MathF.Max(0, MathF.Sin(f * 5 + (limb == Limb.ArmL ? 0 : 2))) * 0.6f, 0),
                    // Au repos, une pince puis l'autre se lève un peu.
                    Anim.Repos => new(MathF.Max(0, MathF.Sin(f * 1.6f + (limb == Limb.ArmL ? 0 : 3))) * 0.25f, 0),
                    _ => default,
                };
            if (still || limb is not (Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)) return default;
            var phase = limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI;
            var out_ = limb is Limb.LegFL or Limb.LegBL ? -1 : 1;
            return new(0, 0, out_ * MathF.Max(0, MathF.Sin(f * trot + phase)) * 0.35f);
        }
        if (s == Species.Carpe)
        {
            var rate = anim switch { Anim.Fuite => 14f, Anim.Sommeil => 1.5f, _ => 6f };
            return limb == Limb.Tail ? new(0, MathF.Sin(f * rate) * 0.5f)
                : limb == Limb.Head ? new(0, MathF.Sin(f * rate + 2) * 0.1f) : default;
        }
        if (s == Species.Orque)
        {
            // Les nageoires rament doucement.
            var beat = anim switch { Anim.Fuite => 9f, Anim.Marche or Anim.Vol => 5f, Anim.Sommeil => 1f, _ => 2f };
            // Les ailes de raie battent large ; la tête suit à peine.
            if (wing != 0) return new(0, 0, wing * MathF.Sin(f * beat * 0.6f) * (anim == Anim.Sommeil ? 0.08f : 0.32f));
            return limb == Limb.Head ? new(MathF.Sin(f * beat * 0.6f - 1.2f) * 0.04f, 0) : default;
        }
        // La fée-dragon bat lentement ; le bout de l'aile suit avec un temps de retard et se plie en remontant.
        if (s == Species.FeeDragon)
        {
            var side = limb is Limb.WingL or Limb.WingTipL ? -1f : limb is Limb.WingR or Limb.WingTipR ? 1f : 0;
            if (side != 0)
            {
                if (anim is not (Anim.Vol or Anim.Fuite)) return default;
                var beat = f * (anim == Anim.Fuite ? MathF.PI * 1.5f : MathF.PI);
                return limb is Limb.WingL or Limb.WingR
                    ? new(0, 0, side * (0.08f + MathF.Sin(beat) * 0.42f))
                    : new(0, side * MathF.Max(0, MathF.Cos(beat)) * -0.16f, side * (MathF.Sin(beat - 1.1f) * 0.4f - 0.05f));
            }
        }
        // Les membranes du drake ondulent quand il plane.
        if (wing != 0 && s == Species.Drake) return new(0, 0, wing * (0.12f + MathF.Sin(f * 3) * 0.16f));
        if (wing != 0)
            return anim switch
            {
                Anim.Vol or Anim.Fuite => new(0, 0, wing * (0.15f + MathF.Sin(f * 11) * 0.6f)),
                Anim.Sommeil => new(0, wing * -1.2f, wing * -0.25f), // repliées le long du dos
                Anim.Curieux => new(0, 0, wing * (0.4f + MathF.Sin(f * 4) * 0.1f)),
                _ => new(0, wing * -0.6f, wing * (0.25f + MathF.Sin(f * 2) * 0.05f)),
            };
        switch (anim)
        {
            case Anim.Vol:
                if (leg) return new(front ? 0.9f : -0.9f, 0);
                return limb == Limb.Tail ? new(MathF.Sin(f * 4) * 0.15f, MathF.Sin(f * 2.5f) * 0.2f) : default;
            case Anim.Marche:
                if (leg) return new(MathF.Sin(f * 6) * 0.5f * diagonal, 0);
                if (arm != 0) return new(MathF.Sin(f * 6) * 0.4f * arm, 0);
                if (limb == Limb.Head) return new(MathF.Sin(f * 12) * 0.04f, 0);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 6) * 0.2f) : default;
            case Anim.Fuite:
                // Au galop, les pattes avant puis les pattes arrière.
                if (leg) return new(MathF.Sin(f * 11 + (front ? 0 : 2.2f)) * 0.9f, 0);
                if (arm != 0) return new(MathF.Sin(f * 11) * 0.9f * arm, 0);
                if (limb == Limb.Head) return new(-0.25f, 0);
                return limb == Limb.Tail ? new(0.6f, 0) : default;
            case Anim.Sommeil:
                if (s == Species.FeeDragon && leg && front) return new(0.55f, 0);
                if (leg) return new(front || s is Species.Veilleur or Species.Kitsa or Species.Neli or Species.Orune or Species.Airan ? 1.45f : -1.45f, 0);
                return limb == Limb.Head ? new(-0.75f + MathF.Sin(f * 1.2f) * 0.03f, 0.25f) : default;
            case Anim.Curieux:
                if (limb == Limb.Head) return new(0.12f + MathF.Sin(f * 3) * 0.14f, MathF.Sin(f * 1.7f) * 0.12f);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 9) * 0.5f) : default;
            default:
                if (limb == Limb.Head) return new(MathF.Sin(f * 0.9f) * 0.08f, MathF.Sin(f * 0.55f) * 0.45f);
                if (arm != 0) return new(MathF.Sin(f * 2) * 0.04f * arm, 0);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 2.4f) * 0.25f) : default;
        }
    }
}

/// <summary>Une créature vivante dans le monde.</summary>
public sealed partial class Creature
{
    public required int Id { get; init; }
    public required Species Species { get; set; }
    public double X, Y, Z;
    public float Yaw;
    public Anim Anim;
    public bool Young;
    /// <summary>Identifiant d'élevage ; null pour un animal sauvage.</summary>
    public string? FarmId;
    internal double Timer;
    internal long NextGiftMs;
    internal int Wounds;
    /// <summary>Secondes de rancune (ou de peur) après un coup ; rythme de la tactique de chasse.</summary>
    internal double Anger, Cycle, Spent;
    internal bool Lit;
    /// <summary>De quel côté un tireur contourne un mur (0 : pas encore choisi).</summary>
    internal sbyte Flank;
    internal Nest? Home;
    /// <summary>Le centre du vol d'un dragon.</summary>
    internal double AnchorX, AnchorY, AnchorZ;
    /// <summary>Secondes restantes d'un trajet avec un voyageur sur le dos.</summary>
    internal double Carry;
    /// <summary>Appelée par une flûte : où elle va, et pour combien de temps encore.</summary>
    internal double Called, CallX, CallY, CallZ;
}

/// <summary>Ce que donne un geste envers un animal.</summary>
/// <summary>« Refund » : un ami avait sorti l'objet de son sac et la créature n'en a pas voulu.</summary>
public readonly record struct Interaction(bool Consumed, int Item, int Count, string Message, bool Refund = false)
{
    /// <summary>Ce que laisse une créature vaincue : plusieurs objets à la fois.</summary>
    public (int Item, int Count)[]? Loot { get; init; }
    /// <summary>Où le butin tombe.</summary>
    public System.Numerics.Vector3? At { get; init; }
}

/// <summary>Ce qu'une créature sait d'un joueur.</summary>
public readonly record struct Presence(int Id, double X, double Y, double Z, int Held, float Yaw = 0);

/// <summary>
/// Les animaux sauvages autour des joueurs. Ils apparaissent et disparaissent avec la distance ;
/// ils ne sont pas enregistrés. En partie à plusieurs, seul l'hôte les fait vivre.
/// </summary>
public sealed partial class Wildlife(Random random, Livestock? livestock = null, Func<long>? clock = null, Graves? graves = null)
{
    private readonly Graves _graves = graves ?? new Graves();
    public const int PerPlayer = 7;
    /// <summary>Geste du basilic monté.</summary>
    public const int PetrifyGesture = -2;
    /// <summary>L'épreuve est réussie : la bête devient un compagnon.</summary>
    public const int TameGesture = -3;
    public const long GrowUpMs = 10 * 60_000, DownMs = 8 * 60_000, BreedMs = 5 * 60_000, FedMs = 2 * 60_000;

    private readonly Func<long> _clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    public Livestock Farm { get; } = livestock ?? new Livestock();
    private readonly List<Creature> _creatures = [];
    private readonly Dictionary<int, (double X, double Z, double Speed)> _players = [];
    private int _nextId = 1;
    private double _sinceSpawn = 10;

    public IReadOnlyList<Creature> All => _creatures;

    /// <summary>La bête devenue compagnon quitte la vie sauvage.</summary>
    public void Tame(int id) => _creatures.RemoveAll(c => c.Id == id);

    public Creature Add(Species species, double x, double y, double z)
    {
        var c = new Creature { Id = _nextId++, Species = species, X = x, Y = y, Z = z, Yaw = random.NextSingle() * MathF.Tau };
        // Son coin, par défaut là où elle naît : sans lui, un oiseau ou un poisson descendrait vers l'altitude zéro.
        (c.AnchorX, c.AnchorY, c.AnchorZ) = (x, y, z);
        _creatures.Add(c);
        return c;
    }

    /// <summary>Le grand dragon se voit de loin.</summary>
    private const double GreatSight = 260;

    /// <summary>Au-delà, une bête s'efface.</summary>
    private static double Far(Species s) => s is Species.GolemMontagne ? GolemSight : Creatures.IsLegend(s) ? LegendSight : s is Species.Dragon ? GreatSight : s is Species.Baleine ? 190 : IsBoss(s) ? 100 : 72;

    private static double Distance2(Creature c, Presence p) => (c.X - p.X) * (c.X - p.X) + (c.Z - p.Z) * (c.Z - p.Z);

    public void Update(World world, IReadOnlyList<Presence> players, bool night, double dt)
    {
        _lastWorld = world;
        if (dt <= 0 || players.Count == 0) return;
        dt = Math.Min(dt, 0.1);
        foreach (var p in players)
        {
            var speed = 0.0;
            if (_players.TryGetValue(p.Id, out var old))
            {
                var moved = Math.Sqrt((p.X - old.X) * (p.X - old.X) + (p.Z - old.Z) * (p.Z - old.Z));
                speed = old.Speed * 0.8 + moved / dt * 0.2;
            }
            _players[p.Id] = (p.X, p.Z, speed);
        }

        // Le golem se voit de loin, et vit même là où le monde n'est pas chargé.
        _creatures.RemoveAll(c => players.All(p => Distance2(c, p) > Far(c.Species) * Far(c.Species)) ||
                                  c.Species != Species.GolemMontagne && world.Peek(Cell(c.X, c.Y, c.Z)) is null);
        Settle(world, players);
        foreach (var c in _creatures)
            // Sonnée par un coup, elle recule et ne fait rien d'autre (à bord, le navire la porte toujours).
            if (c.Species == Species.GolemMontagne) Stroll(world, c, dt);
            // Les légendaires dorment dans leur antre, combattent, ou portent les veilleurs.
            else if (Creatures.IsLegend(c.Species)) Legendary(world, c, players, dt);
            // Les boss mènent leur combat : un coup ne les fait pas reculer.
            else if (IsBoss(c.Species) && c.FarmId is null) Guard(world, c, players, dt);
            else if (CitizenOf(c.Id) is var citizen and >= 0) LiveCitizen(world, c, citizen, players, dt);
            else if (c.Reeling > 0 && c.Aboard is null) Reel(world, c, dt);
            else if (c.Dozing > 0 && c.Aboard is null) { c.Dozing -= dt; c.Anim = Anim.Repos; }
            else if (c.Aboard is { } ship)
            {
                if (c.Reeling > 0) Reel(world, c, dt);
                Sail(world, ship, c, players, night, dt);
            }
            else if (c.Carry > 0 && c.Species == Species.CerfLanterne) Trot(world, c, dt);
            else if (c.Anger > 0) Enraged(world, c, players, dt);
            else if (c.Called > 0) Answer(c, dt);
            else if (IsShadow(c.Species)) Prowl(world, c, players, dt);
            else if (c.Species == Species.Dragon) Soar(world, c, dt);
            else if (c.Species == Species.Baleine) Cruise(c, dt);
            else if (c.Species == Species.Meduse) Drift(world, c, dt);
            else if (c.Species is Species.Etincelle or Species.Plumet) Shoal(world, c, players, dt);
            else if (c.Species == Species.Hippocampe) Bob(c, dt);
            else if (c.Species == Species.Aiguillette) School(world, c, players, dt);
            else if (c.Species == Species.Requin) Hunt(world, c, dt);
            else if (c.Species == Species.Crabe) Scuttle(world, c, players, dt);
            else if (c.Species is Species.Orque or Species.Carpe) Swim(world, c, players, dt);
            else if (Homes.TryGetValue(c.Species, out var habitat)) Roam(world, c, habitat, players, night, dt);
            else if (c.Post is { } post) Toil(world, c, post, players, dt);
            else if (c.Home is { } nest) Dwell(world, c, nest, players, night, dt);
            else Live(world, c, players, night, dt);
        foreach (var c in _creatures)
            if (CitizenOf(c.Id) < 0) Settle(world, c, dt);
        StepShots(world, players, dt);
        foreach (var gone in _eaten) _creatures.Remove(gone);
        _eaten.Clear();

        _sinceSpawn += dt;
        if (_sinceSpawn < 2) return;
        _sinceSpawn = 0;
        foreach (var c in _creatures)
            if (OnFoot(c) && CitizenOf(c.Id) < 0) Unstick(world, c);
        var options = world.Generator.Options;
        Haunt(world, players, night);
        foreach (var p in players)
        {
            // Les villageois restent : ils font partie des constructions, pas de la faune.
            SettleVillage(world, p);
            SettleShips(world, p);
            SettleCity(world, p);
            // Sous la montagne des Martelins, pas de bêtes sauvages : la cité est habitée.
            var inCity = world.Generator.DwarfCityAt(p.X, p.Y, p.Z) is { } town && town.Inside(p.X, p.Y, p.Z);
            if (options.Creatures == Amount.Aucun) continue;
            var born = _nextId;
            SummonBosses(world, p);
            SummonLegends(world, p);
            SummonGolem(world, p);
            if (options.Dragons) SummonDragon(world, p);
            if (options.SeaLife)
            {
                SummonWhale(world, p);
                SummonShoal(world, p);
                SummonSea(world, p);
                SummonAbyss(world, p);
            }
            if (options.Animals && !inCity) SummonFlock(world, p);
            if (options.Beasts && !inCity) SummonBeasts(world, p, night);
            if (IsDeep(world, p))
            {
                // Dans les cités des Martelins, les forges tiennent les ombres à distance.
                if (options.Shadows && !inCity && _creatures.Count(c => c.Species is Species.Rodeur or Species.Colosse && Distance2(c, p) < 40 * 40) < options.Crowd(2))
                    SpawnShadow(world, p);
            }
            else if (!inCity && _creatures.Count(c => c.FarmId is null && c.Home is null && !IsSea(c.Species) && c.Species != Species.Plumet && !IsBoss(c.Species) && !Homes.ContainsKey(c.Species) &&
                Distance2(c, p) < 56 * 56) < options.Crowd(PerPlayer))
                Spawn(world, p);
            // Là où on a chassé il y a peu, la même bête ne repousse pas.
            _creatures.RemoveAll(c => c.Id >= born && IsWildGame(c) && _graves.Resting(c.Species, c.AnchorX, c.AnchorZ, _clock()));
        }
    }

    /// <summary>Fait apparaître les animaux d'élevage proches, et retire ceux qui n'existent plus.</summary>
    private void Settle(World world, IReadOnlyList<Presence> players)
    {
        var now = _clock();
        _creatures.RemoveAll(c => c.FarmId is { } id && Farm.Find(id) is null);
        foreach (var a in Farm.Alive)
        {
            var live = _creatures.FirstOrDefault(c => c.FarmId == a.Id);
            if (live is null)
            {
                if (!players.Any(p => (a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z) < 60 * 60) ||
                    world.Peek(Cell(a.X, a.Y, a.Z)) is null)
                    continue;
                live = Add(a.Species, a.X, a.Y, a.Z);
                live.FarmId = a.Id;
            }
            live.Young = now - a.BornMs < GrowUpMs;
        }
    }

    /// <summary>Un geste envers un animal : le nourrir avec du blé, ou ramasser son duvet.</summary>
    public Interaction Interact(int creatureId, int held, Presence? by = null)
    {
        // Partie avant la réponse : on rend ce qui a pu être offert.
        if (_creatures.FirstOrDefault(c => c.Id == creatureId) is not { } c)
            return new(false, 0, 0, null!, Enum.GetValues<Species>().Any(s => Takes(s, held)));
        var species = c.Species;
        var result = Respond(c, held, by);
        return result with { Refund = !result.Consumed && Takes(species, held) };
    }

    private Interaction Respond(Creature c, int held, Presence? by)
    {
        if (c.Species == Species.Martelin)
            return new(false, 0, 0, held <= Strike(0) ? "On ne lève pas la main sur un Martelin." : "« Bonne mine à toi ! »");
        if (Creatures.IsLegend(c.Species)) return Approach(c, held, by);
        if (held <= Strike(0)) return Fight(c, Strike(0) - held, by);
        if (IsBoss(c.Species)) return new(false, 0, 0, $"{Creatures.Get(c.Species).Name} ne veut rien de toi.");
        // Avant les pays : les montures du bestiaire s'apprivoisent aussi, même depuis une partie rejointe.
        if (held == TameGesture)
        {
            if (CompanionData.IsMount(c.Species)) Tame(c.Id);
            return default;
        }
        if (Homes.ContainsKey(c.Species)) return Meet(c, held);
        if (held == PetrifyGesture)
        {
            if (!IsShadow(c.Species)) return default;
            _creatures.Remove(c);
            Struck(c, by, died: true);
            return new(false, (int)Block.Cristal, c.Species == Species.Colosse ? 8 : 2, "Le rôdeur est changé en pierre et se brise.");
        }
        if (c.Species == Species.Dragon)
        {
            if (c.Anim == Anim.Vol) return new(false, 0, 0, "Il file trop haut.");
            if (held != Items.Ragout) return new(false, 0, 0, "Il te toise. Une odeur de ragoût, peut-être ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il t'a déjà fait ce présent.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, Items.Ecaille, 1, "Le dragon carmin te laisse une écaille.");
        }
        // La main vide, un grand cerf ou une baleine céleste nous emmène un moment, sans lien à tisser.
        if (held == 0 && CanCarry(c.Species))
        {
            c.Carry = Ride.Duration(c.Species);
            return new(false, 0, 0, "Le cerf-lanterne t'emmène. (X pour descendre)");
        }
        if (c.Species == Species.Baleine) return new(false, 0, 0, "Elle chante. Pose-toi sur son dos pour t'y promener.");
        if (c.Species == Species.Meduse) return new(false, 0, 0, "Sa brise te soulève : te voilà léger.");
        if (c.Species is Species.Tortue or Species.Golem)
        {
            var turtle = c.Species == Species.Tortue;
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, turtle ? "Les baies repoussent doucement." : "Il n'a plus de graines pour l'instant.");
            c.NextGiftMs = _clock() + DownMs;
            return turtle ? new(false, Items.Baie, 2, "Tu cueilles des baies sur la carapace.")
                : new(false, Items.Graines, 3, "Le golem te confie des graines.");
        }
        if (c.Species == Species.Aiguillette) return new(false, 0, 0, "Le banc s'écarte entre tes doigts.");
        if (c.Species == Species.Requin) return new(false, 0, 0, "Il t'ignore et poursuit sa ronde.");
        if (c.Species == Species.Crabe) return new(false, 0, 0, "Clac ! Il défend sa place.");
        if (c.Species == Species.Plumet) return new(false, 0, 0, "Il pépie et s'envole un peu plus loin.");
        if (c.Species == Species.Etincelle) return new(false, 0, 0, "Le banc s'écarte puis revient.");
        if (c.Species == Species.Hippocampe) return new(false, 0, 0, "Il se cramponne et te regarde de côté.");
        if (c.Species == Species.Carpe)
        {
            if (held != Items.Filet) return new(false, 0, 0, "Elle te file entre les doigts : il faut un filet.");
            _creatures.Remove(c);
            return new(false, Items.Poisson, 1, "Une carpe-lune dans le filet !");
        }
        if (c.Species is Species.Kitsa or Species.Neli or Species.Orune or Species.Airan) return new(false, 0, 0, "Un salut de la main.");
        if (c.Species is Species.Rodeur or Species.Colosse) return Fight(c, held, by);
        if (c.Species == Species.Fouisseur)
        {
            if (held != Items.Graines) return new(false, 0, 0, "Il renifle : des graines ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a rien trouvé de plus pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, (int)Block.AmbreBraise, 1, "Le fouisseur déterre un morceau d'ambre.");
        }
        if (c.Species == Species.Cabri)
        {
            if (held != Items.Baie) return new(false, 0, 0, "Il renifle tes poches : une baie ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a rien trouvé de plus pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, (int)Block.Lunargent, 1, "Le cabri gratte la roche et déterre un éclat de lunargent.");
        }
        if (c.Species == Species.Balancin)
        {
            if (held != Items.Baie) return new(false, 0, 0, "Il lorgne les baies-lanternes.");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a plus de nectar pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, Items.Nectar, 1, "Le balancin te rapporte du nectar.");
        }
        if (c.Species != Species.Pelotin)
            return new(false, 0, 0, "Il ne se laisse pas apprivoiser.");
        var now = _clock();
        var known = c.FarmId is { } id ? Farm.Find(id) : null;

        if (held != Items.Ble)
        {
            var shears = held == Items.Cisailles;
            // Aux cisailles, on tond même un pelotin sauvage.
            if (shears && known is null)
            {
                if (c.Young) return new(false, 0, 0, "Ce petit n'a pas encore de duvet.");
                if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Son duvet n'a pas encore repoussé.");
                c.NextGiftMs = _clock() + DownMs;
                return new(false, Items.Duvet, 2 + random.Next(2), "Tu tonds un duvet de lune.");
            }
            if (known is null) return new(false, 0, 0, "Donne-lui du blé-lune pour l'apprivoiser.");
            if (c.Young) return new(false, 0, 0, "Ce petit n'a pas encore de duvet.");
            if (now < known.NextDownMs) return new(false, 0, 0, "Son duvet n'a pas encore repoussé.");
            Farm.Put(known with { NextDownMs = now + DownMs, UpdatedUtcMs = now });
            return new(false, Items.Duvet, 1 + random.Next(2) + (shears ? 1 : 0), "Tu récoltes un duvet de lune.");
        }

        if (known is null)
        {
            if (Farm.Full) return new(false, 0, 0, "Ton élevage est complet.");
            var tamed = new FarmAnimal(Guid.NewGuid().ToString("N"), c.Species, c.X, c.Y, c.Z,
                now - GrowUpMs, now, now + DownMs, now, now);
            if (!Farm.Put(tamed)) return default;
            c.FarmId = tamed.Id;
            return new(true, 0, 0, "Le pelotin reste près d'ici désormais.");
        }

        known = known with { X = c.X, Y = c.Y, Z = c.Z, FedMs = now, UpdatedUtcMs = now };
        var message = "Il se régale.";
        var mate = c.Young || now < known.NextBreedMs ? null : _creatures
            .Where(o => o != c && !o.Young && o.FarmId is not null && (o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z) < 36)
            .Select(o => Farm.Find(o.FarmId!))
            .FirstOrDefault(a => a is not null && now - a.FedMs < FedMs && now >= a.NextBreedMs);
        if (mate is not null && !Farm.Full)
        {
            known = known with { NextBreedMs = now + BreedMs };
            Farm.Put(mate with { NextBreedMs = now + BreedMs, UpdatedUtcMs = now });
            Farm.Put(new FarmAnimal(Guid.NewGuid().ToString("N"), c.Species, c.X, c.Y, c.Z,
                now, 0, now + GrowUpMs, now + GrowUpMs, now));
            message = "Un petit pelotin est né !";
        }
        Farm.Put(known);
        return new(true, 0, 0, message);
    }

    private static bool Water(World world, double x, double y, double z) => Blocks.IsWater(world.Peek(Cell(x, y, z)));

    /// <summary>Une orque sauvage au large, là où l'eau est assez profonde.</summary>
    private bool SpawnOrca(World world, Presence near)
    {
        if (_creatures.Any(c => c.Species == Species.Orque && Distance2(c, near) < 90 * 90)) return false;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 14 + random.NextDouble() * 22;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        double y = WorldConst.SeaLevel - 3;
        if (!Water(world, x, y - 2, z) || !Water(world, x, y + 2, z)) return false;
        Add(Species.Orque, x, y, z);
        return true;
    }

    /// <summary>Un banc de carpes dans les lacs.</summary>
    private bool SpawnFish(World world, Presence near)
    {
        var angle = random.NextDouble() * Math.Tau;
        var distance = 8 + random.NextDouble() * 24;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        if (!world.Generator.IsLake((int)Math.Floor(x), (int)Math.Floor(z)) ||
            !Water(world, x, WorldConst.SeaLevel - 1, z) || !Water(world, x, WorldConst.SeaLevel, z)) return false;
        for (var i = random.Next(2, 5); i > 0; i--)
            Add(Species.Carpe, x + random.NextDouble() - 0.5, WorldConst.SeaLevel - 0.4, z + random.NextDouble() - 0.5);
        return true;
    }

    private void Swim(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        c.Timer -= dt;
        if (nearest.Held == CompanionData.FavoriteFood(c.Species) && distance < 10)
        {
            c.Yaw = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));
            (c.Anim, c.Timer) = (distance > 3 ? Anim.Marche : Anim.Curieux, 0.5);
        }
        else if (c.Timer <= 0)
        {
            c.Anim = random.Next(4) == 0 ? Anim.Repos : Anim.Marche;
            c.Yaw = random.NextSingle() * MathF.Tau;
            c.Timer = 3 + random.NextDouble() * 5;
        }
        if (c.Anim != Anim.Marche) return;
        var speed = Creatures.Get(c.Species).Walk * dt;
        double x = c.X - Math.Sin(c.Yaw) * speed, z = c.Z - Math.Cos(c.Yaw) * speed;
        // Le museau reste dans l'eau.
        if (Water(world, x - Math.Sin(c.Yaw) * 1.5, c.Y + 0.5, z - Math.Cos(c.Yaw) * 1.5)) (c.X, c.Z) = (x, z);
        else c.Yaw += 2.4f;
    }

    /// <summary>Rare : un seul dragon carmin à la ronde, au-dessus des Pics de Brume.</summary>
    private void SummonDragon(World world, Presence near)
    {
        if (random.Next(40) != 0 || !world.Generator.IsMist((int)Math.Floor(near.X), (int)Math.Floor(near.Z)) ||
            _creatures.Any(c => c.Species == Species.Dragon))
            return;
        var angle = random.NextDouble() * Math.Tau;
        var dragon = Add(Species.Dragon, near.X + Math.Cos(angle) * 90, 300, near.Z + Math.Sin(angle) * 90);
        (dragon.AnchorX, dragon.AnchorZ, dragon.Anim, dragon.Timer) = (near.X, near.Z, Anim.Vol, 30);
    }

    /// <summary>Il tourne en rond dans le ciel, puis se pose un moment sur un sommet.</summary>
    private void Soar(World world, Creature c, double dt)
    {
        c.Timer -= dt;
        var model = Creatures.Get(c.Species);
        var ground = world.Generator.HeightAt((int)Math.Floor(c.X), (int)Math.Floor(c.Z)) + 1.0;
        if (c.Anim != Anim.Vol)
        {
            if (c.Timer <= 0) (c.Anim, c.Timer) = (Anim.Vol, 35 + random.NextDouble() * 20);
            return;
        }
        double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ;
        // Pile au centre de son cercle, il n'aurait aucune direction à suivre.
        if (dx * dx + dz * dz < 0.01) dx = 1;
        var radius = Math.Max(1, Math.Sqrt(dx * dx + dz * dz));
        // La tangente du cercle, ramenée vers un rayon de 60 blocs.
        var pull = Math.Clamp((radius - 60) / 30, -1, 1);
        double vx = -dz / radius - dx / radius * pull, vz = dx / radius - dz / radius * pull;
        var length = Math.Sqrt(vx * vx + vz * vz);
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        var landing = c.Timer <= 0;
        // Il se pose sur ce qu'il voit vraiment (cime, toit), pas sur le relief d'origine enfoui dessous.
        var perch = landing ? Perch(world, c.X, c.Y, c.Z) : null;
        var speed = model.Run * dt * (landing ? 0.35 : 1);
        c.X += vx / length * speed;
        c.Z += vz / length * speed;
        if (perch is { Height: <= 0 }) perch = (ground, true);
        var wanted = perch?.Height ?? Math.Min(340, Math.Max(ground + 40, 290));
        // Un obstacle qui se dresse devant lui se franchit plus vite qu'on ne descend.
        c.Y += Math.Clamp(wanted - c.Y, -10 * dt, (landing ? 30 : 10) * dt);
        // Jamais sur l'eau ni la lave : il continue son tour et cherche plus loin.
        if (perch is { Dry: true } spot && Math.Abs(c.Y - spot.Height) < 0.5)
            (c.Y, c.Anim, c.Timer) = (spot.Height, random.Next(2) == 0 ? Anim.Repos : Anim.Sommeil, 25);
    }

    /// <summary>La place que prend le dragon posé.</summary>
    private const double PerchRadius = 5;

    /// <summary>
    /// Le dessus du plus haut bloc (solide ou liquide) sous tout son corps, à partir d'un peu au-dessus de lui ;
    /// null si le monde n'est pas chargé là.
    /// </summary>
    private static (double Height, bool Dry)? Perch(World world, double x, double y, double z)
    {
        var top = -1;
        var dry = true;
        foreach (var (bx, bz) in Footprint(x, z, PerchRadius))
            for (var h = Math.Min(WorldConst.Height - 1, (int)Math.Floor(y) + 8); h > Math.Max(top - 1, -1); h--)
            {
                if (world.Peek(new BlockPos(bx, h, bz)) is not { } b) return null;
                var wet = Blocks.IsWater(b) || Fluids.IsLava(b);
                if (!wet && !Blocks.IsSolid(b)) continue;
                if (h > top) (top, dry) = (h, !wet);
                else dry &= !wet;
                break;
            }
        return (top + 1.0, dry);
    }

    /// <summary>Chaque maison d'un village proche a son habitant.</summary>
    private void SettleVillage(World world, Presence near)
    {
        var (vx, vz) = ((int)Math.Floor(near.X / 256), (int)Math.Floor(near.Z / 256));
        if (world.Generator.VillageIn(vx, vz) is not { } village) return;
        foreach (var nest in village.Nests)
        {
            if ((nest.X - near.X) * (nest.X - near.X) + (nest.Z - near.Z) * (nest.Z - near.Z) > 60 * 60 ||
                _creatures.Any(c => c.Home == nest) || Mourned(null, nest) || world.Peek(new BlockPos(nest.X, nest.Y, nest.Z)) is null)
                continue;
            Add(village.People switch { People.Neli => Species.Neli, People.Orune => Species.Orune, People.Airan => Species.Airan, _ => Species.Kitsa }, nest.X + 0.5, nest.Y + 1, nest.Z + 0.5).Home = nest;
        }
    }

    /// <summary>Un Kitsa vaque autour de son nid et se tourne vers les visiteurs.</summary>
    private void Dwell(World world, Creature c, Nest home, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        double hx = home.X + 0.5 - c.X, hz = home.Z + 0.5 - c.Z;
        c.Timer -= dt;
        if (distance < 4)
            (c.Anim, c.Yaw, c.Timer) = (Anim.Curieux, (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z)), 1);
        else if (hx * hx + hz * hz > 2)
            (c.Anim, c.Yaw, c.Timer) = (Anim.Marche, (float)Math.Atan2(-hx, -hz), 0.5);
        else if (c.Timer <= 0)
        {
            c.Anim = night && random.NextDouble() < 0.7 ? Anim.Sommeil : random.Next(3) == 0 ? Anim.Marche : Anim.Repos;
            c.Yaw = random.NextSingle() * MathF.Tau;
            c.Timer = c.Anim == Anim.Marche ? 1 : 3 + random.NextDouble() * 5;
        }
        if (c.Anim != Anim.Marche) return;
        var speed = Creatures.Get(c.Species).Walk * dt;
        if (!Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed)) c.Anim = Anim.Repos;
    }

    private static bool IsDeep(World world, Presence p) =>
        p.Y < world.Generator.HeightAt((int)Math.Floor(p.X), (int)Math.Floor(p.Z)) - 14;

    /// <summary>Vrai si une lumière posée ou un champignon éclaire à moins de six blocs.</summary>
    public static bool NearLight(World world, double x, double y, double z)
    {
        var at = Cell(x, y + 0.5, z);
        for (var dy = -3; dy <= 3; dy++)
        for (var dz = -6; dz <= 6; dz++)
        for (var dx = -6; dx <= 6; dx++)
            if (world.Peek(at.Offset(dx, dy, dz)) is { } b && LightField.Emission(b) > 0)
                return true;
        return false;
    }

    /// <summary>Un rôdeur sort de l'ombre, sur un sol libre et jamais dans la lumière.</summary>
    private void SpawnShadow(World world, Presence near)
    {
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var angle = random.NextDouble() * Math.Tau;
            var distance = 10 + random.NextDouble() * 12;
            var x = (int)Math.Floor(near.X + Math.Cos(angle) * distance);
            var z = (int)Math.Floor(near.Z + Math.Sin(angle) * distance);
            for (var y = (int)near.Y + 3; y > (int)near.Y - 6; y--)
            {
                if (world.Peek(new BlockPos(x, y - 1, z)) is not { } floor || !Blocks.IsSolid(floor) || !Free(world, x, y, z))
                    continue;
                if (NearLight(world, x, y, z)) break;
                // Rarement, dans une grande salle, c'est le colosse qui s'éveille.
                var great = random.Next(ColossusDraw) == 0 && !_creatures.Any(c => c.Species == Species.Colosse) &&
                    Enumerable.Range(1, 3).All(up => Free(world, x, y + up, z));
                Add(great ? Species.Colosse : Species.Rodeur, x + 0.5, y, z + 0.5);
                return;
            }
        }
    }

    /// <summary>Le rôdeur s'approche dans le noir et fuit la lumière.</summary>
    private void Prowl(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        var towards = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));
        c.Timer -= dt;
        if (c.Timer <= 0)
        {
            c.Timer = 0.6;
            // En surface, les cauchemars ne craignent que les lampes ; sous terre, les ombres craignent toute lueur.
            c.Lit = _nightmares.Contains(c.Id) ? NearLamp(world, c.X, c.Y, c.Z) : NearLight(world, c.X, c.Y, c.Z);
        }
        var model = Creatures.Get(c.Species);
        var speed = 0.0;
        if (c.Lit) (c.Anim, c.Yaw, speed) = (Anim.Fuite, towards + MathF.PI, model.Run);
        else if (distance < Monsters[c.Species].Sight && Math.Abs(c.Y - nearest.Y) < 8)
        {
            Chase(world, c, Monsters[c.Species], WayOf(c.Species), nearest, dt);
            return;
        }
        else c.Anim = Anim.Repos;
        if (speed > 0) Step(world, c, -Math.Sin(c.Yaw) * speed * dt, -Math.Cos(c.Yaw) * speed * dt);
    }

    private static BlockPos Cell(double x, double y, double z) =>
        new((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));

    /// <summary>Un petit groupe de la même espèce, sur l'herbe, pas trop près.</summary>
    private void Spawn(World world, Presence near)
    {
        var options = world.Generator.Options;
        if (options.Dragons && random.Next(5) == 0 && SpawnMount(world, near)) return;
        if (options.SeaLife && random.Next(4) == 0 && SpawnOrca(world, near)) return;
        if (options.SeaLife && SpawnFish(world, near)) return;
        if (!options.Animals) return;
        if (random.Next(5) == 0 && SpawnJellyfish(world, near)) return;
        if (random.Next(2) == 0 && SpawnMeadow(world, near)) return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 18 + random.NextDouble() * 24;
        double cx = near.X + Math.Cos(angle) * distance, cz = near.Z + Math.Sin(angle) * distance;
        var species = random.Next(2) == 0 ? Species.CerfLanterne : Species.Pelotin;
        for (var i = random.Next(2, 4); i > 0; i--)
        {
            double x = cx + random.NextDouble() * 6 - 3, z = cz + random.NextDouble() * 6 - 3;
            int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z), y = world.Generator.HeightAt(bx, bz);
            var ground = world.Peek(new BlockPos(bx, y, bz));
            if (ground is Block.Herbe or Block.Mousse or Block.SableAmbre or Block.HerbeBrume && Free(world, bx, y + 1, bz))
            {
                // Les grandes bêtes lentes vivent seules.
                if (ground is Block.Herbe or Block.Mousse && random.Next(9) == 0)
                {
                    var big = ground == Block.Mousse ? Species.Golem : Species.Tortue;
                    if (!_creatures.Any(c => c.Species == big && Distance2(c, near) < 80 * 80)) Add(big, x, y + 1, z);
                    return;
                }
                Add(ground switch { Block.Mousse => Species.Balancin, Block.SableAmbre => Species.Fouisseur, Block.HerbeBrume => Species.Cabri, _ => species },
                    x, y + 1, z);
            }
        }
    }

    /// <summary>Quelques méduses de vent portées par l'air, au-dessus des prés, de la jungle ou de l'eau.</summary>
    private bool SpawnJellyfish(World world, Presence near)
    {
        if (_creatures.Count(c => c.Species == Species.Meduse && Distance2(c, near) < 70 * 70) >= 4) return false;
        var angle = random.NextDouble() * Math.Tau;
        var x = near.X + Math.Cos(angle) * (16 + random.NextDouble() * 24);
        var z = near.Z + Math.Sin(angle) * (16 + random.NextDouble() * 24);
        var y = Math.Max(world.Generator.HeightAt((int)Math.Floor(x), (int)Math.Floor(z)), WorldConst.SeaLevel);
        if (world.Peek(Cell(x, y + 8, z)) != Block.Air) return false;
        for (var i = random.Next(2, 4); i > 0; i--)
        {
            var jelly = Add(Species.Meduse, x + random.NextDouble() * 8 - 4, y + 3 + random.NextDouble() * 9, z + random.NextDouble() * 8 - 4);
            jelly.AnchorY = jelly.Y;
        }
        return true;
    }

    /// <summary>La méduse dérive au gré du vent, sans traverser la roche ni les arbres.</summary>
    private void Drift(World world, Creature c, double dt)
    {
        c.Timer -= dt;
        if (c.Timer <= 0) (c.Yaw, c.Timer, c.Anim) = (random.NextSingle() * MathF.Tau, 5 + random.NextDouble() * 8, Anim.Vol);
        var speed = Creatures.Get(c.Species).Walk * dt;
        double x = c.X - Math.Sin(c.Yaw) * speed, z = c.Z - Math.Cos(c.Yaw) * speed;
        if (world.Peek(Cell(x, c.Y + 1, z)) is Block.Air) (c.X, c.Z) = (x, z);
        else c.Timer = 0;
    }

    /// <summary>Une baleine céleste à la fois, très haut, de temps en temps.</summary>
    private void SummonWhale(World world, Presence near)
    {
        if (_creatures.Any(c => c.Species == Species.Baleine) || random.Next(20) != 0) return;
        var angle = random.NextDouble() * Math.Tau;
        var whale = Add(Species.Baleine, near.X + Math.Cos(angle) * 90, 300 + random.NextDouble() * 50, near.Z + Math.Sin(angle) * 90);
        (whale.AnchorX, whale.AnchorZ, whale.Anim) = (near.X, near.Z, Anim.Vol);
    }

    /// <summary>Elle décrit un très grand cercle, sans jamais se presser.</summary>
    /// <summary>La flûte à dragon : la fée-dragon sauvage des environs vient, sinon il en arrive une.</summary>
    public string Call(double x, double y, double z)
    {
        var c = _creatures.FirstOrDefault(c => c.Species == Species.FeeDragon && (c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z) < 90 * 90);
        if (c is null)
        {
            var angle = random.NextDouble() * Math.Tau;
            c = Add(Species.FeeDragon, x + Math.Cos(angle) * 30, y + 10, z + Math.Sin(angle) * 30);
        }
        (c.Called, c.CallX, c.CallY, c.CallZ) = (40, x, y, z);
        return "Un battement d'ailes te répond : offre-lui des baies.";
    }

    /// <summary>Elle vole droit vers l'appel, se pose tout près et attend un moment.</summary>
    private static void Answer(Creature c, double dt)
    {
        c.Called -= dt;
        double dx = c.CallX - c.X, dy = c.CallY - c.Y, dz = c.CallZ - c.Z, flat = Math.Sqrt(dx * dx + dz * dz);
        if (flat < 3 && Math.Abs(dy) < 0.3)
        {
            c.Anim = Anim.Curieux;
            return;
        }
        if (flat >= 3) c.Yaw = (float)Math.Atan2(-dx, -dz);
        var step = Math.Min(1, Creatures.Get(c.Species).Run * dt / Math.Max(0.01, Math.Sqrt(flat * flat + dy * dy)));
        if (flat >= 3) (c.X, c.Z) = (c.X + dx * step, c.Z + dz * step);
        c.Y += Math.Abs(dy) < 0.3 ? dy : dy * step;
        c.Anim = Anim.Vol;
    }

    public static bool CanCarry(Species s) => s is Species.CerfLanterne;

    /// <summary>Un cerf en voyage trotte droit devant lui et contourne ce qui le gêne.</summary>
    private static void Trot(World world, Creature c, double dt)
    {
        c.Carry -= dt;
        c.Anim = Anim.Marche;
        var speed = Creatures.Get(c.Species).Walk * 2.2 * dt;
        var (x, y, z) = (c.X, c.Y, c.Z);
        var moved = Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed, climb: 2);
        // Le cavalier dépasse : sous les branches basses, on tourne au lieu de l'y coincer.
        if (moved && !Free(world, (int)Math.Floor(c.X), (int)Math.Floor(c.Y + 0.01) + 2, (int)Math.Floor(c.Z)))
            ((c.X, c.Y, c.Z), moved) = ((x, y, z), false);
        if (!moved) c.Yaw += (float)(2.5 * dt);
    }

    private static void Cruise(Creature c, double dt)
    {
        double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ;
        if (dx * dx + dz * dz < 0.01) dx = 1;
        var radius = Math.Max(1, Math.Sqrt(dx * dx + dz * dz));
        var pull = Math.Clamp((radius - 100) / 60, -1, 1);
        double vx = -dz / radius - dx / radius * pull, vz = dx / radius - dz / radius * pull;
        var length = Math.Sqrt(vx * vx + vz * vz);
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        var speed = Creatures.Get(c.Species).Run * dt;
        (c.X, c.Z, c.Anim) = (c.X + vx / length * speed, c.Z + vz / length * speed, Anim.Vol);
    }

    /// <summary>Une seule monture sauvage de chaque sorte à la fois près d'un joueur.</summary>
    private bool SpawnMount(World world, Presence near)
    {
        var species = random.Next(2) == 0 ? Species.FeeDragon : Species.Drake;
        if (_creatures.Any(c => c.Species == species && Distance2(c, near) < 90 * 90)) return false;
        var angle = random.NextDouble() * Math.Tau;
        var x = (int)Math.Floor(near.X + Math.Cos(angle) * 36);
        var z = (int)Math.Floor(near.Z + Math.Sin(angle) * 36);
        var y = world.Generator.HeightAt(x, z);
        var ground = world.Peek(new BlockPos(x, y, z));
        if (ground is not (Block.Herbe or Block.Mousse or Block.SableAmbre or Block.HerbeBrume) || !Free(world, x, y + 1, z)) return false;
        // Le basilic vit dans les canyons, et nulle part ailleurs.
        if (ground == Block.SableAmbre) species = Species.Basilic;
        if (_creatures.Any(c => c.Species == species && Distance2(c, near) < 90 * 90)) return false;
        Add(species, x + 0.5, y + 1, z + 0.5);
        return true;
    }

    private static bool Free(World world, int x, int y, int z) =>
        world.Peek(new BlockPos(x, y, z)) is { } a && !Blocks.IsSolid(a) && !Fluids.IsLava(a) && !Blocks.IsWater(a) &&
        world.Peek(new BlockPos(x, y + 1, z)) is { } b && !Blocks.IsSolid(b) && !Fluids.IsLava(b) && !Blocks.IsWater(b);

    private void Live(World world, Creature c, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var model = Creatures.Get(c.Species);
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        var running = _players[nearest.Id].Speed > 5.2;
        var towards = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));

        var mount = CompanionData.IsMount(c.Species);
        var tempted = (c.Species == Species.Pelotin && nearest.Held is Items.Ble or Items.Graines && distance < 10) ||
                      (c.Species is Species.Balancin or Species.Cabri && nearest.Held == Items.Baie && distance < 10) ||
                      (c.Species == Species.Fouisseur && nearest.Held == Items.Graines && distance < 10) ||
                      (mount && nearest.Held == CompanionData.FavoriteFood(c.Species) && !running && distance < 8);
        // Le cerf et les montures se méfient de qui court ; le cerf, aussi de qui s'approche trop.
        var scared = !tempted && ((c.Species == Species.CerfLanterne && distance < 2.5) ||
                                  ((c.Species == Species.CerfLanterne || mount) && running && distance < 11) ||
                                  (IsShy(c.Species) && running && distance < 9));

        c.Timer -= dt;
        var home = c.FarmId is { } farm ? Farm.Find(farm) : null;
        if (!tempted && home is not null && (c.X - home.X) * (c.X - home.X) + (c.Z - home.Z) * (c.Z - home.Z) > 16)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Marche, (float)Math.Atan2(-(home.X - c.X), -(home.Z - c.Z)), 1);
        }
        else if (scared)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Fuite, towards + MathF.PI, 2.5);
        }
        else if (tempted)
        {
            c.Yaw = towards;
            (c.Anim, c.Timer) = (distance > 2 ? Anim.Marche : Anim.Curieux, 0.5);
        }
        else if (c.Timer <= 0)
        {
            var roll = random.NextDouble();
            c.Anim = night && roll < 0.7 ? Anim.Sommeil
                : distance < 7 && roll < 0.5 ? Anim.Curieux
                : roll < 0.6 ? Anim.Repos : Anim.Marche;
            c.Timer = c.Anim == Anim.Sommeil ? 8 + random.NextDouble() * 10 : 2 + random.NextDouble() * 4;
            if (c.Anim == Anim.Marche) c.Yaw = random.NextSingle() * MathF.Tau;
            if (c.Anim == Anim.Curieux) c.Yaw = towards;
        }

        if (c.Anim is Anim.Marche or Anim.Fuite)
        {
            var speed = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt;
            if (!Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed))
            {
                // Obstacle : on tourne et on réessaie.
                c.Yaw += 1.1f + random.NextSingle();
            }
        }
    }

    private const double Gravity = 12;

    /// <summary>
    /// Une bête qui marche et qui n'a plus rien sous les pattes (bloc miné, coup, atterrissage) redescend.
    /// </summary>
    private static void Settle(World world, Creature c, double dt)
    {
        if (c.Aboard is not null || c.Carry > 0 || c.Called > 0) return;
        // La fée-dragon vole quand on l'appelle ou quand elle se défend ; au repos, elle marche.
        var walks = c.Species == Species.FeeDragon ? c.Anger <= 0 && c.Anim != Anim.Vol : WayOf(c.Species) == Motion.Walk;
        // Des légendaires, seules celles à pattes tombent ; montées, elles suivent leur cavalier.
        if (Creatures.IsLegend(c.Species)) walks = c.Species is Species.DrakeAncestral or Species.BasilicAncestral && c.Legend != LegendState.Captured;
        if (!walks) return;
        var next = c.Y - Gravity * dt;
        var girth = Girth(c.Species);
        var colossus = Colossi.Tramples(c.Species);
        for (var y = (int)Math.Floor(c.Y - 0.01); y >= (int)Math.Floor(next); y--)
        {
            if (world.Peek(Cell(c.X, y, c.Z)) is not { } below) return;
            // Une large bête tient sur ce qui porte n'importe lequel de ses flancs.
            if (!Colossi.Stops(world.Peek, Cell(c.X, y, c.Z), below, colossus) && !Blocks.IsWater(below) && !Fluids.IsLava(below) &&
                !(girth > 0 && Held(world, c.X, y, c.Z, girth, colossus))) continue;
            c.Y = Math.Min(c.Y, Math.Max(next, y + 1));
            return;
        }
        c.Y = next;
    }

    /// <summary>Au-delà de cette demi-largeur, une bête compte ses flancs ; les autres restent un point.</summary>
    private const float Slim = 0.55f, Widest = 3;
    /// <summary>La tortue-montagne compte toute sa carapace.</summary>
    private const float WidestColossus = 5.5f;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Species, float> Girths = new();

    /// <summary>La demi-largeur d'une large bête (mesurée sur son corps et ses pattes), 0 si elle est fine.</summary>
    public static float Girth(Species s) => Girths.GetOrAdd(s, species =>
    {
        // Le golem ne se heurte à rien : sa ronde est tracée d'avance.
        if (species == Species.GolemMontagne) return 0;
        var half = 0f;
        foreach (var t in Creatures.Get(species).Triangles)
            if (t.Limb is Limb.Body or (>= Limb.LegFL and <= Limb.LegBR))
                half = MathF.Max(half, MathF.Max(MathF.Abs(t.A.X), MathF.Max(MathF.Abs(t.B.X), MathF.Abs(t.C.X))));
        return half <= Slim ? 0 : MathF.Min(half * 0.9f, Colossi.Tramples(species) ? WidestColossus : Widest);
    });

    /// <summary>Les colonnes que couvre un rond de ce rayon.</summary>
    private static IEnumerable<(int X, int Z)> Footprint(double x, double z, double radius)
    {
        for (var bx = (int)Math.Floor(x - radius); bx <= (int)Math.Floor(x + radius); bx++)
        for (var bz = (int)Math.Floor(z - radius); bz <= (int)Math.Floor(z + radius); bz++)
        {
            double nx = x - Math.Clamp(x, bx, bx + 1), nz = z - Math.Clamp(z, bz, bz + 1);
            if (nx * nx + nz * nz < radius * radius) yield return (bx, bz);
        }
    }

    private static bool Held(World world, double x, int y, double z, double radius, bool colossus)
    {
        foreach (var (bx, bz) in Footprint(x, z, radius))
            if (world.Peek(new BlockPos(bx, y, bz)) is { } b && Colossi.Stops(world.Peek, new BlockPos(bx, y, bz), b, colossus)) return true;
        return false;
    }

    /// <summary>La place pour le corps dans cette colonne (l'eau ne gêne pas un flanc).</summary>
    private static bool Room(World world, int x, int y, int z, bool colossus)
    {
        var height = colossus ? Colossi.ShellHeight : 2;
        for (var up = 0; up < height; up++)
        {
            var p = new BlockPos(x, y + up, z);
            if (world.Peek(p) is not { } b || Fluids.IsLava(b) || Colossi.Stops(world.Peek, p, b, colossus)) return false;
        }
        return true;
    }

    /// <summary>
    /// Le pas d'une large bête : tout son rond doit tenir, et elle se pose sur la plus haute des marches qu'il
    /// couvre. Déjà prise dans un mur (poussée, apparue là), elle peut bouger tant qu'elle ne s'y enfonce pas plus.
    /// </summary>
    private static bool Stride(World world, Creature c, double dx, double dz, int climb, double girth)
    {
        double x = c.X + dx, z = c.Z + dz;
        var y = (int)Math.Floor(c.Y + 0.01);
        var colossus = Colossi.Tramples(c.Species);
        // Les colosses enjambent davantage.
        if (climb > 0) climb = Math.Max(climb, Math.Min(3, (int)girth));
        var up = 0;
        foreach (var (bx, bz) in Footprint(x, z, girth))
        {
            var rise = 0;
            while (rise <= climb && !Room(world, bx, y + rise, bz, colossus)) rise++;
            if (rise <= climb) up = Math.Max(up, rise);
        }
        var level = y + up;
        if (up == 0)
        {
            var drop = 0;
            while (!Held(world, x, level - 1, z, girth, colossus))
            {
                if (world.Peek(Cell(x, level - 1, z)) is not { } below || Fluids.IsLava(below) || Blocks.IsWater(below) || ++drop > 3)
                    return false;
                level--;
            }
        }
        // Le milieu du corps n'entre ni dans l'eau ni dans un mur.
        int mx = (int)Math.Floor(x), mz = (int)Math.Floor(z);
        if (colossus ? !Room(world, mx, level, mz, true) || Water(world, mx, level, mz) : !Free(world, mx, level, mz)) return false;
        var before = Footprint(c.X, c.Z, girth).Count(p => !Room(world, p.X, y, p.Z, colossus));
        if (Footprint(x, z, girth).Count(p => !Room(world, p.X, level, p.Z, colossus)) > before) return false;
        (c.X, c.Y, c.Z) = (x, level, z);
        return true;
    }

    /// <summary>Avance d'un pas : monte d'un bloc, descend de trois au plus, évite l'eau.</summary>
    public static bool Step(World world, Creature c, double dx, double dz, int climb = 1)
    {
        // On regarde un peu plus loin que le pas, pour ne pas entrer la tête dans un mur.
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length <= 0) return true;
        if (Girth(c.Species) is > 0 and var girth) return Stride(world, c, dx, dz, climb, girth);
        int ax = (int)Math.Floor(c.X + dx + dx / length * 0.4), az = (int)Math.Floor(c.Z + dz + dz / length * 0.4);
        var y = (int)Math.Floor(c.Y + 0.01);
        if (!Free(world, ax, y, az))
        {
            var up = 1;
            while (up <= climb && !Free(world, ax, y + up, az)) up++;
            if (up > climb) return false;
            y += up;
        }
        else
        {
            var drop = 0;
            while (world.Peek(new BlockPos(ax, y - 1, az)) is { } below && !Blocks.IsSolid(below))
            {
                if (Fluids.IsLava(below) || Blocks.IsWater(below) || ++drop > 3) return false;
                y--;
            }
        }
        (c.X, c.Y, c.Z) = (c.X + dx, y, c.Z + dz);
        return true;
    }
}

/// <summary>Un trajet sur le dos d'un grand animal : on le suit, puis il nous laisse.</summary>
public sealed class Ride(int creatureId, Species species)
{
    public int CreatureId => creatureId;
    public Species Species => species;
    public double Left { get; private set; } = Duration(species);

    public static double Duration(Species s) => s == Species.Baleine ? 90 : 45;

    /// <summary>La hauteur du dos, au-dessus des pieds de l'animal.</summary>
    public static double Back(Species s) => s == Species.Baleine ? 10 : 1.25;

    /// <summary>Pose le voyageur sur le dos ; renvoie faux quand le trajet est fini.</summary>
    public bool Update(PlayerBody body, Creature? mount, double dt)
    {
        Left -= dt;
        if (mount is null) return false;
        (body.X, body.Y, body.Z, body.VelocityY) = (mount.X, mount.Y + Back(species), mount.Z, 0);
        return Left > 0;
    }
}
