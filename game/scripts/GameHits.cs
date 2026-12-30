using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les coups portés aux créatures, tels que chacun les voit : cris, sursauts, et la mort.</summary>
public sealed partial class Game
{
    /// <summary>Une créature morte, le temps qu'elle tombe et s'efface. Ce n'est plus qu'une image.</summary>
    private sealed class Dead
    {
        public required CreatureView View;
        public required Fall Fall;
        public required Vector3 To;
        public float Sign, Half, Top, Speed, Floor, Ceiling;
        public double Age, Motes;
        /// <summary>Morte à bord : le corps voyage avec le navire, à cette place du pont.</summary>
        public Ship? Aboard;
        public double U, V;
    }

    private readonly List<Dead> _dead = [];

    private Presence Myself => new(0, _body.X, _body.Y, _body.Z, Held);

    /// <summary>Montre les coups arrivés depuis la dernière image, et les raconte aux invités.</summary>
    private void ShowBlows()
    {
        List<Blow> blows;
        var me = 0;
        if (Session is ClientSession guest)
        {
            blows = [.. guest.Blows];
            guest.Blows.Clear();
            me = guest.Me;
        }
        else
        {
            blows = _wildlife.TakeBlows();
            if (Session is HostSession host) host.ShareBlows(blows);
        }
        foreach (var blow in blows)
        {
            // Notre dernier coup : il compte pour notre profil.
            if (blow.Died && blow.By == me) Vanquished(blow.Species, blow.Young);
            var at = new Vector3(blow.X, blow.Y, blow.Z);
            var away = new Vector3(blow.Dx, 0, blow.Dz);
            var half = Wildlife.Hitbox(blow.Species).Half;
            // Les petites crient aigu, les grosses grave.
            var pitch = Mathf.Clamp(1.25f - 0.25f * half, 0.75f, 1.2f) * (blow.Young ? 1.35f : 1) * (0.93f + Random.Shared.NextSingle() * 0.14f);
            _sounds.Cry(Hits.Family(blow.Species), blow.Died, at + Vector3.Up * 0.6f, pitch);
            if (!_animals.TryGetValue(blow.Id, out var view)) continue;
            // Notre propre coup a déjà fait sursauter la créature.
            if (blow.By != me && away != Vector3.Zero) view.Struck(away);
            if (!blow.Died) continue;
            _animals.Remove(blow.Id);
            Bury(view, blow, at, away);
        }
    }

    private readonly List<Creature> _doomed = [];

    /// <summary>Test : aligne ces espèces devant le joueur, sur une estrade bâtie en plein ciel.</summary>
    public void StageDeaths(string names)
    {
        var kinds = names.Split(',').Select(Enum.Parse<Species>).ToArray();
        var floor = (int)Math.Floor(_body.Y) - 4;
        // Les géants demandent de la place : on recule et on espace selon la plus grande largeur.
        var widest = kinds.Max(k => Creatures.Get(k).Triangles.Max(t => Math.Max(Math.Abs(t.A.X), Math.Abs(t.A.Z))) * 2);
        var (far, gap) = (Math.Max(7, widest * 1.5), Math.Max(3.2, widest * 0.9));
        var half = (int)Math.Ceiling(gap * kinds.Length / 2) + 3;
        for (var dz = -(int)far - half; dz <= -3; dz++)
        for (var dx = -half; dx <= half; dx++)
        {
            var p = new BlockPos((int)Math.Floor(_body.X) + dx, floor, (int)Math.Floor(_body.Z) + dz);
            if (_world.Place(p, Block.Planches)) _view.Refresh(p);
        }
        for (var i = 0; i < kinds.Length; i++)
        {
            var x = _body.X + (i - (kinds.Length - 1) / 2.0) * gap;
            var z = _body.Z - far;
            // Une bête volante est posée en l'air, pour voir sa chute.
            var c = _wildlife.Add(kinds[i], x, floor + (kinds[i] == Species.Phenix ? 3.5 : 1), z);
            c.Yaw = Mathf.Pi / 2;
            _doomed.Add(c);
        }
    }

    /// <summary>Test : un coup à chacune des bêtes mises en scène, pour qu'elle attaque.</summary>
    public void TestShooters()
    {
        foreach (var c in _doomed)
        {
            // Face au joueur.
            c.Yaw = 0;
            _wildlife.Interact(c.Id, Wildlife.Strike(0), Myself);
        }
    }

    /// <summary>Test : les frappe jusqu'à les vaincre ; la dernière ne reçoit qu'un coup.</summary>
    public void TestDeaths(string names)
    {
        for (var i = 0; i < _doomed.Count; i++)
        for (var blow = 0; blow < (i == _doomed.Count - 1 ? 1 : 200); blow++)
        {
            var c = _doomed[i];
            if (!_wildlife.All.Contains(c)) break;
            ShowStrike(c);
            _wildlife.Interact(c.Id, Wildlife.Strike(Items.HachePierre), Myself);
        }
    }

    private void Bury(CreatureView view, Blow blow, Vector3 at, Vector3 away)
    {
        var (half, _, top) = Wildlife.Hitbox(blow.Species);
        int x = Mathf.FloorToInt(at.X), z = Mathf.FloorToInt(at.Z);
        var wet = Blocks.IsWater(_world.PeekAfloat(new BlockPos(x, Mathf.FloorToInt(at.Y + 0.3f), z)) ?? Block.Air);
        // Le sol sous elle, et la surface de l'eau au-dessus.
        var floor = at.Y - 48;
        for (var y = Mathf.FloorToInt(at.Y + 0.1f) - 1; y >= 0 && y > at.Y - 48; y--)
            if (_world.PeekAfloat(new BlockPos(x, y, z)) is { } b && (Blocks.IsSolid(b) || Blocks.IsWater(b) && !wet))
            {
                floor = y + 1;
                break;
            }
        var ceiling = at.Y;
        while (wet && ceiling < at.Y + 24 && Blocks.IsWater(_world.PeekAfloat(new BlockPos(x, Mathf.FloorToInt(ceiling + 1), z)) ?? Block.Air)) ceiling++;
        var size = blow.Young ? 0.6f : 1;
        var local = away.Rotated(Vector3.Up, -view.Rotation.Y);
        _dead.Add(new Dead
        {
            View = view, To = at, Half = half, Top = top, Floor = floor, Ceiling = ceiling,
            Fall = Hits.FallOf(blow.Species, wet, at.Y - floor > 0.8f),
            // Elle bascule du côté où le coup l'envoie.
            Sign = local.X > 0.05f ? -1 : local.X < -0.05f ? 1 : blow.Id % 2 == 0 ? 1 : -1,
        });
        view.Scale = Vector3.One * size;
        if (_world.ShipNear(at.X, at.Y, at.Z) is not { } ship) return;
        var body = _dead[^1];
        body.Aboard = ship;
        (body.U, body.V) = ship.PoseAt(_world.SailTime).Local(at.X, at.Z);
    }

    private void UpdateCorpses(double delta)
    {
        if (delta <= 0) return;
        for (var i = _dead.Count - 1; i >= 0; i--)
        {
            var dead = _dead[i];
            dead.Age += delta;
            if (dead.Age >= Hits.DeathSeconds)
            {
                Motes(dead, 24);
                dead.View.QueueFree();
                _dead.RemoveAt(i);
                continue;
            }
            // Elle finit de glisser là où le coup l'a envoyée.
            var p = dead.View.Position;
            var slide = (float)Math.Min(1, delta * 12);
            (p.X, p.Z) = (Mathf.Lerp(p.X, dead.To.X, slide), Mathf.Lerp(p.Z, dead.To.Z, slide));
            if (dead.Aboard is { } ship)
            {
                var (x, z) = ship.PoseAt(_world.SailTime).World(dead.U, dead.V);
                (p.X, p.Z) = ((float)x, (float)z);
            }
            if (dead.Fall == Fall.Drop && p.Y > dead.Floor)
            {
                dead.Speed += (float)delta * 16;
                p.Y = Math.Max(dead.Floor, p.Y - dead.Speed * (float)delta);
                if (p.Y <= dead.Floor) _sounds.PlayAt(Sound.Toc, p, 0.6f);
            }
            // Un géant mort en plein ciel s'enfonce lentement.
            else if (dead.Fall == Fall.Slump && p.Y > dead.Floor) p.Y = Math.Max(dead.Floor, p.Y - 1.2f * (float)delta);
            else if (dead.Fall == Fall.BellyUp && p.Y < dead.Ceiling) p.Y = Math.Min(dead.Ceiling, p.Y + 0.55f * (float)delta);
            dead.View.Position = p;
            dead.View.Die(Hits.Pose(dead.Fall, dead.Age, dead.Sign, dead.Half, dead.Top), delta);
            if (dead.Age > Hits.FadeFrom && (dead.Motes -= delta) <= 0)
            {
                dead.Motes = 0.2;
                Motes(dead, 8);
            }
        }
    }

    /// <summary>Des grains de lumière qui montent du corps pendant qu'il s'efface.</summary>
    private void Motes(Dead dead, int amount)
    {
        var motes = Effects.Burst(Effects.Chip(0.07f), amount, 1.1);
        motes.Position = dead.View.Position + Vector3.Up * Math.Min(0.6f, dead.Top * 0.3f);
        motes.EmissionSphereRadius = Math.Max(0.3f, dead.Half);
        motes.Direction = Vector3.Up;
        motes.Spread = 35;
        motes.Gravity = new Vector3(0, 0.8f, 0);
        (motes.InitialVelocityMin, motes.InitialVelocityMax) = (0.3f, 1.3f);
        motes.Color = new Color(Random.Shared.Next(3) switch { 0 => "9b6cff", 1 => "38e8d0", _ => "fff1c2" });
        motes.Finished += motes.QueueFree;
        AddChild(motes);
        motes.Restart();
    }
}
