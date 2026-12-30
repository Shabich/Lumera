using Godot;
using Lumera.Core;
using Noise = Lumera.Core.Noise;

namespace Lumera.Game;

/// <summary>
/// Le décor de l'accueil : un petit coin de Lumera construit bloc par bloc, avec les mêmes textures que le jeu.
/// La caméra bouge à peine, très lentement : rien qui donne le mal des transports.
/// </summary>
public sealed partial class Diorama : Node3D
{
    // Le décor tient dans cette boîte, en sections de 16 blocs.
    private const int MinX = -48, MaxX = 48, MaxY = 48, MinZ = -64, MaxZ = 16, Water = 7;

    private readonly Block[,,] _blocks = new Block[MaxX - MinX, MaxY, MaxZ - MinZ];
    private readonly BlockMaterials _materials;
    private readonly Camera3D _camera = new() { Fov = 62, Current = true };
    private readonly List<(CreatureView View, Anim Anim)> _creatures = [];
    private double _time;

    public Diorama(BlockMaterials materials) => _materials = materials;

    public override void _Ready()
    {
        Land();
        Camp();
        Forest();
        Islands();
        Meshes();
        Sky();
        // La partie précédente a pu laisser les ombres portées, qui attendent un soleil.
        _materials.UseShadows(false);
        Creature(Species.Pelotin, new Vector3(-0.8f, 0, -1.2f), 2.6f, Anim.Curieux);
        Creature(Species.CerfLanterne, new Vector3(-6.5f, 0, -9), -2.3f, Anim.Repos);
        Creature(Species.FeeDragon, new Vector3(4.2f, 3.2f, -6), 2.4f, Anim.Vol, 0.32f);
        AddChild(_camera);
        _Process(0);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        Daylight();
        _camera.Position = new Vector3(0.5f, Height(0, 7) + 3.4f, 8);
        // Un degré et demi de chaque côté, sur près d'une minute.
        _camera.Rotation = new Vector3(-0.09f + 0.004f * (float)Math.Sin(_time * 0.09), 0.025f * (float)Math.Sin(_time * 0.12), 0);
        foreach (var (view, anim) in _creatures) view.Animate(anim, delta);
    }

    private void Creature(Species species, Vector3 at, float yaw, Anim anim, float size = 1)
    {
        // L'animation règle la taille du modèle : la nôtre se met sur un support.
        var holder = new Node3D
        {
            Position = at with { Y = Height((int)MathF.Floor(at.X), (int)MathF.Floor(at.Z)) + 1 + at.Y },
            Rotation = new Vector3(0, yaw, 0), Scale = Vector3.One * size,
        };
        var view = new CreatureView(species);
        holder.AddChild(view);
        AddChild(holder);
        _creatures.Add((view, anim));
    }

    private Block Get(int x, int y, int z) =>
        x < MinX || x >= MaxX || y < 0 || y >= MaxY || z < MinZ || z >= MaxZ ? Block.Air : _blocks[x - MinX, y, z - MinZ];

    private void Set(int x, int y, int z, Block block)
    {
        if (x >= MinX && x < MaxX && y >= 0 && y < MaxY && z >= MinZ && z < MaxZ) _blocks[x - MinX, y, z - MinZ] = block;
    }

    /// <summary>La hauteur du sol : plat devant, des collines au loin et sur les côtés, un étang au milieu.</summary>
    private static int Height(int x, int z)
    {
        var far = Math.Max(0, -z - 16) / 5.0;
        var side = Math.Max(0, Math.Abs(x) - 12) / 6.0;
        var roll = Math.Sin(x * 0.23) * Math.Cos(z * 0.19) + Math.Sin((x + z) * 0.11);
        var pond = Math.Sqrt(Math.Pow((x - 2) / 1.7, 2) + Math.Pow(z + 14, 2)) < 6.5 ? 3 : 0;
        return pond > 0 ? Water - 2 : (int)Math.Round(8 + far + side + roll * Math.Min(1, far + side));
    }

    private void Land()
    {
        Block[] flowers = [Block.HerbeHaute, Block.HerbeHaute, Block.HerbeHaute, Block.FleurEtoile, Block.Clochette, Block.HerbeLueur, Block.Fougere, Block.FleurAzur];
        for (var x = MinX; x < MaxX; x++)
        for (var z = MinZ; z < MaxZ; z++)
        {
            var h = Height(x, z);
            var wet = h < Water;
            for (var y = 0; y <= h; y++)
                Set(x, y, z, y < h - 3 ? Block.Pierre : wet ? Block.Sable : y < h ? Block.Terre : Block.Herbe);
            var r = Noise.Hash(41, x, 0, z);
            if (wet)
            {
                for (var y = h + 1; y <= Water; y++) Set(x, y, z, Block.Eau);
                if (r % 11 == 0) Set(x, Water + 1, z, Block.Nenuphar);
            }
            // Devant la caméra, les herbes restent rares : elles cacheraient tout.
            else if (r % 100 < (z > -1 ? 4 : 17))
            {
                var flower = flowers[(int)((r >> 8) % flowers.Length)];
                Set(x, h + 1, z, z > -1 && flower == Block.HerbeHaute ? Block.FleurEtoile : flower);
            }
        }
    }

    /// <summary>Le campement du veilleur : une terrasse, un établi, un coffre, des lanternes.</summary>
    private void Camp()
    {
        var y = Height(2, -3);
        for (var x = 0; x <= 5; x++)
        for (var z = -5; z <= -2; z++)
        {
            Set(x, y, z, Block.Planches);
            Set(x, y + 1, z, Block.Air);
        }
        Set(1, y + 1, -4, Block.Etabli);
        Set(2, y + 1, -4, Block.Coffre);
        Set(3, y + 1, -4, Block.Table);
        Set(3, y + 1, -3, Block.Chaise);
        Set(5, y + 1, -5, Block.Planches);
        Set(5, y + 2, -5, Block.Lanterne);
        Set(0, y + 1, -5, Block.Tronc);
        Set(0, y + 2, -5, Block.Tronc);
        Set(0, y + 3, -5, Block.Lanterne);
        Set(4, y + 1, -4, Block.BuissonBaies);
        foreach (var (x, z) in new[] { (-3, -3), (7, -6), (-7, 0), (8, 1) }) Set(x, Height(x, z) + 1, z, Block.ChampignonPhare);
    }

    private void Forest()
    {
        // À la main autour du campement, au hasard au loin.
        Tree(-9, -7, 9, 4.2f, Block.Feuillage);
        Tree(-16, -2, 12, 4.8f, Block.FeuillageClair);
        Tree(10, -8, 11, 4.5f, Block.FeuillageRose);
        Tree(16, -1, 9, 4, Block.Feuillage);
        Tree(-11, -22, 14, 6, Block.FeuillageDore);
        Tree(15, -24, 13, 5.5f, Block.Feuillage);
        Tree(-1, -34, 15, 6.5f, Block.FeuillageRose);
        var random = new Random(12);
        Block[] leaves = [Block.Feuillage, Block.Feuillage, Block.FeuillageClair, Block.FeuillageDore, Block.FeuillageRose];
        for (var z = MinZ + 4; z < -10; z += 7)
        for (var x = MinX + 4; x < MaxX - 3; x += 7)
        {
            var (tx, tz) = (x + random.Next(-2, 3), z + random.Next(-2, 3));
            // Le milieu reste dégagé : on voit l'étang et le ciel.
            if (Math.Abs(tx) < 10 && tz > -36 || random.Next(4) == 0) continue;
            Tree(tx, tz, random.Next(6, 12), 2.5f + random.NextSingle() * 2.5f, leaves[random.Next(leaves.Length)]);
        }
    }

    private void Tree(int x, int z, int height, float crown, Block leaves)
    {
        var ground = Height(x, z);
        for (var y = 1; y <= height; y++) Set(x, ground + y, z, Block.Tronc);
        foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Set(x + dx, ground + 1, z + dz, Block.Tronc);
        // Une grande boule de feuilles et deux plus petites, à côté.
        Blob(x, ground + height, z, crown, leaves);
        Blob(x - (int)(crown * 0.7f), ground + height - 2, z + 1, crown * 0.6f, leaves);
        Blob(x + (int)(crown * 0.7f), ground + height - 3, z - 1, crown * 0.55f, leaves);
    }

    private void Blob(int cx, int cy, int cz, float radius, Block leaves)
    {
        var r = (int)Math.Ceiling(radius);
        for (var y = -r; y <= r; y++)
        for (var z = -r; z <= r; z++)
        for (var x = -r; x <= r; x++)
        {
            var d = MathF.Sqrt(x * x + y * y * 2.2f + z * z);
            var ragged = Noise.Hash(9, cx + x, cy + y, cz + z) % 100 / 100f;
            if (d <= radius - 0.6f + ragged * 0.9f && Get(cx + x, cy + y, cz + z) == Block.Air) Set(cx + x, cy + y, cz + z, leaves);
        }
    }

    private void Islands()
    {
        Island(6, 26, -46, 6);
        Island(26, 31, -38, 4);
        Island(-24, 30, -52, 5);
    }

    private void Island(int cx, int top, int cz, int radius)
    {
        for (var x = -radius; x <= radius; x++)
        for (var z = -radius; z <= radius; z++)
        {
            var d = MathF.Sqrt(x * x + z * z) / radius;
            if (d > 1) continue;
            var depth = 1 + (int)((1 - d * d) * radius * 1.2f) + (int)(Noise.Hash(5, x, 0, z) % 2);
            for (var j = 0; j < depth; j++)
                Set(cx + x, top - j, cz + z, j == 0 ? Block.HerbeNuage : j < 3 ? Block.PierrePlume : Block.RocheCeleste);
            if (Noise.Hash(6, x, 0, z) % 9 == 0) Set(cx + x, top + 1, cz + z, Block.FleurAzur);
        }
        for (var y = 1; y <= 4; y++) Set(cx, top + y, cz, Block.Tronc);
        Blob(cx, top + 5, cz, radius * 0.6f, Block.FeuillageRose);
        // Un filet d'eau tombe de l'île.
        for (var y = 1; y <= radius * 2 + 3; y++) Set(cx + radius + 1, top - y, cz, Block.Eau);
        Set(cx + radius, top, cz, Block.Eau);
    }

    private void Meshes()
    {
        for (var cx = MinX; cx < MaxX; cx += 16)
        for (var cy = 0; cy < MaxY; cy += 16)
        for (var cz = MinZ; cz < MaxZ; cz += 16)
        {
            var snapshot = new SectionSnapshot { Base = cy };
            var empty = true;
            // Un bloc de plus de chaque côté : les faces cachées par les voisins ne sont pas dessinées.
            for (var y = -1; y <= 16; y++)
            for (var z = -1; z <= 16; z++)
            for (var x = -1; x <= 16; x++)
            {
                var block = Get(cx + x, cy + y, cz + z);
                // Hors de la boîte, sous le sol, on fait comme s'il y avait de la pierre.
                if (block == Block.Air && cy + y < 0) block = Block.Pierre;
                snapshot[x, y, z] = block;
                empty &= block == Block.Air || x is < 0 or > 15 || y is < 0 or > 15 || z is < 0 or > 15;
            }
            if (empty) continue;
            var (solid, water) = Mesher.Build(snapshot);
            foreach (var (data, material) in new[] { (solid, _materials.Solid), (water, _materials.Water) })
                if (!data.IsEmpty)
                    AddChild(new MeshInstance3D { Mesh = WorldView.ToMesh(data, material), Position = new Vector3(cx, cy, cz) });
        }
    }

    private static readonly Color Horizon = new Color("9fc4ee").Lerp(new Color("f4b088"), 0.45f);

    /// <summary>La lumière, redite à chaque image : une partie qu'on vient de quitter a pu laisser la sienne.</summary>
    private void Daylight()
    {
        CreatureView.Light(Colors.White);
        _materials.Set("talisman", Vector4.Zero);
        _materials.Set("soleil", new Vector3(-0.55f, 0.55f, 0.45f).Normalized());
        _materials.Set("lumiere", new Color("ffffff").Lerp(new Color("ffc890"), 0.4f));
        _materials.Set("brume", Horizon);
        _materials.Set("nuit", 0.15f);
        _materials.Set("brume_debut", 34f);
        _materials.Set("brume_fin", 90f);
    }

    /// <summary>Une fin d'après-midi dorée.</summary>
    private void Sky()
    {
        var sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ciel.gdshader") };
        sky.SetShaderParameter("couleur", Horizon);
        sky.SetShaderParameter("nuit", 0.15f);
        sky.SetShaderParameter("soir", 0.55f);
        sky.SetShaderParameter("couchant", -1f);
        sky.SetShaderParameter("pluie", 0f);
        sky.SetShaderParameter("uni", 0f);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                GlowEnabled = _materials.Fine,
            },
        });
    }
}
