using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les légendaires à l'écran : leur réveil, les places sur leur dos, la carte et les essais.</summary>
public sealed partial class Game
{
    private readonly Dictionary<int, float> _wakes = [];
    private string? _seat;
    /// <summary>Vue d'essai « sur le dos » : la hauteur où reposer le joueur quand la bête apparaît.</summary>
    private double? _stageTop;

    private void StartLegends()
    {
        var folder = _world.Storage?.Folder;
        _wildlife.Legends = new LegendBook(folder is null ? null : System.IO.Path.Combine(folder, "legendes.json"));
        _wildlife.Quorum = () =>
        {
            var members = Session is HostSession host ? host.Members.Active.Count()
                : folder is null ? 1 : new Members(System.IO.Path.Combine(folder, "members.json")).Active.Count();
            return (1 + (Session?.Others.Count ?? 0), Math.Max(1, members));
        };
    }

    private void ShowLegend(Creature c, CreatureView view)
    {
        var before = _wakes.GetValueOrDefault(c.Id, c.Wake);
        _wakes[c.Id] = c.Wake;
        view.Wake = c.Wake;
        if (_stageTop is { } top)
        {
            (_body.Y, _body.VelocityY, _stageTop) = (top, 0, null);
        }
        var name = Creatures.Get(c.Species).Name;
        var near = Flat(c, _body.X, _body.Z) < 60 * 60;
        if (near && before <= 0 && c.Wake > 0) _hud.Announce($"{name} s'éveille…");
        if (near && before > 0 && c.Wake <= 0) _hud.Announce($"{name} se rendort.");

        // La place qu'on tient sur son dos : on le dit une fois en y arrivant.
        if (c.Legend != LegendState.Captured || Flat(c, _body.X, _body.Z) > 12 * 12) return;
        var me = new Presence(0, _body.X, _body.Y, _body.Z, Held, _yaw);
        var (pilot, link, striker) = Wildlife.Seated(c, [me]);
        var seat = (pilot ?? link ?? striker) is null ? null : PlaceOf(c);
        if (seat == _seat) return;
        _seat = seat;
        if (seat is not null) _hud.Announce(seat);
    }

    /// <summary>Le texte de la place où l'on se tient, d'après sa position le long du dos.</summary>
    private string? PlaceOf(Creature c)
    {
        var along = (_body.X - c.X) * Math.Sin(c.Yaw) + (_body.Z - c.Z) * Math.Cos(c.Yaw);
        if (Math.Abs(along - LegendSeats.Pilot) < LegendSeats.Reach)
            return "Place turquoise : tu diriges. Regarde où aller ; retourne-toi pour l'arrêter.";
        if (Math.Abs(along - LegendSeats.Link) < LegendSeats.Reach) return "Place violette : tu tiens le lien. Sans toi, elle se rendort.";
        return Math.Abs(along - LegendSeats.Strike) < LegendSeats.Reach
            ? "Place orange : tu attaques. Son souffle chasse les monstres proches." : null;
    }

    // ==================== La carte ====================

    private IEnumerable<MapMark> LegendMarks()
    {
        foreach (var lair in _world.Generator.LegendLairs)
            yield return new($"legende:{lair.Boss}", $"Légende : {lair.Name}", lair.X + 0.5, lair.Z + 0.5, new Color("ffd050"));
    }

    private Task<DwarfCity?>? _nearestCity;
    private DwarfCity? _city;
    private (double X, double Z) _citySought = (double.MaxValue, 0);

    /// <summary>La porte de la cité naine la plus proche, et le golem-montagne quand on le voit.</summary>
    private IEnumerable<MapMark> GiantMarks()
    {
        // La recherche sonde le relief : à part, et seulement quand on a beaucoup marché.
        if (_nearestCity is { IsCompleted: true } done)
        {
            _city = done.IsCompletedSuccessfully ? done.Result : null;
            _nearestCity = null;
        }
        double x = _body.X, z = _body.Z;
        if (_nearestCity is null && Math.Abs(x - _citySought.X) + Math.Abs(z - _citySought.Z) > 256)
        {
            _citySought = (x, z);
            var generator = _world.Generator;
            _nearestCity = Task.Run(() => generator.NearestDwarfCity(x, z));
        }
        // La cité cachée n'est sur aucune carte avant qu'on l'ait trouvée.
        if (_city is { Deep: false } city)
            yield return new("cite", $"Porte de {DwarfCity.Name}", city.Gate.X + 0.5, city.Gate.Z + 0.5, new Color("e8964a"));
        else if (_city is { } found && _bag.Cities.Contains(found.Key))
            yield return new("cite", DwarfCity.Name, found.X + 0.5, found.Z + 0.5, new Color("e8964a"));
        IEnumerable<Creature> seen = Session is ClientSession client ? client.Wild : _wildlife.All;
        foreach (var golem in seen.Where(c => c.Species == Species.GolemMontagne))
            yield return new($"golem:{golem.Id}", "Golem-montagne", golem.X, golem.Z, new Color("9ad06a"));
    }

    // ==================== Essais ====================

    /// <summary>
    /// Test : va voir une légendaire dans son antre. Angle en degrés autour d'elle (0 : de face, 90 : de
    /// profil), à tant de blocs, l'œil à telle hauteur ; « wake » règle son réveil. Hauteur négative : sur son dos.
    /// </summary>
    public void StageLegend(int which, double angle, double distance, double height, float wake)
    {
        var lair = _world.Generator.LegendLairs[which % LegendBook.Count];
        var (x, y, z) = Wildlife.LegendRest(lair);
        var beast = _wildlife.Add(lair.Boss, x, y, z);
        beast.Yaw = 0;
        beast.Wake = wake;
        beast.Anim = wake <= 0 ? Anim.Sommeil : Anim.Repos;
        var turn = angle * Math.PI / 180;
        (_body.X, _body.Z) = (x - Math.Sin(turn) * distance, z - Math.Cos(turn) * distance);
        (_body.Y, _body.Flying) = (y + height - PlayerBody.EyeHeight, true);
        _yaw = (float)Math.Atan2(_body.X - x, _body.Z - z);
        _pitch = (float)Math.Atan2(y + 4 - (y + height), distance);
        if (height < 0)
        {
            var top = y + Creatures.LegendBack + Creatures.LegendLift(lair.Boss, Anim.Repos, 0, wake);
            (_body.X, _body.Y, _body.Z, _body.Flying) = (x, top + 0.05, z + distance, false);
            _stageTop = top + 0.3;
            (_yaw, _pitch) = ((float)(angle * Math.PI / 180), -0.45f);
            Paused = false;
        }
        // Un veilleur à côté donne l'échelle.
        AddChild(new CreatureView(Species.Veilleur) { Position = new Vector3((float)x - 6.5f, (float)y, (float)z - 7), Rotation = new Vector3(0, 2.4f, 0) });
        GD.Print($"légendaire {lair.Name} en {x:F0} {y:F0} {z:F0}");
    }
}
