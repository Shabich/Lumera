namespace Lumera.Core;

/// <summary>
/// Bâtit dans un chunk ce qui lui revient d'une cité. Toutes les coordonnées sont prises à partir de la
/// grand-place (x, z) ; y est la hauteur dans le monde. Ce qui tombe hors du chunk ne coûte presque rien.
/// </summary>
internal sealed partial class DwarfBuilder
{
    private readonly int F;
    private readonly long _seed;
    private readonly TerrainGenerator _world;
    private readonly Chunk _chunk;
    private readonly DwarfCity _city;
    private readonly int _ox, _oz;
    /// <summary>La part de la cité couverte par ce chunk.</summary>
    private readonly int _x0, _z0, _x1, _z1;
    /// <summary>La hauteur de la voûte de chaque colonne du chunk et de sa bordure (0 : de la roche).</summary>
    private readonly int[] _vault = new int[24 * 24];

    public DwarfBuilder(TerrainGenerator world, Chunk chunk, int ox, int oz, DwarfCity city)
    {
        (_world, _chunk, _city, _ox, _oz, _seed) = (world, chunk, city, ox - city.X, oz - city.Z, world.Seed);
        F = city.Floor;
        (_x0, _z0, _x1, _z1) = (_ox, _oz, _ox + 15, _oz + 15);
        for (var j = 0; j < 24; j++)
        for (var i = 0; i < 24; i++)
            _vault[j * 24 + i] = VaultAt(_x0 - 4 + i, _z0 - 4 + j);
    }

    private int Vault(int x, int z) => _vault[(z - _z0 + 4) * 24 + x - _x0 + 4];

    private uint Dice(int x, int y, int z, int salt = 0) => Noise.Hash(_seed + 520 + salt, _city.X + x, y, _city.Z + z);

    private bool Inside(int x, int z) => x >= _x0 && x <= _x1 && z >= _z0 && z <= _z1;
    private bool Touches(int x0, int z0, int x1, int z1) => x1 >= _x0 && x0 <= _x1 && z1 >= _z0 && z0 <= _z1;

    private void Set(int x, int y, int z, Block b)
    {
        if (Inside(x, z)) _chunk.Set(x - _x0, y, z - _z0, b);
    }

    private Block Get(int x, int y, int z) => Inside(x, z) ? _chunk.Get(x - _x0, y, z - _z0) : Block.Air;

    private void Air(int x, int y, int z) => Set(x, y, z, Block.Air);

    private void Fill(int x0, int y0, int z0, int x1, int y1, int z1, Block b)
    {
        for (var z = Math.Max(z0, _z0); z <= Math.Min(z1, _z1); z++)
        for (var x = Math.Max(x0, _x0); x <= Math.Min(x1, _x1); x++)
        for (var y = y0; y <= y1; y++)
            _chunk.Set(x - _x0, y, z - _z0, b);
    }

    private IEnumerable<(int X, int Z)> Columns(int x0, int z0, int x1, int z1)
    {
        for (var z = Math.Max(z0, _z0); z <= Math.Min(z1, _z1); z++)
        for (var x = Math.Max(x0, _x0); x <= Math.Min(x1, _x1); x++)
            yield return (x, z);
    }

    /// <summary>Un bâtisseur du catalogue, dans les mêmes coordonnées.</summary>
    private Architect Kind(int family) => new((x, y, z, b) => Set(x - _city.X, y, z - _city.Z, b), family, _city.X, 0, _city.Z);

    // ----- La roche creusée -----

    /// <summary>La hauteur de la voûte au-dessus du sol, là où s'ouvre une caverne ; 0 dans la roche.</summary>
    private int VaultAt(int x, int z)
    {
        var rough = Noise.Value2(_seed + 511, _city.X + x, _city.Z + z, 9) / 65536.0 - 0.5;
        double Dome(int cx, int cz, double radius, double wall, double high)
        {
            var d = Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) + rough * 4;
            return d >= radius ? 0 : wall + high * Math.Sqrt(1 - d * d / (radius * radius)) + rough * 3;
        }
        var vault = Math.Max(Dome(0, 0, 40.5, 10, 37), Dome(-68, 0, 28.5, 8, 17));
        // L'avenue des Ancêtres et ses quatre niches.
        if (Math.Abs(x) <= 14 && z is >= 36 and <= 92) vault = Math.Max(vault, 42 - x * x / 14.0 + rough * 3);
        if (Math.Abs(x) is > 14 and <= 28 && (Math.Abs(z - 50) <= 8 || Math.Abs(z - 74) <= 8)) vault = Math.Max(vault, 41);
        // La grande salle, à plafond plat.
        if (Math.Abs(x) <= 23 && z is >= -104 and <= -46) vault = Math.Max(vault, 30);
        // Les quartiers : une longue voûte en berceau.
        if (x is >= 46 and <= 96 && Math.Abs(z) <= 30) vault = Math.Max(vault, 27 - z * z / 110.0 + rough * 2);
        // La salle du gouffre.
        if (x is >= -93 and <= -43 && z is >= 58 and <= 90) vault = Math.Max(vault, 17 + rough * 6);
        if (_city.Deep) vault = Math.Max(vault, DeepVault(x, z, rough));
        return (int)vault;
    }

    private void Seal(int x, int z, int y0, int y1)
    {
        for (var y = y0; y <= y1; y++)
            if (Get(x, y, z) is var b && !Blocks.IsOpaque(b)) Set(x, y, z, Block.Ardoise);
    }

    private void Caverns()
    {
        foreach (var (x, z) in Columns(_x0, _z0, _x1, _z1))
        {
            var high = Vault(x, z);
            if (high == 0)
            {
                // Autour des salles, la roche est pleine : ni eau, ni lave, ni grotte n'y entre.
                var near = Math.Max(Math.Max(Vault(x - 3, z), Vault(x + 3, z)), Math.Max(Vault(x, z - 3), Vault(x, z + 3)));
                if (near > 0) Seal(x, z, F - 3, F + near + 3);
                continue;
            }
            Seal(x, z, F - 4, F - 1);
            Seal(x, z, F + high + 1, F + high + 3);
            Set(x, F, z, Block.DallageMartele);
            for (var y = F + 1; y <= F + high; y++) Air(x, y, z);
            // Aux voûtes, des cristaux sertis et des filons qui brillent.
            var r = Dice(x, 1, z);
            if (r % 97 == 0) Set(x, F + high + 1, z, Block.CristalLampe);
            else if (r % 31 == 0) Set(x, F + high + 1, z, Block.FilonOr);
        }
    }

    /// <summary>La roche des parois : des veines de minerai y affleurent.</summary>
    private void Veins(int x, int y, int z)
    {
        var r = Dice(x, y, z, 1);
        if (r % 19 != 0) return;
        if (Get(x, y, z) is Block.Pierre or Block.Ardoise or Block.Basalte or Block.Calcaire)
            Set(x, y, z, ((r >> 8) % 9) switch { < 4 => Block.Houille, < 6 => Block.FilonCuivre, 6 => Block.FilonOr, 7 => Block.Lunargent, _ => Block.Cristal });
    }

    // ----- Les galeries -----

    /// <summary>Les cases des galeries, à la hauteur où l'on marche.</summary>
    private IEnumerable<(int X, int Y, int Z, int Step, bool Along)> Galleries()
    {
        foreach (var (_, corners) in DwarfPlan.Lines)
        {
            var cells = DwarfPlan.Trace(corners, F);
            for (var i = 0; i < cells.Count; i++)
                yield return (cells[i].X, cells[i].Y, cells[i].Z, i, cells[(i + 1) % cells.Count].X != cells[i].X);
        }
        foreach (var (ax, az, bx, bz) in DwarfPlan.Links)
        {
            var length = Math.Max(Math.Abs(bx - ax), Math.Abs(bz - az));
            for (var k = 0; k <= length; k++)
                yield return (ax + Math.Sign(bx - ax) * k, F + 1, az + Math.Sign(bz - az) * k, k, bx != ax);
        }
    }

    private void Mines()
    {
        var cells = Galleries().Where(c => Touches(c.X - 3, c.Z - 3, c.X + 3, c.Z + 3)).ToList();
        foreach (var c in cells)
            foreach (var (x, z) in Columns(c.X - 2, c.Z - 2, c.X + 2, c.Z + 2))
            {
                if (Vault(x, z) > 0) continue;
                Seal(x, z, c.Y - 4, c.Y - 2);
                Set(x, c.Y - 1, z, Dice(x, c.Y, z, 2) % 4 == 0 ? Block.DallageMartele : Block.Ardoise);
                Seal(x, z, c.Y + 5, c.Y + 7);
            }
        // Toutes les parois d'abord : bouchées après coup, elles refermeraient la galerie déjà creusée.
        foreach (var c in cells)
            foreach (var (x, z) in Columns(c.X - 3, c.Z - 3, c.X + 3, c.Z + 3))
                if (Vault(x, z) == 0 && (Math.Abs(x - c.X) == 3 || Math.Abs(z - c.Z) == 3))
                    for (var y = c.Y; y <= c.Y + 3; y++)
                    {
                        Seal(x, z, y, y);
                        Veins(x, y, z);
                    }
        foreach (var c in cells)
            foreach (var (x, z) in Columns(c.X - 2, c.Z - 2, c.X + 2, c.Z + 2))
                if (Vault(x, z) == 0)
                    for (var y = c.Y; y <= c.Y + 4; y++) Air(x, y, z);
        // Les étais : deux montants, une poutre, une lanterne pendue d'un côté puis de l'autre.
        foreach (var c in Galleries())
        {
            if (c.Step % 6 != 3 || !Touches(c.X - 2, c.Z - 2, c.X + 2, c.Z + 2) || Vault(Math.Clamp(c.X, _x0 - 4, _x1 + 4), Math.Clamp(c.Z, _z0 - 4, _z1 + 4)) > 0) continue;
            int sx = c.Along ? 0 : 1, sz = c.Along ? 1 : 0;
            foreach (var side in (int[])[-2, 2])
                for (var y = c.Y; y <= c.Y + 2; y++) Set(c.X + sx * side, y, c.Z + sz * side, Block.EtaiMine);
            for (var k = -2; k <= 2; k++) Set(c.X + sx * k, c.Y + 3, c.Z + sz * k, c.Along ? Block.ChapeauEtai : Block.ChapeauEtaiEO);
            var lamp = c.Step % 12 == 3 ? 1 : -1;
            Set(c.X + sx * lamp, c.Y + 2, c.Z + sz * lamp, Block.LanterneMineSuspendue);
        }
    }

    /// <summary>Les tailles : un boyau court, et au bout la veine qu'on attaque.</summary>
    private void Faces()
    {
        foreach (var f in DwarfPlan.Faces)
        {
            if (!Touches(f.X - 9, f.Z - 9, f.X + 9, f.Z + 9)) continue;
            var y = F + f.Up;
            int px = f.Dz == 0 ? 0 : 1, pz = f.Dz == 0 ? 1 : 0;
            (int, int) At(int along, int side) => (f.X + f.Dx * along + px * side, f.Z + f.Dz * along + pz * side);
            for (var k = 3; k <= DwarfPlan.FaceReach + 2; k++)
            for (var side = -3; side <= 3; side++)
            {
                var (x, z) = At(k, side);
                if (!Inside(x, z)) continue;
                Seal(x, z, y - 3, y + 6);
                if (k < DwarfPlan.FaceReach && Math.Abs(side) <= 2)
                {
                    Set(x, y - 1, z, Block.Ardoise);
                    for (var h = 0; h <= 3; h++) Air(x, y + h, z);
                }
                else
                    for (var h = 0; h <= 3; h++)
                        // La case que le mineur attaque est toujours du minerai.
                        if (k == DwarfPlan.FaceReach && side == 0 && h == 1) Set(x, y + h, z, f.Ore);
                        else if (Math.Abs(side) <= 2 && k <= DwarfPlan.FaceReach + 1 && Dice(x, y + h, z, 3) % 4 != 0) Set(x, y + h, z, f.Ore);
                        else Veins(x, y + h, z);
            }
            var (lx, lz) = At(DwarfPlan.FaceReach - 1, 2);
            Set(lx, y, lz, Block.LanterneMine);
            var (tx, tz) = At(DwarfPlan.FaceReach - 2, -2);
            Set(tx, y, tz, Block.TasMinerai);
            var (cx, cz) = At(3, 2);
            Kind(8).Put(cx, y, cz, "Caisse");
        }
    }

    // ----- Les voies, posées en dernier : rien ne doit les encombrer. -----

    private void Tracks()
    {
        foreach (var (_, corners) in DwarfPlan.Lines)
            foreach (var (x, y, z, block) in DwarfPlan.Laid(corners, F))
            {
                if (!Inside(x, z)) continue;
                if (!Blocks.IsOpaque(Get(x, y - 1, z))) Set(x, y - 1, z, Block.Planches);
                Set(x, y, z, block);
                Air(x, y + 1, z);
                Air(x, y + 2, z);
            }
    }

    public void Build()
    {
        Caverns();
        Mines();
        Faces();
        Chasm();
        Market();
        Avenue();
        Hall();
        Forge();
        Homes();
        if (_city.Deep)
        {
            Quarters();
            // Après les murs des salles : un boyau doit les traverser.
            Burrows();
        }
        else
        {
            Stairs();
            Gate();
        }
        Tracks();
    }
}
