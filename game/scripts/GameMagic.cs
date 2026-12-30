using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les trois dons : apprendre à un autel, puis les lancer en dépensant de la sève.</summary>
public sealed partial class Game
{
    private const double WeightlessSeconds = 12, RevealSeconds = 8;

    private Magic _magic = new();
    private double _weightless, _reveal;
    private readonly Node3D _revealed = new();

    private void LoadMagic()
    {
        _magic = new Magic(ProjectSettings.GlobalizePath("user://gifts.json"));
        AddChild(_revealed);
    }

    private void Learn(BlockPos altar)
    {
        var gift = _world.Generator.GiftOf(altar);
        if (!_magic.Learn(gift))
        {
            _hud.Announce($"Cet autel enseigne {Magic.Name(gift)} : tu le connais déjà.");
            return;
        }
        _merge.Play(new Vector3(altar.X + 0.5f, altar.Y + 1.5f, altar.Z + 0.5f));
        _hud.Announce($"Tu apprends le don de {Magic.Name(gift)}. R : l'utiliser · T : changer de don.");
    }

    public void Cast()
    {
        if (!_magic.Any)
        {
            _hud.Announce("Tu ne connais aucun don. Cherche les autels des veilleurs.");
            return;
        }
        var gift = _magic.Selected;
        var hit = Target();
        if (gift == Gift.Pousse && hit is null) return;
        if (!_magic.Spend(gift))
        {
            _hud.Announce("Pas assez de sève. Repose-toi ou mange.");
            return;
        }
        _sounds.Play(Sound.Don);
        switch (gift)
        {
            case Gift.Pousse:
                Grow(hit!.Value.Block);
                break;
            case Gift.Apesanteur:
                _weightless = WeightlessSeconds;
                _hud.Announce("Tu deviens léger.");
                break;
            default:
                if (hit is { } h && _world.Peek(h.Previous) == Block.Air && !_body.Overlaps(h.Previous))
                    Edit(h.Previous, Block.Lueur);
                Reveal();
                break;
        }
    }

    /// <summary>Mûrit les cultures visées et autour ; fait lever l'herbe-lueur sur l'herbe.</summary>
    private void Grow(BlockPos target)
    {
        for (var dy = -1; dy <= 1; dy++)
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
        {
            var p = target.Offset(dx, dy, dz);
            if (_world.Peek(p) is not { } block) continue;
            if (Farming.IsGrowing(block)) Edit(p, Block.BleMur);
            else if (block == Block.Herbe && (dx * 7 + dz * 3 + p.X + p.Z) % 4 == 0 && _world.Peek(p.Offset(0, 1, 0)) == Block.Air)
                Edit(p.Offset(0, 1, 0), Block.HerbeLueur);
        }
    }

    /// <summary>Montre un instant les minerais proches, à travers la roche.</summary>
    private void Reveal()
    {
        ClearReveal();
        _reveal = RevealSeconds;
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            NoDepthTest = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        var mesh = new BoxMesh { Size = Vector3.One * 0.25f };
        int x = (int)Math.Floor(_body.X), y = (int)Math.Floor(_body.Y), z = (int)Math.Floor(_body.Z), found = 0;
        for (var dy = -10; dy <= 6; dy++)
        for (var dz = -10; dz <= 10; dz++)
        for (var dx = -10; dx <= 10; dx++)
        {
            var block = _world.Peek(new BlockPos(x + dx, y + dy, z + dz));
            if (block is not (Block.Lunargent or Block.AmbreBraise) || ++found > 200) continue;
            var copy = (StandardMaterial3D)material.Duplicate();
            copy.AlbedoColor = block == Block.Lunargent ? new Color(0.7f, 0.85f, 1, 0.8f) : new Color(1, 0.65f, 0.2f, 0.8f);
            _revealed.AddChild(new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = copy,
                Position = new Vector3(x + dx + 0.5f, y + dy + 0.5f, z + dz + 0.5f),
            });
        }
    }

    private void ClearReveal()
    {
        foreach (var child in _revealed.GetChildren()) child.QueueFree();
    }

    private void UpdateMagic(double delta)
    {
        _magic.Update(delta, _vitals.Food, _vitals.Gear.SapBonus);
        _body.Weightless = (_weightless -= delta) > 0;
        if (_reveal > 0 && (_reveal -= delta) <= 0) ClearReveal();
        _hud.SetSap(_magic);
    }

    /// <summary>Test : se place devant l'arbre colossal le plus proche du départ.</summary>
    public void GoToJungle(double distance)
    {
        var spawn = _world.Generator.FindSpawn();
        var best = Enumerable.Range(-40, 81).SelectMany(cz => Enumerable.Range(-40, 81)
                .Select(cx => _world.Generator.GiantTreeIn(cx + spawn.X / 24, cz + spawn.Z / 24)))
            .Where(t => t is not null).Select(t => t!.Value)
            .MinBy(t => Math.Pow(t.X - spawn.X, 2) + Math.Pow(t.Z - spawn.Z, 2));
        (_body.X, _body.Y, _body.Z) = (best.X + 2.5, best.Ground + 6, best.Z + distance);
        _body.Flying = true;
    }

    /// <summary>Test : regarde la grande île flottante la plus proche du départ.</summary>
    public void GoToIsland(double distance)
    {
        var spawn = _world.Generator.FindSpawn();
        var best = Enumerable.Range(-20, 41).SelectMany(cz => Enumerable.Range(-20, 41)
                .Select(cx => _world.Generator.IslandIn(cx + spawn.X / 80, cz + spawn.Z / 80)))
            .Where(i => i is { Radius: >= 27 }).Select(i => i!.Value)
            .MinBy(i => Math.Pow(i.X - spawn.X, 2) + Math.Pow(i.Z - spawn.Z, 2));
        (_body.X, _body.Y, _body.Z) = (best.X + 0.5, best.Top - best.Depth / 3, best.Z + distance);
        _body.Flying = true;
    }

    /// <summary>Test : survole l'arche la plus proche du départ.</summary>
    public void GoToCanyon(double distance)
    {
        var spawn = _world.Generator.FindSpawn();
        var best = Enumerable.Range(-60, 121).SelectMany(cz => Enumerable.Range(-60, 121)
                .Select(cx => _world.Generator.ArchIn(cx + spawn.X / 40, cz + spawn.Z / 40)))
            .Where(a => a is not null).Select(a => a!.Value)
            .MinBy(a => Math.Pow(a.X - spawn.X, 2) + Math.Pow(a.Z - spawn.Z, 2));
        (_body.X, _body.Y, _body.Z) = best.AlongX
            ? (best.X + 0.5, best.Ground + 6, best.Z + distance)
            : (best.X + distance, best.Ground + 6, best.Z + 0.5);
        _body.Flying = true;
        Look(best.AlongX ? 0 : Mathf.Pi / 2, -0.1f);
    }

    /// <summary>Test : se place près de la cascade la plus proche du départ.</summary>
    public void GoToMist(double distance)
    {
        var spawn = _world.Generator.FindSpawn();
        var n = Enumerable.Range(-80, 161).SelectMany(cz => Enumerable.Range(-80, 161)
                .Select(cx => _world.Generator.NeedleIn(cx + spawn.X / 26, cz + spawn.Z / 26)))
            .Where(n => n is { Fall: >= 0, Height: > 48 } v && _world.Generator.IsMist(v.X - 70, v.Z - 70) && _world.Generator.IsMist(v.X + 70, v.Z + 70) &&
                        _world.Generator.IsMist(v.X - 70, v.Z + 70) && _world.Generator.IsMist(v.X + 70, v.Z - 70)).Select(n => n!.Value)
            .MinBy(n => Math.Pow(n.X - spawn.X, 2) + Math.Pow(n.Z - spawn.Z, 2));
        var (dx, dz) = n.Fall switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) };
        var (x, z) = (n.X + dx * distance + dz * distance * 0.4, n.Z + dz * distance - dx * distance * 0.4);
        _body.X = x + 0.5;
        _body.Z = z + 0.5;
        _body.Y = _world.Generator.HeightAt(n.X + dx * (n.Radius + 2), n.Z + dz * (n.Radius + 2)) + n.Height * 1.05;
        _body.Flying = true;
        Look(Mathf.Atan2((float)(x - n.X), (float)(z - n.Z)), -0.3f);
    }

    /// <summary>Test : survole le lac le plus proche du départ.</summary>
    public void GoToLake(double height)
    {
        var spawn = _world.Generator.FindSpawn();
        bool Deep(int x, int z) => _world.Generator.IsLake(x, z);
        var (x, z) = Enumerable.Range(-100, 201).SelectMany(dz => Enumerable.Range(-100, 201)
                .Select(dx => (X: spawn.X + dx * 24, Z: spawn.Z + dz * 24)))
            .Where(p => Deep(p.X, p.Z) && Deep(p.X + 60, p.Z) && Deep(p.X - 60, p.Z) && Deep(p.X, p.Z + 60) && Deep(p.X, p.Z - 60))
            .MinBy(p => Math.Pow(p.X - spawn.X, 2) + Math.Pow(p.Z - spawn.Z, 2));
        (_body.X, _body.Y, _body.Z) = (x + 0.5, WorldConst.SeaLevel + height, z + 0.5);
        _body.Flying = true;
        Look(0, -0.3f);
    }

    /// <summary>Test : se place devant l'autel le plus proche du départ.</summary>
    public void GoToAltar()
    {
        for (var r = 0; r < 8; r++)
        for (var rz = -r; rz <= r; rz++)
        for (var rx = -r; rx <= r; rx++)
        {
            if (_world.Generator.AltarIn(rx, rz) is not { } p) continue;
            (_body.X, _body.Y, _body.Z) = (p.X + 0.5, p.Y + 0.5, p.Z + 4.5);
            _body.Flying = true;
            return;
        }
    }

    /// <summary>Test : apprend un don et le lance sur ce qui est visé.</summary>
    public void TestMagic(Gift gift)
    {
        _magic = new Magic();
        _magic.Learn(gift);
        Cast();
    }
}
