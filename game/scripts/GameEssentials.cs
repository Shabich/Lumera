using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>Les objets indispensables : seau, canne à pêche, instruments, panneaux, cadres…</summary>
public sealed partial class Game
{
    private readonly Random _chance = new();
    private Fishing? _fishing;
    private Node3D? _bobber;
    private Vector3 _bobberAt;
    private readonly SignEditor _signs = new();
    private bool _zooming;
    private float _fov = 75;
    private double _sinceDisplays = 1;

    /// <summary>On est en train d'écrire sur un panneau : les commandes du jeu sont suspendues.</summary>
    private bool Writing => _signs.IsOpen;

    private void StartEssentials()
    {
        AddChild(_signs);
        _signs.Closed += () =>
        {
            if (!Paused && !_hud.PanelOpen) Pointer.Mode = Input.MouseModeEnum.Captured;
        };
    }

    /// <summary>L'objet en main devient un autre (seau plein, seau vide). En créatif, rien ne change.</summary>
    private void Swap(ChunkPos chunk, int into)
    {
        if (Creative || _bag.Slots[_slot] is not { } stack) return;
        var rest = stack.Count > 1 ? stack with { Count = stack.Count - 1 } : null;
        _bag.Slots[_slot] = rest;
        if (Session is not { Connected: true }) _bag.Note(chunk, stack.Item, -1);
        if (rest is null)
        {
            _bag.Slots[_slot] = new Stack(into, 1);
            if (Session is not { Connected: true }) _bag.Note(chunk, into, 1);
            _hud.Refresh();
        }
        else Gain(chunk, into, 1);
    }

    private RayHit? Aim(float reach, bool water)
    {
        if (ShipAhead(reach) is not null) return null;
        var eye = new NVector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        return Raycast.Cast(_world.Peek, eye, new NVector3(d.X, d.Y, d.Z), reach, water);
    }

    /// <summary>Les objets qui agissent même sans viser un bloc plein. Vrai si le clic a servi.</summary>
    private bool UseTool()
    {
        switch (Held)
        {
            case Items.LongueVue:
                return true;
            case Items.Seau or Items.SeauEau or Items.SeauLave:
                UseBucket();
                return true;
            case Items.CanneAPeche:
                UseRod();
                return true;
            default:
                return false;
        }
    }

    private void UseBucket()
    {
        _actionCooldown = 0.35;
        if (Held == Items.Seau)
        {
            if (Aim(Reach, true) is not { } hit || _world.Peek(hit.Block) is not { } liquid || liquid is not (Block.Eau or Block.Lave)) return;
            // Une mer ou un lac ne se vide pas : entourée d'eau, la case se remplit aussitôt.
            var endless = liquid == Block.Eau && ((BlockPos[])[hit.Block.Offset(1, 0, 0), hit.Block.Offset(-1, 0, 0), hit.Block.Offset(0, 0, 1), hit.Block.Offset(0, 0, -1)])
                .Count(p => Fluids.IsWaterSource(_world.Peek(p))) >= 2;
            if (!endless && !Edit(hit.Block, Block.Air)) return;
            _sounds.Play(Sound.Eau);
            Swap(hit.Block.Chunk, liquid == Block.Eau ? Items.SeauEau : Items.SeauLave);
            return;
        }
        if (Aim(Reach, false) is not { } solid || _world.Peek(solid.Block) is not { } target) return;
        // On verse à la place d'une herbe ou d'une plante des mers ; sinon, contre la face visée.
        var at = Rules.IsDecor(target) || Blocks.IsAquatic(target) || target == Block.Lave ? solid.Block : solid.Previous;
        if ((uint)at.Y >= WorldConst.Height || _world.Peek(at) is not { } there) return;
        var water = Held == Items.SeauEau;
        var pour = water ? Block.Eau : Block.Lave;
        // Versés l'un dans l'autre (ou la lave contre l'eau), ils se figent tout de suite ; le reste du temps,
        // c'est l'écoulement qui s'en charge.
        var meets = water ? Fluids.IsLava(there) : Blocks.IsWater(there) ||
            ((BlockPos[])[at.Offset(1, 0, 0), at.Offset(-1, 0, 0), at.Offset(0, 0, 1), at.Offset(0, 0, -1), at.Offset(0, -1, 0), at.Offset(0, 1, 0)])
            .Any(p => (uint)p.Y < WorldConst.Height && Blocks.IsWater(_world.Peek(p)));
        if (meets)
        {
            pour = Block.Basalte;
            _hud.Announce("L'eau et la lave se figent en basalte.");
        }
        if (pour != Block.Eau && _body.Overlaps(at)) return;
        if (!Edit(at, pour)) return;
        _placed.Add(at);
        _sounds.Play(Sound.Eau);
        Swap(at.Chunk, Items.Seau);
    }

    private void UseRod()
    {
        _actionCooldown = 0.5;
        _fishing ??= new Fishing(_chance);
        if (_fishing.Cast)
        {
            var spot = new BlockPos((int)Math.Floor(_bobberAt.X), (int)Math.Floor(_bobberAt.Y - 0.3f), (int)Math.Floor(_bobberAt.Z));
            var caught = _fishing.Reel();
            StopFishing();
            _sounds.Play(Sound.Poser);
            if (caught == 0) return;
            Gain(spot.Chunk, caught, 1);
            _hud.Announce($"Tu remontes : {Items.Get(caught).Name} !");
            WearHeld();
            return;
        }
        if (Aim(14, true) is not { } hit || !Blocks.IsWater(_world.Peek(hit.Block)))
        {
            _hud.Announce("Vise de l'eau pour lancer la ligne.");
            return;
        }
        _fishing.Throw(_rain > 0.3f);
        _bobberAt = new Vector3(hit.Block.X + 0.5f, hit.Block.Y + 0.92f, hit.Block.Z + 0.5f);
        _bobber = Bobber();
        AddChild(_bobber);
        _bobber.Position = _bobberAt;
        _sounds.PlayAt(Sound.Eau, _bobberAt);
    }

    private static Node3D Bobber()
    {
        var root = new Node3D();
        foreach (var (y, color, size) in new[] { (0.06f, "e8584a", 0.18f), (-0.06f, "f4f8ff", 0.16f), (0.2f, "f4f8ff", 0.05f) })
            root.AddChild(new MeshInstance3D
            {
                Position = new Vector3(0, y, 0),
                Mesh = new BoxMesh
                {
                    Size = new Vector3(size, 0.12f, size),
                    Material = new StandardMaterial3D { AlbedoColor = new Color(color), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
                },
            });
        return root;
    }

    private void StopFishing()
    {
        _bobber?.QueueFree();
        _bobber = null;
        if (_fishing is { Cast: true }) _fishing.Reel();
    }

    private void UpdateEssentials(double delta)
    {
        if (_fishing is { Cast: true } fishing && _bobber is { } bobber)
        {
            var far = bobber.Position.DistanceTo(new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z)) > 20;
            if (Held != Items.CanneAPeche || far) StopFishing();
            else
            {
                if (fishing.Update(delta))
                {
                    _sounds.PlayAt(Sound.Eau, _bobberAt);
                    _hud.Announce("Ça mord !");
                }
                var time = Godot.Time.GetTicksMsec() / 1000f;
                bobber.Position = _bobberAt + new Vector3(0, fishing.Biting ? -0.16f + Mathf.Sin(time * 25) * 0.05f : Mathf.Sin(time * 2) * 0.03f, 0);
            }
        }

        // La longue-vue : tant qu'on garde le clic droit.
        var zoom = _zooming && Held == Items.LongueVue && !Paused && !_hud.PanelOpen && Input.IsMouseButtonPressed(MouseButton.Right);
        _zooming = zoom;
        _camera.Fov = Mathf.Lerp(_camera.Fov, zoom ? 18 : _fov, (float)Math.Min(1, delta * 12));
        _hands.Visible = !zoom && !_filming && !SeenFromBehind;

        _hud.SetInstrument(Held switch
        {
            Items.Boussole => Compass(),
            Items.Horloge => Instruments.Clock(Time, DayLength),
            _ => null,
        });

        if ((_sinceDisplays += delta) >= 0.4)
        {
            _sinceDisplays = 0;
            ShowDisplays();
        }
    }

    private string Compass()
    {
        var goal = _home ?? _world.Generator.FindSpawn();
        return Instruments.Compass(goal.X + 0.5 - _body.X, goal.Z + 0.5 - _body.Z, _yaw, _home is not null);
    }

    /// <summary>Clic droit sur les blocs de cette famille. Vrai si le clic a servi.</summary>
    private bool UseEssentialBlock(RayHit hit, Block target)
    {
        var at = hit.Block;
        if (Essentials.IsFrame(target))
        {
            UseFrame(at);
            return true;
        }
        if (Essentials.IsSign(target) && !Essentials.IsSign(Items.AsBlock(Held)))
        {
            WriteOn(at);
            return true;
        }
        if (Essentials.IsPainting(target) && Held == 0)
        {
            Edit(at, Essentials.NextPainting(target));
            _sounds.Play(Sound.Poser);
            return true;
        }
        if (Essentials.IsCake(target))
        {
            _actionCooldown = 0.5;
            if (!Creative && !_vitals.Bite()) _hud.Announce("Tu n'as plus faim.");
            else if (Edit(at, Essentials.Bitten(target))) _sounds.Play(Sound.Croque);
            return true;
        }
        if (Held == Items.Briquet && Essentials.IsCampfire(target))
        {
            _actionCooldown = 0.5;
            if (Edit(at, target == Block.FeuDeCamp ? Block.FeuDeCampAllume : Block.FeuDeCamp))
            {
                _sounds.Play(Sound.Toc);
                WearHeld();
            }
            return true;
        }
        if (Held is Items.PelleBois or Items.PellePierre or Items.PelleLunargent &&
            target is Block.Herbe or Block.Terre or Block.Mousse or Block.HerbeBrume)
        {
            var above = at.Offset(0, 1, 0);
            if (_world.Peek(above) is { } plant && Blocks.Get(plant).Shape == Shape.Cross) BreakBlock(above, 0);
            if (_world.Peek(above) == Block.Air && Edit(at, Block.Sentier))
            {
                _sounds.Play(Sound.Poser);
                WearHeld();
            }
            return true;
        }
        if (Held == Items.Rosee)
        {
            _actionCooldown = 0.4;
            Sprinkle(at);
            return true;
        }
        // Un échafaudage en main sur un échafaudage : la colonne monte d'un étage.
        if (target == Block.Echafaudage && Held == (int)Block.Echafaudage)
        {
            var top = at;
            while (_world.Peek(top) == Block.Echafaudage) top = top.Offset(0, 1, 0);
            if (_world.Peek(top) == Block.Air && Edit(top, Block.Echafaudage))
            {
                _placed.Add(top);
                Use(top);
            }
            return true;
        }
        return false;
    }

    private void Sprinkle(BlockPos at)
    {
        if (Session is ClientSession guest)
        {
            // C'est l'hôte qui fait pousser ; il rend la rosée si elle ne sert à rien.
            Use(at);
            guest.Tend(at);
            return;
        }
        if (Growth.Fertilize(_world, at, _chance) is not { } changed) return;
        foreach (var p in changed)
        {
            _view.Refresh(p);
            Session?.LocalEdit(p, _world.GetBlock(p));
        }
        _sounds.Play(Sound.Don);
        Use(at);
    }

    private void UseFrame(BlockPos p)
    {
        _actionCooldown = 0.4;
        if (_world.ChestAt(p) is not { } slots) return;
        if (slots[0] is not null)
        {
            _chest = p;
            TakeFromChest(0);
            _chest = null;
            _sounds.Play(Sound.Poser);
            return;
        }
        if (_bag.Slots[_slot] is not { } stack) return;
        var one = stack with { Count = 1 };
        if (!Creative) _bag.Slots[_slot] = stack.Count > 1 ? stack with { Count = stack.Count - 1 } : null;
        if (Session is ClientSession client) client.Deposit(p, one.Item, 1, one.Wear, one.Enchant);
        else
        {
            _world.Deposit(p, one.Item, 1, one.Wear, one.Enchant);
            if (!Creative) NoteChest(p, one.Item, -1, one.Wear, one.Enchant);
            (Session as HostSession)?.LocalChest(p);
        }
        _sounds.Play(Sound.Poser);
        _hud.Refresh();
        _sinceDisplays = 1;
    }

    private void WriteOn(BlockPos p)
    {
        _actionCooldown = 0.5;
        Pointer.Mode = Input.MouseModeEnum.Visible;
        _signs.Open(_world.SignAt(p) ?? "", text =>
        {
            if (!_world.SetSign(p, text)) return;
            if (Session is ClientSession guest) guest.WriteSign(p, _world.SignAt(p) ?? "");
            (Session as HostSession)?.PublishSign(p);
            _sinceDisplays = 1;
        });
    }

    /// <summary>Avant de casser un cadre garni, on récupère ce qu'il montre.</summary>
    private void EmptyFrame(BlockPos p, Block block)
    {
        if (!Essentials.IsFrame(block) || _world.ChestAt(p) is not { } slots || slots[0] is null) return;
        _chest = p;
        TakeFromChest(0);
        _chest = null;
        // Chez un ami, la demande est partie avant le coup : ici, le cadre est déjà vide.
        slots[0] = null;
    }

    /// <summary>Un échafaudage cassé emporte tout ce qui montait au-dessus.</summary>
    private void Collapse(BlockPos pos)
    {
        for (var p = pos.Offset(0, 1, 0); p.Y < WorldConst.Height && _world.Peek(p) == Block.Echafaudage; p = p.Offset(0, 1, 0))
        {
            if (!Edit(p, Block.Air)) break;
            Shatter(p, Block.Echafaudage);
            if (!Creative) Harvest(p, (int)Block.Echafaudage, 1);
        }
    }

    // ----- Ce qui se voit sur les cadres et les panneaux -----

    private readonly System.Collections.Generic.Dictionary<BlockPos, (string Key, Node3D Node)> _displays = [];

    private void ShowDisplays()
    {
        var seen = new System.Collections.Generic.HashSet<BlockPos>();
        var here = ChunkPos.Of((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z));
        for (var dx = -3; dx <= 3; dx++)
        for (var dz = -3; dz <= 3; dz++)
        {
            if (!_world.TryGet(new ChunkPos(here.X + dx, here.Z + dz), out var chunk)) continue;
            foreach (var ((x, y, z), slots) in chunk.Chests)
            {
                var block = chunk.Get(x, y, z);
                if (!Essentials.IsFrame(block) || slots[0] is not { } shown) continue;
                var p = new BlockPos(chunk.Pos.X * 16 + x, y, chunk.Pos.Z * 16 + z);
                Display(p, $"{block}:{shown.Item}", () => Exhibit(p, block, shown.Item), seen);
            }
            foreach (var ((x, y, z), text) in chunk.Signs)
            {
                var block = chunk.Get(x, y, z);
                if (!Essentials.IsSign(block)) continue;
                var p = new BlockPos(chunk.Pos.X * 16 + x, y, chunk.Pos.Z * 16 + z);
                Display(p, $"{block}:{text}", () => Lettering(p, block, text), seen);
            }
        }
        foreach (var p in _displays.Keys.Where(p => !seen.Contains(p)).ToArray())
        {
            _displays[p].Node.QueueFree();
            _displays.Remove(p);
        }
    }

    private void Display(BlockPos p, string key, Func<Node3D> make, System.Collections.Generic.HashSet<BlockPos> seen)
    {
        seen.Add(p);
        if (_displays.TryGetValue(p, out var old))
        {
            if (old.Key == key) return;
            old.Node.QueueFree();
        }
        var node = make();
        AddChild(node);
        _displays[p] = (key, node);
    }

    /// <summary>La direction dans laquelle regarde un cadre ou un panneau (vers celui qui l'a posé).</summary>
    private static float Facing(Block block, Block first) => -((int)block - (int)first) * Mathf.Pi / 2;

    private Node3D Exhibit(BlockPos p, Block block, int item)
    {
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y + 0.5f, p.Z + 0.5f), Rotation = new Vector3(0, Facing(block, Block.Cadre), 0) };
        var shown = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.55f, 0.55f) },
            Position = new Vector3(0, 0, -0.5f + 2.5f / 16),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = _materials.IconOf(item),
                Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        };
        root.AddChild(shown);
        return root;
    }

    private static Node3D Lettering(BlockPos p, Block block, string text)
    {
        var turn = Facing(block, Block.Panneau);
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y + 10.5f / 16, p.Z + 0.5f), Rotation = new Vector3(0, turn, 0) };
        // Le même texte des deux côtés de la planche.
        foreach (var (z, yaw) in new[] { (1.1f / 16, 0f), (-1.1f / 16, Mathf.Pi) })
            root.AddChild(new Label3D
            {
                Text = text,
                Position = new Vector3(0, 0, z),
                Rotation = new Vector3(0, yaw, 0),
                PixelSize = 0.0036f,
                FontSize = 36,
                OutlineSize = 0,
                Width = 230,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = new Color("2a1c12"),
                DoubleSided = false,
            });
        return root;
    }

    /// <summary>Test (--essentiels) : une petite exposition devant le joueur et les objets en main.</summary>
    public void TestEssentials(int scene)
    {
        var at = new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y), (int)Math.Floor(_body.Z) - 6);
        void Set(int dx, int dy, int dz, Block b)
        {
            _world.SetBlock(at.Offset(dx, dy, dz), b);
            _view.Refresh(at.Offset(dx, dy, dz));
        }
        for (var dx = -7; dx <= 7; dx++)
        for (var dz = -4; dz <= 7; dz++)
        {
            Set(dx, -1, dz, Block.Planches);
            for (var dy = 0; dy <= 6; dy++) Set(dx, dy, dz, Block.Air);
        }
        if (scene == 2)
        {
            // Les couleurs : enduit, laine, verre, dalle, tapis, escalier.
            for (var c = 0; c < Essentials.Colors; c++)
            {
                var x = c - 6;
                Set(x, 0, -2, Essentials.Plaster(c));
                Set(x, 1, -2, Essentials.Wool(c));
                Set(x, 2, -2, Essentials.StainedGlass(c));
                Set(x, 0, 0, Essentials.PlasterStair(c, 0));
                Set(x, 0, 2, c % 2 == 0 ? Essentials.PlasterSlab(c) : Essentials.Carpet(c));
            }
        }
        else
        {
            for (var x = -6; x <= 6; x++)
            for (var y = 0; y <= 3; y++) Set(x, y, -3, Block.Pierre);
            for (var i = 0; i < 4; i++) Set(-5 + i * 2, 1, -2, Essentials.Painting(i, 0));
            Set(3, 1, -2, Block.Cadre);
            _world.Deposit(at.Offset(3, 1, -2), Items.Boussole, 1);
            Set(5, 1, -2, Block.Cadre);
            _world.Deposit(at.Offset(5, 1, -2), Items.EpeeLunargent, 1);
            Set(-4, 0, 0, Block.Panneau);
            _world.SetSign(at.Offset(-4, 0, 0), "Chez les veilleurs : entrez !");
            Set(-2, 0, 0, Block.Tonneau);
            Set(-1, 0, 0, Block.FeuDeCampAllume);
            Set(0, 0, 0, Block.Gateau);
            Set(1, 0, 0, (Block)((int)Block.Gateau + 3));
            Set(2, 0, 0, Block.Torche);
            for (var y = 0; y < 3; y++) Set(4, y, 0, Block.Echafaudage);
            Set(-6, 0, 0, Block.PousseArbre);
            Set(6, 0, 0, Block.PousseSombre);
            Set(5, 0, 0, Block.PousseArgent);
            for (var z = 2; z <= 6; z++) Set(0, -1, z, Block.Sentier);
        }
        int[] bar = [Items.SeauEau, Items.Boussole, Items.Horloge, Items.Cisailles, Items.CanneAPeche, Items.PelleLunargent, Items.Rosee, Items.Briquet, Items.LongueVue];
        for (var i = 0; i < bar.Length; i++) _bag.Slots[i] = new Stack(bar[i], 1);
        int[] rest = [Items.Seau, Items.SeauLave, Items.PelleBois, Items.PellePierre, (int)Block.Torche, (int)Block.Echafaudage, (int)Block.Tonneau,
            (int)Block.Panneau, (int)Block.Cadre, (int)Block.FeuDeCamp, (int)Block.Gateau, (int)Essentials.Painting(0, 0), Items.Pain, Items.Confiture,
            Items.Brochette, Items.Soupe, Items.CasqueCuir, Items.PlastronLunargent, Items.JambieresEcaille, Items.Pigment, Items.Pigment + 6,
            (int)Block.PousseArbre, (int)Essentials.Plaster(3), (int)Essentials.PlasterStair(8), (int)Essentials.StainedGlass(7), (int)Essentials.Carpet(10)];
        for (var i = 0; i < rest.Length && i + 9 < _bag.Slots.Length; i++) _bag.Slots[i + 9] = new Stack(rest[i], 1);
        _hud.Refresh();
    }
}
