using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// L'expérience et les succès : ce que le joueur fait en survie remplit son profil. En créatif, rien.
/// En partie à plusieurs, chacun tient le sien ; l'hôte dit aux invités ce qu'ils ont cassé et vaincu.
/// </summary>
public sealed partial class Game
{
    /// <summary>Le profil du joueur, le même dans tous les mondes.</summary>
    public PlayerProfile? Profile { get; set; }
    private double _sinceFacts, _sinceProfile;

    private PlayerProfile? Earning => Creative ? null : Profile;

    private string WorldKey => _world.Storage?.Meta.Id is { Length: > 0 } id ? id : _world.Seed.ToString();

    private void Mined(BlockPos pos, Block block, int held)
    {
        if (Earning is not { } profile || PlayerProfile.OreXp(block) == 0) return;
        _pristine ??= new Pristine(_world.Generator);
        profile.Mine(WorldKey, pos, block, _pristine.Is(pos, block), held);
    }

    private void Vanquished(Species species, bool young) => Earning?.Kill(species, young);

    private void Did(string counter) => Earning?.Did(counter);

    private void UpdateProgress(double delta)
    {
        if (Profile is not { } profile) return;
        if (!Creative)
        {
            if (!Paused) profile.Play(delta);
            if ((_sinceFacts += delta) >= 1)
            {
                _sinceFacts = 0;
                profile.Found(_bag.Discovered);
                // Le compagnon d'essai (BondedMs = 1) ne compte pas.
                if (_companion is { BondedMs: > 1 }) profile.Did("companion");
                if (_body.Mount is not null) profile.Did("mount");
                if (_bag.Helped.Count > 0) profile.Did("trade");
                if (WorldReady && _body.Y < 40) profile.Did("depth");
                if (_body.Y > 330) profile.Did("sky");
            }
        }
        var news = profile.TakeNews();
        foreach (var award in news) _hud.Award(award);
        if (news.Count > 0) _sounds.Play(news.Any(n => n.LevelUp) ? Sound.Carillon : Sound.Don);
        _sinceProfile += delta;
        if (news.Count > 0 || _sinceProfile > 10) SaveProfile();
        _hud.SetXp(profile.Level);
    }

    private void SaveProfile()
    {
        _sinceProfile = 0;
        try { Profile?.Save(); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Profil non enregistré : {e.Message}");
        }
    }

    /// <summary>Test : quelques gestes, pour voir la barre, les annonces et l'écran des succès.</summary>
    public void TestProgress()
    {
        if (Profile is not { } profile) return;
        var bag = new HashSet<int> { (int)Block.Tronc, (int)Block.Etabli, Items.PiocheBois };
        profile.Found(bag);
        for (var i = 0; i < 6; i++) profile.Kill(Species.Rodeur, young: false);
    }
}
