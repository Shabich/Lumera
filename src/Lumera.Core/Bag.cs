namespace Lumera.Core;

/// <summary>
/// Une pile d'objets. « Wear » : utilisations déjà faites d'une arme ou d'un outil (0 = neuf).
/// « Enchant » : ses enchantements (voir <see cref="Enchants"/>), 0 = aucun.
/// </summary>
public sealed record Stack(int Item, int Count, int Wear = 0, int Enchant = 0);

/// <summary>
/// L'inventaire d'un joueur, et le carnet des changements faits seul : si la fusion remplace un
/// chunk, ce qu'on y avait récolté est repris et ce qu'on y avait posé est rendu. Rien n'est dupliqué.
/// </summary>
public sealed class Bag
{
    public const int Size = 36, HotbarSize = 9;

    public Stack?[] Slots { get; } = new Stack?[Size];
    /// <summary>Objets à reprendre dès qu'ils réapparaissent (déjà dépensés au moment de la fusion).</summary>
    public Dictionary<int, int> Debt { get; } = [];
    /// <summary>Objets à rendre qui n'avaient pas de place.</summary>
    public Dictionary<int, int> Overflow { get; } = [];
    public Dictionary<ChunkPos, Dictionary<int, int>> Ledger { get; } = [];
    /// <summary>Outils usés à rendre qui n'avaient pas de place : chacun garde son usure.</summary>
    public List<Stack> Waiting { get; } = [];
    /// <summary>Outils usés rangés hors connexion dans un coffre, pour les rendre tels quels.</summary>
    public Dictionary<ChunkPos, List<Stack>> Lent { get; } = [];
    public HashSet<int> Discovered { get; } = [];
    /// <summary>Les peuples qu'on a aidés (un échange avec un de leurs habitants).</summary>
    public HashSet<People> Helped { get; } = [];
    /// <summary>La renommée chez les Martelins : un point par affaire conclue.</summary>
    public int Renown { get; set; }
    /// <summary>Les cités cachées des Martelins qu'on a découvertes (leur clé).</summary>
    public HashSet<int> Cities { get; } = [];

    public int Count(int item) => Slots.Where(s => s?.Item == item).Sum(s => s!.Count);

    /// <summary>Ajoute des objets ; renvoie ce qui n'a pas trouvé de place.</summary>
    public int Add(int item, int count, int wear = 0, int enchant = 0)
    {
        if (!Items.IsKnown(item) || count <= 0) return 0;
        Discovered.Add(item);
        if (Debt.TryGetValue(item, out var owed))
        {
            var paid = Math.Min(owed, count);
            count -= paid;
            if (owed == paid) Debt.Remove(item);
            else Debt[item] = owed - paid;
        }
        var max = Items.Get(item).MaxStack;
        // D'abord compléter les piles existantes, puis remplir les cases vides.
        for (var pass = 0; pass < 2; pass++)
        for (var i = 0; i < Size && count > 0; i++)
        {
            var slot = Slots[i];
            // Un objet enchanté garde sa pile à lui : on n'y ajoute rien, il n'en rejoint aucune.
            if (pass == 0 ? slot?.Item != item || slot.Enchant != 0 || enchant != 0 : slot is not null) continue;
            var put = Math.Min(count, max - (slot?.Count ?? 0));
            if (put <= 0) continue;
            // Un objet usé ou enchanté ne s'empile pas : cela ne concerne que lui.
            Slots[i] = slot is null ? new Stack(item, put, wear, enchant) : slot with { Count = slot.Count + put };
            count -= put;
        }
        return count;
    }

    /// <summary>Combien d'objets de cette pile le sac pourrait prendre.</summary>
    public int Room(Stack stack)
    {
        if (!Items.IsKnown(stack.Item) || stack.Count <= 0) return 0;
        var max = Items.Get(stack.Item).MaxStack;
        var room = Debt.GetValueOrDefault(stack.Item);
        foreach (var slot in Slots)
            if (slot is null) room += max;
            else if (slot.Item == stack.Item && slot.Enchant == 0 && stack.Enchant == 0) room += Math.Max(0, max - slot.Count);
        return Math.Min(room, stack.Count);
    }

    /// <summary>Retire jusqu'à ce nombre d'objets de cette case, pour les jeter ; renvoie la pile retirée.</summary>
    public Stack? Pull(int index, int count)
    {
        if ((uint)index >= Size || count <= 0 || Slots[index] is not { } stack) return null;
        var taken = Math.Min(count, stack.Count);
        Slots[index] = taken == stack.Count ? null : stack with { Count = stack.Count - taken };
        return stack with { Count = taken };
    }

    /// <summary>
    /// Vide toutes les cases (à la mort, dans un monde où le sac tombe) et renvoie ce qu'elles contenaient.
    /// Ce qui attendait une place n'était pas sur nous : cela reste.
    /// </summary>
    public List<Stack> Empty()
    {
        var all = Slots.OfType<Stack>().ToList();
        Array.Clear(Slots);
        return all;
    }

    /// <summary>Met de côté ce qui n'a pas de place : rien ne se perd.</summary>
    public void Keep(int item, int count, int wear = 0, int enchant = 0)
    {
        if (!Items.IsKnown(item) || count <= 0) return;
        if (wear > 0 || enchant != 0) Waiting.Add(new Stack(item, 1, wear, enchant));
        else Overflow[item] = Overflow.GetValueOrDefault(item) + count;
    }

    /// <summary>
    /// Une utilisation de l'objet de cette case. Vrai s'il vient de se briser (la case est alors vide).
    /// Sans effet sur ce qui ne s'use pas.
    /// </summary>
    public bool Wear(int index)
    {
        if (Slots[index] is not { } stack || Durability.MaxUses(stack.Item, stack.Enchant) is not (> 0 and var max)) return false;
        var broken = stack.Wear + 1 >= max;
        Slots[index] = broken ? null : stack with { Wear = stack.Wear + 1 };
        return broken;
    }

    /// <summary>Range ce qui attendait, tant qu'il y a de la place ; vrai si quelque chose est entré.</summary>
    public bool Reclaim()
    {
        var moved = false;
        foreach (var (item, count) in Overflow.ToArray())
        {
            var left = Add(item, count);
            if (left == count) continue;
            moved = true;
            if (left == 0) Overflow.Remove(item);
            else Overflow[item] = left;
        }
        for (var i = Waiting.Count - 1; i >= 0; i--)
        {
            if (Add(Waiting[i].Item, 1, Waiting[i].Wear, Waiting[i].Enchant) > 0) continue;
            Waiting.RemoveAt(i);
            moved = true;
        }
        return moved;
    }

    /// <summary>Retire jusqu'à ce nombre d'objets ; renvoie combien ont été retirés.</summary>
    public int Remove(int item, int count)
    {
        var left = count;
        // Les objets enchantés partent en dernier : on ne les donne pas sans le vouloir.
        for (var pass = 0; pass < 2; pass++)
        for (var i = Size - 1; i >= 0 && left > 0; i--)
        {
            if (Slots[i] is not { } slot || slot.Item != item || (slot.Enchant != 0) != (pass == 1)) continue;
            var take = Math.Min(left, slot.Count);
            Slots[i] = slot.Count == take ? null : slot with { Count = slot.Count - take };
            left -= take;
        }
        return count - left;
    }

    public void Swap(int a, int b) => (Slots[a], Slots[b]) = (Slots[b], Slots[a]);

    /// <summary>
    /// Déplace une pile (ou <paramref name="count"/> objets) vers une case : on complète une pile du même objet,
    /// on remplit une case vide, ou les deux piles s'échangent.
    /// </summary>
    public void Move(int from, int to, int count = int.MaxValue)
    {
        if (from == to || Slots[from] is not { } moved) return;
        var there = Slots[to];
        if (there is not null && there.Item != moved.Item)
        {
            if (count >= moved.Count) Swap(from, to);
            return;
        }
        var max = Items.Get(moved.Item).MaxStack;
        // Deux outils pareils mais pas aussi usés : ils échangent leur place.
        if (there is not null && (max == 1 || there.Enchant != moved.Enchant))
        {
            Swap(from, to);
            return;
        }
        var room = max - (there?.Count ?? 0);
        var put = Math.Min(Math.Min(count, moved.Count), room);
        if (put <= 0) return;
        Slots[to] = moved with { Count = (there?.Count ?? 0) + put };
        Slots[from] = put == moved.Count ? null : moved with { Count = moved.Count - put };
    }

    /// <summary>Met la moitié d'une pile dans une case libre ; renvoie cette case, ou -1.</summary>
    public int Split(int index)
    {
        if (Slots[index] is not { Count: > 1 } stack) return -1;
        var free = Array.IndexOf(Slots, null);
        if (free < 0) return -1;
        Move(index, free, stack.Count / 2);
        return free;
    }

    public bool CanCraft(Recipe recipe, Func<Station, bool> near) =>
        (recipe.Station == Station.Hand || near(recipe.Station)) && recipe.Needs.All(n => Count(n.Item) >= n.Count);

    public bool Craft(Recipe recipe, Func<Station, bool> near)
    {
        if (!CanCraft(recipe, near)) return false;
        var before = (Stack?[])Slots.Clone();
        foreach (var (item, count) in recipe.Needs) Remove(item, count);
        if (Add(recipe.Result, recipe.Count) == 0) return true;
        before.CopyTo(Slots, 0); // pas de place : rien n'est consommé
        return false;
    }

    /// <summary>Une recette apparaît dans le livre dès qu'on a eu l'un de ses ingrédients.</summary>
    public bool Knows(Recipe recipe) => recipe.Needs.Any(n => Discovered.Contains(n.Item));

    /// <summary>
    /// Les gestes faits pendant que deux parties du même monde ont pu exister : annulés seulement si, au
    /// retour, l'hôte dit que sa version du chunk l'emporte. Gardés le temps de la partie.
    /// </summary>
    private readonly Dictionary<ChunkPos, Dictionary<int, int>> _split = [];
    private readonly Dictionary<ChunkPos, List<Stack>> _splitLent = [];

    /// <summary>Note un changement fait hors connexion : +1 récolté, -1 posé.</summary>
    public void Note(ChunkPos chunk, int item, int delta, int wear = 0, int enchant = 0) =>
        Note(Ledger, Lent, chunk, item, delta, wear, enchant);

    /// <summary>Le même, en ligne, quand une autre partie tient peut-être le même monde.</summary>
    public void NoteSplit(ChunkPos chunk, int item, int delta, int wear = 0, int enchant = 0) =>
        Note(_split, _splitLent, chunk, item, delta, wear, enchant);

    /// <summary>Une nouvelle séparation commence : les gestes d'avant sont communs à tous.</summary>
    public void StartSplit()
    {
        _split.Clear();
        _splitLent.Clear();
    }

    private static void Note(Dictionary<ChunkPos, Dictionary<int, int>> ledger, Dictionary<ChunkPos, List<Stack>> lending,
        ChunkPos chunk, int item, int delta, int wear, int enchant)
    {
        if (delta < 0 && (wear > 0 || enchant != 0))
        {
            if (!lending.TryGetValue(chunk, out var lent)) lending[chunk] = lent = [];
            lent.Add(new Stack(item, 1, wear, enchant));
        }
        else if (delta > 0 && lending.TryGetValue(chunk, out var back))
        {
            var found = back.FindIndex(s => s.Item == item && s.Wear == wear && s.Enchant == enchant);
            if (found >= 0) back.RemoveAt(found);
        }
        if (!ledger.TryGetValue(chunk, out var entry)) ledger[chunk] = entry = [];
        entry[item] = entry.GetValueOrDefault(item) + delta;
        if (entry[item] == 0) entry.Remove(item);
        if (entry.Count > 0) return;
        ledger.Remove(chunk);
        lending.Remove(chunk);
    }

    /// <summary>Le chunk est désormais commun aux deux copies : rien à annuler.</summary>
    public void Share(ChunkPos chunk)
    {
        Ledger.Remove(chunk);
        Lent.Remove(chunk);
    }

    /// <summary>La version d'un autre remplace la nôtre : on annule nos effets sur l'inventaire.</summary>
    public void Revert(ChunkPos chunk) => Undo(Ledger, Lent, chunk);

    /// <summary>L'autre partie l'emporte sur ce chunk : on annule ce qu'on y a fait pendant la séparation.</summary>
    public void Overrule(ChunkPos chunk) => Undo(_split, _splitLent, chunk);

    private void Undo(Dictionary<ChunkPos, Dictionary<int, int>> ledger, Dictionary<ChunkPos, List<Stack>> lending, ChunkPos chunk)
    {
        if (!ledger.Remove(chunk, out var entry)) return;
        lending.Remove(chunk, out var lent);
        foreach (var (item, delta) in entry)
        {
            if (delta > 0)
            {
                var missing = delta - Remove(item, delta);
                if (missing > 0) Debt[item] = Debt.GetValueOrDefault(item) + missing;
            }
            else
            {
                // D'abord les outils usés, avec leur usure ; le reste revient neuf.
                var worn = lent?.Where(s => s.Item == item).Take(-delta).ToList() ?? [];
                foreach (var stack in worn)
                    Keep(item, Add(item, 1, stack.Wear, stack.Enchant), stack.Wear, stack.Enchant);
                var rest = -delta - worn.Count;
                Keep(item, Add(item, rest));
            }
        }
    }

    public BagState Save() => new(
        [.. Slots.Select((s, i) => (s, i)).Where(x => x.s is not null).Select(x => new SlotState(x.i, x.s!.Item, x.s.Count, x.s.Wear, x.s.Enchant))],
        new(Debt), new(Overflow),
        [.. Ledger.Select(l => new LedgerState(l.Key.X, l.Key.Z, new(l.Value),
            Lent.TryGetValue(l.Key, out var lent) ? [.. lent.Select(State)] : null))],
        [.. Discovered],
        [.. Waiting.Select(State)],
        [.. Helped.Select(p => (int)p)], Renown, [.. Cities]);

    private static SlotState State(Stack s) => new(0, s.Item, 1, s.Wear, s.Enchant);

    /// <summary>Une pile relue : ce qui est impossible est ramené dans les limites.</summary>
    private static Stack Read(SlotState s, int count)
    {
        var enchant = Enchants.Clamp(s.Item, s.Enchant);
        return new(s.Item, count, Durability.Clamp(s.Item, s.Wear, enchant), enchant);
    }

    public void Load(BagState? state)
    {
        if (state is null) return;
        foreach (var s in state.Slots)
            if ((uint)s.Index < Size && Items.IsKnown(s.Item) && s.Count > 0)
                Slots[s.Index] = Read(s, Math.Min(s.Count, Items.Get(s.Item).MaxStack));
        foreach (var (item, count) in state.Debt) Debt[item] = count;
        foreach (var (item, count) in state.Overflow) Overflow[item] = count;
        foreach (var l in state.Ledger)
        {
            var chunk = new ChunkPos(l.X, l.Z);
            Ledger[chunk] = new(l.Items);
            if (l.Worn is { } worn)
                Lent[chunk] = [.. worn.Where(s => Items.IsKnown(s.Item)).Select(s => Read(s, 1))];
        }
        foreach (var s in state.Waiting ?? [])
            if (Items.IsKnown(s.Item))
            {
                var stack = Read(s, 1);
                Keep(stack.Item, 1, stack.Wear, stack.Enchant);
            }
        Discovered.UnionWith(state.Discovered);
        Renown = Math.Clamp(state.Renown, 0, 999);
        Cities.UnionWith((state.Cities ?? []).Take(1000));
        Helped.UnionWith((state.Helped ?? []).Select(p => (People)p).Where(Enum.IsDefined));
        Reclaim();
    }
}

public sealed record SlotState(int Index, int Item, int Count, int Wear = 0, int Enchant = 0);

public sealed record LedgerState(int X, int Z, Dictionary<int, int> Items, List<SlotState>? Worn = null);

public sealed record BagState(
    List<SlotState> Slots, Dictionary<int, int> Debt, Dictionary<int, int> Overflow,
    List<LedgerState> Ledger, List<int> Discovered, List<SlotState>? Waiting = null, List<int>? Helped = null, int Renown = 0, List<int>? Cities = null);
