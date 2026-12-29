namespace Lumera.Core;

/// <summary>
/// Le geste d'attaque propre à chaque bête qui chasse ou riposte. Les cauchemars et les écumeurs
/// portent déjà le leur avec leur modèle. Angles : positif = la tête se lève, un membre pendant part
/// vers l'avant, une queue descend.
/// </summary>
public static partial class Creatures
{
    /// <summary>Vrai quand le geste est une attaque (« Curieux » chez un paisible n'est que de la curiosité).</summary>
    private static bool Attacking(Species s, Anim anim) =>
        anim == Anim.Riposte || anim == Anim.Curieux && Wildlife.Monsters.ContainsKey(s);

    private static LimbPose? Attack(Species s, Limb limb, float t)
    {
        static float Sin(float x) => MathF.Sin(x);
        // Un coup sec qui revient lentement ; et l'élan qui le précède.
        static float Hit(float x) => MathF.Pow(MathF.Max(0, MathF.Sin(x)), 3);
        static float Wind(float x) => MathF.Max(0, -MathF.Sin(x));

        var frontL = limb == Limb.LegFL;
        var frontR = limb == Limb.LegFR;
        var front = frontL || frontR;
        var back = limb is Limb.LegBL or Limb.LegBR;
        var side = limb is Limb.ArmL or Limb.WingL or Limb.WingTipL or Limb.LegFL or Limb.LegBL or Limb.PawFL ? -1f : 1f;
        var wing = limb is Limb.WingL or Limb.WingR or Limb.WingTipL or Limb.WingTipR;
        var arm = limb is Limb.ArmL or Limb.ArmR;
        var head = limb == Limb.Head;
        var neck = limb is Limb.Neck2 or Limb.Neck3 or Limb.Skull;
        // Le rang dans la queue : 0 à la base.
        var tail = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb == Limb.Tail2 ? 1 : limb - Limb.Tail3 + 2 : -1;

        switch (s)
        {
            case Species.Rodeur: // il se ramasse puis abat ses deux pattes avant
                if (front) return new(Hit(t * 6) * 1.5f - Wind(t * 6) * 0.2f, 0);
                if (head) return new(-0.3f + Hit(t * 6) * 0.35f, 0);
                return tail >= 0 ? new(-0.7f, Sin(t * 14) * 0.15f) : null;
            case Species.Colosse: // un pas de géant qui écrase, patte après patte
                if (front) return new(Hit(t * 2.6f + (frontL ? 0 : MathF.PI)) * 1.3f, 0);
                if (head) return new(Sin(t * 2.6f) * 0.2f, Sin(t * 5.2f) * 0.3f);
                return tail >= 0 ? new(0, Sin(t * 2.6f) * 0.5f) : null;
            case Species.ScorpionAmbre: // le dard fouette par-dessus, les pinces claquent
                if (tail >= 0) return new(-0.15f - Hit(t * 5 - tail * 0.25f) * 0.45f + Wind(t * 5) * 0.12f, 0);
                return arm ? new(0.25f, side * (0.35f + Sin(t * 10) * 0.35f)) : null;
            case Species.VerSables: // il se dresse de tout son long et retombe
                if (neck || head) return new(Wind(t * 3) * 0.55f - Hit(t * 3) * 0.6f, Sin(t * 6) * 0.1f);
                return tail >= 0 ? new(0, Sin(t * 8) * 0.4f) : null;
            case Species.LoupGivre: // il mord et secoue
                if (head) return new(-0.15f + Hit(t * 9) * 0.3f, Sin(t * 18) * 0.45f);
                if (front) return new(0.35f, 0);
                if (back) return new(-0.3f, 0);
                return tail >= 0 ? new(-0.3f, Sin(t * 9) * 0.6f) : null;
            case Species.PanthereLiane: // griffes l'une après l'autre, lianes en fouet
                if (front) return new(Hit(t * 8 + (frontL ? 0 : MathF.PI)) * 1.7f, side * Hit(t * 8 + (frontL ? 0 : MathF.PI)) * -0.5f);
                if (arm) return new(Sin(t * 8 + side) * 0.5f, side * Sin(t * 4) * 0.7f);
                if (head) return new(-0.2f, Sin(t * 4) * 0.2f);
                return tail >= 0 ? new(Sin(t * 5 - tail) * 0.2f, Sin(t * 7 - tail * 0.8f) * 0.5f) : null;
            case Species.GorilleMousse: // il se tambourine le poitrail
                if (front) return new(1.1f + Hit(t * 13 + (frontL ? 0 : MathF.PI)) * 0.8f, side * -0.35f);
                return head ? new(0.35f + Sin(t * 13) * 0.05f, 0) : null;
            case Species.HomardForteresse: // les deux pinces levées qui claquent
                if (front) return new(0.45f + Sin(t * 3 + side) * 0.2f, side * -0.25f);
                if (limb is Limb.PawFL or Limb.PawFR) return new(Hit(t * 9 + side) * 0.8f, 0);
                return tail >= 0 ? new(0.2f + Sin(t * 3) * 0.15f, 0) : null;
            case Species.MureneRuban: // le corps ondule, la tête jaillit
                if (head || neck) return new(Hit(t * 7) * 0.4f, Sin(t * 7) * 0.25f);
                return tail >= 0 ? new(0, Sin(t * 11 - tail * 0.9f) * 0.4f) : null;
            case Species.PoissonAbysses: // la lanterne bat devant la gueule qui s'ouvre
                if (neck) return new(-Hit(t * 4) * 0.5f, Sin(t * 8) * 0.2f);
                if (head) return new(Hit(t * 4) * 0.45f, 0);
                if (wing) return new(0, Sin(t * 12) * 0.5f);
                return tail >= 0 ? new(0, Sin(t * 12) * 0.35f) : null;
            case Species.ChauveSouris: // elle enveloppe de ses ailes et pique
                if (wing || arm) return new(0.3f, side * -(0.4f + Hit(t * 7) * 0.8f), side * Sin(t * 14) * 0.4f);
                return head ? new(-Hit(t * 7) * 0.6f, 0) : null;
            case Species.AraigneeTisseuse: // les quatre pattes avant dressées
                if (front || arm) return new(1.0f + Sin(t * 9 + side + (arm ? 1.5f : 0)) * 0.35f, 0, side * 0.2f);
                if (head) return new(0.2f, 0);
                return tail >= 0 ? new(0.35f + Hit(t * 5) * 0.4f, 0) : null;

            case Species.Dragon: // il arme son cou puis souffle, ailes hautes
                if (neck) return new(Wind(t * 2.4f) * 0.35f - Hit(t * 2.4f) * 0.3f, 0);
                if (head) return new(Wind(t * 2.4f) * 0.4f - Hit(t * 2.4f) * 0.15f, Hit(t * 2.4f) * Sin(t * 9) * 0.25f);
                if (wing) return new(0, 0, side * (0.55f + Sin(t * 4.8f) * 0.2f));
                return tail >= 0 ? new(0, Sin(t * 2.4f - tail * 0.5f) * 0.22f) : null;
            case Species.FeeDragon: // elle danse et sème sa poussière
                if (front) return new(0.7f + Sin(t * 6 + side * 1.6f) * 0.5f, side * 0.25f);
                if (neck || head) return new(Sin(t * 3 - (int)limb) * 0.18f, Sin(t * 6) * 0.22f);
                return tail >= 0 ? new(MathF.Cos(t * 6 - tail * 0.7f) * 0.2f, Sin(t * 6 - tail * 0.7f) * 0.3f) : null;
            case Species.Drake: // morsure en coup de fouet
                if (neck || head) return new(-Hit(t * 5) * 0.28f + Wind(t * 5) * 0.2f, 0);
                if (front) return new(Hit(t * 5) * 0.5f, 0);
                return tail >= 0 ? new(0, Hit(t * 5 + MathF.PI - tail * 0.3f) * 0.5f) : null;
            case Species.Basilic: // immobile, le regard fixe, la queue qui grelotte
                if (head) return new(0.45f + Sin(t * 1.5f) * 0.05f, 0);
                if (front) return new(0.25f, 0, side * 0.25f);
                return tail >= 0 ? new(tail > 3 ? -0.35f : 0, tail > 2 ? Sin(t * 28 + tail) * 0.25f : 0) : null;
            case Species.Phenix: // grand déploiement et battements de braise
                if (wing || arm) return new(0, 0, side * (0.5f + Sin(t * 7) * 0.75f));
                if (head) return new(0.3f + Hit(t * 3.5f) * -0.6f, 0);
                return tail >= 0 ? new(-0.4f - Sin(t * 3.5f) * 0.2f, side * Sin(t * 7 - tail) * 0.15f) : null;
            case Species.LionAile: // il rugit ailes ouvertes et frappe d'une patte
                if (wing || arm) return new(0, 0, side * (0.8f + Sin(t * 3) * 0.12f));
                if (frontR) return new(Hit(t * 5.5f) * 1.8f, -Hit(t * 5.5f) * 0.5f);
                if (head) return new(0.3f - Hit(t * 5.5f) * 0.4f, Sin(t * 22) * 0.06f);
                return tail >= 0 ? new(-0.3f, Sin(t * 5.5f - tail) * 0.4f) : null;
            case Species.AigleTonnerre: // les ailes crépitent, le bec frappe
                if (wing || arm) return new(0, 0, side * (1.0f + Sin(t * 30) * 0.12f));
                return head ? new(-Hit(t * 8) * 0.8f, 0) : null;
            case Species.RaieNuages: // un coup d'aile qui balaie
                if (wing) return new(0, 0, side * (Wind(t * 3.5f) * 0.9f - Hit(t * 3.5f) * 0.7f));
                return tail >= 0 ? new(-Hit(t * 3.5f) * 0.25f, Sin(t * 3.5f - tail) * 0.3f) : null;
            case Species.CerfCerisier: // bois baissés, puis il les relève d'un coup
                if (head) return new(-0.75f + Hit(t * 4) * 1.2f, Sin(t * 4) * 0.15f);
                if (frontL) return new(Hit(t * 8) * 0.8f, 0);
                return tail >= 0 ? new(-0.5f, 0) : null;
            case Species.BelierRoc: // coups de tête en série
                if (head) return new(-0.5f - Hit(t * 7) * 0.45f, 0);
                if (back) return new(-Hit(t * 7) * 0.6f, 0);
                return front ? new(Hit(t * 7) * 0.25f, 0) : null;
            case Species.ChevreNuage: // elle se cabre
                if (front) return new(Wind(t * 3.5f) * 1.5f + Sin(t * 14 + side) * Wind(t * 3.5f) * 0.3f, 0);
                if (head) return new(Wind(t * 3.5f) * 0.4f - Hit(t * 3.5f) * 0.8f, side * 0.1f);
                return back ? new(-Wind(t * 3.5f) * 0.3f, 0) : null;
            case Species.Cabri: // ruade des pattes arrière
                if (back) return new(-Hit(t * 6) * 1.5f, 0);
                if (head) return new(-0.45f, Sin(t * 6) * 0.3f);
                return tail >= 0 ? new(-0.6f, Sin(t * 18) * 0.3f) : null;
            case Species.OursRuche: // grandes gifles, gueule levée
                if (front) return new(0.3f + Hit(t * 4.5f + (frontL ? 0 : MathF.PI)) * 1.5f, side * (0.6f - Hit(t * 4.5f + (frontL ? 0 : MathF.PI)) * 1.2f));
                if (arm) return new(Sin(t * 10) * 0.3f, side * Sin(t * 7) * 0.4f); // les abeilles s'agitent
                return head ? new(0.35f, Sin(t * 16) * 0.1f) : null;
            case Species.YetiDoux: // il arme le bras et lance sa boule de neige
                if (limb == Limb.ArmR) return new(-Wind(t * 3.2f) * 1.1f + Hit(t * 3.2f) * 2.6f, 0);
                if (limb == Limb.ArmL) return new(0.9f - Hit(t * 3.2f) * 1.1f, 0.2f);
                return head ? new(-Hit(t * 3.2f) * 0.25f, 0) : null;
            case Species.SalamandreBrume: // grand fouet de queue
                if (tail >= 0) return new(0, Sin(t * 6 - tail * 0.5f) * (0.25f + tail * 0.12f));
                if (head) return new(0.3f + Hit(t * 6) * 0.2f, -Sin(t * 6) * 0.3f);
                return front ? new(0.2f, side * 0.3f) : null;
            case Species.SerpentPlumes: // dressé en S, puis il frappe
                if (neck || head) return new(Wind(t * 4.5f) * 0.3f - Hit(t * 4.5f) * 0.32f, Sin(t * 2.2f) * 0.1f);
                if (wing) return new(0, side * -0.3f, side * (0.6f + Sin(t * 18) * 0.15f));
                return tail >= 0 ? new(0, Sin(t * 4.5f - tail * 0.7f) * 0.2f) : null;
            case Species.CygneLune: // il bat des ailes et pince du bec
                if (wing || arm) return new(0, side * -0.25f, side * (0.45f + Sin(t * 11) * 0.6f));
                if (neck) return new(-Hit(t * 5) * 0.25f, Sin(t * 2.5f) * 0.12f);
                return head ? new(-Hit(t * 5) * 0.4f, 0) : null;
            case Species.Golem: // les deux poings levés, puis il martèle le sol
                if (arm) return new(Wind(t * 2.8f) * 2.6f + Hit(t * 2.8f) * 0.5f, 0);
                return head ? new(-Hit(t * 2.8f) * 0.4f, 0) : null;
            case Species.FeuFollet: // il tourbillonne
                if (head) return new(0, Sin(t * 12) * 0.7f);
                if (tail >= 0) return new(Sin(t * 12 - tail) * 0.35f, MathF.Cos(t * 12 - tail) * 0.6f);
                return limb == Limb.Body ? null : new LimbPose(MathF.Cos(t * 12 + (int)limb) * 0.6f, 0, side * (0.4f + Sin(t * 12 + (int)limb) * 0.4f));
            case Species.Orque: // coup de nageoire caudale
                if (tail >= 0) return new(Wind(t * 3.8f) * 0.25f - Hit(t * 3.8f) * 0.35f, 0);
                if (head) return new(Hit(t * 3.8f) * 0.2f, 0);
                return wing ? new(0, 0, side * Sin(t * 7.6f) * 0.5f) : null;
            case Species.Requin: // il secoue sa prise
                if (head) return new(Hit(t * 10) * 0.25f, Sin(t * 14) * 0.3f);
                return tail >= 0 ? new(0, -Sin(t * 14) * 0.6f) : null;
            case Species.Meduse: // les filaments se rassemblent et cinglent
                if (tail >= 0) return new(Hit(t * 5) * 0.9f * (tail % 2 == 0 ? 1 : -1), 0, Hit(t * 5) * 0.9f * (tail < 2 ? 1 : -1));
                return limb == Limb.Body ? new LimbPose(Sin(t * 5) * 0.12f, 0) : null;
            case Species.PieuvrePeintre: // tous les bras fouettent en désordre
                return limb is Limb.Body or Limb.Head ? null
                    : new LimbPose(Sin(t * 7 + (int)limb * 2.1f) * 0.55f, Sin(t * 5 + (int)limb) * 0.3f, side * Hit(t * 3.5f) * 0.4f);
            case Species.RaieManteau: // le manteau se referme, le dard passe par-dessus
                if (front) return new(0.3f, side * -Hit(t * 4) * 0.6f, side * Hit(t * 4) * 0.8f);
                if (tail >= 0) return new(-Hit(t * 4) * 0.7f, 0);
                return head ? new(-0.2f, 0) : null;
            case Species.Leviathan: // il se cambre et plonge de toute sa masse
                if (head || neck) return new(Wind(t * 1.6f) * 0.35f - Hit(t * 1.6f) * 0.3f, 0);
                if (front) return new(Sin(t * 3.2f) * 0.6f, side * 0.3f);
                return tail >= 0 ? new(Sin(t * 1.6f - tail * 0.6f) * 0.18f, Sin(t * 3.2f - tail * 0.5f) * 0.12f) : null;
            default:
                return null;
        }
    }

    /// <summary>Le corps entier pendant l'attaque : bonds, élans, vol sur place.</summary>
    private static float? AttackLift(Species s, float t)
    {
        static float Hop(float x) => MathF.Pow(MathF.Max(0, MathF.Sin(x)), 3);
        return s switch
        {
            Species.Rodeur => Hop(t * 6) * 0.25f,
            Species.Colosse => -Hop(t * 5.2f) * 0.1f,
            Species.LoupGivre => -0.08f,
            Species.PanthereLiane => Hop(t * 4) * 0.2f,
            Species.FeeDragon => 0.15f + MathF.Sin(t * 6) * 0.12f,
            Species.Phenix => 0.35f + MathF.Sin(t * 7) * 0.12f,
            Species.AigleTonnerre => 0.2f + MathF.Sin(t * 15) * 0.04f,
            Species.ChevreNuage => Hop(t * 3.5f + MathF.PI) * 0.3f,
            Species.Cabri => Hop(t * 6) * 0.2f,
            Species.FeuFollet => MathF.Sin(t * 9) * 0.25f,
            Species.Golem => -Hop(t * 2.8f) * 0.12f,
            Species.Leviathan => MathF.Sin(t * 1.6f) * 0.3f,
            _ => null,
        };
    }
}
