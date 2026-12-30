namespace Lumera.Game;

public sealed partial class Game
{
    /// <summary>Un message à l'écran venu d'en dehors de la partie (une invitation, par exemple).</summary>
    public void Announce(string text) => _hud.Announce(text);
}
