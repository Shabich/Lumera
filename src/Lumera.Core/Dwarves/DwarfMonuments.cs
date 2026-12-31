namespace Lumera.Core;

/// <summary>Les grands lieux de la cité et leurs monuments.</summary>
internal sealed partial class DwarfBuilder
{
    /// <summary>Un réverbère : un fût de fer et son cristal.</summary>
    private void Lamp(int x, int y, int z, int height = 3)
    {
        for (var h = 0; h < height; h++) Set(x, y + h, z, h == 0 ? Block.PierreForgee : Block.GrilleFer);
        Set(x, y + height, z, Block.CristalLampe);
    }

    /// <summary>Un brasero de cuivre plein de braises.</summary>
    private void Brazier(int x, int y, int z)
    {
        Set(x, y, z, Block.PierreForgee);
        Fill(x - 1, y + 1, z - 1, x + 1, y + 1, z + 1, Block.CuivreMartele);
        Set(x, y + 1, z, Block.Braises);
        Set(x, y + 2, z, Block.Braises);
    }

    /// <summary>Un lustre : une chaîne depuis la voûte et une grappe de cristaux.</summary>
    private void Chandelier(int x, int z, int y)
    {
        if (!Touches(x - 2, z - 2, x + 2, z + 2)) return;
        var top = F + VaultAt(x, z);
        for (var h = y + 2; h <= top; h++) Set(x, h, z, Block.ChaineFer);
        Fill(x - 2, y, z, x + 2, y, z, Block.CuivreMartele);
        Fill(x, y, z - 2, x, y, z + 2, Block.CuivreMartele);
        Fill(x - 1, y - 1, z, x + 1, y - 1, z, Block.CristalLampe);
        Fill(x, y - 1, z - 1, x, y - 1, z + 1, Block.CristalLampe);
        Set(x, y + 1, z, Block.CristalLampe);
    }

    // ----- La grand-place et la Grande Cloche -----

    private void Market()
    {
        if (!Touches(-42, -42, 42, 42)) return;
        foreach (var (x, z) in Columns(-42, -42, 42, 42))
        {
            if (Vault(x, z) == 0) continue;
            var d = (int)Math.Round(Math.Sqrt(x * x + z * z));
            // Des anneaux de cuivre et des rayons autour de la tour.
            Set(x, F, z, d is 12 or 20 or 34 ? Block.CuivreMartele : d < 34 && (x == z || x == -z) ? Block.PierreForgee
                : d < 12 ? Block.PierreForgee : Block.DallageMartele);
        }
        BellTower();
        foreach (var stall in DwarfPlan.Stalls) Stall(stall.X, stall.Z, stall.Back, stall.Goods);
        Tavern();
        foreach (var (x, z) in ((int, int)[])[(16, 0), (-16, 0), (0, 16), (0, -16), (31, 14), (-31, 14), (31, -14), (-31, -14), (14, 31), (-14, 31), (14, -31), (-14, -31)])
        {
            if (z == 0) Brazier(x, F + 1, z);
            else Lamp(x, F + 1, z, 4);
        }
        foreach (var (x, z) in ((int, int)[])[(20, 20), (-20, 20), (20, -20), (-20, -20)]) Chandelier(x, z, F + 24);
    }

    private void BellTower()
    {
        if (!Touches(-8, -8, 8, 8)) return;
        Fill(-7, F + 1, -7, 7, F + 1, 7, Block.DallageMartele);
        // Quatre piles et des arches : on passe sous la tour.
        foreach (var (sx, sz) in ((int, int)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
        {
            Fill(Math.Min(sx * 3, sx * 5), F + 1, Math.Min(sz * 3, sz * 5), Math.Max(sx * 3, sx * 5), F + 11, Math.Max(sz * 3, sz * 5), Block.PierreForgee);
            Set(sx * 6, F + 2, sz * 6, Block.CristalLampe);
            foreach (var y in (int[])[F + 2, F + 9])
                Fill(Math.Min(sx * 3, sx * 5), y, Math.Min(sz * 3, sz * 5), Math.Max(sx * 3, sx * 5), y, Math.Max(sz * 3, sz * 5), Block.CuivreMartele);
        }
        Fill(-5, F + 9, -5, 5, F + 11, 5, Block.PierreForgee);
        Fill(-2, F + 9, -5, 2, F + 9, 5, Block.Air);
        Fill(-5, F + 9, -2, 5, F + 9, 2, Block.Air);
        Set(0, F + 9, 0, Block.CristalLampe);
        // Le corps de l'horloge.
        Fill(-5, F + 12, -5, 5, F + 24, 5, Block.PierreForgee);
        foreach (var (x, z) in ((int, int)[])[(-5, -5), (5, -5), (-5, 5), (5, 5)])
            Fill(x, F + 12, z, x, F + 24, z, Block.CuivreOxyde);
        Fill(-6, F + 12, -6, 6, F + 12, 6, Block.PierreRunique);
        Fill(-6, F + 25, -6, 6, F + 25, 6, Block.CuivreOxyde);
        // Les quatre cadrans : un cercle d'or, les heures en fer, deux aiguilles.
        for (var u = -4; u <= 4; u++)
        for (var v = -4; v <= 4; v++)
        {
            var d = u * u + v * v;
            if (d > 20) continue;
            var b = d > 12 ? Block.CuivreMartele
                : u == 0 && v == 0 ? Block.Cadran
                : u == 0 && v > 0 || v == 0 && u is > 0 and < 3 ? Block.FerForge
                : Math.Abs(u) == 3 && v == 0 || Math.Abs(v) == 3 && u == 0 ? Block.FerForge : Block.Dorure;
            var y = F + 18 + v;
            Set(u, y, 6, b);
            Set(-u, y, -6, b);
            Set(6, y, -u, b);
            Set(-6, y, u, b);
        }
        // La chambre de la cloche, ouverte aux quatre vents.
        foreach (var (sx, sz) in ((int, int)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
        {
            Fill(Math.Min(sx * 4, sx * 5), F + 26, Math.Min(sz * 4, sz * 5), Math.Max(sx * 4, sx * 5), F + 35, Math.Max(sz * 4, sz * 5), Block.PierreForgee);
            Set(sx * 6, F + 26, sz * 6, Block.Braises);
        }
        Fill(-5, F + 36, -5, 5, F + 36, 5, Block.CuivreOxyde);
        for (var y = F + 27; y <= F + 35; y++)
        {
            var radius = (y - F) switch { 27 => 4.4, 28 => 3.8, <= 31 => 3.2, <= 33 => 2.6, 34 => 1.8, _ => 0 };
            if (radius == 0) Set(0, y, 0, Block.ChaineFer);
            else
                foreach (var (x, z) in Columns(-5, -5, 5, 5))
                {
                    var d = Math.Sqrt(x * x + z * z);
                    if (d <= radius && (d > radius - 1.2 || y == F + 34)) Set(x, y, z, y == F + 27 ? Block.Dorure : Block.CuivreMartele);
                }
        }
        Fill(0, F + 28, 0, 0, F + 30, 0, Block.FerForge);
        // Le toit en pointe.
        for (var k = 0; k <= 6; k++) Fill(k - 6, F + 37 + k, k - 6, 6 - k, F + 37 + k, 6 - k, Block.CuivreOxyde);
        Set(0, F + 44, 0, Block.Dorure);
        Set(0, F + 45, 0, Block.CristalLampe);
    }

    private void Stall(int x, int z, int back, DwarfGoods goods)
    {
        if (!Touches(x - 4, z - 4, x + 4, z + 4)) return;
        var (dx, dz) = Rails.Step(back);
        int px = dz == 0 ? 0 : 1, pz = dz == 0 ? 1 : 0;
        var wood = Kind(8);
        var cloth = Kind(goods switch { DwarfGoods.Minerais => 2, DwarfGoods.Outils => 3, DwarfGoods.Lampes => 9, _ => 0 });
        (int, int) At(int side, int deep) => (x + px * side + dx * deep, z + pz * side + dz * deep);
        for (var side = -2; side <= 2; side++)
        {
            var (cx, cz) = At(side, 0);
            wood.Put(cx, F + 1, cz, "Planches");
            // L'auvent aux couleurs de l'étal.
            for (var deep = -1; deep <= 2; deep++)
            {
                var (ax, az) = At(side, deep);
                cloth.Put(ax, F + 4, az, side % 2 == 0 ? "Étoffe" : "Étoffe brodée");
            }
        }
        foreach (var side in (int[])[-2, 2])
        foreach (var deep in (int[])[0, 2])
        {
            var (ax, az) = At(side, deep);
            for (var y = F + (deep == 0 ? 2 : 1); y <= F + 3; y++) Set(ax, y, az, Block.EtaiMine);
        }
        // La marchandise, sur le comptoir et derrière.
        foreach (var side in (int[])[-1, 1])
        {
            var (ax, az) = At(side, 0);
            Set(ax, F + 2, az, goods switch { DwarfGoods.Minerais => Block.TasMinerai, DwarfGoods.Outils => Block.Enclume, DwarfGoods.Lampes => Block.LanterneMine, _ => wood.Of("Bougies") });
            var (bx, bz) = At(side * 2, 2);
            wood.Put(bx, F + 1, bz, goods is DwarfGoods.Vivres or DwarfGoods.Lampes ? "Tonneau" : "Caisse");
        }
        var (lx, lz) = At(0, 1);
        Set(lx, F + 3, lz, Block.LanterneMineSuspendue);
    }

    private void Tavern()
    {
        if (!Touches(12, -36, 32, -18)) return;
        var wood = Kind(8);
        foreach (var (x, z) in ((int, int)[])[(19, -31), (23, -29), (27, -25)])
        {
            wood.Put(x, F + 1, z, "Table");
            wood.Put(x, F + 2, z, "Bougies");
            wood.Put(x - 1, F + 1, z, "Tabouret");
            wood.Put(x, F + 1, z + 1, "Tabouret");
        }
        for (var k = 0; k < 4; k++)
        {
            wood.Put(16 + k, F + 1, -34, "Tonneau");
            if (k % 2 == 0) wood.Put(16 + k, F + 2, -34, "Tonneau");
        }
    }

    // ----- L'avenue des Ancêtres -----

    private void Avenue()
    {
        if (!Touches(-30, 36, 30, 92)) return;
        foreach (var (x, z) in Columns(-14, 40, 14, 92))
            Set(x, F, z, x == 0 ? Block.CuivreMartele : Math.Abs(x) == 5 ? Block.PierreForgee : Block.DallageMartele);
        for (var z = 40; z <= 88; z += 8)
        foreach (var x in (int[])[-11, 11])
            Lamp(x, F + 1, z + (z % 3), 3);
        var which = 0;
        foreach (var z in (int[])[50, 74])
        foreach (var side in (int[])[-1, 1])
        {
            Ancestor(side * 20, z, -side, which++);
            // Deux mâts de cristaux à l'entrée de la niche, et un lustre devant le visage.
            foreach (var dz in (int[])[-9, 9])
            {
                for (var y = F + 1; y <= F + 32; y++) Set(side * 14, y, z + dz, (y - F) % 6 == 0 ? Block.CristalLampe : Block.PierreForgee);
                Set(side * 13, F + 24, z + dz, Block.CristalLampe);
            }
            Chandelier(side * 11, z, F + 29);
            Brazier(side * 11, F + 1, z - 7);
            Brazier(side * 11, F + 1, z + 7);
        }
    }

    /// <summary>
    /// Un Ancêtre de 34 blocs, adossé à sa niche, tourné vers l'avenue. Chacun tient son outil :
    /// le pic, la lanterne, le marteau, la roue de chariot.
    /// </summary>
    private void Ancestor(int x, int z, int face, int which)
    {
        if (!Touches(x - 12, z - 9, x + 12, z + 9)) return;
        const int Stone = 0, Beard = 1, Copper = 2, Gold = 3, Iron = 4, Plinth = 5, Glow = 6, Skin = 7;
        var s = new Sculpt();
        (double, double, double) P(double side, double y, double front) => (front * face, y, side);
        void Box(double side, double y, double front, double w, double h, double d, double round, int stuff, int group = 0) =>
            s.Stone(P(side, y, front), (d, h, w), round, stuff, group);
        Box(0, 2, 0, 8, 2.5, 6, 0.5, Plinth);
        Box(0, 4.5, 0, 7, 0.5, 5.2, 0, Gold);
        // Les bottes, les jambes et le grand tablier.
        foreach (var k in (int[])[-1, 1])
        {
            Box(k * 3, 6, 1, 1.8, 1.4, 2.8, 0.8, Iron, 1);
            s.Limb(P(k * 2.6, 6, 0), P(k * 2.2, 13, 0), 1.9, 2.2, Stone, 1);
        }
        Box(0, 13, -0.3, 4.6, 3.5, 2.8, 1.5, Stone, 1);
        Box(0, 16.5, -0.2, 4.9, 0.7, 3, 0.3, Copper);
        Box(0, 16.5, 2.8, 1.2, 1.2, 0.6, 0.3, Gold);
        s.Mass(P(0, 20.5, -0.5), P3(3.4, 5, 5.8), Stone, 1);
        foreach (var k in (int[])[-1, 1]) s.Mass(P(k * 5.4, 22.8, -0.5), P3(2.8, 2.3, 2.6), Copper, 2);
        // La tête : le visage, le nez, les sourcils, le heaume à cimier.
        s.Mass(P(0, 26.5, 0), P3(3, 3.2, 3.2), Skin, 3);
        s.Mass(P(0, 26.3, 3), P3(1.2, 1.5, 1), Skin, 3);
        Box(0, 28, 2.4, 3, 0.6, 1, 0.4, Beard);
        s.Mass(P(0, 29.6, -0.2), P3(3.5, 2.6, 3.7), Copper, 4);
        Box(0, 28.6, -0.2, 4, 0.5, 4, 0.3, Gold);
        s.Limb(P(0, 31.5, -2), P(0, 34, 0.5), 0.8, 0.8, Gold, 4);
        // La barbe, en trois tresses qui descendent jusqu'à la ceinture.
        s.Mass(P(0, 23.5, 2.2), P3(3.4, 3, 2), Beard, 5);
        foreach (var k in (int[])[-1, 0, 1])
        {
            s.Limb(P(k * 1.8, 22.5, 3), P(k * 2.3, k == 0 ? 14 : 17, 3.4), 1.3, 0.7, Beard, 5);
            Box(k * 2.2, k == 0 ? 15 : 18, 3.4, 1, 0.45, 1, 0.3, Gold);
        }
        // Les bras et l'outil.
        var hands = which == 1 ? 1.5 : 0;
        foreach (var k in (int[])[-1, 1])
        {
            s.Limb(P(k * 6, 22, -0.5), P(k * 6.5, 17.5, 1), 1.8, 1.6, Stone, 6 + k);
            s.Limb(P(k * 6.5, 17.5, 1), P(k * (2.5 - hands), 18, 4.8), 1.5, 1.3, Stone, 6 + k);
            s.Mass(P(k * (2.2 - hands), 18, 5), P3(1.2, 1.2, 1.3), Skin, 8);
        }
        switch (which)
        {
            case 0: // Le pic, la tête au sol.
                s.Limb(P(0, 8, 5.5), P(0, 19, 5.5), 0.7, 0.7, Iron, 9);
                s.Limb(P(-7, 6.5, 5.5), P(0, 8.5, 5.5), 0.5, 1.2, Copper, 9);
                s.Limb(P(0, 8.5, 5.5), P(7, 6.5, 5.5), 1.2, 0.5, Copper, 9);
                break;
            case 1: // La grande lanterne.
                s.Limb(P(0, 18, 5.2), P(0, 14.5, 5.2), 0.5, 0.5, Iron, 9);
                Box(0, 14.2, 5.2, 2.2, 0.5, 2.2, 0.2, Copper);
                Box(0, 11.8, 5.2, 1.6, 2, 1.6, 0.4, Glow);
                Box(0, 9.4, 5.2, 2.2, 0.5, 2.2, 0.2, Copper);
                break;
            case 2: // Le marteau, la tête en bas.
                s.Limb(P(0, 8, 5.5), P(0, 19, 5.5), 0.8, 0.8, Iron, 9);
                Box(0, 7, 5.5, 4, 2.2, 2.2, 0.4, Copper);
                Box(0, 7, 5.5, 4.3, 0.4, 2.4, 0.1, Gold);
                break;
            default: // La roue de chariot.
                for (var i = 0; i < 16; i++)
                {
                    double a = i * Math.PI / 8, b = (i + 1) * Math.PI / 8;
                    s.Limb(P(Math.Cos(a) * 5, 13 + Math.Sin(a) * 5, 5.5), P(Math.Cos(b) * 5, 13 + Math.Sin(b) * 5, 5.5), 0.8, 0.8, Iron, 9);
                    if (i % 4 == 0) s.Limb(P(0, 13, 5.5), P(Math.Cos(a) * 5, 13 + Math.Sin(a) * 5, 5.5), 0.5, 0.5, Copper, 9);
                }
                s.Mass(P(0, 13, 5.5), P3(1.4, 1.4, 1), Gold, 9);
                break;
        }
        (double, double, double) P3(double front, double y, double side) => (front, y, side);
        s.Carve(_chunk, _city.X + _ox, _city.Z + _oz, _city.X + x, F, _city.Z + z, cell =>
        {
            var b = cell.Stuff switch
            {
                Beard => Block.PierrePlume, Copper => Block.CuivreOxyde, Gold => Block.Dorure, Iron => Block.FerForge,
                Plinth => cell.Y is 1 or 2 ? Block.PierreRunique : Block.PierreForgee, Glow => Block.CristalLampe, Skin => Block.CuivreMartele,
                _ => cell.Seam ? Block.BriqueSuie : Block.PierreForgee,
            };
            return (b, b, b);
        });
        // Les yeux.
        foreach (var k in (int[])[-1, 1]) Set(x + face * 3, F + 28, z + k, Block.FerForge);
    }

    // ----- La grande salle et l'Enclume-autel -----

    private void Hall()
    {
        if (!Touches(-25, -108, 25, -44)) return;
        foreach (var (x, z) in Columns(-24, -105, 24, -46))
        {
            var edge = Math.Abs(x) == 24 || z == -105 || z == -46;
            if (edge)
            {
                if (z == -46 && Math.Abs(x) <= 7) continue;
                for (var y = F + 1; y <= F + 31; y++)
                    if (Vault(x, z) < y - F) Set(x, y, z, y - F is 7 or 22 ? Block.PierreRunique : y - F is 6 or 8 ? Block.CuivreMartele : Block.PierreForgee);
                continue;
            }
            Set(x, F, z, Math.Abs(x) <= 4 ? (x % 4 == 0 ? Block.CuivreMartele : Block.PierreForgee) : (x + z & 1) == 0 ? Block.DallageMartele : Block.PierreForgee);
            // Les nervures de la voûte.
            if (z % 12 == 2 || z % 12 == -10 || Math.Abs(x) == 12) Set(x, F + 30, z, Block.PierreForgee);
        }
        foreach (var z in (int[])[-56, -68, -80])
        foreach (var x in (int[])[-13, 13])
            Column(x, z);
        for (var z = -50; z >= -98; z -= 12)
        foreach (var x in (int[])[-23, 23])
        {
            Set(x, F + 5, z, Block.CristalLampe);
            Set(x, F + 15, z, Block.CristalLampe);
        }
        AnvilAltar();
        GreatFace();
    }

    private void Column(int x, int z)
    {
        if (!Touches(x - 4, z - 4, x + 4, z + 4)) return;
        Fill(x - 3, F + 1, z - 3, x + 3, F + 2, z + 3, Block.PierreForgee);
        Fill(x - 3, F + 29, z - 3, x + 3, F + 30, z + 3, Block.Dorure);
        Fill(x - 4, F + 30, z - 4, x + 4, F + 30, z + 4, Block.PierreForgee);
        for (var y = F + 3; y <= F + 28; y++)
        {
            var band = (y - F) is 8 or 20 ? Block.PierreRunique : (y - F) is 3 or 28 ? Block.CuivreMartele : Block.PierreForgee;
            Fill(x - 2, y, z - 1, x + 2, y, z + 1, band);
            Fill(x - 1, y, z - 2, x + 1, y, z + 2, band);
        }
        foreach (var y in (int[])[F + 11, F + 23])
            foreach (var (dx, dz) in ((int, int)[])[(3, 0), (-3, 0), (0, 3), (0, -3)])
                Set(x + dx, y, z + dz, Block.CristalLampe);
    }

    private void AnvilAltar()
    {
        if (!Touches(-14, -102, 20, -82)) return;
        // Trois degrés.
        Fill(-12, F + 1, -100, 12, F + 1, -84, Block.PierreForgee);
        Fill(-10, F + 2, -99, 10, F + 2, -86, Block.PierreForgee);
        Fill(-9, F + 3, -98, 9, F + 3, -87, Block.DallageMartele);
        // L'enclume géante : le pied, la taille, la table et la corne.
        Fill(-4, F + 4, -96, 4, F + 5, -90, Block.FerForge);
        Fill(-2, F + 6, -95, 2, F + 8, -91, Block.FerForge);
        Fill(-7, F + 9, -97, 6, F + 11, -89, Block.FerForge);
        Fill(-7, F + 11, -97, 6, F + 11, -89, Block.CuivreMartele);
        Fill(-6, F + 11, -96, 5, F + 11, -90, Block.FerForge);
        Fill(7, F + 9, -96, 8, F + 11, -90, Block.FerForge);
        Fill(9, F + 10, -95, 10, F + 11, -91, Block.FerForge);
        Fill(11, F + 11, -94, 12, F + 11, -92, Block.FerForge);
        for (var x = -5; x <= 5; x += 2) Set(x, F + 10, -89, Block.PierreRunique);
        // La braise qui veille sur la table.
        Fill(-1, F + 12, -94, 1, F + 12, -92, Block.Braises);
        // Le marteau du Premier Forgeron, posé la tête au sol : personne ne l'a soulevé depuis.
        Fill(13, F + 1, -96, 19, F + 6, -89, Block.PierreForgee);
        foreach (var z in (int[])[-96, -89]) Fill(13, F + 1, z, 19, F + 6, z, Block.Dorure);
        Fill(13, F + 3, -95, 19, F + 4, -90, Block.PierreRunique);
        Fill(15, F + 7, -93, 17, F + 18, -92, Block.EtaiMine);
        Fill(15, F + 19, -93, 17, F + 19, -92, Block.Dorure);
        // Deux chaînes et leurs cristaux au-dessus de l'enclume.
        foreach (var x in (int[])[-9, 9])
        {
            Fill(x, F + 22, -93, x, F + 30, -93, Block.ChaineFer);
            Set(x, F + 21, -93, Block.CristalLampe);
        }
        foreach (var (x, z) in ((int, int)[])[(-11, -85), (11, -85), (-11, -99), (11, -99)]) Brazier(x, F + 2, z);
    }

    /// <summary>Au fond de la salle, le visage du Premier Forgeron, taillé dans le mur.</summary>
    private void GreatFace()
    {
        if (!Touches(-19, -106, 19, -96)) return;
        const int Skin = 0, Beard = 1, Gold = 2, Copper = 3, Eye = 4;
        var s = new Sculpt();
        s.Mass((0, 18, 0), (8, 8.5, 3.2), Skin);
        s.Limb((0, 20, 2.5), (0, 16, 4.6), 1.1, 1.9, Skin);
        foreach (var k in (int[])[-1, 1])
        {
            s.Limb((k * 1.5, 21.5, 3.2), (k * 6.5, 22.5, 2.2), 1.3, 0.8, Beard);
            s.Mass((k * 3.6, 19.5, 2.8), (1.4, 1, 0.8), Eye);
            s.Limb((k * 1, 14.5, 4.2), (k * 9, 11, 2.5), 1.6, 0.7, Beard);
            s.Limb((k * 5, 15, 1.5), (k * 9, 2, 2), 2.8, 1, Beard);
        }
        s.Limb((0, 14, 2), (0, 2, 3), 4.5, 2, Beard);
        s.Stone((0, 25.5, 1), (9.5, 1.5, 2.6), 1, Gold);
        s.Mass((0, 27.5, 0), (8, 3, 2.6), Copper);
        foreach (var k in (int[])[-1, 1]) s.Limb((k * 7, 27, 1), (k * 15, 29, 1), 1.8, 0.4, Copper);
        s.Carve(_chunk, _city.X + _ox, _city.Z + _oz, _city.X, F, _city.Z - 104, cell =>
        {
            var b = cell.Stuff switch { Beard => Block.PierrePlume, Gold => Block.Dorure, Copper => Block.CuivreOxyde, Eye => Block.CristalLampe, _ => Block.PierreSculptee };
            return (b, b, b);
        });
    }
}
