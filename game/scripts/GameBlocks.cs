using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les blocs qui bougent : le coffre qui s'ouvre, la porte qui pivote.</summary>
public sealed partial class Game
{
    private sealed class MovingBlock
    {
        public required BlockPos At;
        public required Node3D Root;
        public Node3D? Lid;
        public Block Was;
        public float Progress;
        public bool Closing;
        public bool WallAlongX;
        public readonly System.Collections.Generic.List<(Node3D Node, Leaf Leaf)> Leaves = [];
        public bool Opening;
    }

    private readonly System.Collections.Generic.Dictionary<BlockPos, MovingBlock> _moving = [];

    private MeshInstance3D Piece(MeshData data, BlockPos at)
    {
        // La pièce prend la lumière de l'endroit où elle est.
        var chunk = at.Chunk;
        var snapshot = SectionSnapshot.Capture(_world, chunk, at.Y >> 4);
        int x = at.X & 15, y = at.Y & 15, z = at.Z & 15;
        var lamp = (snapshot?.Light?.At(x, y, z) ?? 0) / (float)LightField.Max;
        Mesher.Lit(data, lamp, snapshot?.Sky(x, y, z) ?? 1);
        return new MeshInstance3D { Mesh = WorldView.ToMesh(data, _materials.Solid) };
    }

    private void Hide(BlockPos p)
    {
        _view.Hidden.Add(p);
        _view.Refresh(p);
    }

    private void Finish(MovingBlock m)
    {
        _moving.Remove(m.At);
        m.Root.QueueFree();
        _view.Hidden.Remove(m.At);
        _view.Refresh(m.At);
    }

    /// <summary>Le couvercle bascule vers l'arrière, à l'opposé de celui qui ouvre.</summary>
    private void SwingChest(BlockPos p)
    {
        if (_moving.TryGetValue(p, out var already))
        {
            already.Closing = false;
            return;
        }
        if (_world.Peek(p) == Block.Tonneau)
        {
            OpenBarrel(p);
            return;
        }
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y, p.Z + 0.5f) };
        AddChild(root);
        // La caisse reste tournée comme le coffre posé : l'avant ne change pas de côté.
        var chest = _world.Peek(p) ?? Block.Coffre;
        root.Rotation = new Vector3(0, chest switch
        {
            Block.CoffreOuest => -Mathf.Pi / 2,
            Block.CoffreNord => Mathf.Pi,
            Block.CoffreEst => Mathf.Pi / 2,
            _ => 0,
        }, 0);
        var body = Piece(Mesher.ChestBody(), p);
        body.Position = new Vector3(-0.5f, 0, -0.5f);
        root.AddChild(body);
        var lid = new Node3D { Position = new Vector3(0, Mesher.ChestHinge, -0.5f + 1 / 16f) };
        lid.AddChild(Piece(Mesher.ChestLid(), p));
        root.AddChild(lid);
        Hide(p);
        _moving[p] = new MovingBlock { At = p, Root = root, Lid = lid, Was = chest };
        _sounds.Play(Sound.Poser);
    }

    /// <summary>Le couvercle du tonneau bascule à l'opposé de celui qui ouvre.</summary>
    private void OpenBarrel(BlockPos p)
    {
        // Le fût est pareil à chaque quart de tour : on le tourne pour que la charnière soit au fond.
        var root = new Node3D
        {
            Position = new Vector3(p.X + 0.5f, p.Y, p.Z + 0.5f),
            Rotation = new Vector3(0, Mathf.Round(_yaw / (Mathf.Pi / 2)) * Mathf.Pi / 2, 0),
        };
        AddChild(root);
        root.AddChild(Piece(Mesher.BarrelBody(), p));
        var lid = new Node3D { Position = new Vector3(0, Mesher.BarrelHinge, -0.5f + 1 / 16f) };
        lid.AddChild(Piece(Mesher.BarrelLid(), p));
        root.AddChild(lid);
        Hide(p);
        _moving[p] = new MovingBlock { At = p, Root = root, Lid = lid, Was = Block.Tonneau };
        _sounds.Play(Sound.Poser);
    }

    /// <summary>La porte vient de changer d'état : on la montre pivoter de l'ancien au nouveau.</summary>
    private void SwingDoor(BlockPos p)
    {
        if (_world.Peek(p) is not { } block || !Rules.IsDoor(block) || _moving.ContainsKey(p)) return;
        bool Wall(int dx) => _world.Peek(p.Offset(dx, 0, 0)) is { } b && Blocks.IsOpaque(b);
        var alongX = Wall(-1) || Wall(1);
        var root = new Node3D();
        AddChild(root);
        root.AddChild(Piece(Mesher.DoorPanel(alongX), p));
        Hide(p);
        var moving = new MovingBlock { At = p, Root = root, Was = block, WallAlongX = alongX };
        _moving[p] = moving;
        Pose(moving);
    }

    /// <summary>Trappe, volets ou portillon : le bloc a changé, ses battants vont d'une position à l'autre.</summary>
    private void SwingPanels(BlockPos p, Swing swing)
    {
        if (_world.Peek(p) is not { } block) return;
        if (_moving.TryGetValue(p, out var previous)) Finish(previous);
        var info = Blocks.Get(swing.Closed);
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y, p.Z + 0.5f), Rotation = new Vector3(0, -swing.Turn * Mathf.Pi / 2, 0) };
        AddChild(root);
        var centre = new System.Numerics.Vector3(0.5f, 0, 0.5f);
        var moving = new MovingBlock { At = p, Root = root, Was = block, Opening = block != swing.Closed };
        if (swing.Fixed.Length > 0) root.AddChild(Piece(Mesher.Parts(swing.Fixed, info, centre), p));
        foreach (var leaf in swing.Leaves)
        {
            var hinge = leaf.Pivot - centre;
            var node = new Node3D { Position = new Vector3(hinge.X, hinge.Y, hinge.Z) };
            node.AddChild(Piece(Mesher.Parts(leaf.Boxes, info, leaf.Pivot), p));
            root.AddChild(node);
            moving.Leaves.Add((node, leaf));
        }
        Hide(p);
        _moving[p] = moving;
        Pose(moving);
    }

    private static void Pose(MovingBlock m)
    {
        var t = Mathf.SmoothStep(0, 1, m.Progress);
        if (m.Leaves.Count > 0)
        {
            var part = m.Opening ? t : 1 - t;
            foreach (var (node, leaf) in m.Leaves)
            {
                var angle = part * leaf.Quarter * Mathf.Pi / 2;
                node.Rotation = leaf.AroundX ? new Vector3(angle, 0, 0) : new Vector3(0, angle, 0);
            }
            return;
        }
        if (m.Lid is { } lid)
        {
            // Vers l'arrière : le bout du couvercle monte puis passe derrière la charnière.
            lid.Rotation = new Vector3(-t * 1.9f, 0, 0);
            return;
        }
        var opening = m.Was == Block.PorteOuverte;
        var amount = opening ? t : 1 - t;
        var from = Mesher.DoorCenter(m.WallAlongX, false);
        var to = Mesher.DoorCenter(m.WallAlongX, true);
        m.Root.Position = new Vector3(m.At.X + Mathf.Lerp(from.X, to.X, amount), m.At.Y, m.At.Z + Mathf.Lerp(from.Y, to.Y, amount));
        m.Root.Rotation = new Vector3(0, amount * Mathf.Pi / 2, 0);
    }

    private void UpdateMoving(double delta)
    {
        if (_moving.Count == 0) return;
        // En essai, on fige à mi-course pour la photo.
        if (_testHold)
        {
            foreach (var m in _moving.Values)
            {
                m.Progress = m.Lid is null ? (float)_testProgress : 1;
                Pose(m);
            }
            return;
        }
        foreach (var m in _moving.Values.ToArray())
        {
            // Cassé entre-temps : on laisse le décor reprendre.
            if (_world.Peek(m.At) != m.Was)
            {
                Finish(m);
                continue;
            }
            if (m.Lid is not null)
            {
                if (_chest != m.At || !_hud.PanelOpen) m.Closing = true;
                m.Progress = Mathf.Clamp(m.Progress + (float)delta * (m.Closing ? -4 : 3), 0, 1);
                Pose(m);
                if (m.Closing && m.Progress <= 0) Finish(m);
            }
            else
            {
                m.Progress = Mathf.Min(1, m.Progress + (float)delta * 4);
                Pose(m);
                if (m.Progress >= 1) Finish(m);
            }
        }
    }

    /// <summary>Pour les vues : le paysage seul, sans interface ni main.</summary>
    public void PhotoMode()
    {
        _hud.Visible = _hands.Visible = _outline.Visible = false;
        // Les animaux vivent pendant la pose, le photographe ne bouge pas.
        _filming = true;
    }

    private bool _filming;

    /// <summary>Pour la vue de la baleine : elle passe de trois quarts devant le photographe.</summary>
    public void StageWhale()
    {
        var forward = new Vector3(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
        var view = new CreatureView(Species.Baleine)
        {
            Position = new Vector3((float)_body.X, (float)_body.Y - 17, (float)_body.Z) + forward * 46,
            Rotation = new Vector3(0, _yaw + 1.1f, 0),
        };
        AddChild(view);
        view.Animate(Anim.Vol, 0.4);
    }

    /// <summary>
    /// Test : va voir le golem-montagne le plus proche. Angle en degrés autour de lui (0 : de face, 90 : de
    /// profil), à tant de blocs, l'œil à telle hauteur au-dessus du sol. Un veilleur près du poing donne l'échelle.
    /// </summary>
    public void StageGolem(double angle, double distance, double height, bool sky)
    {
        var generator = _world.Generator;
        var site = (from x in Enumerable.Range(-3, 7)
                    from z in Enumerable.Range(-3, 7)
                    let found = generator.GolemIn(x, z)
                    where found is not null
                    orderby (double)found.X * found.X + (double)found.Z * found.Z
                    select found).First();
        // La même place à chaque capture : il est arrêté, au sud de sa ronde.
        var golem = _wildlife.AddGolem(generator, site, Math.PI / 2);
        golem.Anim = Anim.Repos;
        // --ciel : en plein ciel, sans arbres devant, pour juger sa forme.
        if (sky) golem.Y = 420;
        var turn = golem.Yaw + angle * Math.PI / 180;
        (_body.X, _body.Z) = (golem.X - Math.Sin(turn) * distance, golem.Z - Math.Cos(turn) * distance);
        (_body.Y, _body.Flying) = (golem.Y + height - PlayerBody.EyeHeight, true);
        _yaw = (float)Math.Atan2(_body.X - golem.X, _body.Z - golem.Z);
        _pitch = (float)Math.Atan2(golem.Y + 27 - (golem.Y + height), distance);
        // --haut négatif : debout sur sa terrasse, le regard vers l'escalier. S'il ne nous portait pas, on tomberait.
        if (height < 0)
        {
            double c = Math.Cos(golem.Yaw), s = Math.Sin(golem.Yaw);
            (_body.X, _body.Y, _body.Z, _body.Flying) = (golem.X - 12 * s, golem.Y + 47, golem.Z - 12 * c, false);
            (_yaw, _pitch) = (golem.Yaw + Mathf.Pi, -0.35f);
            Paused = false;
        }
        // Devant son poing droit, puis au milieu de l'escalier.
        foreach (var (x, y, z) in new[] { (15.0, 0.0, -44.0), (0.0, (double)GiantScaleStep, 40.0) })
        {
            double c = Math.Cos(golem.Yaw), s = Math.Sin(golem.Yaw);
            var view = new CreatureView(Species.Veilleur)
            {
                Position = new Vector3((float)(golem.X + x * c + z * s), (float)(golem.Y + y), (float)(golem.Z - x * s + z * c)),
                Rotation = new Vector3(0, golem.Yaw, 0),
            };
            AddChild(view);
        }
        GD.Print($"golem en {golem.X:F0} {golem.Y:F0} {golem.Z:F0}, {site}");
    }

    private const int GiantScaleStep = 20;

    /// <summary>Pour la vue des fonds : un banc qui file, le requin derrière lui, des crabes au premier plan.</summary>
    public void StageSea()
    {
        var forward = new Vector3(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
        var right = new Vector3(Mathf.Cos(_yaw), 0, -Mathf.Sin(_yaw));
        var eye = new Vector3((float)_body.X, (float)_body.Y + 1.6f, (float)_body.Z);
        void Put(Species species, Vector3 at, float yaw, Anim anim, float tilt = 0)
        {
            var view = new CreatureView(species) { Position = at, Rotation = new Vector3(tilt, yaw, 0) };
            AddChild(view);
            for (var i = 0; i < 7; i++) view.Animate(anim, 0.031 * (GetChildCount() % 9 + 1));
        }
        // Tous filent vers la gauche.
        var west = _yaw + Mathf.Pi / 2;
        Put(Species.Requin, eye + forward * 7.5f + right * 3.4f + Vector3.Down * 1.6f, west + 0.25f, Anim.Fuite);
        for (var i = 0; i < 46; i++)
        {
            var a = i * 2.4f;
            var r = 0.35f + i % 7 * 0.28f;
            var at = eye + forward * (8.5f + Mathf.Sin(a) * r * 1.4f) + right * (-1.6f + Mathf.Cos(a) * r * 1.7f) + Vector3.Down * (0.7f + Mathf.Sin(a * 1.7f) * r * 0.55f);
            Put(Species.Aiguillette, at, west + Mathf.Sin(a) * 0.35f, Anim.Fuite);
        }
        foreach (var (ahead, side, turn) in new[] { (4.6f, -1.9f, 0.5f), (6.2f, 1.2f, -0.8f), (8f, -3.4f, 1.9f) })
        {
            var at = eye + forward * ahead + right * side;
            var y = (int)at.Y;
            while (y > 1 && !Blocks.IsOpaque(_world.GetBlock(new BlockPos((int)Math.Floor(at.X), y - 1, (int)Math.Floor(at.Z))))) y--;
            Put(Species.Crabe, new Vector3(at.X, y, at.Z), _yaw + Mathf.Pi + turn, Anim.Curieux);
        }
    }

    /// <summary>Test : un ami devant soi, de trois quarts, avec l'objet en main.</summary>
    public void TestFriend(int item)
    {
        var view = new CreatureView(Species.Veilleur, "Ami", 1);
        var ahead = new Vector3((float)(_body.X - Math.Sin(_yaw) * 2.6), (float)_body.Y, (float)(_body.Z - Math.Cos(_yaw) * 2.6));
        view.Position = ahead;
        view.Rotation = new Vector3(0, _yaw + 2.2f, 0);
        AddChild(view);
        view.Hold(item, _materials);
        for (var i = 0; i < 20; i++) view.Animate(Anim.Repos, 0.1);
    }

    /// <summary>Test : un objet en main.</summary>
    public void TestHold(int item)
    {
        _bag.Slots[_slot] = new Stack(item, 1);
        _hud.Refresh();
    }

    /// <summary>Test : un coffre ouvert et une porte en train de s'ouvrir, juste devant.</summary>
    public void TestFacings()
    {
        var sin = -Math.Sin(_yaw);
        var cos = -Math.Cos(_yaw);
        var at = new BlockPos((int)Math.Floor(_body.X + sin * 4), (int)Math.Floor(_body.Y), (int)Math.Floor(_body.Z + cos * 4));
        void Set(int dx, int dy, int dz, Block b)
        {
            _world.SetBlock(at.Offset(dx, dy, dz), b);
            _view.Refresh(at.Offset(dx, dy, dz));
        }
        for (var dx = -5; dx <= 5; dx++)
        for (var dz = -3; dz <= 3; dz++)
        {
            Set(dx, -1, dz, Block.Planches);
            for (var dy = 0; dy <= 3; dy++) Set(dx, dy, dz, Block.Air);
        }
        // L'avant au sud (vers nous), puis le côté, puis l'arrière.
        Set(-3, 0, 0, Block.Coffre);
        Set(-1, 0, 0, Block.CoffreEst);
        Set(1, 0, 0, Block.Four);
        Set(3, 0, 0, Block.FourEst);
        Kindle(at.Offset(1, 0, 0));
    }

    public void TestMoving()
    {
        var sin = -Math.Sin(_yaw);
        var cos = -Math.Cos(_yaw);
        var at = new BlockPos((int)Math.Floor(_body.X + sin * 3), (int)Math.Floor(_body.Y), (int)Math.Floor(_body.Z + cos * 3));
        // Un petit décor d'essai, posé de force dans le monde.
        void Set(int dx, int dy, int dz, Block b)
        {
            _world.SetBlock(at.Offset(dx, dy, dz), b);
            _view.Refresh(at.Offset(dx, dy, dz));
        }
        for (var dx = -2; dx <= 2; dx++)
        for (var dz = -2; dz <= 3; dz++)
        {
            Set(dx, -1, dz, Block.Planches);
            for (var dy = 0; dy <= 2; dy++) Set(dx, dy, dz, Block.Air);
        }
        Set(-1, 0, 0, Block.Coffre);
        for (var dy = 0; dy <= 1; dy++)
        {
            Set(1, dy, 0, Block.PorteOuverte);
            Set(2, dy, 0, Block.Planches);
        }
        // Devant : une trappe, des volets et un portillon, ouverts à mi-course.
        int[] places = [-2, 0, 2];
        string[] names = ["Trappe", "Volets", "Portillon"];
        for (var i = 0; i < 3; i++)
        {
            var closed = Kit.Find(0, names[i]).First;
            var swing = Kit.SwingOf(closed, _yaw)!;
            Set(places[i], 0, 2, swing.Open);
            SwingPanels(at.Offset(places[i], 0, 2), swing);
        }
        Set(-2, 0, 0, Block.Tonneau);
        Set(0, 0, 0, Block.FeuDeCampAllume);
        SwingChest(at.Offset(-2, 0, 0));
        SwingChest(at.Offset(-1, 0, 0));
        _chest = at.Offset(-1, 0, 0);
        SwingDoor(at.Offset(1, 0, 0));
        SwingDoor(at.Offset(1, 1, 0));
        _testHold = true;
    }

    private bool _testHold;
    private double _testProgress = 0.6;
}
