namespace Lumera.Core;

public sealed record Stack(int Item, int Count);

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
    public HashSet<int> Discovered { get; } = [];

    public int Count(int item) => Slots.Where(s => s?.Item == item).Sum(s => s!.Count);

    /// <summary>Ajoute des objets ; renvoie ce qui n'a pas trouvé de place.</summary>
    public int Add(int item, int count)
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
            if (pass == 0 ? slot?.Item != item : slot is not null) continue;
            var put = Math.Min(count, max - (slot?.Count ?? 0));
            if (put <= 0) continue;
            Slots[i] = new Stack(item, (slot?.Count ?? 0) + put);
            count -= put;
        }
        return count;
    }

    /// <summary>Met de côté ce qui n'a pas de place : rien ne se perd.</summary>
    public void Keep(int item, int count)
    {
        if (Items.IsKnown(item) && count > 0) Overflow[item] = Overflow.GetValueOrDefault(item) + count;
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
        return moved;
    }

    /// <summary>Retire jusqu'à ce nombre d'objets ; renvoie combien ont été retirés.</summary>
    public int Remove(int item, int count)
    {
        var left = count;
        for (var i = Size - 1; i >= 0 && left > 0; i--)
        {
            if (Slots[i] is not { } slot || slot.Item != item) continue;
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
        var room = Items.Get(moved.Item).MaxStack - (there?.Count ?? 0);
        var put = Math.Min(Math.Min(count, moved.Count), room);
        if (put <= 0) return;
        Slots[to] = new Stack(moved.Item, (there?.Count ?? 0) + put);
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

    /// <summary>Note un changement fait hors connexion : +1 récolté, -1 posé.</summary>
    public void Note(ChunkPos chunk, int item, int delta)
    {
        if (!Ledger.TryGetValue(chunk, out var entry)) Ledger[chunk] = entry = [];
        entry[item] = entry.GetValueOrDefault(item) + delta;
        if (entry[item] == 0) entry.Remove(item);
        if (entry.Count == 0) Ledger.Remove(chunk);
    }

    /// <summary>Le chunk est désormais commun aux deux copies : rien à annuler.</summary>
    public void Share(ChunkPos chunk) => Ledger.Remove(chunk);

    /// <summary>La version d'un autre remplace la nôtre : on annule nos effets sur l'inventaire.</summary>
    public void Revert(ChunkPos chunk)
    {
        if (!Ledger.Remove(chunk, out var entry)) return;
        foreach (var (item, delta) in entry)
        {
            if (delta > 0)
            {
                var missing = delta - Remove(item, delta);
                if (missing > 0) Debt[item] = Debt.GetValueOrDefault(item) + missing;
            }
            else
            {
                var lost = Add(item, -delta);
                Keep(item, lost);
            }
        }
    }

    public BagState Save() => new(
        [.. Slots.Select((s, i) => (s, i)).Where(x => x.s is not null).Select(x => new SlotState(x.i, x.s!.Item, x.s.Count))],
        new(Debt), new(Overflow),
        [.. Ledger.Select(l => new LedgerState(l.Key.X, l.Key.Z, new(l.Value)))],
        [.. Discovered]);

    public void Load(BagState? state)
    {
        if (state is null) return;
        foreach (var s in state.Slots)
            if ((uint)s.Index < Size && Items.IsKnown(s.Item) && s.Count > 0)
                Slots[s.Index] = new Stack(s.Item, Math.Min(s.Count, Items.Get(s.Item).MaxStack));
        foreach (var (item, count) in state.Debt) Debt[item] = count;
        foreach (var (item, count) in state.Overflow) Overflow[item] = count;
        foreach (var l in state.Ledger) Ledger[new ChunkPos(l.X, l.Z)] = new(l.Items);
        Discovered.UnionWith(state.Discovered);
        Reclaim();
    }
}

public sealed record SlotState(int Index, int Item, int Count);

public sealed record LedgerState(int X, int Z, Dictionary<int, int> Items);

public sealed record BagState(
    List<SlotState> Slots, Dictionary<int, int> Debt, Dictionary<int, int> Overflow,
    List<LedgerState> Ledger, List<int> Discovered);
