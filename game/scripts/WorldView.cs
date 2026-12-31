using System.Collections.Concurrent;
using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Charge les chunks autour du joueur et les affiche. La génération et le calcul des triangles
/// se font sur d'autres fils ; le fil principal ne fait qu'insérer les résultats, par petites doses.
/// </summary>
public sealed partial class WorldView : Node3D
{
    private readonly record struct SectionKey(ChunkPos Pos, int Index);

    private sealed class SectionView
    {
        public int Version;
        public MeshInstance3D? Solid, Water;
        public Dictionary<BlockPos, SnapPlantView>? Plants;
    }

    /// <summary>Selon la machine : on laisse deux cœurs à l'affichage et au reste.</summary>
    private static readonly int MaxJobs = Math.Clamp(System.Environment.ProcessorCount - 2, 3, 12);

    private readonly World _world;
    private readonly BlockMaterials _materials;
    private readonly ConcurrentQueue<Chunk> _generated = new();
    private readonly ConcurrentQueue<(SectionKey Key, int Version, Prepared? Solid, Prepared? Water, List<System.Numerics.Vector3> Plants)> _meshed = new();
    private readonly HashSet<ChunkPos> _generating = [];
    private readonly HashSet<ChunkPos> _displayed = [];
    private readonly Dictionary<SectionKey, SectionView> _sections = [];
    /// <summary>Sections dessinées avec la lumière d'une lampe.</summary>
    private readonly HashSet<SectionKey> _lit = [];
    private readonly Queue<SectionKey> _toMesh = new();
    /// <summary>Sections où l'eau a coulé : à redessiner avant le reste, hors du fil principal.</summary>
    private readonly HashSet<SectionKey> _flowed = [];
    private List<ChunkPos> _ring = [];
    private int _radius;
    private int _meshJobs;
    private ChunkPos? _center;
    private string? _error;

    public event Action<Chunk>? ChunkLoaded;

    /// <summary>Blocs retirés du décor pendant qu'une pièce animée les remplace.</summary>
    public readonly HashSet<BlockPos> Hidden = [];

    private SectionSnapshot? Capture(SectionKey key)
    {
        var snapshot = SectionSnapshot.Capture(_world, key.Pos, key.Index);
        if (snapshot is not null)
            foreach (var p in Hidden)
                if (ChunkPos.Of(p.X, p.Z) == key.Pos && p.Y >> 4 == key.Index)
                    snapshot[p.X & 15, p.Y & 15, p.Z & 15] = Block.Air;
        return snapshot;
    }

    public int Radius
    {
        get => _radius;
        set
        {
            _radius = Math.Clamp(value, 3, 16);
            // Les plus proches d'abord.
            _ring = [];
            for (var z = -_radius; z <= _radius; z++)
            for (var x = -_radius; x <= _radius; x++)
                if (x * x + z * z <= _radius * _radius)
                    _ring.Add(new ChunkPos(x, z));
            _ring.Sort((a, b) => (a.X * a.X + a.Z * a.Z).CompareTo(b.X * b.X + b.Z * b.Z));
        }
    }

    private const int GuestRadius = 2;
    private const double UploadBudgetMs = 2.5, CaptureBudgetMs = 2;
    /// <summary>Le premier chargement est fini : désormais la fluidité passe avant la vitesse d'arrivée.</summary>
    public bool Settled { get; set; }
    private ChunkPos[] _guests = [];
    /// <summary>Les chunks illisibles : on ne les redemande pas sans fin.</summary>
    private readonly HashSet<ChunkPos> _broken = [];
    private readonly ConcurrentQueue<ChunkPos> _failed = new();

    /// <summary>Chez l'hôte : les chunks où sont ses amis, gardés en mémoire (mais pas dessinés).</summary>
    public ChunkPos[] Guests
    {
        set
        {
            if (_guests.SequenceEqual(value)) return;
            _guests = value;
            if (_center is { } center) UnloadFar(center);
        }
    }

    private bool NearGuest(ChunkPos p) =>
        _guests.Any(g => Math.Abs(p.X - g.X) <= GuestRadius && Math.Abs(p.Z - g.Z) <= GuestRadius);

    private void UnloadFar(ChunkPos center)
    {
        var limit = (_radius + 2) * (_radius + 2);
        foreach (var pos in _world.Loaded.Where(p => (p.X - center.X) * (p.X - center.X) + (p.Z - center.Z) * (p.Z - center.Z) > limit &&
                     !NearGuest(p)).ToArray())
            _world.Unload(pos);
    }

    public WorldView(World world, BlockMaterials materials, int radius)
    {
        _world = world;
        _materials = materials;
        Radius = radius;
    }

    /// <summary>Vrai quand tout ce qui est à portée est généré et affiché.</summary>
    public bool IsIdle => _generating.Count == 0 && _toMesh.Count == 0 && _flowed.Count == 0 && _meshJobs == 0 &&
                          _meshed.IsEmpty && _ring.All(o => _center is { } c && _displayed.Contains(new(c.X + o.X, c.Z + o.Z)));

    public int SectionCount => _sections.Count;

    public void Update(Vector3 player)
    {
        if (_error is { } error)
        {
            _error = null;
            GD.PushError(error);
        }
        var center = ChunkPos.Of(Mathf.FloorToInt(player.X), Mathf.FloorToInt(player.Z));
        if (center != _center) Recenter(center);

        while (_failed.TryDequeue(out var lost))
        {
            _generating.Remove(lost);
            _broken.Add(lost);
        }
        for (var i = 0; i < MaxJobs && _generated.TryDequeue(out var chunk); i++)
        {
            _generating.Remove(chunk.Pos);
            _world.Insert(chunk);
            ChunkLoaded?.Invoke(chunk);
        }
        RequestChunks(center);
        QueueReadyChunks(center);
        StartMeshJobs();
        // Une fois le monde affiché, l'arrivée du terrain ne prend que quelques millisecondes par image.
        var spent = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 12 && (!Settled || spent.Elapsed.TotalMilliseconds < UploadBudgetMs) && _meshed.TryDequeue(out var done); i++)
            if (_sections.TryGetValue(done.Key, out var view) && view.Version == done.Version)
                Show(done.Key, view, done.Solid, done.Water, done.Plants);
        if (!Settled && IsIdle) Settled = true;
    }

    private void RequestChunks(ChunkPos center)
    {
        foreach (var guest in _guests)
            for (var dz = -GuestRadius; dz <= GuestRadius; dz++)
            for (var dx = -GuestRadius; dx <= GuestRadius; dx++)
                if (!Request(new ChunkPos(guest.X + dx, guest.Z + dz))) return;
        // Un anneau de plus que l'affichage : le maillage a besoin des voisins.
        foreach (var o in _ring)
        {
            for (var dz = -1; dz <= 1; dz++)
            for (var dx = -1; dx <= 1; dx++)
                if (!Request(new ChunkPos(center.X + o.X + dx, center.Z + o.Z + dz))) return;
        }
    }

    /// <summary>Lance le calcul d'un chunk ; faux quand toutes les places sont prises.</summary>
    private bool Request(ChunkPos pos)
    {
        if (_generating.Count >= MaxJobs) return false;
        if (_world.TryGet(pos, out _) || _broken.Contains(pos) || !_generating.Add(pos)) return true;
        Task.Run(() =>
        {
            try { _generated.Enqueue(_world.Create(pos)); }
            // Un fichier abîmé n'est pas écrasé : le chunk reste vide et l'erreur est signalée.
            catch (Exception e)
            {
                _error = $"Chunk {pos} : {e.Message}";
                _failed.Enqueue(pos);
            }
        });
        return true;
    }

    private void QueueReadyChunks(ChunkPos center)
    {
        if (_toMesh.Count > 0) return;
        foreach (var o in _ring)
        {
            var pos = new ChunkPos(center.X + o.X, center.Z + o.Z);
            if (_displayed.Contains(pos) || !NeighborsLoaded(pos)) continue;
            _displayed.Add(pos);
            for (var i = 0; i < WorldConst.SectionCount; i++) _toMesh.Enqueue(new SectionKey(pos, i));
            return;
        }
    }

    private bool NeighborsLoaded(ChunkPos pos)
    {
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            if (!_world.TryGet(new ChunkPos(pos.X + dx, pos.Z + dz), out _))
                return false;
        return true;
    }

    private void StartMeshJobs()
    {
        var copies = 0;
        var spent = System.Diagnostics.Stopwatch.StartNew();
        while (_meshJobs < MaxJobs && copies < MaxJobs && (!Settled || spent.Elapsed.TotalMilliseconds < CaptureBudgetMs))
        {
            SectionKey key;
            if (_flowed.Count > 0) _flowed.Remove(key = _flowed.First());
            else if (!_toMesh.TryDequeue(out key)) break;
            // Voisins déchargés entre-temps : la colonne sera retentée au lieu d'être oubliée.
            if (!NeighborsLoaded(key.Pos))
            {
                _displayed.Remove(key.Pos);
                continue;
            }
            var snapshot = Capture(key);
            if (snapshot is null)
            {
                // Une section devenue vide ou enfouie ne doit pas garder son ancien dessin.
                if (_sections.TryGetValue(key, out var stale))
                {
                    stale.Version++;
                    Show(key, stale, null, null, []);
                }
                continue;
            }
            copies++;
            MarkLit(key, snapshot.Light is not null);
            var view = ViewOf(key);
            var version = ++view.Version;
            Interlocked.Increment(ref _meshJobs);
            Task.Run(() =>
            {
                try
                {
                    var (solid, water) = Mesher.Build(snapshot);
                    // La mise en forme des sommets se fait ici aussi : il ne reste que l'envoi à la carte graphique.
                    _meshed.Enqueue((key, version, Prepare(solid), Prepare(water), solid.Plants));
                }
                catch (Exception e) { _error = $"Affichage {key} : {e.Message}"; }
                finally { Interlocked.Decrement(ref _meshJobs); }
            });
        }
    }

    /// <summary>Après un bloc cassé ou posé : recalcule tout de suite les sections touchées.</summary>
    public void Refresh(BlockPos p)
    {
        var done = new HashSet<SectionKey>();
        for (var dy = -2; dy <= 2; dy++)
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
        {
            var y = p.Y + dy;
            if ((uint)y >= WorldConst.Height) continue;
            var key = new SectionKey(ChunkPos.Of(p.X + dx, p.Z + dz), y >> 4);
            if (!_displayed.Contains(key.Pos) || !done.Add(key)) continue;
            var view = ViewOf(key);
            view.Version++;
            var snapshot = Capture(key);
            var (solid, water) = snapshot is null ? (new MeshData(), new MeshData()) : Mesher.Build(snapshot);
            MarkLit(key, snapshot?.Light is not null);
            Show(key, view, Prepare(solid), Prepare(water), solid.Plants);
        }
        RefreshLight(p, done);
    }

    /// <summary>Un liquide a coulé ici : les sections touchées seront redessinées sous peu, une seule fois chacune.</summary>
    public void Flowed(BlockPos p)
    {
        for (var dy = -1; dy <= 1; dy++)
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
        {
            var y = p.Y + dy;
            if ((uint)y >= WorldConst.Height) continue;
            var key = new SectionKey(ChunkPos.Of(p.X + dx, p.Z + dz), y >> 4);
            if (_displayed.Contains(key.Pos)) _flowed.Add(key);
        }
    }

    private void MarkLit(SectionKey key, bool lit)
    {
        if (lit) _lit.Add(key);
        else _lit.Remove(key);
    }

    /// <summary>Une lampe porte à 14 blocs : les sections voisines sont recalculées un peu après.</summary>
    private void RefreshLight(BlockPos p, HashSet<SectionKey> alreadyDone)
    {
        var center = ChunkPos.Of(p.X, p.Z);
        var around = new List<SectionKey>();
        var lamps = false;
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
        {
            var index = (p.Y >> 4) + dy;
            var key = new SectionKey(new ChunkPos(center.X + dx, center.Z + dz), index);
            if ((uint)index >= WorldConst.SectionCount || !_displayed.Contains(key.Pos)) continue;
            lamps |= _lit.Contains(key) ||
                     (_world.TryGet(key.Pos, out var chunk) && chunk.Section(index).HasLamp);
            if (!alreadyDone.Contains(key)) around.Add(key);
        }
        if (lamps)
            foreach (var key in around) _toMesh.Enqueue(key);
    }

    /// <summary>Un réglage a changé : tout est redessiné.</summary>
    public void RedrawAll() => _displayed.Clear();

    /// <summary>Un chunk entier a été remplacé : lui et ses voisins seront redessinés.</summary>
    public void Reload(ChunkPos pos)
    {
        ReadOnlySpan<(int, int)> around = [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)];
        foreach (var (dx, dz) in around) _displayed.Remove(new ChunkPos(pos.X + dx, pos.Z + dz));
    }

    private SectionView ViewOf(SectionKey key)
    {
        if (!_sections.TryGetValue(key, out var view)) _sections[key] = view = new SectionView();
        return view;
    }

    private void Show(SectionKey key, SectionView view, Prepared? solid, Prepared? water, List<System.Numerics.Vector3> plants)
    {
        view.Solid = Apply(view.Solid, solid, _materials.Solid, key);
        view.Water = Apply(view.Water, water, _materials.Water, key);
        if (view.Water is not null) view.Water.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        PlacePlants(key, view, plants);
    }

    private MeshInstance3D? Apply(MeshInstance3D? node, Prepared? data, Material material, SectionKey key)
    {
        if (data is null)
        {
            node?.QueueFree();
            return null;
        }
        var mesh = Upload(data, material);
        if (node is null)
        {
            node = new MeshInstance3D { Position = new Vector3(key.Pos.X * 16, key.Index * 16, key.Pos.Z * 16) };
            AddChild(node);
        }
        node.Mesh = mesh;
        return node;
    }

    /// <summary>Les sommets d'un dessin, prêts à envoyer ; préparés hors du fil d'affichage.</summary>
    private sealed record Prepared(Vector3[] Positions, Vector3[] Normals, Vector2[] Uvs, Vector2[] Extra, int[] Indices);

    private static Prepared? Prepare(MeshData data)
    {
        if (data.IsEmpty) return null;
        var count = data.Positions.Count;
        var positions = new Vector3[count];
        var normals = new Vector3[count];
        var uvs = new Vector2[count];
        var extra = new Vector2[count];
        for (var i = 0; i < count; i++)
        {
            var p = data.Positions[i];
            var n = data.Normals[i];
            positions[i] = new Vector3(p.X, p.Y, p.Z);
            normals[i] = new Vector3(n.X, n.Y, n.Z);
            uvs[i] = new Vector2(data.Uvs[i].X, data.Uvs[i].Y);
            // Ombre (≤ 1) et lampe (par pas de 2) dans un nombre, texture et ciel dans l'autre ; le shader les sépare.
            var lamp = i < data.Lamp.Count ? Mathf.RoundToInt(data.Lamp[i] * 100) : 0;
            var sky = i < data.Sky.Count ? Mathf.RoundToInt(data.Sky[i] * 15) : 15;
            extra[i] = new Vector2(data.Layers[i] + 1000 * sky, lamp * 2 + data.Shade[i]);
        }
        return new Prepared(positions, normals, uvs, extra, data.Indices.ToArray());
    }

    private static ArrayMesh Upload(Prepared data, Material material)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = data.Positions;
        arrays[(int)Mesh.ArrayType.Normal] = data.Normals;
        arrays[(int)Mesh.ArrayType.TexUV] = data.Uvs;
        arrays[(int)Mesh.ArrayType.TexUV2] = data.Extra;
        arrays[(int)Mesh.ArrayType.Index] = data.Indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }

    public static ArrayMesh ToMesh(MeshData data, Material material) =>
        Prepare(data) is { } prepared ? Upload(prepared, material) : new ArrayMesh();

    private void Recenter(ChunkPos center)
    {
        _center = center;
        var limit = (_radius + 2) * (_radius + 2);
        bool Far(ChunkPos p) => (p.X - center.X) * (p.X - center.X) + (p.Z - center.Z) * (p.Z - center.Z) > limit;

        // Les colonnes dont le calcul était encore en attente seront remises dans la file.
        foreach (var key in _toMesh) _displayed.Remove(key.Pos);
        _toMesh.Clear();
        _displayed.RemoveWhere(Far);
        foreach (var key in _sections.Keys.Where(k => Far(k.Pos)).ToArray())
        {
            var view = _sections[key];
            view.Solid?.QueueFree();
            view.Water?.QueueFree();
            PlacePlants(key, view, []);
            _sections.Remove(key);
        }
        _lit.RemoveWhere(k => Far(k.Pos));
        UnloadFar(center);
    }
}
