namespace Lumera.Core;

/// <summary>
/// Les icônes des objets : des formes en volume (éclairées d'en haut à gauche), des détails,
/// et un contour sombre pour qu'elles se détachent dans le sac.
/// </summary>
public static partial class Textures
{
    /// <summary>Une petite toile : -1 est vide.</summary>
    private sealed class Sketch
    {
        private readonly int[,] _color = new int[32, 32];
        private readonly bool[,] _glow = new bool[32, 32];

        public Sketch()
        {
            for (var x = 0; x < 32; x++)
            for (var y = 0; y < 32; y++)
                _color[x, y] = -1;
        }

        public void Dot(int x, int y, int rgb, bool glow = false)
        {
            if (x is < 0 or > 31 || y is < 0 or > 31) return;
            (_color[x, y], _glow[x, y]) = (rgb, glow);
        }

        public bool Filled(int x, int y) => x is >= 0 and < 32 && y is >= 0 and < 32 && _color[x, y] >= 0;

        /// <summary>Tous les points d'une forme, peints selon leur position.</summary>
        public void Fill(Func<float, float, bool> inside, Func<int, int, int> paint, bool glow = false)
        {
            for (var x = 0; x < 32; x++)
            for (var y = 0; y < 32; y++)
                if (inside(x + 0.5f, y + 0.5f))
                    Dot(x, y, paint(x, y), glow);
        }

        /// <summary>Une boule ou un galet : la couleur s'éclaire vers le haut à gauche.</summary>
        public void Ball(float cx, float cy, float rx, float ry, int rgb, bool glow = false) =>
            Fill((x, y) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1, (x, y) =>
            {
                var light = -((x + 0.5f - cx) / rx + (y + 0.5f - cy) / ry) * 0.7f;
                return Tone(rgb, light > 0.6f ? 1.3f : light > 0.15f ? 1.12f : light > -0.35f ? 1f : light > -0.75f ? 0.82f : 0.68f);
            }, glow);

        /// <summary>Une barre épaisse d'un point à un autre, claire d'un côté, sombre de l'autre.</summary>
        public void Bar(float x0, float y0, float x1, float y1, float width, int rgb, bool glow = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = dx * dx + dy * dy;
            Fill((x, y) =>
            {
                var t = Math.Clamp(((x - x0) * dx + (y - y0) * dy) / length, 0, 1);
                float ex = x - x0 - dx * t, ey = y - y0 - dy * t;
                return ex * ex + ey * ey <= width * width / 4;
            }, (x, y) =>
            {
                // De quel côté de l'axe ? Le côté tourné vers la lumière est plus clair.
                var side = ((x + 0.5f - x0) * dy - (y + 0.5f - y0) * dx) / MathF.Sqrt(length);
                if (dy * 1 - dx * 1 < 0) side = -side;
                return Tone(rgb, side > width * 0.18f ? 0.76f : side < -width * 0.18f ? 1.22f : 1f);
            }, glow);
        }

        public void Polygon((float X, float Y)[] points, Func<int, int, int> paint, bool glow = false) =>
            Fill((x, y) =>
            {
                var inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    if (points[i].Y > y != points[j].Y > y && x < (points[j].X - points[i].X) * (y - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X)
                        inside = !inside;
                return inside;
            }, paint, glow);

        /// <summary>Recopie sur l'image, avec un contour sombre autour de ce qui est peint.</summary>
        public void Print(Image32 color, Image32 glow)
        {
            for (var x = 0; x < 32; x++)
            for (var y = 0; y < 32; y++)
            {
                if (_color[x, y] >= 0)
                {
                    color.Set(x, y, _color[x, y]);
                    if (_glow[x, y]) glow.Set(x, y, _color[x, y]);
                    continue;
                }
                color.Set(x, y, 0, 0);
                foreach (var (nx, ny) in ((int, int)[])[(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)])
                {
                    if (!Filled(nx, ny)) continue;
                    color.Set(x, y, Tone(_color[nx, ny], 0.34f));
                    break;
                }
            }
        }
    }

    private static bool DrawIcon(Tile tile, Image32 color, Image32 glow)
    {
        const int Wood = 0x8C6444, WoodLight = 0xC79F74, Leather = 0x6A422C, Stone = 0x9A9CA8, Silver = 0x4AA8FF, Gold = 0xFFD658;
        var s = new Sketch();
        uint Rnd(int x, int y, int salt = 0) => Dice(tile, 40 + salt, x, y);

        // Un manche de bois veiné, sa poignée de cuir et son pommeau.
        void Handle(float x1 = 22, float y1 = 10)
        {
            s.Bar(4.5f, 27.5f, x1, y1, 3.2f, Wood);
            for (var i = 0; i < 4; i++) s.Bar(6 + i * 1.8f, 24.5f - i * 1.8f, 7.6f + i * 1.8f, 26.1f - i * 1.8f, 1.2f, i % 2 == 0 ? Leather : 0x8A5A3C);
            s.Ball(4.6f, 27.6f, 2.2f, 2.2f, Leather);
        }

        // Un fer fin en croissant, pointu aux deux bouts, à cheval sur le haut du manche.
        void Pickaxe(int head, bool shine)
        {
            Handle(23, 9);
            const float Cx = 12, Cy = 20, Radius = 15.5f, Span = 1.05f;
            float Turn(float x, float y) => MathF.Atan2(y - Cy, x - Cx) + MathF.PI / 4;
            float Out(float x, float y) => MathF.Sqrt((x - Cx) * (x - Cx) + (y - Cy) * (y - Cy)) - Radius;
            s.Fill((x, y) =>
            {
                var t = MathF.Abs(Turn(x, y)) / Span;
                return t <= 1 && MathF.Abs(Out(x, y)) <= 0.7f + 2 * (1 - t * t);
            }, (x, y) => Tone(head, Out(x + 0.5f, y + 0.5f) > 0.8f ? 1.3f : Out(x + 0.5f, y + 0.5f) < -0.9f ? 0.72f
                : Rnd(x / 2, y / 2) % 7 == 0 ? 0.88f : 1f), shine);
            // La douille qui serre le fer, et son rivet.
            s.Bar(20.5f, 8.5f, 23.5f, 11.5f, 4.4f, Leather);
            s.Ball(22, 10, 1.3f, 1.3f, Gold);
            if (shine)
                foreach (var (x, y) in ((int, int)[])[(9, 5), (19, 7), (27, 20)]) s.Dot(x, y, 0xFFFFFF, true);
        }

        // Une hache à barbe : un tranchant évasé et courbe d'un côté du manche, un petit talon de l'autre.
        void Axe(int head)
        {
            Handle(24, 8);
            const float Half = 0.7071f;
            // « along » suit le manche vers le haut, « out » s'en écarte vers le tranchant.
            (float Along, float Out) Local(float x, float y) => ((x - 21 - (y - 11)) * Half, (-(x - 21) - (y - 11)) * Half);
            float Edge(float along) => 11.5f - (along + 1.5f) * (along + 1.5f) / 14f;
            s.Fill((x, y) =>
            {
                var (along, outward) = Local(x, y);
                if (outward is < -4 and > -6) return false;
                if (outward < 0) return outward > -4 && MathF.Abs(along) <= 2.4f;
                var top = 2.6f + outward * 0.22f;
                var bottom = -2.6f - MathF.Max(0, outward - 2) * 0.75f;
                return along <= top && along >= bottom && outward <= Edge(along);
            }, (x, y) =>
            {
                var (along, outward) = Local(x + 0.5f, y + 0.5f);
                if (outward > Edge(along) - 2) return Tone(head, 1.45f);
                return Tone(head, along > 1.5f ? 1.15f : along < -3 ? 0.78f : Rnd(x / 2, y / 2) % 6 == 0 ? 0.88f : 0.96f);
            });
            s.Bar(19, 9.5f, 22.5f, 13, 3.2f, Leather);
            s.Ball(21, 11, 1.3f, 1.3f, Gold);
        }

        // Des boîtes de couleur vues de trois quarts, comme les blocs dans le sac.
        void Volume((int Color, float X0, float Y0, float Z0, float X1, float Y1, float Z1)[] boxes)
        {
            var depth = new float[32, 32];
            for (var x = 0; x < 32; x++)
            for (var y = 0; y < 32; y++)
                depth[x, y] = float.MinValue;
            foreach (var b in boxes)
            for (var i = 0; i <= 48; i++)
            for (var j = 0; j <= 48; j++)
            {
                float u = i / 48f, v = j / 48f;
                foreach (var (x, y, z, shade) in ((float, float, float, float)[])[
                    (b.X0 + u * (b.X1 - b.X0), b.Y1, b.Z0 + v * (b.Z1 - b.Z0), 1.18f),
                    (b.X0 + u * (b.X1 - b.X0), b.Y0 + v * (b.Y1 - b.Y0), b.Z1, 0.94f),
                    (b.X1, b.Y0 + v * (b.Y1 - b.Y0), b.Z0 + u * (b.Z1 - b.Z0), 0.68f)])
                {
                    var sx = (int)(16 + (x - z) * 19);
                    var sy = (int)(17 + (x + z - 1) * 9.6f - (y - 0.45f) * 20);
                    if (sx is < 0 or > 31 || sy is < 0 or > 31 || x + y + z <= depth[sx, sy]) continue;
                    depth[sx, sy] = x + y + z;
                    s.Dot(sx, sy, Tone(b.Color, shade));
                }
            }
        }

        // Le cordon d'un talisman.
        void Cord(int light, int dark)
        {
            for (var i = 0; i < 9; i++) { s.Dot(6 + i, 1 + i, i % 2 == 0 ? light : dark); s.Dot(26 - i, 1 + i, i % 2 == 0 ? light : dark); }
        }

        // Une cape : son drap, son col, son ourlet, puis le motif de son rang.
        void Cloak(int cloth, int hem, int trim, int rank)
        {
            (float, float)[] shape = rank switch
            {
                1 => [(11, 4), (21, 4), (24, 9), (27, 29), (16, 27), (5, 29), (8, 9)],
                2 => [(10, 3), (22, 3), (26, 10), (30, 30), (23, 24), (16, 31), (9, 24), (2, 30), (6, 10)],
                _ => [(8, 1), (13, 6), (19, 6), (24, 1), (25, 10), (31, 25), (26, 24), (24, 31), (19, 25), (16, 30), (13, 25), (8, 31), (6, 24), (1, 25), (7, 10)],
            };
            s.Polygon(shape, (x, y) => Tone(cloth, (x + (y > 14 ? (x < 16 ? y / 6 : -y / 6) : 0)) % 5 == 0 ? 0.72f : x < 11 ? 1.2f : 1));
            s.Ball(16, 6.5f, 7, 3, Tone(cloth, 0.6f));
            for (var x = 1; x < 32; x++)
            for (var y = 31; y > 10; y--)
                if (s.Filled(x, y) && !s.Filled(x, y + 1)) { s.Dot(x, y, hem, true); s.Dot(x, y - 1, hem, true); break; }
            s.Ball(16, 9.5f, 2.6f, 2.6f, rank == 1 ? 0x4AA8FF : rank == 2 ? 0x58E8F8 : 0xFF8A3A, rank > 1);
            if (rank == 1)
                for (var y = 13; y < 25; y += 3) s.Dot(16, y, trim);
            else if (rank == 2)
                foreach (var (x, y) in ((float, float)[])[(12, 16), (20, 16), (16, 22)])
                    s.Polygon([(x, y - 4), (x + 2.5f, y), (x, y + 4), (x - 2.5f, y)], (px, _) => px < x ? trim : hem, true);
            else
                for (var y = 14; y < 24; y += 4)
                {
                    s.Bar(16, y + 3, 11, y, 1.6f, hem, true);
                    s.Bar(16, y + 3, 21, y, 1.6f, hem, true);
                    s.Dot(16, y + 2, trim, true);
                }
        }

        // Une paire de bottes, vues de côté, avec le revers et l'ornement de leur rang.
        void Boots(int hide, int sole, int trim, int rank)
        {
            foreach (var (dx, shade) in ((int, float)[])[(10, 0.72f), (0, 1f)])
            {
                var top = rank == 1 ? 11 : 7;
                s.Polygon([(5 + dx, top), (13 + dx, top), (13 + dx, 20), (20 + dx, 23), (20 + dx, 29), (5 + dx, 29)], (x, y) =>
                    Tone(y > 25 ? sole : y < top + 3 ? trim : hide, shade * (x < 8 + dx ? 1.2f : 1)));
                if (rank == 1)
                    for (var y = 16; y < 23; y += 3) s.Bar(10 + dx, y, 13 + dx, y + 1, 1, Tone(trim, shade));
                if (rank == 2) s.Ball(9 + dx, 16, 2.4f, 2.4f, Tone(0x2A8AE8, shade), true);
                if (rank == 3)
                {
                    for (var k = 0; k < 3; k++) s.Bar(5 + dx, 14 + k * 4, 1 + dx, 8 + k * 4, 1.8f, Tone(0xFF8A3A, shade), true);
                    s.Polygon([(9 + dx, 12), (12 + dx, 16), (9 + dx, 21), (6 + dx, 16)], (_, _) => Tone(0xFFE9A8, shade), true);
                }
            }
        }

        void Board(float x0, float y0, float x1, float y1) =>
            s.Fill((x, y) => x >= x0 && x < x1 && y >= y0 && y < y1, (x, y) =>
                Tone(WoodLight, y == (int)y0 ? 1.18f : y >= (int)y1 - 1 || x >= (int)x1 - 1 ? 0.7f : y % 4 == 3 ? 0.86f : Rnd(x / 3, y) % 6 == 0 ? 0.92f : 1f));

        void Fish(int body, int belly, int fin, bool grilled)
        {
            s.Polygon([(21, 16), (30, 8), (28, 16), (30, 25)], (x, y) => Tone(fin, (x + y) % 3 == 0 ? 0.8f : 1f));
            s.Polygon([(9, 11), (15, 5), (20, 11)], (x, y) => Tone(fin, x % 2 == 0 ? 0.82f : 1.1f));
            s.Polygon([(11, 21), (15, 27), (18, 20)], (_, _) => fin);
            s.Ball(13, 16, 11, 7, body);
            s.Fill((x, y) => y > 18 && (x - 13) * (x - 13) / 100f + (y - 16) * (y - 16) / 36f <= 1, (x, y) => Tone(belly, y > 20 ? 0.85f : 1));
            // Les écailles en arcs, ou les marques du gril.
            for (var x = 9; x < 22; x += grilled ? 4 : 3)
            for (var y = 12; y < 20; y++)
            {
                var at = x + (grilled ? (y - 12) / 2 : y is 14 or 15 or 16 ? 1 : 0);
                if (s.Filled(at, y)) s.Dot(at, y, grilled ? 0x5A2E18 : Tone(body, 0.8f));
            }
            s.Dot(5, 14, 0xFFFFFF); s.Dot(6, 14, 0x14101E); s.Dot(5, 15, 0x14101E); s.Dot(6, 15, 0x14101E);
            s.Dot(3, 18, 0x5A2E18); s.Dot(4, 18, 0x5A2E18);
        }

        // Une fiole de verre remplie, avec son bouchon.
        // Un morceau de viande avec son os.
        void Cut(int flesh, int light, int shade)
        {
            s.Bar(19, 13, 27, 5, 3.4f, 0xF4ECD8);
            s.Ball(26, 4, 2.4f, 2.4f, 0xF4ECD8); s.Ball(28.5f, 6.5f, 2.4f, 2.4f, 0xF4ECD8);
            s.Ball(14, 19, 11, 10, flesh);
            s.Ball(12, 16, 5, 3.5f, light);
            s.Ball(17, 24, 4, 2.2f, shade);
        }

        void Flask(int liquid, bool shine)
        {
            s.Ball(16, 21, 9.5f, 9, 0xC8E4F0);
            s.Fill((x, y) => y > 17 && (x - 16) * (x - 16) + (y - 21) * (y - 21) < 62, (x, y) =>
                Tone(liquid, y < 19 ? 1.35f : x < 13 ? 1.12f : x > 19 ? 0.8f : 1), shine);
            Board(13, 8, 19, 13);
            s.Fill((x, y) => x >= 12 && x < 20 && y >= 11 && y < 13, (_, _) => 0xE4F4FF);
            Board(14, 3, 18, 8);
            s.Dot(10, 18, 0xFFFFFF); s.Dot(10, 19, 0xFFFFFF); s.Dot(11, 17, 0xFFFFFF);
            s.Dot(18, 21, 0xFFFFFF, shine); s.Dot(14, 25, Tone(liquid, 1.4f), shine);
        }

        // Une épée en diagonale : lame claire sur le dessus, garde en travers, poignée de cuir.
        void Sword(int blade)
        {
            s.Bar(11, 21, 22, 10, 4.6f, blade);
            // La pointe : la lame s'effile jusqu'à un seul point, en suivant la diagonale.
            s.Fill((x, y) => x - y is >= 11 and <= 28 && Math.Abs(x + y - 31.5f) <= (28 - (x - y)) * 0.3f + 0.6f,
                (x, y) => x + y < 31 ? Tone(blade, 1.12f) : Tone(blade, 0.9f));
            s.Bar(12, 19, 27, 4, 1.2f, Tone(blade, 1.35f));
            s.Bar(5.5f, 17.5f, 14.5f, 26.5f, 2.8f, 0x9A7A34);
            s.Bar(9, 23, 4, 28, 3, Leather);
            s.Ball(3.5f, 28.5f, 2.2f, 2.2f, 0xD9B45A);
        }

        switch (tile)
        {
            case Tile.EpeeBois: Sword(WoodLight); break;
            case Tile.EpeePierre: Sword(Stone); break;
            case Tile.EpeeLunargent: Sword(Silver); break;
            case Tile.Baton:
                s.Bar(6, 27, 26, 6, 3.6f, Wood);
                s.Bar(17, 16, 14, 11, 1.8f, Wood);
                s.Ball(13.5f, 9.5f, 2.6f, 2, 0x6CC55A);
                foreach (var (x, y) in ((int, int)[])[(10, 22), (11, 21), (19, 13), (22, 10)]) s.Dot(x, y, 0x5C3F33);
                break;
            case Tile.PiocheBois: Pickaxe(WoodLight, false); break;
            case Tile.PiochePierre: Pickaxe(Stone, false); break;
            case Tile.PiocheLunargent: Pickaxe(Silver, true); break;
            case Tile.HacheBois: Axe(WoodLight); break;
            case Tile.HachePierre: Axe(Stone); break;
            case Tile.Houe:
                Handle(23, 9);
                // Un col, puis une lame plate qui redescend en équerre.
                s.Bar(22.5f, 9.5f, 15, 3.5f, 3, Stone);
                s.Polygon([(16.5f, 1.5f), (17.5f, 5), (10.5f, 13.5f), (5.5f, 9)], (x, y) => Tone(Stone, x + y < 17 ? 1.3f : y - x > -2 ? 0.8f : 1.05f));
                s.Bar(5.8f, 9, 10.5f, 13.2f, 1.6f, 0xF5ECD9);
                s.Bar(20.5f, 8, 23.5f, 11, 4, Leather);
                break;
            case Tile.Arrosoir:
                Volume(Items.WateringCan);
                foreach (var (x, y) in ((int, int)[])[(29, 19), (28, 22), (30, 24)]) { s.Dot(x, y, 0xC8F0FF, true); s.Dot(x, y + 1, 0x6FC7E0); }
                break;
            case Tile.Graines:
                foreach (var (x, y) in ((int, int)[])[(9, 9), (20, 7), (15, 16), (24, 18), (7, 22), (17, 25)])
                {
                    s.Ball(x, y, 3.4f, 2.6f, 0xD9B45A);
                    s.Dot(x - 1, y - 1, 0xFFF4C0); s.Dot(x + 1, y, 0x9A7A34); s.Dot(x + 1, y - 3, 0x6CC55A, true); s.Dot(x + 2, y - 4, 0x8FE07A, true);
                }
                break;
            case Tile.Ble:
                foreach (var (x, lean) in ((int, int)[])[(9, -4), (16, 0), (23, 4)])
                {
                    s.Bar(16, 29, x + lean / 2, 13, 1.8f, 0xB89848);
                    for (var i = 0; i < 4; i++)
                    foreach (var side in (int[])[-1, 1])
                        s.Ball(x + lean * (4 - i) / 4f + side * 1.9f, 5.5f + i * 3, 1.8f, 2.2f, i == 0 ? 0xFFF2B0 : 0xE8C45A, true);
                    s.Ball(x + lean, 3.5f, 1.5f, 2.4f, 0xFFF2B0, true);
                }
                s.Bar(11, 23, 21, 23, 2.6f, 0x4AB0A0);
                break;
            case Tile.Baie:
                s.Bar(16, 9, 19, 2, 2, 0x4A6A38);
                s.Ball(10, 7, 6, 3, 0x5AB04A);
                for (var i = 6; i < 14; i++) s.Dot(i, 7, 0x2F7A34);
                s.Ball(11, 19, 7, 7, 0xF0A03C, true); s.Ball(22, 16, 6, 6, 0xF5B44A, true); s.Ball(19, 24, 5.5f, 5.5f, 0xE8862C, true);
                foreach (var (x, y) in ((int, int)[])[(8, 16), (9, 15), (20, 13), (17, 22)]) s.Dot(x, y, 0xFFF4C8, true);
                break;
            case Tile.Galette:
                s.Ball(16, 18, 13, 9, 0xB8803C);
                s.Ball(16, 16, 13, 8.5f, 0xE0AC60);
                // Un croissant de lune cuit sur la croûte.
                s.Fill((x, y) => (x - 16) * (x - 16) + (y - 15.5f) * (y - 15.5f) * 1.6f < 40 && (x - 19) * (x - 19) + (y - 14) * (y - 14) * 1.6f > 30, (_, _) => 0xFFF0B8);
                foreach (var (x, y) in ((int, int)[])[(7, 14), (24, 13), (25, 18), (10, 20), (20, 21)]) { s.Dot(x, y, 0x8A5A28); s.Dot(x + 1, y, 0xF8D088); }
                break;
            case Tile.Duvet:
                foreach (var (x, y, r) in ((float, float, float)[])[(10, 12, 6), (21, 11, 6.5f), (9, 21, 6), (22, 21, 6.5f), (16, 8, 5), (16, 23, 6), (16, 16, 8)])
                    s.Ball(x, y, r, r, 0xE4D8F0);
                for (var i = 0; i < 14; i++)
                {
                    var (x, y) = ((int)(Rnd(i, 1) % 20) + 6, (int)(Rnd(i, 2) % 18) + 7);
                    s.Dot(x, y, 0xFFFFFF); s.Dot(x + 1, y - 1, 0xFFFFFF); s.Dot(x + 1, y + 1, 0xBCA8D8);
                }
                break;
            case Tile.Nectar: Flask(0xB070FF, true); break;
            case Tile.Baume:
                s.Ball(16, 21, 11, 8, 0x9C5A4A);
                s.Ball(16, 15, 10, 3.5f, 0x6E3A30);
                s.Ball(16, 14, 8.5f, 2.8f, 0xFFD98A, true);
                s.Ball(14, 11, 3.5f, 4, 0xFF8A4A, true); s.Ball(18, 9, 2, 3, 0xFFB060, true);
                s.Bar(6, 20, 26, 20, 2, 0xD9C878);
                s.Dot(9, 22, 0xFFF0C0); s.Dot(9, 23, 0xC89060);
                break;
            case Tile.Rappel:
                s.Polygon([(16, 2), (25, 13), (22, 25), (16, 30), (9, 24), (7, 12)], (x, y) =>
                    x < 16 ? (y < 13 ? 0x7CFFEA : x + y < 30 ? 0x38E8D0 : 0x24A898) : (y < 13 ? 0xC4A0FF : x + y < 40 ? 0x9B6CFF : 0x6A40C0), true);
                for (var y = 4; y < 29; y++) s.Dot(16, y, 0xE8FFFF, true);
                s.Bar(8, 13, 16, 16, 1.2f, 0xC8FFF4, true); s.Bar(16, 16, 24, 13, 1.2f, 0xD8C8FF, true);
                s.Dot(12, 9, 0xFFFFFF, true); s.Dot(11, 10, 0xFFFFFF, true);
                break;
            case Tile.Ragout:
                s.Ball(16, 21, 13, 8, 0x8C5C44);
                s.Ball(16, 16.5f, 12.5f, 4.5f, 0xB07A58);
                s.Ball(16, 16.5f, 10.5f, 3.2f, 0xC8582C);
                s.Ball(11, 16, 2.6f, 1.8f, 0xFFB648, true); s.Ball(19, 17, 2.8f, 1.8f, 0xB070E0); s.Ball(16, 14.5f, 2.2f, 1.6f, 0x8FD06A); s.Ball(22, 15.5f, 1.8f, 1.4f, 0xFFE9A8);
                for (var x = 6; x < 27; x += 3) s.Dot(x, 23, 0xD9C878);
                // La vapeur.
                foreach (var (x, y) in ((int, int)[])[(11, 9), (12, 8), (12, 7), (11, 6), (18, 10), (19, 9), (19, 8), (18, 7), (18, 6), (19, 5)]) s.Dot(x, y, 0xE8ECF4);
                break;
            case Tile.Ecaille:
                s.Polygon([(16, 2), (24, 7), (28, 15), (24, 24), (16, 30), (8, 24), (4, 15), (8, 7)], (x, y) =>
                {
                    var ring = (int)(MathF.Sqrt((x - 16) * (x - 16) + (y - 30) * (y - 30)) / 4);
                    return Tone(ring % 2 == 0 ? 0xB4222E : 0xD8483A, x < 12 && y < 16 ? 1.2f : x > 21 ? 0.75f : 1);
                });
                s.Bar(16, 4, 16, 26, 1.6f, 0xFF8A3A, true);
                for (var i = 0; i < 3; i++) { s.Bar(16, 12 + i * 5, 9, 8 + i * 5, 1, 0xFFB648, true); s.Bar(16, 12 + i * 5, 23, 8 + i * 5, 1, 0xFFB648, true); }
                break;
            case Tile.CapeLunargent: Cloak(0x8FB4E0, 0xD8E8FF, 0xF5FAFF, 1); break;
            case Tile.CapeCristal: Cloak(0x6A3AA8, 0x58E8F8, 0xC8FFFF, 2); break;
            case Tile.CapeCarmine: Cloak(0xB0202C, 0xFF8A3A, 0xFFE9A8, 3); break;
            case Tile.BottesCuir: Boots(0x9A5E34, 0x6A422C, 0xD9B878, 1); break;
            case Tile.BottesLunargent: Boots(0x8FB4E0, 0x3A5A90, 0xF5FAFF, 2); break;
            case Tile.BottesCarmine: Boots(0xB0202C, 0x3A1420, 0xFFB648, 3); break;
            case Tile.TalismanCuir:
                Cord(0x8A5A3C, 0x5A3820);
                s.Ball(16, 20, 9, 9, 0xA86C3C);
                s.Ball(16, 20, 6.5f, 6.5f, 0x6A422C);
                s.Polygon([(13, 15), (19, 16), (18, 21), (14, 26), (15, 21)], (x, _) => x < 16 ? 0xFFF8E8 : 0xC8B890);
                break;
            case Tile.TalismanLunargent:
                Cord(0xF5FAFF, 0x8FB4E0);
                s.Polygon([(16, 9), (27, 20), (16, 31), (5, 20)], (x, y) => Tone(0xC8D8F4, x + y < 34 ? 1.15f : x > 19 ? 0.7f : 0.9f));
                s.Ball(16, 20, 5.5f, 5.5f, 0x2A8AE8, true);
                s.Ball(14.5f, 18.5f, 2, 2, 0xD8F4FF, true);
                foreach (var (x, y) in ((int, int)[])[(16, 11), (16, 29), (7, 20), (25, 20)]) s.Ball(x, y, 1.4f, 1.4f, 0x8FFFF0, true);
                break;
            case Tile.ReliqueDorrun:
                // Une tête de pierre aux yeux clos, sur son socle, avec sa rune qui veille.
                s.Polygon([(7, 27), (25, 27), (27, 31), (5, 31)], (x, y) => y == 27 ? 0x8A8078 : 0x5A524E);
                s.Ball(16, 16, 10, 12, 0xA89890);
                s.Bar(7, 11, 25, 11, 3, 0x7A6C68);
                s.Bar(10, 16, 14, 17, 1.6f, 0x3A2E30);
                s.Bar(18, 17, 22, 16, 1.6f, 0x3A2E30);
                s.Bar(16, 16, 16, 21, 2.4f, 0xC0B0A4);
                s.Bar(12, 24, 20, 24, 1.4f, 0x5A4A48);
                s.Polygon([(16, 4), (19, 7), (16, 10), (13, 7)], (x, _) => x < 16 ? 0xC8FFF4 : 0x38E8D0, true);
                break;
            case Tile.TalismanAmbre:
                Cord(0xFFD658, 0xA87828);
                for (var i = 0; i < 8; i++)
                {
                    var a = i / 8f * MathF.Tau;
                    s.Ball(16 + MathF.Cos(a) * 9, 20 + MathF.Sin(a) * 9, 2.4f, 2.4f, i % 2 == 0 ? 0xFFD658 : 0x58E8F8, i % 2 == 1);
                }
                s.Ball(16, 20, 8, 8, 0xD87818);
                s.Ball(16, 20, 5, 5, 0xFFA828, true);
                s.Ball(14, 18, 2.2f, 2.2f, 0xFFF0B0, true);
                break;
            case Tile.ViandeCrue: Cut(0xC8485A, 0xF0A0A8, 0x8C2C3C); break;
            case Tile.ViandeCuite:
                Cut(0x9A5A30, 0xD89A58, 0x5A3018);
                foreach (var (x, y) in ((int, int)[])[(11, 14), (15, 17), (19, 20)]) s.Bar(x - 2, y + 3, x + 3, y - 2, 1.4f, 0x4A2814);
                break;
            case Tile.Cuir:
                s.Polygon([(6, 4), (12, 7), (20, 7), (26, 4), (28, 10), (24, 15), (28, 24), (23, 29), (19, 25), (13, 25), (9, 29), (4, 24), (8, 15), (4, 10)],
                    (x, y) => Rnd(x, y) % 7 == 0 ? 0x8A5430 : x + y < 26 ? 0xC08450 : 0xA86C3C);
                for (var x = 10; x < 23; x += 3) { s.Dot(x, 11, 0xF0D0A0); s.Dot(x, 21, 0xF0D0A0); }
                break;
            case Tile.Plume:
                s.Polygon([(26, 3), (27, 11), (22, 19), (13, 25), (9, 23), (10, 15), (17, 7)],
                    (x, y) => (x + y) % 4 == 0 ? 0x8AB8E0 : x + y < 30 ? 0xF4F8FF : 0xB8D8F4);
                s.Bar(5, 29, 24, 6, 1.4f, 0xE8D8A0);
                break;
            case Tile.Ecailles:
                foreach (var (x, y) in ((float, float)[])[(11, 11), (21, 11), (16, 19)])
                {
                    s.Ball(x, y, 6.5f, 8, 0x3AA890);
                    s.Ball(x - 1, y - 2, 3, 4, 0x78D8B8);
                }
                break;
            case Tile.Croc:
                s.Polygon([(8, 5), (20, 6), (24, 12), (22, 20), (15, 28), (17, 19), (14, 13), (9, 11)],
                    (x, y) => x + y < 27 ? 0xFFF8E8 : x > 19 ? 0xC8B890 : 0xEADFC0);
                s.Bar(8, 7, 20, 8, 3, 0x8A6A48);
                break;
            case Tile.Poisson: Fish(0x9FD0F0, 0xE8F6FF, 0x8A6CE0, false); break;
            case Tile.PoissonGrille: Fish(0xC88448, 0xF0C080, 0x7A4A2A, true); break;
            case Tile.Filet:
                Handle(15, 17);
                for (var x = 10; x < 31; x++)
                for (var y = 2; y < 22; y++)
                    if ((x - 20) * (x - 20) + (y - 11) * (y - 11) < 80 && ((x + y) % 4 == 0 || (x - y + 32) % 4 == 0)) s.Dot(x, y, 0xD8CCA0);
                s.Fill((x, y) => (x - 20.5f) * (x - 20.5f) + (y - 11.5f) * (y - 11.5f) is > 68 and < 104, (x, y) => (x + y) % 5 == 0 ? 0x8A9A4A : 0xB8A858);
                break;
            case Tile.Talisman:
                for (var i = 0; i < 9; i++) { s.Dot(6 + i, 1 + i, i % 2 == 0 ? 0xD9C878 : 0x9A8A48); s.Dot(26 - i, 1 + i, i % 2 == 0 ? 0xD9C878 : 0x9A8A48); }
                s.Ball(16, 20, 11, 11, 0xC8B058);
                s.Ball(16, 20, 8, 8, 0xA82430);
                s.Ball(16, 20, 4.5f, 4.5f, 0xFF8A3A, true);
                s.Ball(15, 19, 2, 2, 0xFFE9A8, true);
                foreach (var (x, y) in ((int, int)[])[(16, 10), (16, 30), (6, 20), (26, 20)]) s.Ball(x, y, 1.6f, 1.6f, 0xF5ECD9);
                break;
            case Tile.Cape:
                s.Polygon([(11, 4), (21, 4), (24, 9), (29, 28), (25, 25), (21, 29), (16, 25), (11, 29), (7, 25), (3, 28), (8, 9)], (x, y) =>
                    Tone(0x2B4A78, (x + (y > 14 ? (x < 16 ? y / 6 : -y / 6) : 0)) % 5 == 0 ? 0.72f : x < 11 ? 1.2f : 1));
                s.Ball(16, 5.5f, 7, 3.5f, 0x22305A);
                for (var x = 4; x < 29; x++)
                for (var y = 29; y > 10; y--)
                    if (s.Filled(x, y) && !s.Filled(x, y + 1)) { s.Dot(x, y, 0x38E8D0, true); break; }
                s.Ball(16, 9, 2.4f, 2.4f, 0xD9C878);
                foreach (var (x, y) in ((int, int)[])[(16, 15), (15, 16), (17, 16), (16, 17), (12, 21), (20, 21)]) s.Dot(x, y, 0x8FFFF0, true);
                break;
            case Tile.Grappin:
                // Un rouleau de liane et son crochet à trois dents.
                for (var i = 0; i < 40; i++)
                {
                    var a = i / 40f * MathF.Tau;
                    s.Ball(12 + MathF.Cos(a) * 7, 21 + MathF.Sin(a) * 6, 1.9f, 1.9f, i % 5 == 0 ? 0x8FFFF0 : 0x3F8F5A);
                }
                s.Bar(17, 17, 24, 9, 2, 0x56A86C);
                s.Bar(24, 9, 27, 4, 2.4f, 0xC8D4E8);
                s.Bar(24, 9, 18, 5, 2, 0xC8D4E8);
                s.Bar(24, 9, 29, 14, 2, 0xC8D4E8);
                foreach (var (x, y) in ((int, int)[])[(27, 3), (17, 4), (30, 15)]) s.Dot(x, y, 0xF5FAFF, true);
                break;
            case Tile.BottesPlume:
                foreach (var (dx, shade) in ((int, float)[])[(9, 0.75f), (0, 1f)])
                {
                    s.Polygon([(5 + dx, 8), (13 + dx, 8), (13 + dx, 20), (20 + dx, 23), (20 + dx, 28), (5 + dx, 28)], (x, y) =>
                        Tone(y > 25 ? 0xD8E4F0 : y < 11 ? 0xF5ECD9 : 0x6C8CC8, shade * (x < 8 + dx ? 1.2f : 1)));
                    for (var k = 0; k < 3; k++) s.Bar(5 + dx, 15 + k * 3, 1 + dx, 10 + k * 3, 1.4f, Tone(0xF0FAFF, shade), true);
                }
                break;
            case Tile.Flute:
                // Un roseau percé, bagué d'argent, avec son cordon et quelques notes.
                s.Bar(5, 27, 25, 7, 4.5f, 0xC9A86A);
                foreach (var t in (float[])[0.05f, 0.5f, 0.95f]) s.Ball(5 + 20 * t, 27 - 20 * t, 3, 3, 0xC8D4E8);
                for (var i = 0; i < 4; i++) s.Ball(10 + i * 3.2f, 22 - i * 3.2f, 1, 1, 0x4A3018);
                s.Bar(8, 24, 13, 30, 1, 0x38E8D0, true);
                foreach (var (x, y) in ((int, int)[])[(26, 16), (29, 4)]) { s.Ball(x, y + 4, 2, 1.6f, 0x8FFFF0, true); s.Bar(x + 1.5f, y + 4, x + 1.5f, y - 1, 1, 0x8FFFF0, true); }
                break;
            case Tile.IconeDalle:
                Board(2, 16, 30, 25);
                s.Fill((x, y) => x >= 2 && x < 30 && y >= 12 && y < 16, (x, y) => Tone(WoodLight, x % 9 == 0 ? 0.85f : 1.22f));
                break;
            case Tile.IconeEscalier:
                Board(3, 18, 29, 28);
                s.Fill((x, y) => x >= 3 && x < 17 && y >= 15 && y < 18, (_, _) => Tone(WoodLight, 1.22f));
                Board(17, 8, 29, 18);
                s.Fill((x, y) => x >= 17 && x < 29 && y >= 5 && y < 8, (_, _) => Tone(WoodLight, 1.22f));
                break;
            case Tile.ReliqueYshael:
                // Une lanterne à oreilles de renard, sa flamme rose.
                s.Polygon([(8, 11), (8, 2), (14, 9)], (x, _) => x < 10 ? 0xE86A38 : 0xFF8A50);
                s.Polygon([(24, 11), (24, 2), (18, 9)], (x, _) => x > 22 ? 0xE86A38 : 0xFF8A50);
                s.Ball(16, 18, 10, 10, 0x8A3A2A);
                s.Ball(16, 18, 7, 7.5f, 0xFF5A9C, true);
                s.Ball(16, 19, 3.5f, 4, 0xFFF0C0, true);
                s.Bar(10, 28, 22, 28, 3, 0x5A3020);
                s.Bar(16, 29, 16, 31, 2, 0xE8B45A);
                break;
            case Tile.ReliqueOume:
                // Une perle d'eau dans sa coquille.
                s.Polygon([(4, 19), (10, 30), (22, 30), (28, 19), (16, 24)], (x, y) => x % 4 == 0 ? 0x8A9AC0 : y > 26 ? 0xA8B8D8 : 0xD0DCF0);
                s.Ball(16, 14, 9.5f, 9.5f, 0x2A8AE8, true);
                s.Ball(16, 14, 6, 6, 0x58C8FF, true);
                s.Ball(13, 11, 2.4f, 2.4f, 0xF0FCFF, true);
                break;
            case Tile.ReliqueSeil:
                // Une grande plume claire sur un anneau de pierre.
                s.Polygon([(27, 2), (28, 12), (21, 22), (11, 26), (11, 18), (18, 7)],
                    (x, y) => (x + y) % 5 == 0 ? 0x58C8B0 : x + y < 30 ? 0xF4FFF8 : 0xC8FFE4, true);
                s.Bar(6, 30, 24, 8, 1.6f, 0x6A8A80);
                s.Ball(8, 28, 4, 4, 0x58C8B0, true);
                s.Ball(8, 28, 1.8f, 1.8f, 0xF4FFF8, true);
                break;
            case Tile.IconeTable:
                Board(6, 13, 10, 29); Board(22, 13, 26, 29);
                Board(2, 9, 30, 13);
                s.Fill((x, y) => x >= 3 && x < 29 && y >= 6 && y < 9, (x, _) => Tone(WoodLight, x % 8 == 0 ? 0.88f : 1.22f));
                s.Ball(12, 6, 3, 2, 0xC86A4A); s.Ball(21, 5.5f, 1.8f, 2.4f, 0xF2C46D, true);
                break;
            case Tile.IconeChaise:
                Board(19, 3, 24, 19);
                Board(9, 20, 13, 30); Board(20, 20, 24, 30);
                Board(7, 17, 25, 21);
                s.Ball(14, 16, 6, 2.4f, 0x6A4AA0);
                s.Ball(21.5f, 6, 1.5f, 1.5f, Gold);
                break;
            default:
                return false;
        }
        s.Print(color, glow);
        return true;
    }
}
