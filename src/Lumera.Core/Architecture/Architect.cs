namespace Lumera.Core;

/// <summary>
/// La planche à dessin d'un bâtisseur : on dessine un bâtiment une fois, façade au sud (z positif),
/// puis on le pose dans n'importe quelle direction. Les blocs orientés tournent avec lui.
/// Directions : 0 nord, 1 est, 2 sud, 3 ouest.
/// </summary>
internal sealed class Architect(Action<int, int, int, Block> set, int family, int x, int y, int z, int front = 2)
{
    private readonly int _turn = (front - 2 + 4) & 3;

    public const int N = 0, E = 1, S = 2, W = 3;

    /// <summary>Le même chantier ailleurs ou dans une autre matière.</summary>
    public Architect At(int dx, int dy, int dz, int? otherFamily = null, int? otherFront = null)
    {
        var (wx, wz) = Rotate(dx, dz);
        return new Architect(set, otherFamily ?? family, x + wx, y + dy, z + wz, otherFront ?? ((_turn + 2) & 3));
    }

    private (int X, int Z) Rotate(int dx, int dz)
    {
        for (var i = 0; i < _turn; i++) (dx, dz) = (-dz, dx);
        return (dx, dz);
    }

    public void Raw(int dx, int dy, int dz, Block block)
    {
        var (wx, wz) = Rotate(dx, dz);
        set(x + wx, y + dy, z + wz, block);
    }

    public void Air(int dx, int dy, int dz) => Raw(dx, dy, dz, Block.Air);

    /// <summary>Pose un modèle du catalogue ; <paramref name="way"/> est son orientation dans le dessin.</summary>
    public void Put(int dx, int dy, int dz, string piece, int way = 0) => Raw(dx, dy, dz, Of(piece, way));

    public Block Of(string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + facings switch
        {
            // Dalles et trappes : 0 en bas, 1 en haut. Poutres et portillons : ils tournent.
            2 => piece.StartsWith("Dalle") || piece == "Trappe" ? way & 1 : (way + _turn) & 1,
            4 => (way + _turn) & 3,
            // Escaliers : le côté de la marche haute, plus 4 pour un escalier renversé.
            8 => ((way + _turn) & 3) | (way & 4),
            _ => 0,
        });
    }

    public void Fill(int x0, int y0, int z0, int x1, int y1, int z1, string piece, int way = 0)
    {
        for (var dy = y0; dy <= y1; dy++)
        for (var dz = z0; dz <= z1; dz++)
        for (var dx = x0; dx <= x1; dx++)
            Put(dx, dy, dz, piece, way);
    }

    public void Clear(int x0, int y0, int z0, int x1, int y1, int z1)
    {
        for (var dy = y0; dy <= y1; dy++)
        for (var dz = z0; dz <= z1; dz++)
        for (var dx = x0; dx <= x1; dx++)
            Air(dx, dy, dz);
    }

    /// <summary>Les quatre côtés d'un carré de demi-largeur <paramref name="r"/>, avec la direction vers l'extérieur.</summary>
    public static IEnumerable<(int X, int Z, int Out, int Along)> Ring(int r)
    {
        for (var i = -r; i <= r; i++)
        {
            yield return (i, -r, N, i);
            yield return (i, r, S, i);
        }
        for (var i = -r + 1; i <= r - 1; i++)
        {
            yield return (r, i, E, i);
            yield return (-r, i, W, i);
        }
    }

    public static int Opposite(int way) => (way + 2) & 3;

    /// <summary>
    /// Un toit à quatre pans en tuiles, qui déborde et se relève aux angles.
    /// <paramref name="r"/> est la demi-largeur du bâtiment ; renvoie la hauteur du faîte.
    /// </summary>
    public int HipRoof(int dy, int r, string stair = "Escalier (tuiles)", string slab = "Dalle (tuiles)", string block = "Tuiles", string ridge = "Dalle (planches)")
    {
        // L'avant-toit : une fine avancée sous la première rangée, les angles retroussés.
        foreach (var (rx, rz, _, _) in Ring(r + 2))
        {
            var corner = Math.Abs(rx) == r + 2 && Math.Abs(rz) == r + 2;
            Put(rx, dy, rz, slab, corner ? 0 : 1);
            if (corner) Put(rx, dy + 1, rz, slab);
        }
        var height = dy;
        for (var k = r + 1; k >= 1; k--, height++)
        {
            foreach (var (rx, rz, outward, along) in Ring(k))
            {
                if (Math.Abs(along) == k)
                {
                    // L'arêtier : un fin liseré de bois sur l'angle du toit.
                    Put(rx, height, rz, block);
                    Put(rx, height + 1, rz, ridge);
                }
                else Put(rx, height, rz, stair, Opposite(outward));
            }
        }
        Put(0, height - 1, 0, block);
        Put(0, height, 0, block);
        return height;
    }

    /// <summary>
    /// Un toit à deux pans dont les pignons sont au nord et au sud. <paramref name="hw"/> et <paramref name="hl"/>
    /// sont les demi-dimensions des murs ; les pignons sont bouchés et percés d'un jour.
    /// </summary>
    public void GableRoof(int dy, int hw, int hl, string gable, string window = "Vitre en vitrail",
        string stair = "Escalier (tuiles)", string slab = "Dalle (tuiles)", string block = "Tuiles")
    {
        for (var dz = -hl - 1; dz <= hl + 1; dz++)
        {
            var end = Math.Abs(dz) == hl + 1;
            // L'égout du toit, qui avance de part et d'autre.
            Put(-hw - 2, dy, dz, slab, 1);
            Put(hw + 2, dy, dz, slab, 1);
            for (var k = 0; k <= hw; k++)
            {
                var x = hw + 1 - k;
                Put(-x, dy + k, dz, stair, E);
                Put(x, dy + k, dz, stair, W);
                // La sous-face du débord, renversée, qui donne de l'épaisseur.
                if (end)
                {
                    Put(-x + 1, dy + k, dz, stair, W | 4);
                    Put(x - 1, dy + k, dz, stair, E | 4);
                }
            }
            Put(0, dy + hw + 1, dz, block);
            Put(0, dy + hw + 2, dz, "Dalle (planches)");
        }
        foreach (var dz in new[] { -hl, hl })
        {
            for (var k = 0; k <= hw; k++)
            for (var x = -(hw - k); x <= hw - k; x++)
                Put(x, dy + k, dz, k == hw ? "Rondin" : x == 0 ? "Rondin" : gable);
            Put(0, dy + 1, dz, window);
        }
        // Les épis du faîte, relevés aux deux bouts.
        foreach (var dz in new[] { -hl - 1, hl + 1 })
        {
            Put(0, dy + hw + 2, dz, "Tuiles");
            Put(0, dy + hw + 3, dz, "Dalle (planches)");
        }
    }
}
