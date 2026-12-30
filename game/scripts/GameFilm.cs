using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le film de la page de téléchargement : on vole (ou on nage) à dos de monture, avec une escorte.</summary>
public partial class Game
{
    private sealed record Flight(float From, float To, float Distance, float Height, double Speed, double Floor, double Clearance)
    {
        public readonly List<(CreatureView View, Vector3 Offset)> Escort = [];
        public double Time;
    }

    private Flight? _flight;

    /// <summary>
    /// <paramref name="plan"/> : « Monture:Escorte+Escorte:angleDébut:angleFin:distance:hauteur:vitesse:marge ».
    /// Les angles tournent autour du cavalier (0 = derrière lui).
    /// </summary>
    public void StageFlight(string plan)
    {
        var p = plan.Split(':');
        float N(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
        TestCompanion(Enum.Parse<Species>(p[0]), true);
        _body.Flying = true;
        _flight = new Flight(N(2), N(3), N(4), N(5), N(6), _body.Y, N(7));
        // Chacun sa place autour de nous : devant à gauche, à droite, en haut derrière, au loin.
        Vector3[] places = [new(-15, 2, -17), new(17, 6, -13), new(-20, 9, 4), new(13, -3, -27), new(2, 12, -32), new(-28, 0, -20)];
        var names = p[1].Split('+', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < names.Length && i < places.Length; i++)
        {
            var species = Enum.Parse<Species>(names[i]);
            var view = new CreatureView(species);
            AddChild(view);
            // Les grands dragons restent au large, sinon ils bouchent la vue ; les petites bêtes s'approchent.
            var near = species is Species.FeeDragon or Species.Dragon ? 1.25f : 0.55f;
            _flight.Escort.Add((view, places[i] * near));
        }
        Fly(0);
    }

    private void Fly(double delta)
    {
        var f = _flight!;
        f.Time += delta;
        var forward = new Vector3(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
        // On suit le relief de loin, pour ne jamais entrer dans une colline.
        var ground = 0;
        for (var ahead = 0; ahead <= 32; ahead += 8)
            ground = Math.Max(ground, _world.Generator.HeightAt(
                (int)Math.Floor(_body.X + forward.X * ahead), (int)Math.Floor(_body.Z + forward.Z * ahead)));
        var target = Math.Max(f.Floor, ground + f.Clearance) + Math.Sin(f.Time * 1.3) * 1.2;
        _body.X += forward.X * f.Speed * delta;
        _body.Z += forward.Z * f.Speed * delta;
        _body.Y = delta == 0 ? target : Mathf.Lerp(_body.Y, target, Math.Min(1, delta * 1.5));
        _body.VelocityY = 0;
        var turn = new Basis(Vector3.Up, _yaw);
        var here = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        for (var i = 0; i < f.Escort.Count; i++)
        {
            var (view, place) = f.Escort[i];
            var sway = new Vector3(Mathf.Sin((float)f.Time * 0.7f + i), Mathf.Sin((float)f.Time * 1.6f + i * 2) * 0.8f, 0);
            view.Position = here + turn * (place + sway);
            view.Rotation = new Vector3(0, _yaw, 0);
            view.Animate(Anim.Vol, delta);
        }
    }

    /// <summary>La caméra du film : à côté du cavalier, en tournant lentement autour de lui.</summary>
    private void FlightCamera()
    {
        var f = _flight!;
        var angle = Mathf.Lerp(f.From, f.To, (float)Math.Min(1, f.Time / 4.5));
        var rider = Seat(new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z));
        _camera.Position = rider + new Basis(Vector3.Up, _yaw + angle) * new Vector3(0, f.Height, f.Distance);
        _camera.LookAt(rider + new Vector3(0, -0.3f, 0));
    }
}
