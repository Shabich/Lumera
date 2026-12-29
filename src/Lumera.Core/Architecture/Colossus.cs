namespace Lumera.Core;

/// <summary>Le colosse du veilleur endormi : une tête sculptée aux yeux clos, son anneau brisé, ses mains et sa colonnade.</summary>
public sealed partial class TerrainGenerator
{
    private void Statue(Chunk chunk, int ox, int oz, Ruin r)
    {
        // Le monument flotte au-dessus du point le plus haut alentour : il ne creuse plus le terrain.
        var h = Hover(r);
        var moon = RuinPlan(chunk, ox, oz, r, h);
        var white = moon.At(0, 0, 0, otherFamily: 7);
        var night = moon.At(0, 0, 0, otherFamily: 5);
        var bronze = moon.At(0, 0, 0, otherFamily: 2);
        uint Roll(int x, int y, int z) => (uint)(Noise.Hash(Seed + 93, r.X + x, y, r.Z + z) % 1000);

        // Le parvis rond : cercles de pierre, rayons de nuit, et l'herbe qui revient.
        for (var dz = -15; dz <= 15; dz++)
        for (var dx = -15; dx <= 15; dx++)
        {
            var d = dx * dx + dz * dz;
            if (d > 225) continue;
            Underside(chunk, ox, oz, r.X + dx, r.Z + dz, h - 1, d);
            if (d > 130 && Roll(dx, 0, dz) < (d - 130) * 9) { moon.Raw(dx, 0, dz, Block.Mousse); continue; }
            if (d is >= 196 and <= 216) bronze.Put(dx, 0, dz, "Frise");
            else if (d is >= 100 and <= 120) white.Put(dx, 0, dz, "Mosaïque");
            else if (dx == 0 || Math.Abs(dx) == Math.Abs(dz)) night.Put(dx, 0, dz, "Grandes dalles");
            else moon.Put(dx, 0, dz, (dx + dz) % 2 == 0 ? "Carrelage" : "Grandes dalles");
        }

        // Le grand anneau dressé derrière la tête ; un quart est tombé.
        const int RingY = 17, RingZ = -8;
        for (var y = 0; y <= 31; y++)
        for (var dx = -15; dx <= 15; dx++)
        {
            var ry = y - RingY;
            var d = dx * dx + ry * ry;
            if (d is < 130 or > 182) continue;
            if (dx > 4 && ry > 3 && dx + ry < 22) continue;
            var inner = d < 146;
            for (var dz = 0; dz <= 1; dz++)
                if (inner) bronze.Put(dx, y, RingZ - dz, "Pierre polie");
                else bronze.Put(dx, y, RingZ - dz, Roll(dx, y, dz) < 90 ? "Briques fissurées" : "Briques");
        }
        // Huit gemmes sur l'anneau, et les pointes du soleil.
        foreach (var (x, y) in ((int, int)[])[(0, 13), (-13, 0), (-9, 9), (-9, -9), (13, 0), (9, -9)])
        {
            moon.Raw(x, RingY + y, RingZ + 1, Block.Cristal);
            var (px, py) = (x == 0 ? 0 : Math.Sign(x), y == 0 ? 0 : Math.Sign(y));
            for (var k = 1; k <= 2; k++)
                if (RingY + y + py * (k + 1) > 0) bronze.Put(x + px * (k + 1), RingY + y + py * (k + 1), RingZ, k == 2 ? "Borne" : "Pierre ciselée");
        }

        // La tête : un ovale allongé, le menton plus étroit.
        const int HeadY = 15, HeadZ = -3, Ry = 10, Rz = 6;
        static int Width(int ry) => ry < -5 ? 6 + (ry + 5) / 2 : 7;
        static bool Inside(int x, int ry, int z)
        {
            long rx = Width(ry);
            long a = rx * rx, b = Ry * Ry + 6, c = Rz * Rz + 4;
            return x * x * b * c + ry * ry * a * c + z * z * a * b <= a * b * c;
        }
        // La surface du visage à cet endroit, ou null hors de la tête.
        static int? Face(int x, int ry)
        {
            for (var z = Rz + 1; z >= 0; z--)
                if (Inside(x, ry, z)) return HeadZ + z;
            return null;
        }
        // Le crâne s'est ouvert du côté droit.
        bool Broken(int x, int ry, int z) => x + ry + (int)(Roll(x, ry, z) % 2) >= 11 && ry > 3;

        for (var ry = -Ry - 1; ry <= Ry + 1; ry++)
        for (var z = -Rz - 1; z <= Rz + 1; z++)
        for (var x = -8; x <= 8; x++)
        {
            var y = HeadY + ry;
            if (y < 1 || !Inside(x, ry, z) || Broken(x, ry, z)) continue;
            var roll = Roll(x, y, z);
            if (z < 0 && roll < 260) moon.Put(x, y, HeadZ + z, "Briques moussues");
            else white.Put(x, y, HeadZ + z, roll < 45 ? "Briques fissurées" : z < -2 ? "Grandes dalles" : "Pierre polie");
        }
        // Dans la brèche : un cœur de cristal et des glyphes.
        for (var x = 1; x <= 4; x++)
        for (var y = HeadY + 3; y <= HeadY + 5; y++)
        {
            moon.Raw(x, y, HeadZ, Block.Glyphe);
            if ((x + y) % 2 == 0) moon.Raw(x, y + 1, HeadZ, Block.Cristal);
        }

        // Les traits, posés sur la surface.
        void Relief(int x, int ry, int depth, Architect stone, string piece)
        {
            if (Face(x, ry) is { } z && !Broken(x, ry, z - HeadZ)) stone.Put(x, HeadY + ry, z + depth, piece);
        }
        void Hollow(int x, int ry, Architect stone, string piece)
        {
            if (Face(x, ry) is not { } z) return;
            moon.Air(x, HeadY + ry, z);
            stone.Put(x, HeadY + ry, z - 1, piece);
        }
        foreach (var side in (int[])[-1, 1])
        {
            // Sourcil, paupière close cernée de nuit, et la larme de lumière.
            for (var x = 2; x <= 5; x++)
            {
                Relief(side * x, x == 5 ? 2 : 3, 1, white, "Pierre ciselée");
                Relief(side * x, 1, 0, white, "Grandes dalles");
                Relief(side * x, 0, 0, night, "Dalle (pierre polie)");
            }
            foreach (var ry in (int[])[-2, -4])
                if (Face(side * 3, ry) is { } z) moon.Raw(side * 3, HeadY + ry, z, Block.Cristal);
            // Oreilles longues et pendants de bronze.
            for (var ry = -4; ry <= 2; ry++) white.Put(side * 8, HeadY + ry, HeadZ, "Pierre ciselée");
            for (var ry = -7; ry <= -5; ry++) bronze.Put(side * 8, HeadY + ry, HeadZ, "Pierre polie");
            moon.Raw(side * 8, HeadY - 8, HeadZ, Block.Cristal);
        }
        // Le nez, long et droit ; la bouche close ; le menton.
        for (var ry = -2; ry <= 3; ry++) Relief(0, ry, 1, white, "Pierre polie");
        Relief(0, -3, 2, white, "Pierre polie");
        Relief(0, -2, 2, white, "Pierre polie");
        foreach (var x in (int[])[-1, 1]) Relief(x, -3, 1, white, "Pierre polie");
        for (var x = -2; x <= 2; x++)
        {
            Hollow(x, -5, night, "Pierre polie");
            if (Math.Abs(x) < 2) Relief(x, -6, 1, white, "Pierre ciselée");
        }
        // Le diadème de bronze et sa gemme au front.
        for (var x = -7; x <= 7; x++)
        {
            Relief(x, 5, 1, bronze, "Frise");
            Relief(x, 6, 1, bronze, x % 2 == 0 ? "Pierre ciselée" : "Pierre polie");
        }
        foreach (var (x, ry) in ((int, int)[])[(-1, 7), (0, 7), (0, 8), (-4, 7), (-4, 8), (-6, 7)]) Relief(x, ry, 1, bronze, "Pierre polie");
        if (Face(0, 6) is { } brow) moon.Raw(0, HeadY + 6, brow + 2, Block.Cristal);

        // Le collier, à demi enfoui.
        for (var x = -10; x <= 10; x++)
        for (var z = -8; z <= 4; z++)
        {
            var d = x * x * 36 + (z + 3) * (z + 3) * 100;
            if (d is < 2300 or > 3900) continue;
            night.Put(x, 3, z, "Briques");
            if (d > 3000) bronze.Put(x, 4, z, Math.Abs(x) % 3 == 0 ? "Pierre ciselée" : "Frise");
        }

        // Deux mains sorties de terre portent la vasque.
        foreach (var side in (int[])[-1, 1])
        {
            for (var z = 7; z <= 11; z++)
            {
                for (var y = 1; y <= 2; y++) white.Put(side * 4, y, z, "Pierre polie");
                white.Put(side * 5, 1, z, "Grandes dalles");
                // Les doigts se referment sur le bord.
                if (z % 2 == 1)
                {
                    white.Put(side * 4, 3, z, "Pierre polie");
                    white.Put(side * 3, 4, z, "Pierre ciselée");
                }
            }
            for (var y = 1; y <= 3; y++) white.Put(side * 4, y, 6, "Pierre polie");
            white.Put(side * 3, 3, 6, "Pierre polie");
        }
        for (var z = 7; z <= 11; z++)
        for (var x = -3; x <= 3; x++)
        {
            var rim = Math.Abs(x) == 3 || z is 7 or 11;
            bronze.Put(x, 2, z, "Pierre polie");
            if (rim) bronze.Put(x, 3, z, "Frise");
            else moon.Raw(x, 3, z, Block.Eau);
        }
        for (var y = 3; y <= 4; y++) moon.Raw(0, y, 9, Block.Cristal);

        // La colonnade en arc : des colonnes debout, d'autres brisées.
        (int X, int Z, int Tall)[] columns =
            [(-13, 6, 9), (-14, -1, 4), (-12, -8, 11), (13, 6, 3), (14, -1, 10), (12, -8, 6), (-9, 12, 3), (9, 12, 7)];
        foreach (var (x, z, tall) in columns)
        {
            night.Put(x, 1, z, "Socle de colonne");
            for (var y = 2; y <= tall; y++) white.Put(x, y, z, "Colonne cannelée");
            if (tall >= 6)
            {
                white.Put(x, tall + 1, z, "Chapiteau");
                moon.Put(x, tall + 2, z, tall >= 9 ? "Grappe de cristaux" : "Brasero");
                for (var y = tall; y > tall - 3 - (int)(Roll(x, 0, z) % 3); y--) moon.Put(x, y, z + 1, "Liane");
            }
            else moon.Put(x, tall + 1, z, "Dalle (briques)");
        }

        // Les lianes de l'anneau, les buissons et les éclats tombés.
        for (var x = -12; x <= 3; x += 3)
        {
            var top = RingY + (int)Math.Sqrt(Math.Max(0, 130 - x * x));
            for (var k = 1; k <= 3 + (int)(Roll(x, 1, 0) % 5); k++) moon.Put(x, top - k, RingZ + 1, "Liane");
        }
        for (var i = 0; i < 70; i++)
        {
            var roll = Noise.Hash(Seed + 98, r.X, i, r.Z);
            int x = (int)(roll % 29) - 14, z = (int)((roll >> 8) % 29) - 14;
            var d = x * x + z * z;
            if (d < 90 || d > 210 || Math.Abs(x) < 6 && z > 0) continue;
            if (i % 4 == 0) moon.Put(x, 1, z, "Rocher");
            else if (i % 4 == 1) white.Put(x, 1, z, "Dalle (briques)");
            else moon.Raw(x, 1, z, i % 4 == 2 ? Block.Feuillage : Block.HerbeLueur);
        }
        // Un gros morceau de l'anneau et un du crâne, au sol.
        foreach (var (x, y, z) in ((int, int, int)[])[(10, 1, -3), (11, 1, -3), (11, 2, -3), (12, 1, -2), (11, 1, -4), (10, 1, 2), (11, 1, 2), (10, 2, 2)])
            if (z < 0) bronze.Put(x, y, z, "Briques");
            else white.Put(x, y, z, "Pierre polie");

        // Sous la tête, qui lévite elle aussi : un fil de cristaux.
        for (var y = 1; y <= 3; y += 2) moon.Raw(0, y, HeadZ, Block.Cristal);
        FloatingDebris(chunk, ox, oz, r, h);
    }

    /// <summary>La hauteur du parvis : huit blocs au-dessus du plus haut point qu'il recouvre.</summary>
    public int Hover(Ruin r)
    {
        var top = r.Ground;
        for (var dz = -16; dz <= 16; dz += 4)
        for (var dx = -16; dx <= 16; dx += 4)
            top = Math.Max(top, HeightAt(r.X + dx, r.Z + dz));
        return top + 8;
    }

    /// <summary>Le rocher sous le parvis, en pointe, avec ses racines pendantes et ses cristaux.</summary>
    private void Underside(Chunk chunk, int ox, int oz, int wx, int wz, int top, int d)
    {
        var roll = Noise.Hash(Seed + 99, wx, 0, wz);
        var depth = 1 + (225 - d) * (225 - d) / 3600 + (int)(roll % 3);
        for (var y = top; y > top - depth; y--)
            Put(chunk, wx - ox, y, wz - oz,
                y > top - 2 ? RuinStone(wx, y, wz, 70) : Noise.Value3(Seed + 99, wx, y, wz, 4) < 24000 ? Block.Mousse : Block.Pierre);
        if ((roll >> 8) % 11 != 0) return;
        var hang = 2 + (int)((roll >> 16) % 6);
        for (var k = 0; k < hang; k++) Put(chunk, wx - ox, top - depth - k, wz - oz, Block.Liane);
        if ((roll >> 24) % 4 == 0) Put(chunk, wx - ox, top - depth - hang, wz - oz, Block.Cristal);
    }

    /// <summary>Les éclats en suspension autour, et l'escalier de pierres flottantes qui monte jusqu'au parvis.</summary>
    private void FloatingDebris(Chunk chunk, int ox, int oz, Ruin r, int h)
    {
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        for (var i = 0; i < 16; i++)
        {
            var roll = Noise.Hash(Seed + 100, r.X, i, r.Z);
            var angle = i * Math.Tau / 16 + (roll % 100) / 300.0;
            var far = 17.0;
            int x = r.X + (int)Math.Round(Math.Cos(angle) * far), z = r.Z + (int)Math.Round(Math.Sin(angle) * far);
            var y = h - 3 + (int)((roll >> 8) % 22);
            Set(x, y, z, RuinStone(x, y, z, 60));
            if (i % 2 == 0) Set(x, y - 1, z, Block.Pierre);
            if (i % 3 == 0) Set(x, y + 1, z, Block.Cristal);
            if (i % 4 == 1) Set(x - Math.Sign(x - r.X), y, z, Block.Mousse);
        }
        // Une pierre tous les deux ou trois pas, chacune un bloc plus bas, jusqu'à toucher terre.
        for (var k = 0; k < 60; k++)
        {
            var angle = Math.PI / 2 + k * 0.16;
            int x = r.X + (int)Math.Round(Math.Cos(angle) * 16), z = r.Z + (int)Math.Round(Math.Sin(angle) * 16);
            var y = h - k;
            for (var dz = 0; dz <= 1; dz++)
            for (var dx = 0; dx <= 1; dx++)
                Set(x + dx, y, z + dz, RuinStone(x + dx, y, z + dz, 30));
            if (y <= HeightAt(x, z) + 1) break;
        }
    }
}
