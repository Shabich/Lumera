using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Parler aux habitants des villages et les situer sur la carte.</summary>
public sealed partial class Game
{
    private void Talk(Creature kitsa)
    {
        var (vx, vz) = ((int)Math.Floor(kitsa.X / 256), (int)Math.Floor(kitsa.Z / 256));
        if (_world.Generator.VillageIn(vx, vz) is not { } village) return;
        var job = village.NestAt(kitsa.X, kitsa.Z).Job;
        var (title, words) = job switch
        {
            Job.Cuisine => ("Kitsa cuisinière", "Ça mijote ! Qu'apportes-tu ?"),
            Job.Tissage => ("Kitsa tisserande", "Le duvet fait les meilleurs fils."),
            Job.Memoire => ("Kitsa conteuse", "Nos lanternes se sont perdues autour du village. En rapporterais-tu trois ?"),
            _ => ("Kitsa bâtisseur", "Le bois de voûte garde bien la lumière."),
        };
        _sounds.PlayAt(Sound.Kitsa, new Vector3((float)kitsa.X, (float)kitsa.Y + 1, (float)kitsa.Z));
        _hud.Announce(words);
        _chest = null;
        _hud.ShowChest(null);
        _hud.ShowOffers($"Échanges · {title}", Village.Offers(job));
        _hud.TogglePanel();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Les villages déjà vus : leur centre figure sur la carte explorée.</summary>
    private IEnumerable<(double X, double Z, Color Color)> VillageMarks()
    {
        var (vx, vz) = ((int)Math.Floor(_body.X / 256), (int)Math.Floor(_body.Z / 256));
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            if (_world.Generator.VillageIn(vx + dx, vz + dz) is { } v && _map.ColorAt(v.X, v.Z) != WorldMap.Unknown)
                yield return (v.X, v.Z, new Color("f2a446"));
    }

    /// <summary>Test : se place au bord du village le plus proche du départ, ou devant un Kitsa.</summary>
    public void GoToVillage(double distance)
    {
        var spawn = _world.Generator.FindSpawn();
        var v = Enumerable.Range(-12, 25).SelectMany(z => Enumerable.Range(-12, 25)
                .Select(x => _world.Generator.VillageIn(x + spawn.X / 256, z + spawn.Z / 256)))
            .Where(v => v is not null)
            .MinBy(v => Math.Pow(v!.X - spawn.X, 2) + Math.Pow(v!.Z - spawn.Z, 2))!;
        (_body.X, _body.Y, _body.Z) = (v.X + 0.5, v.Ground + 18, v.Z + distance);
        _body.Flying = true;
    }

    /// <summary>Test : ouvre les échanges d'un habitant.</summary>
    public void TestTalk()
    {
        if (_wildlife.All.FirstOrDefault(c => c.Species == Species.Kitsa) is { } kitsa) Talk(kitsa);
    }
}
