namespace Lumera.Core;

/// <summary>Les textures du catalogue, peintes par le code. Le dessin change d'une famille à l'autre.</summary>
public static partial class Kit
{
    /// <summary>Le motif de mosaïque de chaque pays : trois rangées de trois carreaux, du centre vers le bord.</summary>
    private static readonly string[] MosaicQuarters =
    [
        "###" + "#.." + "#.#", // prés : fleur
        "###" + "#.." + "#..", // jungle : grande croix
        "###" + "##." + "#..", // ambre : losange
        "..#" + "..#" + "##.", // brume : anneau
        "###" + "..." + "##.", // lacs : vagues
        "#.." + ".#." + "..#", // violet : étoile en diagonale
        "##." + "#.#" + ".##", // nacre : coquillage
        ".#." + "###" + ".#.", // nuage : petites croix
        "#.." + "##." + "###", // granit : montagne
        "#.#" + "..." + "#.#", // lune : glyphe
    ];

    internal static void Paint(Tile tile, Image32 color, Image32 glow)
    {
        var index = (int)tile - FirstTile;
        var f = Families[index / Mats];
        var mat = (Mat)(index % Mats);
        uint Rnd(int x, int y, int salt = 0) => Noise.Hash(900 + index, x, y, salt);

        static int Tone(int rgb, float by) =>
            (Math.Clamp((int)(((rgb >> 16) & 255) * by), 0, 255) << 16) |
            (Math.Clamp((int)(((rgb >> 8) & 255) * by), 0, 255) << 8) |
            Math.Clamp((int)((rgb & 255) * by), 0, 255);
        static int Mix(int a, int b, float t) =>
            ((int)(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t) << 16) |
            ((int)(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t) << 8) |
            (int)((a & 255) * (1 - t) + (b & 255) * t);

        void Put(int x, int y, int rgb, bool shine = false, int alpha = 255)
        {
            if ((uint)x >= 32 || (uint)y >= 32) return;
            color.Set(x, y, rgb, alpha);
            if (shine) glow.Set(x, y, rgb);
        }
        void Each(Func<int, int, int> paint)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                Put(x, y, paint(x, y));
        }
        void Clear()
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                Put(x, y, 0, alpha: 0);
        }
        // Le grain : des taches larges et un piqué fin, pour que rien ne soit uni.
        int Grain(int x, int y, int rgb, float force = 1) =>
            Tone(rgb, 1 + ((int)(Rnd(x / 4, y / 4, 1) % 9) - 4) * 0.022f * force + ((int)(Rnd(x, y, 2) % 7) - 3) * 0.018f * force);
        // Une pierre en relief dans un rectangle, avec son joint autour.
        void Stone(int x0, int y0, int w, int h, int rgb, float bevel = 1)
        {
            for (var y = y0; y < y0 + h; y++)
            for (var x = x0; x < x0 + w; x++)
            {
                int px = (x + 64) % 32, py = (y + 64) % 32;
                if (x == x0 || y == y0) { Put(px, py, Grain(px, py, f.Joint)); continue; }
                var by = 1f;
                if (x == x0 + 1 || y == y0 + 1) by = 1 + 0.18f * bevel;
                if (x == x0 + w - 1 || y == y0 + h - 1) by = 1 - 0.22f * bevel;
                Put(px, py, Grain(px, py, Tone(rgb, by)));
            }
        }
        void Bricks(int w, int h, int shift, float spread)
        {
            for (var row = 0; row * h < 32; row++)
            for (var k = -1; k * w < 32; k++)
                Stone(k * w + (row % 2) * shift, row * h, w, h, Tone(f.Rock, 1 + ((int)(Rnd(k & 7, row, 3) % 7) - 3) * spread));
        }
        // L'emblème de la famille : dix dessins différents, dans un carré de rayon r autour du centre.
        bool Emblem(float x, float y, float r)
        {
            var (ax, ay) = (Math.Abs(x), Math.Abs(y));
            var d = MathF.Sqrt(x * x + y * y);
            var angle = MathF.Atan2(y, x);
            return f.Index switch
            {
                0 => d < r * (0.45f + 0.5f * Math.Abs(MathF.Cos(angle * 2.5f))),                       // fleur à cinq pétales
                1 => ax / r + MathF.Pow(ay / r, 2) < 0.75f || (ax < 1 && ay < r),                      // grande feuille
                2 => ay + ax * 1.2f < r * 1.1f && !(ay < r * 0.25f && ax < r * 0.2f),                  // losange de braise
                3 => Math.Abs(d - r * 0.75f) < 1.3f && !(y > r * 0.3f && x > 0) || d < 2,              // spirale de brume
                4 => Math.Abs(y - MathF.Sin(x * 0.7f) * 2) < 1.2f || Math.Abs(y + 5 - MathF.Sin(x * 0.7f) * 2) < 1.2f && ax < r * 0.7f, // vagues
                5 => d < r * 0.9f && !(MathF.Sqrt((x - 3) * (x - 3) + (y + 2) * (y + 2)) < r * 0.75f), // croissant
                6 => d < r && (int)((angle + 3.15f) * 3.2f) % 2 == 0 && y < r * 0.5f || d < 2.5f,      // coquillage
                7 => ax < r * (1 - ay / r) * 0.45f + 0.8f && ay < r || ay < r * (1 - ax / r) * 0.45f + 0.8f && ax < r, // étoile
                8 => y > -r && y < r * 0.7f && ax < (y + r) * 0.55f && !(y > 0 && ax < 1.5f),          // montagne
                _ => d < r && d > r - 2.2f || ax < 1.2f && ay < r * 0.55f || ay < 1.2f && ax < r * 0.55f, // glyphe des veilleurs
            };
        }
        void Carve(int cx, int cy, float r, int rgb, bool shine = false)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
            {
                if (!Emblem(x - cx + 0.5f, y - cy + 0.5f, r)) continue;
                var edge = !Emblem(x - cx - 0.5f, y - cy - 0.5f, r) ? 1.3f : !Emblem(x - cx + 1.5f, y - cy + 1.5f, r) ? 0.72f : 1f;
                Put(x, y, Tone(rgb, edge), shine);
            }
        }
        // Le bois : des fibres qui ondulent et quelques nœuds.
        int Fiber(int along, int across, int rgb)
        {
            var wave = (int)(MathF.Sin((along + f.Index * 3) * 0.35f + across / 5) * 1.2f);
            var line = Rnd(0, across + wave, 4) % 6;
            var by = line == 0 ? 0.84f : line == 1 ? 1.1f : 1f;
            return Tone(rgb, by * (1 + ((int)(Rnd(along / 3, across, 5) % 5) - 2) * 0.025f));
        }
        void Plank(int x0, int y0, int w, int h, bool vertical)
        {
            var tone = Tone(f.Timber, 1 + ((int)(Rnd(x0 & 31, y0 & 31, 6) % 7) - 3) * 0.035f);
            for (var y = y0; y < y0 + h; y++)
            for (var x = x0; x < x0 + w; x++)
            {
                int px = (x + 64) % 32, py = (y + 64) % 32;
                var seam = x == x0 || y == y0;
                var lit = x == x0 + 1 || y == y0 + 1;
                Put(px, py, seam ? f.TimberDark : Tone(vertical ? Fiber(py, px, tone) : Fiber(px, py, tone), lit ? 1.14f : 1f));
            }
        }
        void Stem(float x0, float y0, float x1, float y1, int rgb, float width = 1)
        {
            var steps = (int)(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                var (x, y) = (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t);
                for (var w = 0; w < width; w++) Put((int)x + w, (int)y, Tone(rgb, w == 0 ? 1.1f : 0.82f));
            }
        }
        void Disc(float cx, float cy, float r, int rgb, bool shine = false)
        {
            for (var y = (int)(cy - r) - 1; y <= cy + r + 1; y++)
            for (var x = (int)(cx - r) - 1; x <= cx + r + 1; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                var light = -(x - cx + y - cy) / r;
                Put(x, y, Tone(rgb, light > 0.6f ? 1.25f : light > -0.2f ? 1.02f : 0.76f), shine);
            }
        }
        void Flower(float cx, float cy, float r)
        {
            var petals = 4 + f.Index % 3;
            for (var p = 0; p < petals; p++)
            {
                var a = p * MathF.Tau / petals + f.Index;
                Disc(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, r * 0.75f, Tone(f.Flower, p % 2 == 0 ? 1f : 0.88f), f.Index is 1 or 5 or 9);
            }
            Disc(cx, cy, r * 0.6f, f.Glow, shine: true);
        }

        switch (mat)
        {
            case Mat.Brute:
                Each((x, y) => Grain(x, y, f.Rock, 1.9f));
                // Des veines propres à la famille.
                for (var v = 0; v < 3; v++)
                {
                    float x = Rnd(v, 0, 7) % 32, y = Rnd(v, 1, 7) % 32;
                    for (var i = 0; i < 14; i++)
                    {
                        Put((int)x & 31, (int)y & 31, Mix(f.Rock, f.Accent, 0.45f));
                        x += (f.Index % 3) - 1 + (Rnd(v, i, 8) % 3 - 1f);
                        y += 1;
                    }
                }
                break;
            case Mat.Paves:
            {
                // Des galets : chaque pixel appartient à la graine la plus proche.
                Span<(float X, float Y)> seeds = stackalloc (float, float)[11];
                for (var i = 0; i < seeds.Length; i++) seeds[i] = (Rnd(i, 0, 9) % 32, Rnd(i, 1, 9) % 32);
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    float best = 1e9f, second = 1e9f, dx0 = 0, dy0 = 0;
                    var who = 0;
                    for (var i = 0; i < seeds.Length; i++)
                    {
                        var dx = ((x - seeds[i].X + 48) % 32) - 16;
                        var dy = ((y - seeds[i].Y + 48) % 32) - 16;
                        var d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d < best) { second = best; best = d; who = i; dx0 = dx; dy0 = dy; }
                        else if (d < second) second = d;
                    }
                    Put(x, y, second - best < 1.4f ? Grain(x, y, f.Joint)
                        : Grain(x, y, Tone(f.Rock, 1 + (who % 5 - 2) * 0.06f - (dx0 + dy0) * 0.022f)));
                }
                break;
            }
            case Mat.Briques:
                Bricks(16, 8, 8 - f.Index % 3 * 2, 0.03f);
                break;
            case Mat.Briquettes:
                Bricks(8, 4 + f.Index % 2 * 4 / 2, 4, 0.045f);
                break;
            case Mat.GrandesDalles:
                Stone(0, 0, 32, 16, f.Rock);
                Stone(f.Index % 2 == 0 ? 0 : 10, 16, 20, 16, Tone(f.Rock, 1.05f));
                Stone(f.Index % 2 == 0 ? 20 : 30, 16, 12, 16, Tone(f.Rock, 0.93f));
                break;
            case Mat.Polie:
                Each((x, y) =>
                {
                    var edge = x == 0 || y == 0 ? 1.25f : x == 31 || y == 31 ? 0.72f : 1f;
                    var sheen = (x + y + f.Index * 5) % 41 is < 4 ? 1.1f : 1f;
                    return Tone(Grain(x, y, f.Rock, 0.5f), edge * sheen * (1.06f - y * 0.004f));
                });
                break;
            case Mat.Ciselee:
                Each((x, y) => Grain(x, y, f.Rock, 0.7f));
                for (var i = 0; i < 32; i++)
                {
                    Put(i, 0, f.Joint); Put(0, i, f.Joint); Put(i, 31, Tone(f.Rock, 0.7f)); Put(31, i, Tone(f.Rock, 0.7f));
                    if (i is < 3 or > 28) continue;
                    Put(i, 3, Tone(f.Rock, 0.7f)); Put(3, i, Tone(f.Rock, 0.7f)); Put(i, 28, Tone(f.Rock, 1.25f)); Put(28, i, Tone(f.Rock, 1.25f));
                }
                Carve(16, 16, 10, Mix(f.Rock, f.Accent, 0.55f));
                break;
            case Mat.Gravee:
                Each((x, y) => Grain(x, y, Tone(f.Rock, 0.86f), 0.8f));
                // Quatre lignes de signes, comme une écriture perdue.
                for (var row = 0; row < 4; row++)
                for (var sign = 0; sign < 5; sign++)
                {
                    int ox = 2 + sign * 6, oy = 3 + row * 7;
                    var bits = Rnd(sign, row, 10);
                    for (var i = 0; i < 12; i++)
                    {
                        if ((bits >> i & 1) == 0) continue;
                        Put(ox + i % 3, oy + i / 3, f.Glow, shine: (bits >> 20 & 3) == 0);
                        Put(ox + i % 3 + 1, oy + i / 3 + 1, Tone(f.Rock, 0.55f));
                    }
                }
                break;
            case Mat.Mosaique:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    float cx = x / 4 * 4 + 2 - 16, cy = y / 4 * 4 + 2 - 16;
                    var d = MathF.Sqrt(cx * cx + cy * cy);
                    // L'emblème est donné pour un quart, en petits carreaux à partir du centre, puis mis en miroir :
                    // il est ainsi toujours centré.
                    int i = (int)Math.Abs(cx) / 4, j = (int)Math.Abs(cy) / 4;
                    var motif = i < 3 && j < 3 && MosaicQuarters[f.Index][j * 3 + i] == '#';
                    var tint = motif ? f.Accent : d is > 11 and < 15 ? f.Fabric : d >= 15 ? f.Trim : f.Rock;
                    var by = 1 + ((int)(Rnd(x / 4, y / 4, 11) % 7) - 3) * 0.035f;
                    Put(x, y, x % 4 == 0 || y % 4 == 0 ? f.Joint : Tone(tint, x % 4 == 1 || y % 4 == 1 ? by * 1.12f : by));
                }
                break;
            case Mat.Moussue:
            case Mat.Fissuree:
                Bricks(16, 8, 8 - f.Index % 3 * 2, 0.04f);
                if (mat == Mat.Moussue)
                {
                    for (var x = 0; x < 32; x++)
                    {
                        var drop = 3 + (int)(Rnd(x / 3, 0, 12) % 9) + (int)(Rnd(x, 1, 12) % 3);
                        for (var y = 0; y < drop; y++) Put(x, y, Grain(x, y, y == drop - 1 ? Tone(f.Leaf, 0.7f) : f.Leaf, 2.4f));
                    }
                    for (var i = 0; i < 26; i++) Put((int)(Rnd(i, 2, 12) % 32), 14 + (int)(Rnd(i, 3, 12) % 18), Tone(f.Leaf, 0.9f));
                    for (var i = 0; i < 5; i++) Put((int)(Rnd(i, 4, 12) % 30) + 1, (int)(Rnd(i, 5, 12) % 8) + 1, f.Flower);
                }
                else
                    for (var c = 0; c < 4; c++)
                    {
                        float x = 3 + Rnd(c, 0, 13) % 26, y = 3 + Rnd(c, 1, 13) % 20;
                        for (var i = 0; i < 10; i++)
                        {
                            Put((int)x, (int)y, Tone(f.Joint, 0.6f));
                            Put((int)x + 1, (int)y, Tone(f.Rock, 1.2f));
                            x += Rnd(c, i, 14) % 3 - 1f;
                            y += Rnd(c, i, 15) % 2;
                        }
                    }
                break;
            case Mat.Carrelage:
                for (var ty = 0; ty < 2; ty++)
                for (var tx = 0; tx < 2; tx++)
                    Stone(tx * 16, ty * 16, 16, 16, (tx + ty) % 2 == 0 ? f.Rock : Mix(f.Rock, f.Fabric, 0.6f), 0.8f);
                Carve(8, 8, 4.5f, Mix(f.Rock, f.Accent, 0.4f));
                Carve(24, 24, 4.5f, Mix(f.Rock, f.Accent, 0.4f));
                break;
            case Mat.Frise:
                Each((x, y) => Grain(x, y, f.Rock, 0.6f));
                foreach (var (y, by) in new[] { (0, 1.3f), (1, 1.15f), (6, 0.65f), (7, 1.25f), (24, 0.65f), (25, 1.25f), (30, 0.8f), (31, 0.6f) })
                    for (var x = 0; x < 32; x++) Put(x, y, Tone(f.Rock, by));
                for (var x = 0; x < 32; x++)
                {
                    // Des perles en haut, des denticules en bas.
                    if (x % 4 is 1 or 2) { Put(x, 3, Tone(f.Rock, 1.2f)); Put(x, 4, Tone(f.Rock, 0.75f)); }
                    if (x % 6 < 3) { Put(x, 27, Tone(f.Rock, 1.15f)); Put(x, 28, Tone(f.Rock, 0.8f)); }
                }
                Carve(8, 16, 7, Mix(f.Rock, f.Accent, 0.5f));
                Carve(24, 16, 7, Mix(f.Rock, f.Accent, 0.5f));
                break;
            case Mat.Tuiles:
            {
                var roof = Mix(f.Accent, f.Rock, 0.3f);
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var row = y / 8;
                    var ox = (x + row % 2 * 4) % 8;
                    var oy = y % 8;
                    // Le bas arrondi de chaque écaille.
                    var round = oy > 4 && Math.Abs(ox - 3.5f) > 7.5f - oy + (f.Index % 2);
                    var tone = Tone(roof, 1 + ((int)(Rnd((x + row % 2 * 4) / 8 % 4, row, 16) % 7) - 3) * 0.05f);
                    Put(x, y, round || ox == 0 ? Tone(tone, 0.55f) : Tone(tone, 1.22f - oy * 0.07f));
                }
                break;
            }
            case Mat.Planches:
                for (var row = 0; row < 4; row++)
                {
                    var cut = (int)(Rnd(row, 0, 17) % 24) + 4;
                    Plank(cut, row * 8, 32, 8, false);
                    Put((cut + 2) % 32, row * 8 + 3, f.Metal());
                    Put((cut + 29) % 32, row * 8 + 3, f.Metal());
                }
                break;
            case Mat.Lambris:
                Each((x, y) => Fiber(y, x, f.Timber));
                for (var p = 0; p < 2; p++)
                for (var y = 3; y < 29; y++)
                for (var x = 3 + p * 16; x < 13 + p * 16; x++)
                {
                    var rim = x == 3 + p * 16 || y == 3 ? 0.62f : x == 12 + p * 16 || y == 28 ? 1.3f : x == 4 + p * 16 || y == 4 ? 0.8f : 1.06f;
                    Put(x, y, Tone(Fiber(y, x, f.Timber), rim));
                }
                Carve(8, 16, 4, f.TimberDark);
                Carve(24, 16, 4, f.TimberDark);
                for (var i = 0; i < 32; i++) { Put(i, 0, f.TimberDark); Put(i, 31, f.TimberDark); Put(0, i, f.TimberDark); Put(16, i, f.TimberDark); }
                break;
            case Mat.Parquet:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var column = x / 8;
                    var diagonal = column % 2 == 0 ? y + x % 8 : y - x % 8 + 8;
                    var tone = Tone(f.Timber, 1 + ((int)(Rnd(column, (diagonal + 32) / 5 % 7, 18) % 7) - 3) * 0.045f);
                    Put(x, y, x % 8 == 0 || (diagonal + 40) % 5 == 0 ? f.TimberDark : Fiber(diagonal, column * 3 + x % 8 / 2, tone));
                }
                break;
            case Mat.Ecorce:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var ridge = (x + (int)(MathF.Sin(y * 0.4f + x / 6 * 2) * 1.4f) + 32) % (5 + f.Index % 3);
                    Put(x, y, Grain(x, y, Tone(f.TimberDark, ridge == 0 ? 0.65f : ridge == 1 ? 1.45f : ridge == 2 ? 1.2f : 1f)));
                }
                for (var i = 0; i < 12; i++) Disc(Rnd(i, 0, 19) % 32, Rnd(i, 1, 19) % 32, 1.3f, Mix(f.TimberDark, f.Leaf, 0.7f));
                break;
            case Mat.BoutDeBois:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var d = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) + Rnd(x / 3, y / 3, 20) % 3 * 0.4f;
                    var edge = Math.Max(Math.Abs(x - 15.5f), Math.Abs(y - 15.5f)) > 13;
                    Put(x, y, edge ? Grain(x, y, f.TimberDark, 2) : Tone(f.Timber, (int)d % 3 == 0 ? 0.76f : 1.1f - d * 0.006f));
                }
                for (var i = 2; i < 13; i++) Put(15 + i / 3, 15 - i, f.TimberDark);
                break;
            case Mat.Colombage:
            case Mat.Croisillon:
            {
                var plaster = Mix(f.Trim, 0xF0E6D2, 0.6f);
                Each((x, y) => Grain(x, y, plaster, 0.7f));
                if (mat == Mat.Croisillon)
                    for (var i = 0; i < 32; i++)
                    for (var w = -2; w <= 2; w++)
                    {
                        var tone = Tone(Fiber(i, w + 8, f.TimberDark), w == -2 ? 1.35f : w == 2 ? 0.7f : 1f);
                        Put(i + w, i, tone);
                        Put(31 - i - w, i, tone);
                    }
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var beam = Math.Min(Math.Min(x, 31 - x), Math.Min(y, 31 - y));
                    if (beam < 3) Put(x, y, Tone(y is < 3 or > 28 ? Fiber(x, y, f.TimberDark) : Fiber(y, x, f.TimberDark), beam == 0 ? 1.3f : beam == 2 ? 0.72f : 1f));
                }
                foreach (var (x, y) in new[] { (1, 1), (30, 1), (1, 30), (30, 30) }) Put(x, y, f.Metal());
                break;
            }
            case Mat.Etoffe:
                Each((x, y) => Tone(f.Fabric, ((x / 2 + y / 2) % 2 == 0 ? 1.07f : 0.93f) * ((x + y * 2) % 5 == 0 ? 0.9f : 1f) * (1 + ((int)(Rnd(x / 6, y / 6, 21) % 5) - 2) * 0.02f)));
                break;
            case Mat.Brodee:
                Each((x, y) => Tone(f.Fabric, (x / 2 + y / 2) % 2 == 0 ? 1.05f : 0.95f));
                for (var i = 0; i < 32; i++)
                {
                    Put(i, 1, f.Trim); Put(i, 30, f.Trim); Put(1, i, f.Trim); Put(30, i, f.Trim);
                    var tooth = i % 4 < 2 ? i % 4 : 4 - i % 4;
                    Put(i, 4 + tooth, f.Accent); Put(i, 27 - tooth, f.Accent); Put(4 + tooth, i, f.Accent); Put(27 - tooth, i, f.Accent);
                }
                Carve(16, 16, 8, f.Trim);
                Carve(16, 16, 4, f.Accent);
                break;
            case Mat.Banniere:
                Each((x, y) => Tone(f.Fabric, 1 + MathF.Sin(x * 0.55f) * 0.12f + ((x + y) % 2 == 0 ? 0.04f : -0.04f)));
                for (var i = 0; i < 32; i++)
                {
                    Put(i, 3, f.Trim); Put(i, 4, Tone(f.Trim, 0.75f)); Put(i, 26, f.Trim);
                    Put(3, i, f.Trim); Put(28, i, f.Trim);
                    if (i % 3 != 0) { Put(i, 29, f.Accent); Put(i, 30, Tone(f.Accent, 0.8f)); }
                }
                Carve(16, 15, 9, f.Trim, shine: f.Index == 9);
                break;
            case Mat.Verre:
                Clear();
                for (var i = 0; i < 32; i++)
                {
                    foreach (var (x, y) in new[] { (i, 0), (i, 31), (0, i), (31, i) }) Put(x, y, Tone(f.Glass, x == 0 || y == 0 ? 1.15f : 0.8f));
                }
                for (var i = 0; i < 9; i++)
                {
                    Put(4 + i, 13 - i, Tone(f.Glass, 1.25f));
                    if (i < 6) Put(5 + i, 17 - i, f.Glass);
                    if (i < 7) Put(20 + i, 28 - i, f.Glass);
                }
                break;
            case Mat.Vitrail:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    float cx = x - 15.5f, cy = y - 15.5f;
                    var d = MathF.Sqrt(cx * cx + cy * cy);
                    var sector = (int)((MathF.Atan2(cy, cx) + MathF.PI) / MathF.Tau * (6 + f.Index % 3 * 2));
                    var lead = Emblem(cx, cy, 8) != Emblem(cx + 1, cy, 8) || Emblem(cx, cy, 8) != Emblem(cx, cy + 1, 8) ||
                               (int)d == 11 || x is 0 or 31 || y is 0 or 31 || d > 11 && (x + y) % 13 == 0;
                    var tint = Emblem(cx, cy, 8) ? f.Flower : d < 11 ? f.Glass : sector % 3 == 0 ? f.Accent : sector % 3 == 1 ? f.Fabric : f.Trim;
                    Put(x, y, lead ? 0x2A2630 : Tone(tint, 1.15f - (x + y) * 0.005f + Rnd(x / 3, y / 3, 22) % 3 * 0.05f), shine: !lead && Emblem(cx, cy, 8));
                }
                break;
            case Mat.Treillis:
                Clear();
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var a = (x + y) % 10;
                    var b = (x - y + 40) % 10;
                    var frame = x < 2 || y < 2 || x > 29 || y > 29;
                    if (frame) Put(x, y, Fiber(x, y, f.TimberDark));
                    else if (a < 3) Put(x, y, Tone(f.Timber, a == 0 ? 1.25f : a == 2 ? 0.75f : 1f));
                    else if (b < 3) Put(x, y, Tone(f.Timber, b == 0 ? 1.1f : b == 2 ? 0.65f : 0.88f));
                }
                break;
            case Mat.Lampe:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var d = MathF.Sqrt((x % 16 - 7.5f) * (x % 16 - 7.5f) + (y % 16 - 7.5f) * (y % 16 - 7.5f));
                    var c = Mix(0xFFFFFF, f.Glow, Math.Clamp(d / 7, 0, 1));
                    Put(x, y, Tone(c, Rnd(x / 2, y / 2, 23) % 7 == 0 ? 0.88f : 1f), shine: true);
                }
                for (var i = 0; i < 32; i++) { Put(i, 0, f.Metal()); Put(i, 15, f.Metal()); Put(0, i, f.Metal()); Put(16, i, f.Metal()); }
                break;
            case Mat.Metal:
                Each((x, y) => Tone(f.Metal(), 1 + ((int)(Rnd(x, y / 5, 24) % 7) - 3) * 0.035f + (y % 16 < 2 ? 0.2f : 0)));
                for (var x = 3; x < 32; x += 8)
                for (var y = 4; y < 32; y += 16) { Put(x, y, Tone(f.Metal(), 1.6f)); Put(x + 1, y + 1, Tone(f.Metal(), 0.5f)); }
                break;
            case Mat.Touffe:
                Clear();
                for (var b = 0; b < 13; b++)
                {
                    var x = 5 + b * 1.8f;
                    var lean = (int)(Rnd(b, 0, 25) % 13) - 6;
                    var high = 6 + Rnd(b, 1, 25) % 16;
                    var tone = Tone(f.Leaf, 0.85f + b % 3 * 0.14f);
                    Stem(x, 31, x + lean * 0.35f, 31 - high * 0.65f, tone, b % 4 == 0 ? 2 : 1);
                    Stem(x + lean * 0.35f, 31 - high * 0.65f, x + lean, 31 - high, Tone(tone, 1.15f));
                    if (b % 5 == 0) Disc(x + lean, 31 - high, 1.2f, f.Flower);
                }
                break;
            case Mat.Fleur:
                Clear();
                Stem(16, 31, 15, 20, Tone(f.Leaf, 0.8f), 2);
                Stem(15, 20, 16, 11, f.Leaf, 2);
                for (var i = 0; i < 8; i++)
                {
                    var w = i < 4 ? i / 2 + 1 : (8 - i) / 2 + 1;
                    for (var k = 0; k < w; k++)
                    {
                        Put(14 - i, 26 - i / 2 - k + 1, Tone(f.Leaf, k == 0 ? 1.2f : 0.9f));
                        Put(17 + i, 22 - i / 2 - k + 1, Tone(f.Leaf, k == 0 ? 1.1f : 0.8f));
                    }
                }
                Flower(16, 8, 4.2f);
                break;
            case Mat.Parterre:
                Clear();
                for (var i = 0; i < 7; i++)
                {
                    float x = 4 + i * 4 + Rnd(i, 0, 26) % 3, y = 14 + Rnd(i, 1, 26) % 12;
                    Stem(16, 31, x, y, Tone(f.Leaf, 0.75f + i % 3 * 0.15f));
                    Flower(x, y, 2.2f);
                }
                for (var i = 0; i < 26; i++) Disc(4 + Rnd(i, 2, 26) % 24, 27 + Rnd(i, 3, 26) % 5, 1.4f, Tone(f.Leaf, 0.9f));
                break;
            case Mat.Buisson:
                Clear();
                for (var i = 0; i < 46; i++)
                {
                    var a = Rnd(i, 0, 27) % 628 / 100f;
                    var d = MathF.Sqrt(Rnd(i, 1, 27) % 100 / 100f);
                    Disc(16 + MathF.Cos(a) * d * 12, 20 + MathF.Sin(a) * d * 10, 2.4f, Tone(f.Leaf, 0.75f + (i % 5) * 0.13f));
                }
                for (var i = 0; i < 9; i++) Disc(7 + Rnd(i, 2, 27) % 19, 13 + Rnd(i, 3, 27) % 14, 1.3f, f.Flower, f.Index is 1 or 5 or 9);
                break;
            case Mat.Liane:
                Clear();
                for (var v = 0; v < 4; v++)
                {
                    float x = 4 + v * 8;
                    var end = 16 + (int)(Rnd(v, 0, 28) % 16);
                    for (var y = 0; y < end; y++)
                    {
                        x += MathF.Sin(y * 0.35f + v * 2) * 0.45f;
                        Put((int)x, y, Tone(f.Leaf, 0.75f));
                        if (y % 4 == v % 4) Disc(x + (y % 8 < 4 ? -2 : 2), y, 1.8f, Tone(f.Leaf, 0.95f + v % 2 * 0.15f));
                    }
                    Disc(x, end, 1.8f, f.Flower, f.Index is 1 or 5 or 9);
                }
                break;
            case Mat.Chapeau:
                Each((x, y) => Grain(x, y, f.Flower, 0.8f));
                for (var i = 0; i < 14; i++) Disc(Rnd(i, 0, 29) % 32, Rnd(i, 1, 29) % 32, 1.2f + i % 3, Mix(f.Flower, 0xFFFFFF, 0.65f), shine: true);
                break;
            case Mat.Cristal:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des facettes en biais, certaines plus claires que d'autres.
                    var facet = (x + y / 2) / 5 + (x - y / 3 + 32) / 7;
                    var tint = Mix(f.Glow, f.Accent, (facet % 4) * 0.22f);
                    var edge = (x + y / 2) % 5 == 0;
                    Put(x, y, edge ? Mix(tint, 0xFFFFFF, 0.55f) : Tone(tint, 1.12f - y * 0.009f), shine: edge || facet % 3 == 0);
                }
                break;
        }
    }

    /// <summary>La ferrure assortie à la famille.</summary>
    private static int Metal(this Family f) => f.Index switch
    {
        1 or 6 => 0x6E8A80,
        2 or 8 => 0x8A6A3A,
        7 => 0xD8B868,
        9 => 0xB8A060,
        _ => 0x55586A,
    };
}
