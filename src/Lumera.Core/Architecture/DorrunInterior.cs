namespace Lumera.Core;

/// <summary>
/// L'intérieur du sanctuaire, creusé dans la montagne : le vestibule, la grande nef à deux étages,
/// ses galeries, ses chapelles, la forge, la bibliothèque des tablettes, la crypte et l'abside de l'autel.
/// Sens des formes orientées : 0 nord, 1 est, 2 sud, 3 ouest.
/// </summary>
internal sealed partial class DorrunPlan
{
    private const int North = 0, East = 1, South = 2, West = 3;

    /// <summary>Les coffres : leur place et ce qu'ils gardent.</summary>
    public static readonly (int X, int Y, int Z, (int Item, int Count)[] Loot)[] Chests =
    [
        (-30, -7, -30, [(Items.ReliqueDorrun, 1), ((int)Block.Lunargent, 6), ((int)Block.Cristal, 4)]),
        (-19, -7, -30, [((int)Block.AmbreBraise, 12), (Items.Croc, 4)]),
        (-33, 1, -30, [((int)Block.Cristal, 3), ((int)Block.Lanterne, 4)]),
        (32, 1, -30, [((int)Block.Lunargent, 8), ((int)Block.AmbreBraise, 6)]),
    ];

    private void Interior()
    {
        Vestibule();
        Nave();
        Galleries();
        Chapels();
        Apse();
        Library();
        Crypt();
        Forge();
    }

    // ----- Outils -----

    /// <summary>Une salle : des murs appareillés d'une case d'épaisseur, un plafond, un vide.</summary>
    private void Room(int x0, int x1, int z0, int z1, int height)
    {
        for (var z = z0 - 1; z <= z1 + 1; z++)
        for (var x = x0 - 1; x <= x1 + 1; x++)
        {
            var inside = x >= x0 && x <= x1 && z >= z0 && z <= z1;
            for (var y = 0; y <= height + 1; y++)
            {
                if (inside && y >= 1 && y <= height) Set(x, y, z, Block.Air);
                // On ne rebouche pas une salle voisine déjà creusée.
                else if (!IsOpen(x, y, z)) Set(x, y, z, y == 0 ? K(Brume, "Grandes dalles") : y == height + 1 ? Ceiling(x, z) : Masonry(x, y, z));
            }
            Cover(x, z, height + 1);
        }
    }

    private bool IsOpen(int x, int y, int z) => Inside(x, y, z) && _cells[Index(x, y, z)] == (ushort)Block.Air;

    private static Block Ceiling(int x, int z) =>
        (x + 64) % 4 == 0 || (z + 80) % 4 == 0 ? K(Canyon, "Grandes dalles") : K(Brume, "Briques");

    /// <summary>Le mur courant : soubassement, bandeau de cuivre, briques et filons qui affleurent.</summary>
    private static Block Masonry(int x, int y, int z)
    {
        if (y is 1 or 2) return K(Vallees, "Grandes dalles");
        if (y == 3 || y == 9) return K(Canyon, "Frise");
        var r = Roll(x, y, z, 14);
        if (r < 3) return K(Vallees, "Briques fissurées");
        if (y > 14) return r < 8 ? K(Brume, "Briques fissurées") : K(Brume, "Briques");
        return K(Vallees, "Briques");
    }

    /// <summary>Creuse sans toucher aux murs : pour les portes.</summary>
    private void Open(int x0, int x1, int y0, int y1, int z0, int z1) => Box(x0, x1, y0, y1, z0, z1, Block.Air);

    /// <summary>Un escalier dont la marche haute est du côté <paramref name="high"/>.</summary>
    private static Block Stairs(int family, string matter, int high, bool upside = false) =>
        K(family, $"Escalier ({matter})", high + (upside ? 4 : 0));

    /// <summary>Une porte en plein cintre, bordée d'une archivolte, dans un mur qui court d'ouest en est.</summary>
    private void DoorZ(int cx, int half, int z0, int z1, int top)
    {
        for (var z = z0; z <= z1; z++)
        for (var x = cx - half - 1; x <= cx + half + 1; x++)
        {
            var a = Math.Abs(x - cx);
            var rise = top - (a * a * 3 + half * half / 2) / (half * half);
            for (var y = 1; y <= top + 1; y++)
                if (a <= half && y <= rise) Set(x, y, z, Block.Air);
                else if (a <= half + 1 && y <= rise + 2 && !IsOpen(x, y, z))
                    Set(x, y, z, a == half + 1 && y % 4 == 0 ? K(Canyon, "Pierre gravée") : K(Canyon, "Frise"));
            Set(x, 0, z, K(Canyon, "Grandes dalles"));
            Cover(x, z, top + 2);
        }
    }

    /// <summary>La même dans un mur qui court du nord au sud.</summary>
    private void DoorX(int cz, int half, int x0, int x1, int top)
    {
        for (var x = x0; x <= x1; x++)
        for (var z = cz - half - 1; z <= cz + half + 1; z++)
        {
            var a = Math.Abs(z - cz);
            var rise = top - (a * a * 2) / (half * half + 1);
            for (var y = 1; y <= top + 1; y++)
                if (a <= half && y <= rise) Set(x, y, z, Block.Air);
                else if (a <= half + 1 && y <= rise + 1 && !IsOpen(x, y, z)) Set(x, y, z, K(Canyon, "Frise"));
            Set(x, 0, z, K(Canyon, "Grandes dalles"));
            Cover(x, z, top + 2);
        }
    }

    /// <summary>Un bas-relief le long d'un mur : pilastres, panneaux sculptés, écritures et appliques.</summary>
    private void Reliefs(int from, int to, int fixedAt, int wall, int top)
    {
        var alongX = wall is North or South;
        for (var i = from; i <= to; i++)
        {
            var (x, z) = alongX ? (i, fixedAt) : (fixedAt, i);
            var (bx, bz) = wall switch { North => (x, z - 1), South => (x, z + 1), East => (x + 1, z), _ => (x - 1, z) };
            // Rien devant une porte.
            if (IsOpen(bx, 1, bz)) continue;
            var k = (i + 200) % 5;
            if (k == 0)
            {
                Set(x, 1, z, K(Vallees, "Socle de colonne"));
                for (var y = 2; y < top; y++) Set(x, y, z, K(Vallees, "Colonne cannelée"));
                Set(x, top, z, K(Canyon, "Chapiteau"));
                continue;
            }
            for (var y = 4; y <= Math.Min(top - 1, 7); y++)
                Set(x, y, z, K(Canyon, "Panneau sculpté", wall));
            // Les scènes de la mine, incrustées dans le mur lui-même.
            for (var y = 4; y <= Math.Min(top - 1, 7); y++)
                Set(bx, y, bz, (k + y) % 4 == 0 ? Block.AmbreBraise : (k + y) % 2 == 0 ? K(Canyon, "Pierre gravée") : K(Fonds, "Pierre ciselée"));
            Set(x, top, z, K(Vallees, "Corniche", wall));
            if (k == 2 && top > 8) Set(x, 8, z, K(Canyon, "Applique", wall));
        }
    }

    /// <summary>Une chaîne qui descend de la voûte, et sa lanterne.</summary>
    private void Lantern(int x, int ceiling, int z, int y)
    {
        for (var k = y + 1; k < ceiling; k++) Set(x, k, z, K(Fonds, "Colonnette"));
        Set(x, y, z, K(Canyon, "Lanterne suspendue"));
    }

    private void Brazier(int x, int y, int z)
    {
        Set(x, y, z, K(Vallees, "Socle de colonne"));
        Set(x, y + 1, z, K(Canyon, "Brasero"));
    }

    private void OfferingTable(int x, int y, int z)
    {
        Set(x, y, z, K(Vallees, "Table"));
        Set(x, y + 1, z, K(Canyon, "Bougies"));
        Set(x - 1, y, z, K(Canyon, "Urne"));
        Set(x + 1, y, z, K(Fonds, "Urne"));
    }

    /// <summary>Un grand Orune de pierre, debout sur son socle, le pic à la main.</summary>
    private void OruneStatue(int x, int z, int front, int side)
    {
        var (fx, fz) = front switch { South => (0, 1), North => (0, -1), East => (1, 0), _ => (-1, 0) };
        var (rx, rz) = (-fz, fx);
        void P(int across, int y, int ahead, Block b) => Set(x + rx * across + fx * ahead, y, z + rz * across + fz * ahead, b);
        for (var a = -2; a <= 2; a++)
        for (var d = -1; d <= 1; d++)
        {
            P(a, 1, d, K(Canyon, "Grandes dalles"));
            P(a, 2, d, Math.Abs(a) == 2 || Math.Abs(d) == 1 ? K(Canyon, "Frise") : K(Vallees, "Briques"));
        }
        foreach (var a in (int[])[-1, 1])
        {
            P(a, 3, 0, K(Fonds, "Pierre polie"));
            P(a, 3, 1, Stairs(Fonds, "pierre polie", (front + 2) & 3));
            P(a, 4, 0, K(Brume, "Pierre polie"));
        }
        for (var y = 5; y <= 7; y++)
        for (var a = -1; a <= 1; a++)
        {
            P(a, y, 0, y == 5 ? K(Canyon, "Frise") : K(Brume, "Briques"));
            P(a, y, -1, K(Brume, "Grandes dalles"));
        }
        for (var a = -1; a <= 1; a++)
        for (var y = 8; y <= 9; y++)
            P(a, y, -1, y == 9 ? K(Canyon, "Pierre polie") : K(Vallees, "Pierre polie"));
        foreach (var a in (int[])[-2, 2])
        {
            P(a, 7, 0, K(Vallees, "Pierre polie"));
            P(a, 6, 0, K(Brume, "Pierre polie"));
            P(a, 5, 1, K(Vallees, "Pierre polie"));
        }
        // La tête, la barbe claire et le casque à lanterne.
        for (var a = -1; a <= 1; a++)
        {
            P(a, 8, 0, K(Vallees, "Pierre polie"));
            P(a, 7, 1, K(Ciel, "Pierre polie"));
            P(a, 9, 0, K(Canyon, "Pierre polie"));
        }
        P(0, 6, 1, K(Ciel, "Pierre polie"));
        P(0, 8, 1, K(Vallees, "Dalle (pierre polie)"));
        P(0, 10, 0, K(Canyon, "Grappe de cristaux"));
        // Le pic.
        for (var y = 3; y <= 9; y++) P(side * 3, y, 1, K(Fonds, "Colonnette"));
        for (var a = 2; a <= 4; a++) P(side * a, 10, 1, K(Fonds, "Pierre polie"));
        P(side * 5, 9, 1, K(Fonds, "Pierre polie"));
        P(side * 1, 9, 1, K(Fonds, "Dalle (pierre polie)", 1));
    }

    // ----- Le vestibule -----

    private void Vestibule()
    {
        Room(-13, 13, -30, -20, 14);
        // La porte d'entrée, depuis le passage sous la robe.
        DoorZ(0, 4, -19, -19, 13);
        for (var z = -30; z <= -20; z++)
        for (var x = -13; x <= 13; x++)
        {
            var a = Math.Abs(x);
            var d = a + Math.Abs(z + 25);
            Set(x, 0, z, a <= 2 ? (x == 0 && z % 4 == 0 ? Block.Glyphe : K(Canyon, "Carrelage"))
                : a == 3 ? K(Canyon, "Frise")
                : d is 9 or 10 ? K(Canyon, "Mosaïque") : d < 9 ? K(Vallees, "Mosaïque")
                : x is -13 or 13 || z is -30 or -20 ? K(Canyon, "Briques")
                : (x + z + 100) % 2 == 0 ? K(Vallees, "Carrelage") : K(Brume, "Grandes dalles"));
        }
        Reliefs(-12, -6, -20, South, 11);
        Reliefs(6, 12, -20, South, 11);
        // Quatre colonnes et les poutres du plafond.
        foreach (var x in (int[])[-7, 7])
        foreach (var z in (int[])[-22, -28])
        {
            Column(x, z, 1, 14);
            Set(x, 6, z + 1, K(Canyon, "Applique", North));
        }
        foreach (var z in (int[])[-22, -25, -28])
        for (var x = -13; x <= 13; x++)
            if (Math.Abs(x) != 7) Set(x, 14, z, K(Canyon, "Grandes dalles"));
        foreach (var x in (int[])[-4, 4])
        foreach (var z in (int[])[-22, -28])
            Lantern(x, 14, z, 9);
        foreach (var s in (int[])[-1, 1])
        {
            Brazier(s * 5, 1, -29);
            // Les gardiens de la nef.
            OruneStatue(s * 10, -28, South, -s);
        }
    }

    /// <summary>Une colonne à socle, fût cannelé et chapiteau.</summary>
    private void Column(int x, int z, int from, int to)
    {
        Set(x, from, z, K(Vallees, "Socle de colonne"));
        for (var y = from + 1; y < to; y++) Set(x, y, z, y % 6 == 0 ? K(Canyon, "Pilier") : K(Vallees, "Colonne cannelée"));
        Set(x, to, z, K(Canyon, "Chapiteau"));
    }

    // ----- La nef -----

    private static readonly int[] Bays = [-36, -42, -48, -54];

    /// <summary>La voûte de la nef : un berceau sur la travée centrale, plat sur les côtés.</summary>
    private static int Vault(int x) => Math.Abs(x) <= 9 ? 19 + (int)(8 * Math.Sqrt(Math.Max(0, 1 - Sq(x / 10.0)))) : 19;

    private void Nave()
    {
        for (var z = -59; z <= -32; z++)
        for (var x = -18; x <= 18; x++)
        {
            var inside = Math.Abs(x) <= 17 && z is >= -58 and <= -33;
            for (var y = 0; y <= Vault(x) + 2; y++)
            {
                if (inside && y >= 1 && y <= Vault(x)) Set(x, y, z, Block.Air);
                else if (!IsOpen(x, y, z)) Set(x, y, z, Masonry(x, y, z));
            }
            Cover(x, z, Vault(x) + 2);
        }
        // La grande porte entre le vestibule et la nef.
        DoorZ(0, 5, -32, -31, 13);
        NaveFloor();

        foreach (var z in Bays)
        {
            // Les nervures de la voûte, et la clef d'ambre.
            for (var x = -10; x <= 10; x++)
            {
                Set(x, Vault(x), z, K(Canyon, "Grandes dalles"));
                if (Math.Abs(x) is > 0 and < 10 && Vault(x) - Vault(Math.Abs(x) + 1) >= 1)
                    for (var y = Vault(Math.Abs(x) + 1); y < Vault(x); y++) Set(x, y, z, K(Vallees, "Grandes dalles"));
            }
            Set(0, Vault(0), z, Block.AmbreBraise);
            foreach (var s in (int[])[-1, 1])
            {
                // Le grand pilier : base, fût à deux bagues, chapiteau débordant.
                Box(Math.Min(s * 9, s * 10), Math.Max(s * 9, s * 10), 1, 1, z - 1, z, K(Canyon, "Briques"));
                Box(Math.Min(s * 9, s * 10), Math.Max(s * 9, s * 10), 2, 9, z - 1, z, (_, y, _) =>
                    y is 2 ? K(Canyon, "Frise") : y == 6 ? K(Canyon, "Pierre gravée") : K(Vallees, "Pierre polie"));
                Box(Math.Min(s * 9, s * 10), Math.Max(s * 9, s * 10), 10, 11, z - 1, z, (_, y, _) => y == 10 ? K(Canyon, "Pierre ciselée") : K(Canyon, "Frise"));
                foreach (var dz in (int[])[-2, 1]) Set(s * 9, 10, z + dz, Stairs(Canyon, "pierre polie", dz < 0 ? South : North, true));
                Set(s * 8, 10, z, Stairs(Canyon, "pierre polie", s > 0 ? East : West, true));
                Set(s * 8, 10, z - 1, Stairs(Canyon, "pierre polie", s > 0 ? East : West, true));
                Set(s * 8, 4, z, K(Canyon, "Applique", s > 0 ? East : West));
                // Le second étage : des colonnettes doubles jusqu'à la naissance de la voûte.
                Column(s * 10, z, 12, 19);
                Column(s * 10, z - 1, 12, 19);
            }
        }
        // Les arcades basses, entre les piliers.
        foreach (var s in (int[])[-1, 1])
        foreach (var (a, b) in ((int, int)[])[(-33, -35), (-38, -41), (-44, -47), (-50, -53), (-56, -58)])
        {
            for (var z = b; z <= a; z++)
            {
                Set(s * 10, 11, z, K(Canyon, "Frise"));
                var edge = Math.Min(a - z, z - b);
                if (edge == 0) Set(s * 10, 9, z, Stairs(Vallees, "briques", z == a ? South : North, true));
                if (edge <= 1) Set(s * 10, 10, z, edge == 0 ? K(Vallees, "Briques") : Stairs(Vallees, "briques", a - z < z - b ? South : North, true));
                else Set(s * 10, 10, z, K(Vallees, "Dalle (briques)", 1));
            }
        }
        // Lustres : une couronne de lanternes au-dessus de l'allée.
        foreach (var z in (int[])[-39, -51])
        {
            Lantern(0, Vault(0), z, 16);
            for (var x = -3; x <= 3; x++)
            for (var dz = -3; dz <= 3; dz++)
            {
                var d = x * x + dz * dz;
                if (d is >= 8 and <= 10) Set(x, 15, z + dz, K(Canyon, "Grandes dalles"));
            }
            for (var k = -3; k <= 3; k++) { if (k != 0) Set(k, 15, z, K(Brume, "Poutre")); }
            foreach (var (x, dz) in ((int, int)[])[(3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, 2), (2, -2), (-2, -2)])
                Set(x, 14, z + dz, K(Canyon, "Lanterne suspendue"));
        }
        foreach (var z in (int[])[-45, -57])
        foreach (var x in (int[])[-6, 6])
            Lantern(x, Vault(x), z, 13);
        Reliefs(-12, -7, -33, South, 9);
        Reliefs(7, 12, -33, South, 9);
    }

    private void NaveFloor()
    {
        for (var z = -58; z <= -33; z++)
        for (var x = -17; x <= 17; x++)
        {
            var a = Math.Abs(x);
            var ring = x * x + (z + 45) * (z + 45);
            var star = ring < 36 && (x == 0 || z == -45 || a == Math.Abs(z + 45));
            var floor = a <= 2 ? (x == 0 && z % 4 == 0 ? Block.Glyphe : K(Canyon, "Carrelage")) : a == 3 ? K(Canyon, "Frise")
                : star ? K(Canyon, "Pierre ciselée") : ring is >= 36 and <= 49 ? K(Canyon, "Mosaïque") : ring < 36 ? K(Vallees, "Mosaïque")
                : a >= 11 ? ((z + 80) % 6 == 0 ? K(Canyon, "Briques") : (x + z + 100) % 2 == 0 ? K(Vallees, "Carrelage") : K(Brume, "Carrelage"))
                : K(Brume, "Grandes dalles");
            Set(x, 0, z, floor);
            // Deux canaux d'eau claire, avec des passages devant les piliers.
            if (a == 7 && z is >= -56 and <= -35 && !Bays.Contains(z) && z != -45)
            {
                Set(x, 0, z, Block.Eau);
                Set(x, -1, z, K(Ciel, "Pierre polie"));
            }
            else if (a is 6 or 8 && z is >= -57 and <= -34) Set(x, 0, z, K(Canyon, "Briques"));
        }
    }

    // ----- Les galeries -----

    private void Galleries()
    {
        foreach (var s in (int[])[-1, 1])
        {
            for (var z = -58; z <= -33; z++)
            {
                for (var a = 10; a <= 17; a++)
                    Set(s * a, 11, z, a == 10 ? K(Canyon, "Frise") : (a + z + 100) % 3 == 0 ? K(Canyon, "Grandes dalles") : K(Vallees, "Grandes dalles"));
                if (!Bays.Contains(z) && !Bays.Contains(z + 1)) Set(s * 10, 12, z, K(Vallees, "Balustrade"));
            }
            // Des poutres sous la galerie et des lanternes dans les bas-côtés.
            foreach (var z in Bays)
                for (var a = 11; a <= 17; a++) Set(s * a, 10, z, K(Brume, "Poutre"));
            foreach (var z in (int[])[-39, -51, -57])
            {
                Lantern(s * 13, 11, z, 7);
                Lantern(s * 14, 20, z, 16);
            }
            // La volée de marches, le long du mur.
            for (var k = 0; k <= 10; k++)
            {
                var z = -34 - k;
                foreach (var a in (int[])[16, 17])
                {
                    for (var y = 1; y < k + 1; y++) Set(s * a, y, z, K(Vallees, "Briques"));
                    Set(s * a, k + 1, z, Stairs(Vallees, "briques", North));
                    for (var y = k + 2; y <= k + 5 && y <= 14; y++) Set(s * a, y, z, Block.Air);
                }
                if (k >= 6) Set(s * 15, 12, z, K(Vallees, "Balustrade"));
            }
            Set(s * 15, 12, -40, K(Vallees, "Balustrade"));
            foreach (var a in (int[])[16, 17]) Set(s * a, 12, -33, K(Vallees, "Balustrade"));
            // Là-haut : des bancs, des tablettes, des urnes et le mur gravé.
            for (var z = -56; z <= -46; z += 1)
            {
                var k = (z + 80) % 5;
                if (k == 0) { Column(s * 17, z, 12, 19); continue; }
                Set(s * 17, 12, z, k == 2 ? K(Fonds, "Stèle gravée", s > 0 ? East : West) : k == 4 ? K(Canyon, "Urne") : K(Pres, "Bibliothèque", s > 0 ? East : West));
                for (var y = 14; y <= 17; y++) Set(s * 17, y, z, K(Canyon, "Panneau sculpté", s > 0 ? East : West));
            }
            foreach (var z in (int[])[-43, -49, -55]) Set(s * 12, 12, z, K(Pres, "Banc", s > 0 ? West : East));
            for (var y = 14; y <= 19; y++) Set(s * 14, y, -58, K(Canyon, "Bannière"));
            Brazier(s * 13, 12, -57);
        }
    }

    // ----- Les chapelles -----

    private void Chapels()
    {
        foreach (var s in (int[])[-1, 1])
        foreach (var z in (int[])[-39, -51])
        {
            var (x0, x1) = s > 0 ? (19, 26) : (-26, -19);
            var far = s * 26;
            Room(x0, x1, z - 3, z + 3, 8);
            DoorX(z, 2, s * 18, s * 18, 7);
            for (var x = x0; x <= x1; x++)
            for (var dz = -3; dz <= 3; dz++)
                Set(x, 0, z + dz, Math.Abs(dz) == 3 ? K(Canyon, "Frise") : (x + dz + 100) % 2 == 0 ? K(Vallees, "Mosaïque") : K(Brume, "Grandes dalles"));
            foreach (var dz in (int[])[-3, 3]) Column(s * 20, z + dz, 1, 8);
            Lantern(s * 22, 9, z, 6);
            var back = s > 0 ? East : West;
            if (s < 0 && z == -39) MineRelics(far, z, s);
            else if (s < 0) CrystalBreach(far, z, s);
            else if (z == -39) AnvilChapel(far, z, s);
            else
            {
                OruneStatue(s * 25, z, West, 1);
                OfferingTable(s * 22, 1, z - 2);
                OfferingTable(s * 22, 1, z + 2);
                for (var y = 4; y <= 7; y++)
                foreach (var dz in (int[])[-2, 2])
                    Set(far, y, z + dz, K(Canyon, "Bannière", back));
            }
        }
    }

    /// <summary>Le chariot, ses rails, et le filon qu'on n'a pas fini d'arracher au mur.</summary>
    private void MineRelics(int far, int z, int s)
    {
        for (var k = 2; k <= 7; k++) Set(far - s * k, 1, z, K(Pres, "Trappe"));
        foreach (var k in (int[])[3, 4])
        {
            var x = far - s * k;
            Set(x, 2, z, Stairs(Vallees, "planches", k == 3 == s > 0 ? West : East, true));
            Set(x, 3, z, k == 3 ? Block.Lunargent : Block.AmbreBraise);
        }
        for (var dz = -3; dz <= 3; dz++)
        for (var y = 1; y <= 7; y++)
        {
            var vein = Roll(far, y, z + dz, 40);
            Set(far + s, y, z + dz, vein < 18 ? Block.Lunargent : vein < 34 ? Block.AmbreBraise : Raw(far, y, z + dz));
            if (y <= 3 && vein % 3 == 0 && dz != 0) Set(far, y, z + dz, vein % 2 == 0 ? K(Vallees, "Rocher", vein & 3) : Raw(far, y, z + dz));
        }
        Set(far, 1, z - 3, K(Pres, "Tonneau"));
        Set(far - s, 1, z - 3, K(Pres, "Caisse"));
        Set(far - s * 2, 1, z + 3, K(Pres, "Caisse"));
        Set(far - s * 2, 2, z + 3, K(Canyon, "Bougies"));
    }

    /// <summary>La roche à vif des parois intérieures, sans les bandes sombres du dehors.</summary>
    private static Block Raw(int x, int y, int z) =>
        Roll(x, y, z, 45) switch { < 60 => Block.Pierre, < 85 => K(Vallees, "Pierre brute"), _ => K(Brume, "Pierre brute") };

    /// <summary>La montagne rentre : roche brute, mousse, racines et grands cristaux.</summary>
    private void CrystalBreach(int far, int z, int s)
    {
        for (var k = 0; k <= 4; k++)
        for (var dz = -4; dz <= 4; dz++)
        for (var y = 0; y <= 9; y++)
        {
            var x = far - s * k + s;
            var reach = 3.4 - k + Noise.Value3(Seed + 41, x, y, z + dz, 3) / 26000.0 + Math.Abs(dz) * 0.5 + Math.Abs(y - 4) * 0.18 - 2;
            if (reach <= 0 || Math.Abs(dz) <= 1 && y is >= 1 and <= 2 && k > 2) continue;
            var r = Roll(x, y, z + dz, 42);
            Set(x, y, z + dz, r < 18 ? Block.PierreMoussue : r < 26 ? Block.Mousse : Raw(x, y, z + dz));
        }
        for (var k = 1; k <= 6; k++)
        for (var dz = -3; dz <= 3; dz++)
        {
            var x = far - s * k;
            var r = Roll(x, 1, z + dz, 43);
            if (Get(x, 1, z + dz) != Block.Air) continue;
            if (Get(x, 0, z + dz) != Block.Air && r < 30)
                Set(x, 1, z + dz, r < 10 ? K(Fonds, "Grappe de cristaux") : r < 18 ? Block.CristalAzur : r < 24 ? K(Jungle, "Galets") : K(Jungle, "Grand champignon", r & 3));
        }
        for (var k = 1; k <= 5; k++)
        for (var dz = -3; dz <= 3; dz++)
        {
            var x = far - s * k;
            var r = Roll(x, 8, z + dz, 44);
            if (r >= 22 || Math.Abs(dz) <= 1 && k != 5) continue;
            for (var y = 8; y > 8 - 1 - r % 4; y--)
                if (Get(x, y, z + dz) == Block.Air) Set(x, y, z + dz, r % 2 == 0 ? Block.Liane : Block.Racines);
        }
    }

    private void AnvilChapel(int far, int z, int s)
    {
        Box(Math.Min(far, far - s * 2), Math.Max(far, far - s * 2), 1, 1, z - 2, z + 2, K(Canyon, "Briques"));
        Set(far - s, 2, z, K(Fonds, "Chapiteau"));
        foreach (var dz in (int[])[-2, 2])
        {
            Set(far - s, 2, z + dz, K(Canyon, "Brasero"));
            for (var y = 3; y <= 6; y++) Set(far, y, z + dz, K(Canyon, "Bannière", s > 0 ? East : West));
        }
        // Le grand pic d'offrande, fiché dans le mur.
        for (var y = 2; y <= 6; y++) Set(far, y, z, K(Pres, "Poteau"));
        for (var dz = -2; dz <= 2; dz++) Set(far, 7 - (Math.Abs(dz) == 2 ? 1 : 0), z + dz, K(Brume, "Pierre polie"));
        foreach (var dz in (int[])[-3, 3])
        {
            Set(far - s * 3, 1, z + dz, K(Pres, "Tonneau"));
            Set(far - s * 4, 1, z + dz, K(Vallees, "Urne"));
        }
    }

    // ----- L'abside et l'autel -----

    private const int ApseZ = -59, ApseBack = -71, ShaftZ = -63;

    private void Apse()
    {
        for (var z = ApseBack - 1; z <= ApseZ; z++)
        for (var x = -13; x <= 13; x++)
        {
            // Un plan en demi-cercle aplati, coiffé d'une demi-coupole.
            var flat = Sq(x / 11.5) + Sq((z - ApseZ) / 13.0);
            var height = (int)(12 + 11 * Math.Sqrt(Math.Max(0, 1 - flat)));
            var inside = flat <= 1 && z > ApseBack;
            for (var y = 0; y <= 25; y++)
            {
                if (inside && y >= 1 && y <= height) Set(x, y, z, Block.Air);
                else if (!IsOpen(x, y, z)) Set(x, y, z, y > 10 && x % 3 == 0 ? K(Canyon, "Grandes dalles") : Masonry(x, y, z));
            }
            Cover(x, z, 25);
            if (!inside) continue;
            var d = Math.Sqrt(x * x + (z - ShaftZ) * (z - ShaftZ));
            Set(x, 0, z, d is >= 5 and < 6 ? K(Canyon, "Mosaïque") : d < 5 ? K(Ciel, "Pierre polie")
                : (x + z + 100) % 2 == 0 ? K(Vallees, "Carrelage") : K(Canyon, "Carrelage"));
        }
        // L'arc triomphal qui ouvre l'abside.
        for (var x = -11; x <= 11; x++)
        {
            var a = Math.Abs(x);
            var low = a >= 9 ? 1 : 12 + (int)(9 * Math.Sqrt(Math.Max(0, 1 - Sq(x / 9.5))));
            for (var y = low; y <= Vault(x); y++)
                Set(x, y, ApseZ, y <= low + 1 ? K(Canyon, "Frise") : a == 9 && y < 14 ? K(Vallees, "Pierre polie") : Masonry(x, y, ApseZ));
        }
        // L'estrade : deux degrés d'escaliers jusqu'à l'autel.
        for (var x = -7; x <= 7; x++)
        for (var z = -69; z <= -60; z++)
        {
            if (!IsOpen(x, 1, z)) continue;
            var a = Math.Abs(x);
            Set(x, 1, z, z == -60 ? Stairs(Vallees, "pierre polie", North) : a == 7 ? K(Canyon, "Frise") : K(Vallees, "Grandes dalles"));
            if (a <= 5 && z <= -62)
                Set(x, 2, z, z == -62 ? Stairs(Canyon, "pierre polie", North) : a == 5 ? K(Canyon, "Frise") : K(Canyon, "Carrelage"));
        }
        Set(AltarX, AltarY, AltarZ, Block.AutelDorrun);
        foreach (var s in (int[])[-1, 1])
        {
            Brazier(s * 4, 3, -63);
            Set(s * 6, 2, -63, K(Canyon, "Urne"));
            Set(s * 2, 3, -66, K(Canyon, "Stèle gravée", North));
            Set(s * 5, 2, -61, K(Canyon, "Bougies"));
            Column(s * 6, -67, 2, 14);
            Set(s * 6, 15, -67, K(Canyon, "Grappe de cristaux"));
            OruneStatue(s * 8, -61, South, -s);
        }
        // Le grand disque du dieu, au fond : des anneaux d'ambre autour d'un cœur de lumière.
        for (var y = 4; y <= 20; y++)
        for (var x = -8; x <= 8; x++)
        {
            var d = Math.Sqrt(x * x + (y - 12) * (y - 12));
            if (d > 8) continue;
            Set(x, y, ApseBack + 1, d >= 7 ? K(Canyon, "Frise") : d >= 6 ? K(Ciel, "Pierre polie")
                : d >= 4.5 ? K(Canyon, "Pierre gravée") : d >= 2.5 ? K(Canyon, "Mosaïque") : d >= 1.5 ? Block.AmbreBraise : Block.Lanterne);
            var (bx, by) = (Math.Abs(x), Math.Abs(y - 12));
            if (d is >= 2.5 and < 7 && (bx == 0 || by == 0 || bx == by)) Set(x, y, ApseBack + 2, K(Canyon, "Panneau sculpté", North));
        }
        for (var y = 6; y <= 14; y++)
        foreach (var x in (int[])[-10, 10])
            if (IsOpen(x, y, -63)) Set(x, y, -63, K(Canyon, "Bannière", x > 0 ? East : West));
        // Le puits de lumière, au-dessus de l'autel : la suite dépend de la hauteur de la montagne.
        for (var z = ShaftZ - 1; z <= ShaftZ + 1; z++)
        for (var x = -1; x <= 1; x++)
        {
            for (var y = 20; y <= MaxY; y++)
                if (Get(x, y, z) != Block.Air) Set(x, y, z, Block.Air);
                else if (y > 26) break;
            _roof[Column2(x, z)] = Shaft;
        }
    }

    // ----- La bibliothèque des tablettes et la crypte -----

    private void Library()
    {
        Room(-34, -16, -31, -19, 8);
        DoorX(-25, 2, -15, -14, 7);
        for (var x = -34; x <= -16; x++)
        for (var z = -31; z <= -19; z++)
            Set(x, 0, z, (x + z + 100) % 2 == 0 ? K(Pres, "Parquet") : K(Vallees, "Parquet"));
        // Des rayonnages contre les murs, et deux travées au milieu.
        for (var x = -31; x <= -17; x++)
        {
            if (x % 6 == 0) { Column(x, -31, 1, 8); Column(x, -19, 1, 8); continue; }
            for (var y = 1; y <= 4; y++)
            {
                Set(x, y, -31, K(Pres, "Bibliothèque", North));
                Set(x, y, -19, K(Vallees, "Bibliothèque", South));
            }
            Set(x, 5, -31, K(Fonds, "Stèle gravée", North));
            Set(x, 5, -19, x % 2 == 0 ? K(Canyon, "Urne") : K(Canyon, "Bougies"));
        }
        foreach (var x in (int[])[-27, -21])
        for (var z = -29; z <= -27; z++)
        {
            Set(x, 1, z, K(Pres, "Bibliothèque", East));
            Set(x, 2, z, K(Pres, "Bibliothèque", West));
            Set(x, 3, z, K(Canyon, "Dalle (planches)"));
        }
        // La table de lecture, sa chandelle et ses bancs.
        for (var x = -25; x <= -22; x++)
        {
            Set(x, 1, -23, K(Pres, "Table"));
            Set(x, 1, -22, K(Pres, "Banc", South));
            Set(x, 1, -24, K(Pres, "Banc", North));
        }
        Set(-24, 2, -23, K(Canyon, "Bougies"));
        Set(-18, 1, -28, K(Fonds, "Stèle gravée", East));
        Set(-18, 1, -22, K(Fonds, "Stèle gravée", East));
        foreach (var x in (int[])[-29, -23, -18]) Lantern(x, 9, -25, 6);
        for (var y = 3; y <= 6; y++) Set(-34, y, -25, K(Canyon, "Bannière", West));
    }

    private void Crypt()
    {
        // La salle basse, sous la bibliothèque.
        for (var z = -32; z <= -20; z++)
        for (var x = -32; x <= -17; x++)
        {
            var inside = x is >= -31 and <= -18 && z is >= -31 and <= -21;
            for (var y = -8; y <= -1; y++)
                if (inside && y is >= -7 and <= -2) Set(x, y, z, Block.Air);
                else if (y == -8) Set(x, y, z, (x + z + 100) % 3 == 0 ? Block.PierreMoussue : K(Fonds, "Grandes dalles"));
                else Set(x, y, z, Roll(x, y, z, 50) < 10 ? K(Fonds, "Briques fissurées") : y == -5 ? K(Fonds, "Frise") : K(Fonds, "Briques"));
        }
        // La descente, depuis la bibliothèque : la marche haute au sud.
        for (var k = 0; k <= 7; k++)
        {
            var z = -21 - k;
            foreach (var x in (int[])[-34, -33])
            {
                Set(x, -k, z, Stairs(Fonds, "pierre polie", South));
                for (var y = -k - 1; y >= -8; y--) Set(x, y, z, K(Fonds, "Briques"));
                for (var y = -k + 1; y <= 4; y++) Set(x, y, z, Block.Air);
            }
            Set(-35, -k + 2, z, K(Fonds, "Briques"));
            Set(-32, 1, z, K(Vallees, "Balustrade"));
        }
        for (var z = -32; z <= -28; z++)
        for (var x = -35; x <= -32; x++)
        for (var y = -8; y <= -1; y++)
        {
            var inside = x is -34 or -33 && z >= -31 && y is >= -7 and <= -2;
            if (inside) Set(x, y, z, Block.Air);
            else if (Get(x, y, z) != Block.Air && (z == -32 || x == -35 || y is -8 or -1)) Set(x, y, z, K(Fonds, "Briques"));
        }
        for (var z = -30; z <= -28; z++)
        for (var y = -7; y <= -4; y++)
            Set(-32, y, z, Block.Air);
        // Les gisants des anciens mineurs.
        foreach (var x in (int[])[-28, -24, -20])
        {
            for (var z = -28; z <= -25; z++)
            {
                Set(x, -7, z, K(Vallees, "Grandes dalles"));
                Set(x, -6, z, K(Vallees, "Dalle (pierre polie)"));
            }
            Set(x, -6, -28, K(Vallees, "Pierre polie"));
            Set(x, -6, -25, K(Canyon, "Frise"));
            Set(x, -7, -24, K(Canyon, "Bougies"));
            Set(x, -7, -30, K(Fonds, "Stèle gravée", North));
        }
        foreach (var x in (int[])[-26, -22]) Set(x, -2, -26, K(Canyon, "Lanterne suspendue"));
        Set(-18, -7, -22, K(Fonds, "Grappe de cristaux"));
        Set(-31, -7, -22, K(Fonds, "Grappe de cristaux"));
        foreach (var x in (int[])[-25, -23, -19])
            Set(x, -2, -30, Block.Racines);
    }

    // ----- La forge -----

    private void Forge()
    {
        Room(16, 34, -31, -19, 9);
        DoorX(-25, 2, 14, 15, 7);
        for (var x = 16; x <= 34; x++)
        for (var z = -31; z <= -19; z++)
            Set(x, 0, z, (x + z + 100) % 4 == 0 ? Block.Basalte : K(Fonds, "Grandes dalles"));
        // La fosse de braise, au fond, derrière son muret, et la hotte.
        for (var x = 29; x <= 34; x++)
        for (var z = -28; z <= -22; z++)
        {
            var rim = x == 29 || z is -28 or -22;
            Set(x, 0, z, rim ? K(Canyon, "Briques") : Block.Lave);
            if (!rim) Set(x, -1, z, K(Fonds, "Briques"));
            if (rim) Set(x, 1, z, K(Canyon, "Muret (briques)"));
            var h = 6 + Math.Max(0, x - 31);
            for (var y = h; y <= 9; y++) Set(x, y, z, rim || y == h ? K(Canyon, "Frise") : K(Canyon, "Briques"));
        }
        foreach (var (x, z) in ((int, int)[])[(25, -23), (25, -27)])
        {
            Set(x, 1, z, K(Fonds, "Chapiteau"));
            Set(x - 1, 1, z, K(Pres, "Tabouret"));
        }
        // Établis, réserves, minerais.
        for (var x = 17; x <= 27; x++)
        {
            if (x % 5 == 0) { Column(x, -31, 1, 9); Column(x, -19, 1, 9); continue; }
            Set(x, 1, -31, x % 2 == 0 ? K(Pres, "Tonneau") : K(Pres, "Caisse"));
            Set(x, 1, -19, K(Vallees, "Table"));
            if (x % 3 == 0) Set(x, 2, -19, x % 2 == 0 ? Block.Lunargent : Block.AmbreBraise);
            for (var y = 3; y <= 5; y++) Set(x, y, -31, K(Canyon, "Panneau sculpté", North));
        }
        for (var x = 18; x <= 21; x++)
        for (var z = -28; z <= -26; z++)
        {
            var r = Roll(x, 1, z, 60);
            if (r < 70) Set(x, 1, z, r < 25 ? Block.Lunargent : r < 45 ? Block.AmbreBraise : K(Fonds, "Rocher", r & 3));
        }
        foreach (var x in (int[])[20, 26]) Lantern(x, 10, -25, 6);
        Brazier(17, 1, -29);
        Brazier(17, 1, -21);
    }
}
