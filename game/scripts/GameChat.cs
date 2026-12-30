using Godot;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>La discussion écrite (Entrée).</summary>
public sealed partial class Game
{
    /// <summary>Le nom affiché quand on écrit seul (à plusieurs, c'est celui de la partie).</summary>
    public string PlayerName { get; set; } = Lumera.Core.Settings.DefaultName;

    private void OpenChat()
    {
        _hud.Chat.Open();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void StartChat()
    {
        _hud.Chat.Send = text =>
        {
            if (Session is { } session) session.Say(text);
            else _hud.Chat.Add(new ChatLine(0, PlayerName, text));
        };
        _hud.Chat.Closed = () =>
        {
            if (!Paused && !_hud.PanelOpen) Input.MouseMode = Input.MouseModeEnum.Captured;
        };
    }

    /// <summary>Test : quelques messages d'exemple, et la saisie ouverte si demandé.</summary>
    public void TestChat(bool open)
    {
        foreach (var line in new[]
        {
            ChatLine.System("Lou a rejoint le rêve."),
            new ChatLine(1, "Lou", "Coucou ! Je suis près du grand arbre."),
            new ChatLine(0, PlayerName, "J'arrive, garde-moi du bois."),
            new ChatLine(2, "Sacha", "Attention, un cauchemar rôde près du village. Ne sortez pas sans lanterne ni épée cette nuit, et restez bien groupés !"),
            ChatLine.System("Sacha a perdu connaissance."),
            new ChatLine(1, "Lou", "[b]oups[/b]"),
        })
            _hud.Chat.Add(line);
        if (open) _hud.Chat.Open();
    }
}
