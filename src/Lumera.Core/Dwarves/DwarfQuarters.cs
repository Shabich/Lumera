namespace Lumera.Core;

/// <summary>La forge, les quartiers d'habitation, le gouffre, le grand escalier et la porte.</summary>
internal sealed partial class DwarfBuilder
{
    // ----- La forge et la Gueule -----

    private void Forge()
    {
        if (!Touches(-98, -30, -38, 30)) return;
        foreach (var (x, z) in Columns(-97, -29, -40, 29))
            if (Vault(x, z) > 0) Set(x, F, z, (x + 200) % 7 == 0 || (z + 200) % 7 == 0 ? Block.DallageMartele : Block.BriqueSuie);
        // Deux coulées de lave, qu'on franchit par des ponts de fer.
        foreach (var z0 in (int[])[-6, 5])
            for (var x = -91; x <= -72; x++)
            for (var z = z0; z <= z0 + 1; z++)
            {
                Set(x, F - 2, z, Block.BriqueSuie);
                Set(x, F - 1, z, Block.Lave);
                Set(x, F, z, x is -82 or -81 ? Block.FerForge : Block.Lave);
            }
        foreach (var (x, z) in DwarfPlan.Anvils)
        {
            Set(x, F + 1, z, Block.Enclume);
            Set(x + 2, F + 1, z, Block.Braises);
            Set(x + 2, F + 1, z + 1, Block.BriqueSuie);
            Set(x + 2, F + 1, z - 1, Block.BriqueSuie);
            Set(x + 3, F + 1, z, Block.BriqueSuie);
            Set(x - 2, F + 1, z, Block.TasMinerai);
            Lamp(x - 3, F + 1, z - 3, 3);
        }
        // Les cheminées de brique jusqu'à la voûte.
        foreach (var (x, z) in ((int, int)[])[(-84, -18), (-84, 18), (-54, -18), (-54, 18)])
        {
            if (!Touches(x - 2, z - 2, x + 2, z + 2)) continue;
            var top = F + VaultAt(x, z) + 1;
            Fill(x - 1, F + 1, z - 1, x + 1, top, z + 1, Block.BriqueSuie);
            Fill(x - 2, F + 1, z - 2, x + 2, F + 3, z + 2, Block.BriqueSuie);
            Set(x + 2, F + 2, z, Block.Braises);
            Set(x - 2, F + 2, z, Block.Braises);
            Set(x, F + 2, z + 2, Block.Braises);
            Set(x, F + 2, z - 2, Block.Braises);
            for (var y = F + 7; y < top; y += 6) Fill(x - 1, y, z - 1, x + 1, y, z + 1, Block.FerForge);
        }
        // Deux mâts de cristaux de part et d'autre de la Gueule.
        foreach (var z in (int[])[-14, 14])
        {
            for (var y = F + 1; y <= F + 17; y++) Set(-87, y, z, (y - F) % 5 == 2 ? Block.CristalLampe : Block.FerForge);
            Brazier(-85, F + 1, z - Math.Sign(z) * 3);
        }
        Maw();
    }

    /// <summary>La Gueule de forge : une tête de vingt blocs dont la bouche est le grand four.</summary>
    private void Maw()
    {
        if (!Touches(-100, -15, -84, 15)) return;
        const int Stone = 0, Copper = 1, Iron = 2, Eye = 3, Brick = 4;
        var s = new Sculpt();
        s.Stone((0, 8, 0), (4, 9, 11), 3, Brick);
        s.Mass((1, 13, 0), (5, 7, 9), Stone);
        s.Limb((4.5, 14, 0), (6.5, 10.5, 0), 1.3, 2.2, Stone);
        foreach (var k in (int[])[-1, 1])
        {
            s.Limb((5, 16, k * 1.5), (4, 17.5, k * 8), 1.5, 0.8, Copper);
            s.Mass((5, 13.8, k * 4), (1, 1.2, 1.5), Eye);
            s.Limb((4, 9, k * 7), (3, 1, k * 11), 2.6, 1.4, Iron);
        }
        s.Stone((0.5, 19.5, 0), (5, 1.5, 10), 1, Copper);
        s.Mass((0, 20, 0), (4.5, 4, 8), Copper);
        // La bouche, un four assez grand pour y entrer.
        s.Hole((5, 4, 0), (6, 4.5, 5.5));
        s.Carve(_chunk, _city.X + _ox, _city.Z + _oz, _city.X - 93, F, _city.Z, cell =>
        {
            var b = cell.Stuff switch { Copper => Block.CuivreOxyde, Iron => Block.FerForge, Eye => Block.Braises, Brick => Block.BriqueSuie, _ => Block.CuivreMartele };
            return (b, b, b);
        });
        // Le feu au fond de la bouche, et les dents de fer.
        Fill(-95, F + 1, -4, -92, F + 1, 4, Block.Braises);
        Fill(-95, F, -4, -92, F, 4, Block.BriqueSuie);
        for (var z = -4; z <= 4; z += 2)
        {
            Set(-88, F + 8, z, Block.FerForge);
            Set(-88, F + 1, z + 1, Block.FerForge);
        }
    }

    // ----- Les quartiers d'habitation -----

    private void Homes()
    {
        if (!Touches(44, -32, 98, 32)) return;
        var wood = Kind(8);
        foreach (var (x, z, front, storey) in DwarfPlan.Houses) House(wood, x, z, front, storey);
        // Les coursives des étages, leurs garde-corps et les passerelles par-dessus la rue.
        for (var storey = 1; storey < 3; storey++)
        {
            var y = F + storey * DwarfPlan.StoreyHeight;
            foreach (var (inner, rail) in ((int, int)[])[(81, 81), (55, 57)])
            {
                Fill(Math.Min(inner, inner == 81 ? 83 : 57), y, -27, inner == 81 ? 83 : 57, y, 27, Block.Planches);
                for (var z = -27; z <= 27; z++)
                    if (Math.Abs(z - (storey == 1 ? -5 : 5)) > 2 && z % 9 != 0) wood.Put(rail, y + 1, z, "Clôture");
                for (var z = -27; z <= 27; z += 9)
                {
                    Fill(rail, y - DwarfPlan.StoreyHeight + 1, z, rail, y - 1, z, Block.EtaiMine);
                    Set(rail, y + 1, z, Block.LanterneMine);
                }
            }
            var bridge = storey == 1 ? -5 : 5;
            Fill(58, y, bridge - 1, 80, y, bridge + 1, Block.Planches);
            for (var x = 58; x <= 80; x++)
            {
                wood.Put(x, y + 1, bridge - 2, "Clôture");
                wood.Put(x, y + 1, bridge + 2, "Clôture");
                Set(x, y, bridge - 2, Block.Planches);
                Set(x, y, bridge + 2, Block.Planches);
            }
        }
        // Des chaînes pour grimper d'un étage à l'autre.
        foreach (var x in (int[])[80, 58])
            Fill(x, F + 1, 0, x, F + 2 * DwarfPlan.StoreyHeight + 1, 0, Block.ChaineFer);
        foreach (var z in (int[])[-27, -13, 13, 27])
        {
            Lamp(63, F + 1, z, 4);
            Lamp(73, F + 1, z, 4);
        }
        Chandelier(70, -16, F + 19);
        Chandelier(70, 16, F + 19);
    }

    private void House(Architect wood, int x, int z, int front, int storey)
    {
        var inward = front == 3 ? 1 : -1;
        var back = front == 3 ? 96 : 46;
        int x0 = Math.Min(x, back), x1 = Math.Max(x, back);
        if (!Touches(x0 - 1, z - 6, x1 + 1, z + 6)) return;
        var y = F + 1 + storey * DwarfPlan.StoreyHeight;
        var wall = Dice(x, storey, z) % 2 == 0 ? Block.BriqueSuie : Block.PierreForgee;
        Fill(x0, y - 1, z - 5, x1, y - 1, z + 5, storey == 0 ? Block.DallageMartele : Block.PierreForgee);
        Fill(x0, y, z - 5, x1, y + 5, z + 5, wall);
        Fill(x0 + 1, y, z - 4, x1 - 1, y + 4, z + 4, Block.Air);
        Fill(x, y + 5, z - 5, x, y + 5, z + 5, Block.CuivreOxyde);
        // La porte, encadrée de cuivre, sa lanterne et une fenêtre grillée.
        Fill(x, y, z - 1, x, y + 3, z + 1, Block.CuivreMartele);
        Fill(x, y, z, x, y + 2, z, Block.Air);
        Fill(x, y + 1, z + 3, x, y + 2, z + 3, Block.GrilleFer);
        Set(x - inward, y + 3, z + 2, Block.LanterneMine);
        Set(x - inward, y + 2, z + 2, wall);
        // Le lit, la table, l'âtre.
        Set(x + inward * 4, y, z + 2, Beds.Foot(front == 3 ? 1 : 3));
        Set(x + inward * 5, y, z + 2, Beds.Head(front == 3 ? 1 : 3));
        wood.Put(x + inward * 4, y, z - 2, "Table");
        wood.Put(x + inward * 4, y + 1, z - 2, "Bougies");
        wood.Put(x + inward * 3, y, z - 2, "Tabouret");
        wood.Put(x + inward, y, z - 4, "Tonneau");
        wood.Put(x + inward * 2, y, z - 4, "Caisse");
        Set(x + inward * 6, y - 1, z, Block.Braises);
        Set(x + inward * 3, y + 4, z, Block.LanterneMineSuspendue);
        for (var k = 1; k <= 3; k++) Set(x + inward * k, y - 1, z, Block.CuivreMartele);
    }

    // ----- Le gouffre et son pont -----

    private void Chasm()
    {
        if (!Touches(-95, 56, -41, 92)) return;
        foreach (var (x, z) in Columns(-90, 61, -46, 87))
        {
            var rough = (int)(Noise.Value2(_seed + 512, _city.X + x, _city.Z + z, 5) / 16000);
            if (Math.Min(Math.Min(x + 90, -46 - x), Math.Min(z - 61, 87 - z)) < rough - 1) continue;
            Seal(x, z, F - 32, F - 28);
            for (var y = F - 27; y <= F - 25; y++) Set(x, y, z, Block.Lave);
            for (var y = F - 24; y <= F; y++) Air(x, y, z);
        }
        // Les parois du puits : roche pleine, filons et cristaux.
        foreach (var (x, z) in Columns(-93, 58, -43, 90))
        {
            if (x is >= -90 and <= -46 && z is >= 61 and <= 87) continue;
            Seal(x, z, F - 30, F - 1);
            for (var y = F - 24; y < F; y++) Veins(x, y, z);
        }
        // Le pont : des madriers, des garde-corps, des chaînes, et une pile de bois jusqu'à la lave.
        var wood = Kind(8);
        for (var x = -91; x <= -45; x++)
        {
            Fill(x, F, 70, x, F, 74, Block.Planches);
            wood.Put(x, F + 1, 70, "Clôture");
            wood.Put(x, F + 1, 74, "Clôture");
            if ((x + 100) % 11 != 0) continue;
            foreach (var z in (int[])[70, 74])
            {
                Fill(x, F - 27, z, x, F - 1, z, Block.EtaiMine);
                Fill(x, F + 2, z, x, F + 4, z, Block.EtaiMine);
                Set(x, F + 5, z, Block.LanterneMine);
                Fill(x, F + 6, z, x, F + VaultAt(x, z), z, Block.ChaineFer);
            }
        }
        // Des seaux de mine qui pendent au-dessus du vide.
        foreach (var (x, z, down) in ((int, int, int)[])[(-80, 80, 9), (-64, 66, 14), (-56, 82, 6)])
        {
            if (!Inside(x, z)) continue;
            Fill(x, F - down + 1, z, x, F + VaultAt(x, z), z, Block.ChaineFer);
            Set(x, F - down, z, Block.TasMinerai);
            Set(x, F - down - 1, z, Block.FerForge);
        }
        foreach (var (x, z) in ((int, int)[])[(-92, 60), (-44, 60), (-92, 88), (-44, 88), (-68, 89)]) Brazier(x, F + 1, z);
    }

    // ----- Le grand escalier et la porte -----

    private const int ShaftZ = DwarfPlan.GateZ;
    /// <summary>Ce qu'on descend à chaque tour, en demi-blocs.</summary>
    private const int Turn = 36;

    private void Stairs()
    {
        if (!Touches(-11, ShaftZ - 11, 11, ShaftZ + 11)) return;
        var g = _city.Ground;
        var slab = Kind(3).Of("Dalle (pierre polie)");
        foreach (var (x, z) in Columns(-10, ShaftZ - 10, 10, ShaftZ + 10))
        {
            var (dx, dz) = (x, z - ShaftZ);
            var r = Math.Sqrt(dx * dx + dz * dz);
            if (r > 10.3) continue;
            if (r > 8.6)
            {
                // Le chemisage, ouvert en bas vers l'avenue et en haut vers la porte.
                for (var y = F - 2; y <= g; y++)
                    if (y > F && y <= F + 9 && dz < 0 && Math.Abs(dx) <= 7) continue;
                    else Set(x, y, z, (y - F) % 18 == 0 ? Block.PierreRunique : (y - F) % 18 is 1 or 17 ? Block.CuivreMartele : Block.PierreForgee);
                continue;
            }
            Seal(x, z, F - 3, F - 1);
            Set(x, F, z, Block.DallageMartele);
            for (var y = F + 1; y <= g + 8; y++) Air(x, y, z);
            if (r < 3.4)
            {
                // Le pilier central, cerclé de runes et de lanternes.
                for (var y = F + 1; y <= g; y++)
                    Set(x, y, z, (y - F) % 9 == 0 ? (r > 2.4 ? Block.CristalLampe : Block.PierreForgee) : (y - F) % 9 is 1 or 8 ? Block.CuivreMartele : Block.PierreForgee);
                continue;
            }
            // Les marches : un demi-bloc à la fois. L'angle part du sud, côté porte, et tourne vers l'est.
            var turn = Math.Atan2(dx, dz) / Math.Tau;
            if (turn < 0) turn += 1;
            var down = (int)(turn * Turn);
            for (var h = (g + 1) * 2 - down; h > (F + 1) * 2; h -= Turn)
            {
                var y = (h - 1) / 2;
                if ((h & 1) == 0) Set(x, y, z, Block.DallageMartele);
                else
                {
                    Set(x, y, z, slab);
                }
                Set(x, y - 1, z, Block.PierreForgee);
            }
            // Des lanternes contre la paroi.
            if (r > 7.6 && (x + z) % 5 == 0)
                for (var h = (g + 1) * 2 - down; h > (F + 8) * 2; h -= Turn) Set(x, (h - 1) / 2 + 4, z, Block.LanterneMine);
        }
        // Le mur au départ de l'escalier : on ne tombe pas du mauvais côté.
        Fill(-1, g - 2, ShaftZ + 4, -1, g + 3, ShaftZ + 8, Block.PierreForgee);
        Set(-1, g + 4, ShaftZ + 8, Block.CristalLampe);
        // La margelle, ouverte au sud.
        foreach (var (x, z) in Columns(-11, ShaftZ - 11, 11, ShaftZ + 11))
        {
            var r = Math.Sqrt(x * x + (z - ShaftZ) * (z - ShaftZ));
            if (r is <= 8.6 or > 10.3) continue;
            for (var y = g + 1; y <= g + 8; y++) Air(x, y, z);
            if (!(z > ShaftZ && Math.Abs(x) <= 6))
            {
                Set(x, g + 1, z, Block.PierreForgee);
                Set(x, g + 2, z, (x + z) % 6 == 0 ? Block.CristalLampe : Block.CuivreOxyde);
            }
        }
    }

    private void Gate()
    {
        if (!Touches(-26, ShaftZ - 14, 26, DwarfPlan.South)) return;
        var g = _city.Ground;
        // Le parvis : des fondations jusqu'au terrain, des dalles, et le ciel dégagé.
        foreach (var (x, z) in Columns(-24, ShaftZ - 13, 24, DwarfPlan.South - 2))
        {
            var inShaft = x * x + (z - ShaftZ) * (z - ShaftZ) <= 106;
            var terrain = _chunk.GeneratedGround(x - _x0, z - _z0);
            // Au-dessus du puits, la margelle reste ; plus haut, le relief est emporté comme ailleurs.
            if (inShaft)
                for (var y = g + 9; y <= Math.Max(g + 46, terrain + 8); y++) Air(x, y, z);
            else
            {
                for (var y = Math.Max(F + 60, Math.Min(terrain, g) - 2); y < g; y++) Set(x, y, z, Block.Ardoise);
                Set(x, g, z, Math.Abs(x) <= 4 ? (x == 0 ? Block.CuivreMartele : Block.PierreForgee) : Math.Abs(x) >= 23 || z >= DwarfPlan.South - 3 ? Block.PierreForgee : Block.DallageMartele);
                for (var y = g + 1; y <= Math.Max(g + 46, terrain + 8); y++) Air(x, y, z);
            }
        }
        // Les deux pylônes, en retraits successifs, et le linteau.
        foreach (var side in (int[])[-1, 1])
        {
            void Block3(int near, int far, int y0, int y1, int z0, int z1, Block b) =>
                Fill(Math.Min(side * near, side * far), g + y0, ShaftZ + z0, Math.Max(side * near, side * far), g + y1, ShaftZ + z1, b);
            Block3(9, 22, 1, 4, 8, 18, Block.PierreForgee);
            Block3(9, 20, 5, 26, 9, 17, Block.PierreForgee);
            Block3(9, 20, 5, 5, 9, 17, Block.PierreRunique);
            Block3(9, 20, 24, 24, 9, 17, Block.CuivreMartele);
            Block3(10, 19, 27, 32, 10, 16, Block.PierreForgee);
            Block3(11, 18, 33, 35, 11, 15, Block.CuivreOxyde);
            Block3(13, 16, 36, 37, 12, 14, Block.CuivreOxyde);
            Brazier(side * 14, g + 38, ShaftZ + 13);
            // Les vantaux de fer, grands ouverts.
            Block3(9, 9, 1, 18, 11, 16, Block.FerForge);
            Block3(9, 9, 6, 6, 11, 16, Block.CuivreMartele);
            Block3(9, 9, 13, 13, 11, 16, Block.CuivreMartele);
            // La garde de pierre : une tête casquée sur chaque pylône.
            Guard(side * 15, g, ShaftZ + 18);
            Lamp(side * 6, g + 1, ShaftZ + 22, 4);
            Brazier(side * 8, g + 1, ShaftZ + 30);
        }
        Fill(-10, g + 20, ShaftZ + 9, 10, g + 29, ShaftZ + 17, Block.PierreForgee);
        Fill(-10, g + 21, ShaftZ + 9, 10, g + 21, ShaftZ + 17, Block.PierreRunique);
        Fill(-10, g + 30, ShaftZ + 10, 10, g + 30, ShaftZ + 16, Block.CuivreOxyde);
        // L'arc du passage.
        foreach (var side in (int[])[-1, 1])
            for (var k = 0; k < 4; k++)
                Fill(side * (8 - k) - (side > 0 ? 0 : 0), g + 19 - 3 + k, ShaftZ + 9, side * (8 - k), g + 19, ShaftZ + 17, Block.PierreForgee);
        // L'emblème : un pic et un marteau croisés, au-dessus d'une braise.
        for (var k = -4; k <= 4; k++)
        {
            Set(k, g + 25 + k / 2 * 1, ShaftZ + 18, Block.Dorure);
            Set(k, g + 25 - k / 2, ShaftZ + 18, Block.Dorure);
        }
        Fill(3, g + 26, ShaftZ + 18, 5, g + 28, ShaftZ + 18, Block.CuivreMartele);
        Fill(-5, g + 27, ShaftZ + 18, -2, g + 27, ShaftZ + 18, Block.CuivreMartele);
        Fill(-1, g + 21, ShaftZ + 18, 1, g + 22, ShaftZ + 18, Block.Braises);
        for (var x = -8; x <= 8; x += 8) Set(x, g + 31, ShaftZ + 13, Block.CristalLampe);
    }

    private void Guard(int x, int g, int z)
    {
        if (!Touches(x - 6, z - 4, x + 6, z + 6)) return;
        const int Skin = 0, Beard = 1, Helm = 2, Eye = 3;
        var s = new Sculpt();
        s.Mass((0, 16, 0), (3.6, 4, 2.4), Skin);
        s.Limb((0, 17, 2), (0, 14.5, 3.2), 0.8, 1.3, Skin);
        foreach (var k in (int[])[-1, 1])
        {
            s.Limb((k * 0.5, 13, 2.8), (k * 4, 11, 1.5), 1, 0.5, Beard);
            s.Mass((k * 1.6, 17, 2.2), (0.7, 0.6, 0.6), Eye);
        }
        s.Limb((0, 12, 1), (0, 4, 1.5), 2.6, 0.8, Beard);
        s.Mass((0, 20.8, 0), (4.2, 2.8, 3), Helm);
        s.Stone((0, 19.6, 1), (4.6, 0.6, 2.6), 0.3, Helm);
        s.Carve(_chunk, _city.X + _ox, _city.Z + _oz, _city.X + x, g, _city.Z + z, cell =>
        {
            var b = cell.Stuff switch { Beard => Block.PierrePlume, Helm => Block.CuivreOxyde, Eye => Block.Braises, _ => Block.CuivreMartele };
            return (b, b, b);
        });
    }
}
