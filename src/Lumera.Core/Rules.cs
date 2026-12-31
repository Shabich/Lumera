namespace Lumera.Core;

/// <summary>Les changements de bloc permis à un joueur. L'hôte applique les mêmes aux invités.</summary>
public static class Rules
{
    /// <summary>Blocs qui peuvent être posés dans le vide ou dans l'eau.</summary>
    private static bool Placeable(Block b) => (int)b >= Kit.FirstId || Resonance.Is(b) && Resonance.Read(b).Kind != Echo.Pont ||
        Essentials.Is(b) && b != Block.Sentier && b != Block.FeuDeCampAllume || Abysses.Is(b) || Dwarves.Is(b) || Beds.IsPart(b) || b is
        Block.Herbe or Block.Terre or Block.Pierre or Block.Ardoise or Block.Sable or Block.Tronc or
        Block.Feuillage or Block.Planches or Block.HerbeLueur or Block.PierrePlume or Block.Lanterne or
        Block.Lunargent or Block.AmbreBraise or Block.Etabli or Block.Four or Block.Verre or
        Block.PorteFermee or Block.BuissonBaies or Block.TroncVoute or Block.FeuillageVoute or Block.Liane or Block.Mousse or Block.GresAmbre or Block.GresRose or Block.GresSombre or Block.SableAmbre or Block.Cristal or Block.ChampignonPhare or Block.LanternePerdue or Block.HerbeBrume or Block.RocheBrume or Block.AiguillesPin or Block.Vase or Block.Nenuphar or Block.Roseau or (>= Block.Coffre and <= Block.Lit) or Block.Lueur ||
        Blocks.IsChest(b) || Blocks.IsFurnace(b) || IsDecor(b) || Blocks.IsAquatic(b) || b is Block.TroncArgent or Block.FeuillageClair or Block.TroncSombre or Block.FeuillageDore or Block.FeuillageRose or Block.RocheCeleste or Block.Recif or Block.PierreSculptee or Block.PierreMoussue or Block.Glyphe or Block.Calcaire or Block.Basalte or Block.OsFossile or Block.RacineAncienne or Block.MousseLueur or Block.ChapeauLueur or Block.CristalAzur;

    /// <summary>Les petites plantes du tapis : on peut bâtir à leur place.</summary>
    public static bool IsDecor(Block b) => b is >= Block.Fougere and <= Block.Racines or Block.HerbeNuage or Block.FleurAzur ||
        (int)b >= Kit.FirstId && Blocks.Get(b).Shape == Shape.Cross;

    public static bool IsDoor(Block b) => b is Block.PorteFermee or Block.PorteOuverte;

    /// <summary><paramref name="below"/> est le bloc sous la case visée.</summary>
    public static bool Allowed(Block current, Block wanted, Block below)
    {
        if (current == wanted) return false;
        // On bâtit dans un liquide qui coule comme dans le vide.
        if (Fluids.IsFlow(current) && wanted != Block.Air) current = Block.Air;
        // L'eau et la lave ne se cassent pas, mais le seau les ramasse.
        if (wanted == Block.Air) return Blocks.Get(current).Breakable || current is Block.Eau or Block.Lave;
        // Une pousse demande un bon sol.
        if (Essentials.IsSapling(wanted) && !Essentials.Fertile(below)) return false;
        if (Essentials.Changes(current, wanted)) return true;
        // Un rail voisin se tourne vers celui qu'on pose.
        if (Rails.IsTrack(current) && Rails.IsTrack(wanted)) return true;
        return (current, wanted) switch
        {
            (Block.Air, Block.Pousse) => below is Block.Labour or Block.LabourHumide,
            // La vie des mers ne se pose que dans l'eau.
            (_, _) when Blocks.IsAquatic(wanted) => current == Block.Eau && Placeable(wanted),
            (Block.Air or Block.Eau or Block.Lave, _) => Placeable(wanted) || current == Block.Air && wanted is Block.Eau or Block.Lave,
            (_, _) when IsDecor(current) || Blocks.IsAquatic(current) => Placeable(wanted) || wanted is Block.Eau or Block.Lave,
            (Block.Herbe or Block.Terre or Block.Mousse or Block.HerbeBrume, Block.Sentier) => true,
            (Block.Sentier, Block.Labour) => true,
            (Block.Herbe or Block.Terre or Block.Mousse or Block.HerbeBrume, Block.Labour) => true,
            (Block.Labour, Block.LabourHumide) => true,
            (Block.Pousse or Block.BleJeune, Block.BleMur) => true, // don de Pousse
            // Trappes, volets, portillons et portes du catalogue : ouvert et fermé sont le même objet.
            _ when Kit.Toggles(current, wanted) => true,
            // Les lampes du catalogue s'éteignent et se rallument.
            _ when Kit.Switched(current) == wanted => true,
            // Accorder ou toucher un appareil d'écho : le même appareil, réglé autrement.
            _ when Resonance.Is(current) && Resonance.Is(wanted) => Resonance.Read(current).Kind == Resonance.Read(wanted).Kind,
            (Block.Lanterne, Block.LanterneEteinte) or (Block.LanterneEteinte, Block.Lanterne) => true,
            (Block.PorteFermee, Block.PorteOuverte) or (Block.PorteOuverte, Block.PorteFermee) => true,
            _ => false,
        };
    }
}
