namespace Lumera.Core;

/// <summary>
/// Ce que se disent les Martelins : de courtes phrases liées à ce qu'ils font et à l'heure. Tout vient de
/// l'heure et du numéro de l'habitant : l'hôte et les invités lisent les mêmes bulles.
/// </summary>
public static class DwarfTalk
{
    private const double Turn = 8, Shown = 4;

    private static readonly Dictionary<DwarfDeed, string[]> Lines = new()
    {
        [DwarfDeed.Marche] = ["Hop, hop, en route.", "Mes bottes connaissent le chemin.", "On se voit à la Chope !", "Pas le temps de flâner."],
        [DwarfDeed.Mine] = ["Ce filon chante !", "Encore un coup…", "La roche est dure aujourd'hui.", "Du bon cuivre, ça.", "Attention aux éboulis."],
        [DwarfDeed.Forge] = ["Le fer rougit, tape !", "Quelle chaleur…", "Celle-là sera solide.", "Passe-moi le soufflet.", "Un beau tranchant."],
        [DwarfDeed.Vend] = ["Approchez, approchez !", "Arrivage tout frais !", "Le meilleur prix sous la montagne.", "La réserve n'attendra pas."],
        [DwarfDeed.Attend] = ["Le chariot traîne…", "Encore une minute.", "Hm.", "Où est-il passé ?"],
        [DwarfDeed.Charge] = ["Allez, dans la hotte.", "C'est lourd, ce matin.", "Direction la forge."],
        [DwarfDeed.Depose] = ["Et voilà pour toi.", "Compte bien !", "Une charge de plus.", "Ouf, mon dos."],
        [DwarfDeed.Cultive] = ["Ils poussent bien, mes champignons.", "Un peu d'eau, et ça luit.", "Le ragoût sera bon."],
        [DwarfDeed.Repas] = ["Passe le pain !", "Encore du ragoût ?", "J'avais une faim de troll.", "Ma barbe a goûté la soupe.", "Bonne tablée !"],
        [DwarfDeed.Taverne] = ["Santé !", "Une autre tournée !", "Tu connais celle du gobelin ?", "À la vieille Enclume !", "Bière noire, cœur chaud."],
        [DwarfDeed.Promenade] = ["Les Anciens veillent.", "La cloche a sonné juste.", "J'ai des courses à faire.", "Belle voûte, quand même."],
        [DwarfDeed.Dort] = ["Zzz…", "Rrrr… du mithril…"],
    };

    private static readonly (string, string)[] Chats =
    [
        ("Alors, ta journée ?", "Trois chariots pleins."), ("Tu reprends quand ?", "Après une bonne sieste."),
        ("On parle d'un filon d'or.", "On en parle toujours."), ("Ta barbe a poussé !", "Merci, j'y travaille."),
        ("La forge a livré ?", "Les étals sont pleins."), ("Tu as vu l'étranger ?", "Grand, et sans barbe."),
    ];

    private static readonly string[] Angry = ["Hé ! Pas touche !", "Ma cité !", "Tu répareras ça !", "Vandale !"];
    private static readonly string[] Curious = ["Un visiteur ?!", "Comment es-tu descendu ?", "Bienvenue aux Forgefonds.", "Ne casse rien, hein."];

    private static string Pick(string[] from, long n) => from[(int)((n % from.Length + from.Length) % from.Length)];

    /// <summary>La bulle de cet habitant à cet instant, ou null. « visitor » : un joueur est à côté de lui.</summary>
    public static string? Line(DwarfSociety society, int citizen, DwarfState state, double time, bool angry, bool visitor)
    {
        var who = society.Citizens[citizen];
        if (angry) return Pick(Angry, citizen + (long)(time / 5));
        // À table et à la taverne, les voisins se répondent : l'un pose la question, l'autre réplique.
        if (state.Deed is DwarfDeed.Repas or DwarfDeed.Taverne)
        {
            var pair = who.Member / 2;
            var turn = (long)Math.Floor(time / Turn) + pair * 3 + who.Team;
            var at = time - Math.Floor(time / Turn) * Turn;
            if (Noise.Hash(society.City.Key, (int)turn, pair, 11) % 3 == 0)
            {
                var chat = Chats[Noise.Hash(society.City.Key, (int)turn, pair, 12) % (uint)Chats.Length];
                return who.Member % 2 == 0 ? at < 3.5 ? chat.Item1 : null : at is >= 3.5 and < 7 ? chat.Item2 : null;
            }
        }
        var moment = time + citizen * 3.7;
        var slot = (long)Math.Floor(moment / 11);
        if (moment - slot * 11 >= Shown || Noise.Hash(society.City.Key, (int)slot, citizen, 13) % 3 != 0) return null;
        if (visitor && state.Deed != DwarfDeed.Dort) return Pick(Curious, slot + citizen);
        // L'heure s'entend : au réveil et à la relève, on se le dit.
        var hour = DwarfSociety.Hour(who.Team, time);
        if (state.Deed == DwarfDeed.Marche && hour < 60) return "C'est mon quart, j'y vais.";
        if (state.Deed == DwarfDeed.Marche && DwarfSociety.Moment(hour) == 3) return "Au lit, je tombe de sommeil.";
        return Pick(Lines[state.Deed], slot + citizen);
    }

    /// <summary>Deux habitants se croisent : un salut.</summary>
    public static string Greeting(DwarfSociety society, int to, double time) =>
        Pick(["Salut, {0} !", "Bonne mine, {0} !", "Ho, {0} !"], to + (long)(time / 30)).Replace("{0}", society.Citizens[to].Name.Split(' ')[0]);
}
