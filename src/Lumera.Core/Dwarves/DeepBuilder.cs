namespace Lumera.Core;

/// <summary>Les quartiers du sud de la cité cachée, et les boyaux qui la relient aux grottes.</summary>
internal sealed partial class DwarfBuilder
{
    private static int DeepVault(int x, int z, double rough)
    {
        foreach (var r in HiddenPlan.Rooms)
            if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)
                return r.High + (int)(rough * 2);
        return 0;
    }

    private void Quarters()
    {
        // Les murs d'abord : les passages sont percés au travers.
        RoomWalls();
        foreach (var (x0, z0, x1, z1) in HiddenPlan.Doors)
            foreach (var (x, z) in Columns(x0, z0, x1, z1))
            {
                Seal(x, z, F - 3, F - 1);
                Set(x, F, z, Block.DallageMartele);
                for (var y = F + 1; y <= F + 4; y++) Air(x, y, z);
                Set(x, F + 5, z, Block.CuivreMartele);
            }
        // La passerelle sur le gouffre, du grand circuit au pont des mines.
        Fill(-69, F, 58, -67, F, 70, Block.Planches);
        Fill(-69, F + 1, 70, -67, F + 1, 70, Block.Air);
        for (var z = 61; z <= 69; z++)
            foreach (var x in (int[])[-70, -66]) Kind(8).Put(x, F + 1, z, "Clôture");
        foreach (var x in (int[])[-70, -66])
            for (var z = 61; z <= 69; z++) Set(x, F, z, Block.Planches);
        StreetsAndLamps();
        CommonRoom();
        TavernRoom();
        Storerooms();
        Dormitory();
        MushroomFarm();
        ShopRow();
        // Le tas de minerai de la forge, à côté de la rue de l'ouest.
        Set(HiddenPlan.ForgeStore.X, F + 1, HiddenPlan.ForgeStore.Z + 2, Block.TasMinerai);
        Set(HiddenPlan.ForgeStore.X + 1, F + 1, HiddenPlan.ForgeStore.Z + 2, Block.TasMinerai);
    }

    /// <summary>Les murs des salles : un soubassement, un bandeau de cuivre et des piliers à cristaux.</summary>
    private void RoomWalls()
    {
        foreach (var r in (Room[])[HiddenPlan.Commons, HiddenPlan.Tavern, HiddenPlan.Stores, HiddenPlan.Dorms, HiddenPlan.Farm])
        {
            if (!Touches(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1)) continue;
            foreach (var (x, z) in Columns(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1))
            {
                // Le mur est la première colonne hors de la voûte ; les passages restent ouverts.
                var side = x == r.X0 - 1 || x == r.X1 + 1;
                if (!side && z != r.Z0 - 1 && z != r.Z1 + 1 || Vault(x, z) > 0) continue;
                var pillar = (side ? z - r.Z0 : x - r.X0) % 7 == 3;
                var wall = r == HiddenPlan.Tavern ? Block.Planches : r == HiddenPlan.Farm ? Block.Ardoise : Block.PierreForgee;
                for (var y = F + 1; y <= F + r.High - 1; y++)
                    Set(x, y, z, pillar ? (y == F + 5 ? Block.CristalLampe : Block.BriqueSuie)
                        : y == F + 1 ? Block.BriqueSuie : y == F + 5 ? Block.CuivreMartele : wall);
            }
        }
    }

    private void StreetsAndLamps()
    {
        foreach (var (x, z) in Columns(-7, 92, 7, 194))
            if (Vault(x, z) > 0) Set(x, F, z, x == 3 ? Block.CuivreMartele : Block.DallageMartele);
        foreach (var (x, z) in Columns(-92, 138, 118, 142))
            Set(x, F, z, z == 140 ? Block.PierreForgee : Block.DallageMartele);
        for (var z = 100; z <= 146; z += 12)
        {
            Lamp(-5, F + 1, z, 3);
            Lamp(7, F + 1, z, 3);
        }
        for (var x = -84; x <= 112; x += 14)
            if (Math.Abs(x) > 10) Lamp(x, F + 1, 137, 3);
    }

    private void CommonRoom()
    {
        var r = HiddenPlan.Commons;
        if (!Touches(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1)) return;
        var wood = Kind(8);
        foreach (var z in HiddenPlan.TableRows)
            for (var x = -40; x <= -16; x++)
            {
                wood.Put(x, F + 1, z, "Table");
                if (x % 5 == 0) wood.Put(x, F + 2, z, "Bougies");
            }
        // Le grand âtre au fond, et les lustres.
        Fill(-44, F + 1, 110, -43, F + 6, 122, Block.BriqueSuie);
        Fill(-43, F + 1, 113, -43, F + 3, 119, Block.Air);
        Fill(-44, F + 1, 113, -44, F + 1, 119, Block.Braises);
        foreach (var (x, z) in ((int, int)[])[(-34, 108), (-22, 108), (-34, 124), (-22, 124)]) Chandelier(x, z, F + 8);
    }

    private void TavernRoom()
    {
        var r = HiddenPlan.Tavern;
        if (!Touches(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1)) return;
        var wood = Kind(8);
        foreach (var (x, z) in Columns(r.X0, r.Z0, r.X1, r.Z1)) Set(x, F, z, Block.Planches);
        foreach (var z in HiddenPlan.TableRows)
            for (var x = 16; x <= 32; x += 4)
            {
                wood.Put(x, F + 1, z, "Table");
                wood.Put(x + 1, F + 1, z, "Table");
                wood.Put(x, F + 2, z, "Bougies");
            }
        // Le comptoir, les tonneaux, l'enseigne de braise.
        for (var z = 104; z <= 128; z++)
        {
            wood.Put(38, F + 1, z, "Planches");
            if (z % 3 == 0) wood.Put(38, F + 2, z, "Bougies");
            wood.Put(43, F + 1, z, "Tonneau");
            if (z % 2 == 0) wood.Put(43, F + 2, z, "Tonneau");
        }
        foreach (var (x, z) in ((int, int)[])[(18, 108), (30, 108), (18, 124), (30, 124)]) Chandelier(x, z, F + 7);
    }

    private void Storerooms()
    {
        var r = HiddenPlan.Stores;
        if (!Touches(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1)) return;
        var wood = Kind(8);
        foreach (var z in (int[])[112, 120, 128, 133])
            for (var x = -94; x <= -50; x++)
            {
                if (Math.Abs(x + 72) <= 2 || x % 9 == 0) continue;
                var roll = Dice(x, z, 7, 4) % 6;
                if (roll == 0) Set(x, F + 1, z, Block.TasMinerai);
                else if (roll < 4)
                {
                    wood.Put(x, F + 1, z, roll == 1 ? "Tonneau" : "Caisse");
                    if (Dice(x, z, 8, 4) % 3 == 0) wood.Put(x, F + 2, z, "Caisse");
                }
            }
        foreach (var x in (int[])[-86, -62])
            foreach (var z in (int[])[117, 126]) Lamp(x, F + 1, z, 4);
    }

    private void Dormitory()
    {
        var r = HiddenPlan.Dorms;
        if (!Touches(r.X0 - 1, r.Z0 - 1, r.X1 + 1, r.Z1 + 1)) return;
        var wood = Kind(8);
        foreach (var (x, z) in Columns(r.X0, r.Z0, r.X1, r.Z1)) Set(x, F, z, Block.Planches);
        foreach (var (x, z) in HiddenPlan.Beds)
        {
            Set(x, F + 1, z, Beds.Foot(2));
            Set(x, F + 1, z + 1, Beds.Head(2));
            wood.Put(x + 1, F + 1, z + 1, "Caisse");
        }
        foreach (var x in (int[])[71, 73])
            foreach (var z in (int[])[113, 121, 129]) Lamp(x, F + 1, z, 3);
    }

    private void MushroomFarm()
    {
        var r = HiddenPlan.Farm;
        if (!Touches(r.X0 - 5, r.Z0 - 5, r.X1 + 5, r.Z1 + 5)) return;
        foreach (var (x, z) in Columns(r.X0, r.Z0, r.X1, r.Z1))
        {
            var lane = Math.Abs(x - 3) <= 2 || HiddenPlan.FarmLanes.Any(l => Math.Abs(z - l) <= 1) || z < 152;
            if (lane)
            {
                Set(x, F, z, Block.DallageMartele);
                continue;
            }
            Set(x, F, z, Block.MousseLueur);
            var roll = Dice(x, z, 9, 5) % 7;
            if (roll < 2 && Math.Abs(z - 168) > 2) Set(x, F + 1, z, Block.ChampignonPhare);
        }
        // Quelques champignons géants, plus hauts qu'un Martelin.
        foreach (var (x, z, tall) in ((int, int, int)[])[(-34, 162, 7), (-18, 188, 6), (24, 188, 8), (36, 162, 6), (-36, 186, 5), (16, 162, 5)])
        {
            if (!Touches(x - 3, z - 3, x + 3, z + 3)) continue;
            Fill(x, F + 1, z, x, F + tall, z, Block.Calcaire);
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
            {
                var d = dx * dx + dz * dz;
                if (d <= 10) Set(x + dx, F + tall + 1, z + dz, Block.ChapeauLueur);
                if (d <= 4) Set(x + dx, F + tall + 2, z + dz, Block.ChapeauLueur);
            }
        }
    }

    private void ShopRow()
    {
        var wood = Kind(8);
        foreach (var (sx, goods) in HiddenPlan.ShopFronts)
        {
            if (!Touches(sx - 7, 147, sx + 7, 162)) continue;
            var wall = goods is DwarfGoods.Outils or DwarfGoods.Minerais ? Block.BriqueSuie : Block.PierreForgee;
            // La devanture est ouverte sur la rue : trois murs, un bandeau de cuivre et une enseigne.
            Fill(sx - 7, F + 1, 150, sx - 7, F + 6, 160, wall);
            Fill(sx + 7, F + 1, 150, sx + 7, F + 6, 160, wall);
            Fill(sx - 7, F + 1, 160, sx + 7, F + 6, 160, wall);
            Fill(sx - 7, F + 6, 150, sx + 7, F + 6, 150, Block.CuivreMartele);
            Set(sx, F + 7, 150, goods switch
            {
                DwarfGoods.Minerais => Block.TasMinerai, DwarfGoods.Outils => Block.Enclume,
                DwarfGoods.Lampes => Block.CristalLampe, _ => Block.ChampignonPhare,
            });
            Stall(sx, 154, 2, goods);
            for (var x = sx - 5; x <= sx + 5; x += 2)
                wood.Put(x, F + 1, 159, goods is DwarfGoods.Vivres or DwarfGoods.Lampes ? "Tonneau" : "Caisse");
            Set(sx - 6, F + 3, 151, Block.LanterneMine);
            Set(sx - 6, F + 2, 151, wall);
        }
    }

    /// <summary>
    /// Les boyaux : étroits, tortueux, sans rien de bâti à leur sortie. On n'y trouve que des restes :
    /// quelques rails abandonnés, une lanterne oubliée.
    /// </summary>
    private void Burrows()
    {
        foreach (var path in _city.Burrows)
        {
            var near = path.Select((p, i) => (X: p.X - _city.X, p.Y, Z: p.Z - _city.Z, I: i))
                .Where(p => Touches(p.X - 2, p.Z - 2, p.X + 3, p.Z + 3)).ToList();
            foreach (var p in near)
            {
                foreach (var (x, z) in Columns(p.X - 1, p.Z - 1, p.X + 2, p.Z + 2))
                for (var y = p.Y - 1; y <= p.Y + 3; y++)
                    if (Get(x, y, z) == Block.Lave) Set(x, y, z, Block.Basalte);
                foreach (var (x, z) in Columns(p.X, p.Z, p.X + 1, p.Z + 1)) Seal(x, z, p.Y - 1, p.Y - 1);
            }
            foreach (var p in near)
                foreach (var (x, z) in Columns(p.X, p.Z, p.X + 1, p.Z + 1))
                    for (var y = p.Y; y <= p.Y + 2; y++) Air(x, y, z);
            foreach (var p in near)
            {
                // Les restes, posés là où le sol tient.
                if (!Blocks.IsOpaque(Get(p.X, p.Y - 1, p.Z))) continue;
                var along = p.I + 1 < path.Count && path[p.I + 1].X != path[p.I].X;
                if (p.I % 41 is >= 20 and <= 26 && p.I != 23 && path[Math.Max(0, p.I - 1)].Y == p.Y)
                    Set(p.X, p.Y, p.Z, along ? Block.RailEO : Block.Rail);
                else if (p.I % 57 == 30) Set(p.X + (along ? 0 : 1), p.Y, p.Z + (along ? 1 : 0), Block.LanterneMine);
            }
        }
    }
}
