namespace Lumera.Core;

public sealed record VitalsState(double Health, double Food);

/// <summary>Vie et faim. On ne perd jamais son sac : tomber à zéro ramène au point d'arrivée.</summary>
public sealed class Vitals
{
    public const double Max = 20, Breath = 12;

    public double Health { get; private set; } = Max;
    public double Food { get; private set; } = Max;
    public double Air { get; private set; } = Breath;
    public bool Dead => Health <= 0;
    /// <summary>Les parures qu'on porte : la cape et les bottes amortissent les coups.</summary>
    public Gear Gear;

    /// <summary>Le souffle complet, en secondes : « Long souffle » l'allonge.</summary>
    public double MaxAir => Breath * (1 + 0.5 * Gear.Breath) * Gear.AirFactor;

    /// <summary>« Sève douce » : un coup porté rend un peu de vie.</summary>
    public void Heal(double amount)
    {
        if (!Dead) Health = Math.Min(Max, Health + amount);
    }

    public void Update(double dt, bool running, bool headUnderwater, bool sharedAir = false)
    {
        // Le ventre se vide en une vingtaine de minutes, plus vite en courant.
        Food = Math.Max(0, Food - dt * Max / (running ? 600 : 1500));
        // L'orque partage son air : on tient huit fois plus longtemps.
        Air = Math.Min(MaxAir, headUnderwater ? Math.Max(0, Air - dt / (sharedAir ? 8 : 1)) : Air + dt * 4);
        if (Venom > 0) { Venom -= dt; Hurt(dt * 0.8); }
        if (Air <= 0) Health -= dt * 2;
        else if (Food <= 0) Health = Math.Max(Math.Min(Health, 1), Health - dt * 0.25); // la faim seule ne tue pas
        else if (Food > 14 && Health < Max) Health = Math.Min(Max, Health + dt * 0.5);
    }

    /// <summary>En créatif : ni faim, ni blessure, ni noyade.</summary>
    /// <summary>Une part de gâteau ; faux si l'on n'a plus faim.</summary>
    public bool Bite()
    {
        if (Food > Max - 1) return false;
        Food = Math.Min(Max, Food + 3);
        return true;
    }

    public void Refill() => (Health, Food, Air) = (Max, Max, MaxAir);

    /// <summary>Choc à l'atterrissage, selon la vitesse de chute.</summary>
    public void Land(double speed)
    {
        if (speed > 15) Hurt((speed - 15) * 0.9);
    }

    /// <summary>Mange si on a assez faim.</summary>
    public bool Eat(int item)
    {
        // Le baume ne nourrit pas : il soigne.
        if (item == Items.Baume)
        {
            if (Health > Max - 1) return false;
            Health = Math.Min(Max, Health + 8);
            return true;
        }
        if (item == Items.Ragout)
        {
            if (Food > Max - 1 && Health > Max - 1) return false;
            (Food, Health) = (Math.Min(Max, Food + 12), Math.Min(Max, Health + 4));
            return true;
        }
        if (item == Items.BiereNoire)
        {
            if (Food > Max - 1 && Health > Max - 1) return false;
            (Food, Health) = (Math.Min(Max, Food + 9), Math.Min(Max, Health + 6));
            return true;
        }
        if (item is Items.Confiture or Items.Soupe)
        {
            if (Food > Max - 1 && Health > Max - 1) return false;
            var (food, health) = item == Items.Soupe ? (11, 5) : (6, 2);
            (Food, Health) = (Math.Min(Max, Food + food), Math.Min(Max, Health + health));
            return true;
        }
        var value = item switch { Items.Baie => 3, Items.Galette => 9, Items.Nectar => 2, Items.PoissonGrille => 8, Items.ViandeCrue => 2, Items.ViandeCuite => 8,
            Items.Pain => 7, Items.Brochette => 12, Abysses.Salade => 6, _ => 0 };
        if (value == 0 || Food > Max - 1) return false;
        Food = Math.Min(Max, Food + value);
        return true;
    }

    /// <summary>Brûlure ou coup, amorti par la cape et les bottes.</summary>
    public void Hurt(double amount) => Health -= amount * (1 - Gear.Armor);

    /// <summary>La lave : le talisman de braise en protège ; sinon la cape et les bottes amortissent.</summary>
    public void Burn(double amount) => Hurt(amount * (1 - Gear.LavaWard));

    /// <summary>Secondes de venin qui restent.</summary>
    public double Venom { get; private set; }

    /// <summary>Faim creusée, souffle coupé, venin : les ruses des monstres.</summary>
    public void Weaken(double hunger, double choke, double venom)
    {
        Food = Math.Max(0, Food - hunger);
        // Sans souffle, c'est la vie qui part.
        if (choke > 0) Hurt(choke);
        Venom = Math.Max(Venom, venom);
    }

    public void Revive() => (Health, Food, Air, Venom) = (Max, Math.Max(Food, 10), MaxAir, 0);

    public VitalsState Save() => new(Health, Food);

    public void Load(VitalsState? state)
    {
        if (state is null) return;
        Health = Math.Clamp(state.Health, 1, Max);
        Food = Math.Clamp(state.Food, 0, Max);
    }
}
