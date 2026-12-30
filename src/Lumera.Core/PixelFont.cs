using System.Text;

namespace Lumera.Core;

/// <summary>
/// La police en pixels de Lumera, dessinée ici lettre par lettre, puis rangée dans un fichier TrueType
/// fabriqué en mémoire : elle reste nette à toutes les tailles, avec ombres et contours.
/// </summary>
public static class PixelFont
{
    /// <summary>Un dessin : sa première ligne (0 : haut des majuscules, négatif : au-dessus) et ses lignes.</summary>
    public readonly record struct Glyph(int Top, string[] Rows)
    {
        public int Width => Rows.Length == 0 ? 0 : Rows[0].Length;
        public bool Lit(int x, int row) => Rows[row][x] == '#';
    }

    private const int Unit = 100, Ascent = 9, Descent = 2, SpaceWidth = 3;

    public static IReadOnlyDictionary<char, Glyph> Glyphs { get; } = Draw();

    private static Dictionary<char, Glyph> Draw()
    {
        var all = new Dictionary<char, Glyph>();
        // « # » allumé, « . » éteint, « / » ligne suivante.
        void Add(char c, string rows, int top = 0) => all[c] = new Glyph(top, rows.Split('/'));
        void Low(char c, string rows) => Add(c, rows, 2);

        Add('A', ".###./#...#/#...#/#####/#...#/#...#/#...#");
        Add('B', "####./#...#/#...#/####./#...#/#...#/####.");
        Add('C', ".###./#...#/#..../#..../#..../#...#/.###.");
        Add('D', "####./#...#/#...#/#...#/#...#/#...#/####.");
        Add('E', "#####/#..../#..../####./#..../#..../#####");
        Add('F', "#####/#..../#..../####./#..../#..../#....");
        Add('G', ".###./#...#/#..../#.###/#...#/#...#/.###.");
        Add('H', "#...#/#...#/#...#/#####/#...#/#...#/#...#");
        Add('I', "###/.#./.#./.#./.#./.#./###");
        Add('J', "..###/...#./...#./...#./...#./#..#./.##..");
        Add('K', "#...#/#..#./#.#../##.../#.#../#..#./#...#");
        Add('L', "#..../#..../#..../#..../#..../#..../#####");
        Add('M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#");
        Add('N', "#...#/##..#/##..#/#.#.#/#..##/#..##/#...#");
        Add('O', ".###./#...#/#...#/#...#/#...#/#...#/.###.");
        Add('P', "####./#...#/#...#/####./#..../#..../#....");
        Add('Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#");
        Add('R', "####./#...#/#...#/####./#.#../#..#./#...#");
        Add('S', ".####/#..../#..../.###./....#/....#/####.");
        Add('T', "#####/..#../..#../..#../..#../..#../..#..");
        Add('U', "#...#/#...#/#...#/#...#/#...#/#...#/.###.");
        Add('V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#..");
        Add('W', "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#");
        Add('X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#");
        Add('Y', "#...#/#...#/.#.#./..#../..#../..#../..#..");
        Add('Z', "#####/....#/...#./..#../.#.../#..../#####");

        Low('a', ".###./....#/.####/#...#/.####");
        Add('b', "#..../#..../#.##./##..#/#...#/#...#/####.");
        Low('c', ".###./#...#/#..../#...#/.###.");
        Add('d', "....#/....#/.##.#/#..##/#...#/#...#/.####");
        Low('e', ".###./#...#/#####/#..../.####");
        Add('f', "..##/.#../####/.#../.#../.#../.#..");
        Low('g', ".####/#...#/#...#/.####/....#/....#/.###.");
        Add('h', "#..../#..../#.##./##..#/#...#/#...#/#...#");
        Add('i', "#/./#/#/#/#/#");
        Add('j', "....#/...../....#/....#/....#/....#/....#/#...#/.###.");
        Add('k', "#.../#.../#..#/#.#./##../#.#./#..#");
        Add('l', "#./#./#./#./#./#./.#");
        Low('m', "##.#./#.#.#/#.#.#/#...#/#...#");
        Low('n', "####./#...#/#...#/#...#/#...#");
        Low('o', ".###./#...#/#...#/#...#/.###.");
        Low('p', "#.##./##..#/#...#/#...#/####./#..../#....");
        Low('q', ".##.#/#..##/#...#/#...#/.####/....#/....#");
        Low('r', "#.##./##..#/#..../#..../#....");
        Low('s', ".####/#..../.###./....#/####.");
        Add('t', ".#./.#./###/.#./.#./.#./..#");
        Low('u', "#...#/#...#/#...#/#...#/.####");
        Low('v', "#...#/#...#/#...#/.#.#./..#..");
        Low('w', "#...#/#...#/#.#.#/#.#.#/.####");
        Low('x', "#...#/.#.#./..#../.#.#./#...#");
        Low('y', "#...#/#...#/#...#/.####/....#/....#/.###.");
        Low('z', "#####/...#./..#../.#.../#####");

        Add('0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###.");
        Add('1', "..#../.##../..#../..#../..#../..#../#####");
        Add('2', ".###./#...#/....#/..##./.#.../#...#/#####");
        Add('3', ".###./#...#/....#/..##./....#/#...#/.###.");
        Add('4', "...##/..#.#/.#..#/#...#/#####/....#/....#");
        Add('5', "#####/#..../####./....#/....#/#...#/.###.");
        Add('6', "..##./.#.../#..../####./#...#/#...#/.###.");
        Add('7', "#####/#...#/....#/...#./..#../..#../..#..");
        Add('8', ".###./#...#/#...#/.###./#...#/#...#/.###.");
        Add('9', ".###./#...#/#...#/.####/....#/...#./.##..");

        Add('.', "#/#", 5);
        Add(',', "#/#/#", 5);
        Add(':', "#/#/./#/#", 2);
        Add(';', "#/#/./#/#/#", 2);
        Add('!', "#/#/#/#/#/./#");
        Add('?', ".###./#...#/....#/...#./..#../...../..#..");
        Add('\'', "#/#");
        Add('’', "#/#");
        Add('‘', "#/#");
        Add('"', "#.#/#.#");
        Add('“', "#.#/#.#");
        Add('”', "#.#/#.#");
        Add('(', "..#/.#./#../#../#../.#./..#");
        Add(')', "#../.#./..#/..#/..#/.#./#..");
        Add('[', "###/#../#../#../#../#../###");
        Add(']', "###/..#/..#/..#/..#/..#/###");
        Add('{', "..#/.#./.#./#../.#./.#./..#");
        Add('}', "#../.#./.#./..#/.#./.#./#..");
        Add('<', "...#/..#./.#../#.../.#../..#./...#");
        Add('>', "#.../.#../..#./...#/..#./.#../#...");
        Add('-', "#####", 3);
        Add('‐', "###", 3);
        Add('–', "#####", 3);
        Add('—', "#######", 3);
        Add('−', "#####", 3);
        Add('_', "#####", 7);
        Add('+', "..#../..#../#####/..#../..#..", 1);
        Add('=', "#####/...../#####", 2);
        Add('*', "#..#/.##./#..#", 1);
        Add('/', "....#/...#./...#./..#../.#.../.#.../#....");
        Add('\\', "#..../.#.../.#.../..#../...#./...#./....#");
        Add('|', "#/#/#/#/#/#/#");
        Add('%', "#...#/#..#./...#./..#../.#.../.#..#/#...#");
        Add('&', "..#../.#.#./..#../.##.#/#..#./#..#./.##.#");
        Add('#', ".#.#./.#.#./#####/.#.#./#####/.#.#./.#.#.");
        Add('@', ".####./#....#/#.##.#/#.#.##/#.###./#...../.####.");
        Add('$', "..#../.####/#.#../.###./..#.#/####./..#..");
        Add('^', "..#../.#.#./#...#");
        Add('`', "#./.#");
        Add('~', ".##..#/#..##.", 2);
        Add('€', "..###/.#.../####./.#.../####./.#.../..###");
        Add('°', ".#./#.#/.#.");
        Add('«', "..#..#/.#..#./#..#../.#..#./..#..#", 1);
        Add('»', "#..#../.#..#./..#..#/.#..#./#..#..", 1);
        Add('…', "#.#.#", 6);
        Add('·', "#/#", 3);
        Add('•', "##/##", 3);
        Add('×', "#...#/.#.#./..#../.#.#./#...#", 1);
        Add('÷', "..#../...../#####/...../..#..", 1);
        Add('●', ".###./#####/#####/#####/.###.", 1);
        Add('○', ".###./#...#/#...#/#...#/.###.", 1);
        Add('◆', "..#../.###./#####/.###./..#..", 1);
        Add('◇', "..#../.#.#./#...#/.#.#./..#..", 1);
        Add('▲', "..#../.###./.###./#####", 2);
        Add('▼', "#####/.###./.###./..#..", 2);
        Add('◀', "...#/..##/.###/####/.###/..##/...#");
        Add('▶', "#.../##../###./####/###./##../#...");
        Add('←', "..#..../.#...../#######/.#...../..#....", 1);
        Add('→', "....#../.....#./#######/.....#./....#..", 1);
        Add('↑', "..#../.###./#.#.#/..#../..#../..#../..#..");
        Add('↓', "..#../..#../..#../..#../#.#.#/.###./..#..");
        Add('✓', "....#/...##/#.##./###../.#...", 1);
        Add('♥', ".#.#./#####/#####/.###./..#..", 1);
        Add('★', "..#../..#../#####/.###./.#.#./#...#");
        Add('☾', ".##../##.../##.../##.../###.#/.###.", 1);

        Add('œ', ".##.##./#..#..#/#..####/#..#.../.##.###", 2);
        Add('æ', ".##.##./...#..#/.######/#..#.../.##.###", 2);
        Add('Œ', ".######/#..#.../#..#.../#..###./#..#.../#..#.../.######");
        Add('Æ', ".######/#..#.../#..#.../######./#..#.../#..#.../#..####");
        Add('ß', ".##../#..#./#..#./#.#../#..#./#...#/#.##.");

        // Les accents : deux lignes posées au-dessus de la lettre.
        var accents = new Dictionary<char, string[]>
        {
            ['́'] = ["...#.", "..#.."], // aigu
            ['̀'] = [".#...", "..#.."], // grave
            ['̂'] = ["..#..", ".#.#."], // circonflexe
            ['̈'] = [".....", ".#.#."], // tréma
            ['̃'] = [".##.#", "#.##."], // tilde
        };
        foreach (var c in "àáâäãèéêëìíîïòóôöõùúûüÿñÀÁÂÄÃÈÉÊËÌÍÎÏÒÓÔÖÕÙÚÛÜŸÑ")
        {
            var parts = c.ToString().Normalize(NormalizationForm.FormD);
            var (letter, mark) = (parts[0], accents[parts[1]]);
            var lower = char.IsLower(letter);
            // Le i perd son point ; il est étroit, son accent aussi.
            var body = letter == 'i' ? new Glyph(2, [".#.", ".#.", ".#.", ".#.", ".#."]) : all[letter];
            var width = Math.Max(body.Width, letter is 'i' or 'I' ? 3 : 5);
            var cut = (5 - width) / 2;
            string Centre(string row) => new string('.', (width - row.Length) / 2) + row + new string('.', width - row.Length - (width - row.Length) / 2);
            var rows = new List<string>(mark.Select(m => m.Substring(cut, width)));
            // Sur une minuscule, l'accent tient dans le vide ; sur une majuscule, il dépasse par le haut.
            if (!lower) rows.Add(new string('.', width));
            var top = lower ? 0 : -3;
            rows.AddRange(body.Rows.Select(Centre));
            all[c] = new Glyph(top, [.. rows]);
        }
        var c2 = all['C'].Rows.ToList();
        c2.AddRange(["..#..", ".##.."]);
        all['Ç'] = new Glyph(0, [.. c2]);
        var c3 = all['c'].Rows.ToList();
        c3.AddRange(["..#..", ".##.."]);
        all['ç'] = new Glyph(2, [.. c3]);
        return all;
    }

    private static readonly char[] Spaces = [' ', ' ', ' '];

    /// <summary>Le fichier TrueType complet de la police.</summary>
    public static byte[] Build()
    {
        // Le numéro 0 est le carré des caractères inconnus.
        var order = new List<(char Char, Glyph Glyph)> { ('\0', new Glyph(0, ["#####", "#...#", "#...#", "#...#", "#...#", "#...#", "#####"])) };
        order.AddRange(Spaces.Select(c => (c, new Glyph(0, []))));
        order.AddRange(Glyphs.Select(g => (g.Key, g.Value)));
        order.Sort(1, order.Count - 1, Comparer<(char Char, Glyph Glyph)>.Create((a, b) => a.Char.CompareTo(b.Char)));

        var glyf = new Writer();
        var loca = new Writer();
        var hmtx = new Writer();
        int maxPoints = 0, maxContours = 0, maxAdvance = 0;
        foreach (var (c, glyph) in order)
        {
            loca.U32(glyf.Length);
            // Les pixels voisins d'une même ligne forment un seul rectangle.
            var boxes = new List<(int X0, int Y0, int X1, int Y1)>();
            for (var row = 0; row < glyph.Rows.Length; row++)
            for (var x = 0; x < glyph.Width; x++)
            {
                if (!glyph.Lit(x, row)) continue;
                var start = x;
                while (x + 1 < glyph.Width && glyph.Lit(x + 1, row)) x++;
                var top = (7 - glyph.Top - row) * Unit;
                boxes.Add((start * Unit, top - Unit, (x + 1) * Unit, top));
            }
            var advance = (glyph.Rows.Length == 0 ? SpaceWidth + 1 : glyph.Width + 1) * Unit;
            maxAdvance = Math.Max(maxAdvance, advance);
            hmtx.U16(advance);
            hmtx.U16(boxes.Count == 0 ? 0 : boxes.Min(b => b.X0));
            if (boxes.Count == 0) continue;
            maxPoints = Math.Max(maxPoints, boxes.Count * 4);
            maxContours = Math.Max(maxContours, boxes.Count);
            glyf.U16(boxes.Count);
            glyf.U16(boxes.Min(b => b.X0));
            glyf.U16(boxes.Min(b => b.Y0));
            glyf.U16(boxes.Max(b => b.X1));
            glyf.U16(boxes.Max(b => b.Y1));
            for (var i = 0; i < boxes.Count; i++) glyf.U16(i * 4 + 3);
            glyf.U16(0); // pas d'instructions
            for (var i = 0; i < boxes.Count * 4; i++) glyf.U8(1); // tous les points sont sur le contour
            // Dans le sens des aiguilles d'une montre : en bas à gauche, en haut, à droite, en bas.
            var points = boxes.SelectMany(b => new[] { (b.X0, b.Y0), (b.X0, b.Y1), (b.X1, b.Y1), (b.X1, b.Y0) }).ToArray();
            var last = 0;
            foreach (var (x, _) in points) { glyf.U16(x - last); last = x; }
            last = 0;
            foreach (var (_, y) in points) { glyf.U16(y - last); last = y; }
            glyf.Pad(4);
        }
        loca.U32(glyf.Length);

        var codes = order.Select((g, i) => (g.Char, Index: i)).Skip(1).ToList();
        var cmap = new Writer();
        cmap.U16(0);
        cmap.U16(1);
        cmap.U16(3);
        cmap.U16(1);
        cmap.U32(12);
        var segments = codes.Count + 1;
        var power = 1;
        while (power * 2 <= segments) power *= 2;
        cmap.U16(4);
        cmap.U16(16 + segments * 8);
        cmap.U16(0);
        cmap.U16(segments * 2);
        cmap.U16(power * 2);
        cmap.U16((int)Math.Log2(power));
        cmap.U16((segments - power) * 2);
        foreach (var (c, _) in codes) cmap.U16(c);
        cmap.U16(0xFFFF);
        cmap.U16(0);
        foreach (var (c, _) in codes) cmap.U16(c);
        cmap.U16(0xFFFF);
        foreach (var (c, index) in codes) cmap.U16(index - c);
        cmap.U16(1);
        for (var i = 0; i < segments; i++) cmap.U16(0);

        var head = new Writer();
        head.U32(0x00010000);
        head.U32(0x00010000);
        head.U32(0);
        head.U32(0x5F0F3CF5);
        head.U16(3);
        head.U16(10 * Unit); // une « taille » de police vaut dix pixels du dessin
        head.U32(0); head.U32(0); head.U32(0); head.U32(0);
        head.U16(0); head.U16(-Descent * Unit); head.U16(maxAdvance); head.U16((Ascent + 1) * Unit);
        head.U16(0);
        head.U16(8);
        head.U16(2);
        head.U16(1); // loca sur 32 bits
        head.U16(0);

        var hhea = new Writer();
        hhea.U32(0x00010000);
        hhea.U16(Ascent * Unit);
        hhea.U16(-Descent * Unit);
        hhea.U16(0);
        hhea.U16(maxAdvance);
        hhea.U16(0); hhea.U16(0); hhea.U16(maxAdvance);
        hhea.U16(1); hhea.U16(0); hhea.U16(0);
        for (var i = 0; i < 4; i++) hhea.U16(0);
        hhea.U16(0);
        hhea.U16(order.Count);

        var maxp = new Writer();
        maxp.U32(0x00010000);
        maxp.U16(order.Count);
        maxp.U16(maxPoints);
        maxp.U16(maxContours);
        maxp.U16(0); maxp.U16(0); maxp.U16(2);
        for (var i = 0; i < 8; i++) maxp.U16(0);

        var os2 = new Writer();
        os2.U16(4);
        os2.U16(500); os2.U16(400); os2.U16(5); os2.U16(0);
        foreach (var v in (int[])[650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0]) os2.U16(v);
        for (var i = 0; i < 10; i++) os2.U8(0);
        os2.U32(1); os2.U32(0); os2.U32(0); os2.U32(0);
        foreach (var b in "LUMR"u8) os2.U8(b);
        os2.U16(0x40);
        os2.U16(32); os2.U16(0xFFFF);
        os2.U16(Ascent * Unit); os2.U16(-Descent * Unit); os2.U16(0);
        os2.U16(Ascent * Unit); os2.U16(Descent * Unit);
        os2.U32(1); os2.U32(0);
        os2.U16(5 * Unit); os2.U16(7 * Unit); os2.U16(0); os2.U16(32); os2.U16(1);

        var name = new Writer();
        var names = new[] { (1, "Lumera Pixel"), (2, "Regular"), (4, "Lumera Pixel"), (6, "LumeraPixel-Regular") };
        name.U16(0);
        name.U16(names.Length);
        name.U16(6 + names.Length * 12);
        var offset = 0;
        foreach (var (id, text) in names)
        {
            name.U16(3); name.U16(1); name.U16(0x409); name.U16(id);
            name.U16(text.Length * 2);
            name.U16(offset);
            offset += text.Length * 2;
        }
        foreach (var (_, text) in names)
        foreach (var c in text) name.U16(c);

        var post = new Writer();
        post.U32(0x00030000);
        post.U32(0);
        post.U16(-Unit); post.U16(Unit);
        for (var i = 0; i < 5; i++) post.U32(0);

        // Les tables, rangées dans l'ordre de leurs noms.
        (string Tag, Writer Data)[] tables =
        [
            ("OS/2", os2), ("cmap", cmap), ("glyf", glyf), ("head", head), ("hhea", hhea),
            ("hmtx", hmtx), ("loca", loca), ("maxp", maxp), ("name", name), ("post", post),
        ];
        var file = new Writer();
        file.U32(0x00010000);
        file.U16(tables.Length);
        file.U16(128); file.U16(3); file.U16(tables.Length * 16 - 128);
        var at = 12 + tables.Length * 16;
        foreach (var (tag, data) in tables)
        {
            var size = data.Length;
            data.Pad(4);
            foreach (var c in tag) file.U8(c);
            file.U32(data.Sum());
            file.U32(at);
            file.U32(size);
            at += data.Length;
        }
        foreach (var (_, data) in tables) file.Append(data);
        return file.ToArray();
    }

    /// <summary>Écrit des nombres avec l'octet de poids fort en premier, comme le veut TrueType.</summary>
    private sealed class Writer
    {
        private readonly List<byte> _bytes = [];
        public int Length => _bytes.Count;
        public void U8(int v) => _bytes.Add((byte)v);
        public void U16(int v) { U8(v >> 8); U8(v); }
        public void U32(long v) { U16((int)(v >> 16)); U16((int)v); }
        public void Append(Writer other) => _bytes.AddRange(other._bytes);
        public void Pad(int multiple) { while (_bytes.Count % multiple != 0) _bytes.Add(0); }

        public uint Sum()
        {
            uint sum = 0;
            for (var i = 0; i < _bytes.Count; i++) sum += (uint)_bytes[i] << (24 - i % 4 * 8);
            return sum;
        }

        public byte[] ToArray() => [.. _bytes];
    }
}
