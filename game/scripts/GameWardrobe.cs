using Godot;
using Lumera.Core;

namespace Lumera.Game;

public sealed partial class Game
{
    /// <summary>
    /// Test : des veilleurs habillés devant le joueur (tenue 1 à 4, ou 0 pour les quatre côte à côte),
    /// tournés de « angle » degrés, figés dans une allure. La meilleure tenue va aussi dans le sac.
    /// </summary>
    public void TestWardrobe(int set, float angle, string gait, int look)
    {
        var shown = set == 0 ? Outfits.Sets : [Outfits.Sets[Math.Clamp(set, 1, Outfits.Sets.Count) - 1]];
        var worn = shown[^1].Worn;
        int[] bag =
        [
            Gear.Helmets[worn.Helmet - 1], Gear.Chestplates[worn.Chest - 1], Gear.Leggings[worn.Legs - 1],
            Gear.Bootses[worn.Boots - 1], Gear.Capes[worn.Cape - 1], Gear.Talismans[worn.Talisman - 1],
        ];
        for (var i = 0; i < bag.Length; i++) _bag.Slots[9 + i] = new Stack(bag[i], 1);
        _hud.Refresh();
        var (forward, side) = (new Vector3((float)-Math.Sin(_yaw), 0, (float)-Math.Cos(_yaw)), new Vector3((float)Math.Cos(_yaw), 0, (float)-Math.Sin(_yaw)));
        var at = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z) + forward * (set == 0 ? 4.4f : 3f);
        for (var i = 0; i < shown.Count; i++)
        {
            var view = new CreatureView(Species.Veilleur, variant: look, worn: shown[i].Worn.Code)
            {
                Position = at + side * ((i - (shown.Count - 1) / 2f) * 1.3f),
                Rotation = new Vector3(0, _yaw + Mathf.Pi + Mathf.DegToRad(angle), 0),
                Gliding = gait == "vol",
                Swimming = gait == "nage",
            };
            AddChild(view);
            var anim = gait switch { "marche" or "nage" => Anim.Marche, "course" => Anim.Fuite, "vol" => Anim.Vol, _ => Anim.Repos };
            for (var k = 0; k < 40; k++) view.Animate(anim, 0.0465);
        }
    }
}
