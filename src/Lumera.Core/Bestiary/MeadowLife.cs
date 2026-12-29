namespace Lumera.Core;

/// <summary>Où vivent les bêtes des prés, des forêts et de la jungle.</summary>
public sealed partial class Wildlife
{
    /// <summary>Elles détalent devant qui leur court après.</summary>
    private static bool IsShy(Species s) => s is Species.LievrePissenlit or Species.CerfCerisier or Species.EcureuilPlaneur;

    /// <summary>Une rencontre dans l'herbe ou la mousse : une petite bande, ou une grande bête solitaire.</summary>
    private bool SpawnMeadow(World world, Presence near)
    {
        var angle = random.NextDouble() * Math.Tau;
        var distance = 18 + random.NextDouble() * 24;
        double cx = near.X + Math.Cos(angle) * distance, cz = near.Z + Math.Sin(angle) * distance;
        ReadOnlySpan<Species> natives =
            [Species.Mousseron, Species.RenardBraise, Species.HibouEcorce, Species.LievrePissenlit, Species.OursRuche, Species.CerfCerisier, Species.EcureuilPlaneur, Species.PapillonVitrail];
        ReadOnlySpan<Species> jungle =
            [Species.PanthereLiane, Species.ParesseuxJardin, Species.GrenouilleCloche, Species.ToucanLanterne, Species.SerpentPlumes, Species.GorilleMousse, Species.PapillonVitrail];
        var deep = world.Generator.IsJungle((int)Math.Floor(cx), (int)Math.Floor(cz));
        var species = deep ? jungle[random.Next(jungle.Length)] : natives[random.Next(natives.Length)];
        var alone = species is Species.OursRuche or Species.CerfCerisier or Species.HibouEcorce or
            Species.PanthereLiane or Species.ParesseuxJardin or Species.SerpentPlumes or Species.GorilleMousse;
        if (alone && _creatures.Any(c => c.Species == species && Distance2(c, near) < 80 * 80)) return false;
        var born = false;
        for (var i = alone ? 1 : random.Next(1, 4); i > 0; i--)
        {
            double x = cx + random.NextDouble() * 6 - 3, z = cz + random.NextDouble() * 6 - 3;
            int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z), y = world.Generator.HeightAt(bx, bz);
            if (world.Peek(new BlockPos(bx, y, bz)) is not (Block.Herbe or Block.Mousse) || !Free(world, bx, y + 1, bz)) continue;
            Add(species, x, y + 1, z);
            born = true;
        }
        return born;
    }
}
