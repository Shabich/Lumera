using System.Text.Json;

namespace Lumera.Core;

/// <summary>Une légendaire : intacte, vaincue (on peut la capturer) ou capturée (elle appartient au monde).</summary>
public enum LegendState : byte { Intact, Defeated, Captured }

/// <summary>Ce qu'un monde sait d'une légendaire : une seule fiche par espèce, donc jamais de doublon.</summary>
public sealed record LegendRecord(Species Species, LegendState State, double X, double Y, double Z, float Yaw, long UpdatedUtcMs);

/// <summary>Les légendaires d'un monde (legendes.json).</summary>
public sealed class LegendBook
{
    public const int Count = 4;
    private readonly string? _path;
    private readonly Dictionary<Species, LegendRecord> _all = [];

    /// <summary>Sans chemin, tout reste en mémoire (tests).</summary>
    public LegendBook(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            foreach (var record in JsonSerializer.Deserialize<List<LegendRecord>>(File.ReadAllText(path)) ?? [])
                Keep(record);
        }
        // Un fichier abîmé est mis de côté : le monde s'ouvre quand même.
        catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
    }

    public IReadOnlyCollection<LegendRecord> All => _all.Values;
    public LegendRecord? Find(Species s) => _all.GetValueOrDefault(s);
    public LegendState State(Species s) => Find(s)?.State ?? LegendState.Intact;

    public static bool IsValid(LegendRecord r) =>
        Creatures.IsLegend(r.Species) && r.State <= LegendState.Captured && double.IsFinite(r.X + r.Y + r.Z) && float.IsFinite(r.Yaw) &&
        Math.Abs(r.X) < 1e7 && Math.Abs(r.Z) < 1e7 && r.Y is > 0 and < WorldConst.Height;

    /// <summary>
    /// L'état ne recule jamais (capturée l'emporte sur vaincue, vaincue sur intacte) ; à état égal, la
    /// nouvelle la plus récente donne l'endroit où elle dort.
    /// </summary>
    private bool Keep(LegendRecord record)
    {
        if (!IsValid(record)) return false;
        if (_all.GetValueOrDefault(record.Species) is { } mine &&
            (record.State < mine.State || record.State == mine.State && record.UpdatedUtcMs <= mine.UpdatedUtcMs)) return false;
        _all[record.Species] = record;
        return true;
    }

    public void Put(LegendRecord record)
    {
        if (Keep(record)) Save();
    }

    public void Merge(IEnumerable<LegendRecord> others)
    {
        var limit = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 4 * 60 * 1000;
        var changed = false;
        foreach (var record in others)
            if (record.UpdatedUtcMs <= limit) changed |= Keep(record);
        if (changed) Save();
    }

    private void Save()
    {
        if (_path is null) return;
        WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(_all.Values.ToList()));
    }
}

/// <summary>Les trois places sur le dos d'une légendaire, de l'avant vers l'arrière (Z dans son repère).</summary>
public static class LegendSeats
{
    public const float Pilot = -3.4f, Link = 0, Strike = 3.4f;
    /// <summary>On tient la place tant qu'on reste à cette distance de son milieu.</summary>
    public const float Reach = 1.7f;
}

public static partial class Creatures
{
    public static bool IsLegend(Species s) => s is >= Species.FeeDragonAncestrale and <= Species.OrqueAncestrale;
}

public sealed partial class Creature
{
    /// <summary>Le réveil d'une légendaire, de 0 (endormie) à 1 (dressée).</summary>
    public float Wake { get; set; }
    public LegendState Legend { get; set; }
}

/// <summary>
/// La vie des légendaires : elles dorment dans leur antre (on peut leur marcher dessus sans les réveiller),
/// un coup d'arme les défie ; vaincues, elles se capturent si plus de la moitié du monde est en ligne, et
/// se montent à deux au moins, chacun à sa place sur leur dos.
/// </summary>
public sealed partial class Wildlife
{
    public const double WakeSeconds = 6;
    public const int LegendSight = 160;

    public LegendBook Legends { get; set; } = new();

    /// <summary>Combien de membres du monde sont en ligne, et combien il en compte.</summary>
    public Func<(int Online, int Members)> Quorum { get; set; } = () => (1, 1);

    /// <summary>Plus de la moitié : deux parties séparées ne peuvent pas la capturer chacune de leur côté.</summary>
    public static bool Enough(int online, int members) => online * 2 > Math.Max(1, members);

    /// <summary>Qui dirige, qui tient le lien et qui attaque : trois personnes différentes, à leur place sur le dos.</summary>
    public static (Presence? Pilot, Presence? Link, Presence? Striker) Seated(Creature c, IReadOnlyList<Presence> players)
    {
        double cos = Math.Cos(c.Yaw), sin = Math.Sin(c.Yaw);
        var top = c.Y + Creatures.LegendBack + Creatures.LegendLift(c.Species, Anim.Repos, 0, c.Wake);
        Presence? At(float seat, Presence? one, Presence? other)
        {
            double x = c.X + seat * sin, z = c.Z + seat * cos;
            foreach (var p in players)
                if (p.Id != one?.Id && p.Id != other?.Id && Math.Abs(p.Y - top) < 1.8 &&
                    (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < LegendSeats.Reach * LegendSeats.Reach)
                    return p;
            return null;
        }
        var pilot = At(LegendSeats.Pilot, null, null);
        var link = At(LegendSeats.Link, pilot, null);
        return (pilot, link, At(LegendSeats.Strike, pilot, link));
    }

    /// <summary>Où dort une légendaire qu'on n'a jamais déplacée.</summary>
    public static (double X, double Y, double Z) LegendRest(Lair lair) =>
        (lair.X + 0.5, lair.Boss == Species.OrqueAncestrale ? WorldConst.SeaLevel - 3 : lair.Ground + 1, lair.Z + 0.5);

    private void SummonLegends(World world, Presence near)
    {
        foreach (var lair in world.Generator.LegendLairs)
        {
            var record = Legends.Find(lair.Boss);
            var moved = record is { State: LegendState.Captured };
            var (x, y, z) = moved ? (record!.X, record.Y, record.Z) : LegendRest(lair);
            if ((x - near.X) * (x - near.X) + (z - near.Z) * (z - near.Z) > 120 * 120) continue;
            if (_creatures.Any(c => c.Species == lair.Boss) || world.Peek(Cell(x, y, z)) is null) continue;
            var beast = Add(lair.Boss, x, y, z);
            (beast.DenX, beast.DenY, beast.DenZ) = LegendRest(lair);
            beast.Yaw = moved ? record!.Yaw : 0;
            beast.Step = BossStep.Asleep;
            beast.Anim = Anim.Sommeil;
            beast.Legend = Legends.State(lair.Boss);
        }
    }

    private void Legendary(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        c.Reeling = 0;
        c.Dozing = 0;
        if (c.Step == BossStep.Unset) (c.DenX, c.DenY, c.DenZ, c.Step) = (c.X, c.Y, c.Z, BossStep.Asleep);
        c.Legend = Legends.State(c.Species);
        if (c.Legend == LegendState.Captured)
        {
            Ridden(world, c, players, dt);
            return;
        }
        if (c.Legend == LegendState.Defeated || c.Vigor >= 1 && c.Step == BossStep.Asleep)
        {
            Repose(world, c, dt, (c.DenX, c.DenY, c.DenZ));
            return;
        }
        // Défiée : elle prend le temps de s'éveiller avant le combat.
        if (c.Wake < 1)
        {
            c.Wake = (float)Math.Min(1, c.Wake + dt / WakeSeconds);
            c.Anim = Anim.Curieux;
            return;
        }
        Guard(world, c, players, dt);
    }

    /// <summary>Elle rejoint l'endroit donné, puis se couche et se rendort.</summary>
    private void Repose(World world, Creature c, double dt, (double X, double Y, double Z) rest)
    {
        double dx = rest.X - c.X, dz = rest.Z - c.Z, dy = rest.Y - c.Y, flat = Math.Sqrt(dx * dx + dz * dz);
        if (flat > 1 || Math.Abs(dy) > 0.6)
        {
            // Debout d'abord, puis en route.
            c.Wake = (float)Math.Min(1, c.Wake + dt / 3);
            var step = Math.Min(flat, 6 * dt);
            if (flat > 0.01)
            {
                c.Yaw = (float)Math.Atan2(-dx, -dz);
                (c.X, c.Z) = (c.X + dx / flat * step, c.Z + dz / flat * step);
            }
            // Au-dessus du relief tant qu'elle est loin, puis elle descend.
            var target = flat > 6 ? Math.Max(rest.Y, Ground(world, c.Species, c.X, c.Z)) : rest.Y;
            c.Y += Math.Clamp(target - c.Y, -6 * dt, 6 * dt);
            c.Anim = c.Species == Species.FeeDragonAncestrale ? Anim.Vol : Anim.Marche;
            return;
        }
        c.Wake = (float)Math.Max(0, c.Wake - dt / 5);
        c.Anim = c.Wake > 0 ? Anim.Repos : Anim.Sommeil;
    }

    /// <summary>La hauteur à laquelle elle repose à cet endroit.</summary>
    private static double Ground(World world, Species s, double x, double z) =>
        s == Species.OrqueAncestrale ? WorldConst.SeaLevel - 3 : world.Generator.HeightAt((int)Math.Floor(x), (int)Math.Floor(z)) + 1;

    /// <summary>Un endroit sûr pour se poser : la terre ferme et assez plate, ou pour l'orque une eau profonde.</summary>
    public static bool SafeRest(TerrainGenerator generator, Species s, double x, double z)
    {
        int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
        var here = generator.HeightAt(ix, iz);
        foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(0, 0), (8, 0), (-8, 0), (0, 8), (0, -8)])
        {
            var h = generator.HeightAt(ix + dx, iz + dz);
            if (s == Species.OrqueAncestrale ? h > WorldConst.SeaLevel - 6 : h < WorldConst.SeaLevel || Math.Abs(h - here) > 3) return false;
        }
        return true;
    }

    private void Ridden(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var (pilot, link, striker) = Seated(c, players);
        if (pilot is { } driver && link is not null)
        {
            c.Wake = (float)Math.Min(1, c.Wake + dt / WakeSeconds);
            c.Spent = Math.Max(0, c.Spent - dt);
            if (c.Wake < 1)
            {
                c.Anim = Anim.Curieux;
                return;
            }
            Cruise(world, c, driver, dt);
            if (striker is not null && c.Spent <= 0) Breathe(c);
            if (c.Spent > 1.9) c.Anim = Anim.Riposte;
            return;
        }
        if (c.Wake <= 0)
        {
            c.Anim = Anim.Sommeil;
            return;
        }
        // Plus assez de monde : elle se pose en lieu sûr (chez elle au besoin) et se rendort.
        var rest = SafeRest(world.Generator, c.Species, c.X, c.Z)
            ? (c.X, Ground(world, c.Species, c.X, c.Z), c.Z) : (c.DenX, c.DenY, c.DenZ);
        Repose(world, c, dt, rest);
        if (c.Wake <= 0) Remember(c);
    }

    private void Remember(Creature c) =>
        Legends.Put(new(c.Species, LegendState.Captured, c.X, c.Y, c.Z, c.Yaw, _clock()));

    /// <summary>Elle va où regarde celui qui dirige ; qu'il se retourne, et elle s'arrête.</summary>
    private void Cruise(World world, Creature c, Presence pilot, double dt)
    {
        var turn = Math.IEEERemainder(pilot.Yaw - c.Yaw, Math.Tau);
        var fly = c.Species == Species.FeeDragonAncestrale;
        var swim = c.Species == Species.OrqueAncestrale;
        var speed = 0.0;
        if (Math.Abs(turn) < 2.4)
        {
            c.Yaw += (float)Math.Clamp(turn, -0.6 * dt, 0.6 * dt);
            speed = fly ? 8 : swim ? 6 : c.Species == Species.DrakeAncestral ? 5 : 3.5;
        }
        double fx = -Math.Sin(c.Yaw), fz = -Math.Cos(c.Yaw);
        double Height(double far) => world.Generator.HeightAt((int)Math.Floor(c.X + fx * far), (int)Math.Floor(c.Z + fz * far));
        // Une falaise, l'eau (pour les marcheuses) ou le rivage (pour l'orque) l'arrêtent.
        if (swim ? Height(12) > WorldConst.SeaLevel - 5 : !fly && (Height(9) > c.Y + 5 || Height(9) < WorldConst.SeaLevel)) speed = 0;
        (c.X, c.Z) = (c.X + fx * speed * dt, c.Z + fz * speed * dt);
        var target = swim ? WorldConst.SeaLevel - 3
            : fly ? Math.Min(WorldConst.Height - 40, Math.Max(Math.Max(Height(0), Height(12)), Math.Max(Height(24), WorldConst.SeaLevel)) + 13)
            : Height(0) + 1;
        c.Y += Math.Clamp(target - c.Y, -5 * dt, 5 * dt);
        c.Anim = fly ? Anim.Vol : speed > 0 ? Anim.Marche : Anim.Repos;
    }

    /// <summary>Celui qui attaque la fait souffler : le monstre le plus proche disparaît dans sa lumière.</summary>
    private void Breathe(Creature c)
    {
        var target = _creatures
            .Where(o => IsMonster(o.Species) && !IsBoss(o.Species) && (o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z) < 28 * 28 &&
                        Math.Abs(o.Y - c.Y) < 24 && !_eaten.Contains(o))
            .OrderBy(o => (o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z))
            .FirstOrDefault();
        if (target is null) return;
        c.Spent = 2.5;
        _eaten.Add(target);
        Struck(target, null, died: true);
    }

    /// <summary>Un geste envers une légendaire : la défier d'un coup d'arme, ou la capturer la main vide.</summary>
    private Interaction Approach(Creature c, int held, Presence? by)
    {
        var name = Creatures.Get(c.Species).Name;
        var state = Legends.State(c.Species);
        if (held <= Strike(0))
        {
            var item = (Strike(0) - held) % LootingStep;
            if (state != LegendState.Intact) return new(false, 0, 0, $"{name} ne se bat plus.");
            // Ni la pioche ni la main : on se promène sur son dos sans risque de la défier.
            var weapon = Arms.Of(item) is not null || Items.IsKnown(item) && Items.Get(item) is { Tool: ToolKind.Sword };
            if (c.Vigor >= 1 && c.Wake <= 0 && !weapon) return new(false, 0, 0, $"{name} dort. Seule une arme la défierait.");
            return Fight(c, Strike(0) - held, by);
        }
        if (held < 0) return default;
        switch (state)
        {
            case LegendState.Intact:
                return new(false, 0, 0, $"{name} dort. Frappe-la avec une arme pour la défier.");
            case LegendState.Defeated:
                if (held != 0) return new(false, 0, 0, "Approche la main vide pour tisser le fil avec elle.");
                var (online, members) = Quorum();
                if (!Enough(online, members))
                    return new(false, 0, 0, $"Il faut plus de la moitié des membres du monde en ligne ({online} sur {members}) pour la capturer.");
                c.Legend = LegendState.Captured;
                Remember(c);
                return new(false, 0, 0, $"{name} appartient désormais à ce monde. Montez à deux sur son dos : place turquoise pour diriger, violette pour tenir le lien.");
            default:
                return new(false, 0, 0, "À deux au moins sur son dos (turquoise : diriger ; violet : le lien ; orange : attaquer), elle s'éveille.");
        }
    }

    /// <summary>Vaincue, elle reste : elle retourne s'endormir et attend qu'on la capture.</summary>
    private Interaction Fall(Creature c, int looting)
    {
        (c.Wounds, c.Vigor, c.Stage) = (0, 1, 0);
        c.Step = BossStep.Asleep;
        c.Legend = LegendState.Defeated;
        Legends.Put(new(c.Species, LegendState.Defeated, c.DenX, c.DenY, c.DenZ, c.Yaw, _clock()));
        var loot = Roll(c.Species, random, looting);
        var named = loot.Length == 0 ? "" : " Butin : " + string.Join(", ", loot.Select(l => $"{l.Count} × {Items.Get(l.Item).Name}")) + ".";
        return new(false, 0, 0, $"{Creatures.Get(c.Species).Name} est vaincue : elle s'incline et se rendort.{named}")
            { Loot = loot, At = new((float)c.X, (float)c.Y + 7, (float)c.Z) };
    }
}
