using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using Lumera.Eos;

namespace Lumera.Game;

/// <summary>La connexion à Internet, les amis et le gardien du salon, tenus à jour à chaque image.</summary>
public sealed partial class OnlineNode : Node
{
    private readonly IOnline _online;
    private double _sinceDoor;

    private OnlineNode(IOnline online, OnlineFriends friends)
    {
        (_online, Friends, Door) = (online, friends, new DoorKeeper(online));
        ProcessMode = ProcessModeEnum.Always;
    }

    public IOnline Online => _online;
    public OnlineFriends Friends { get; }
    public DoorKeeper Door { get; }

    /// <summary>Null si Internet n'est pas possible avec cette version ; <paramref name="problem"/> dit pourquoi.</summary>
    public static OnlineNode? Start(string name, Identity identity, string dataFolder, out string problem)
    {
        var program = System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? "";
        // Les clés : celles posées dans le dossier du jeu, sinon (en développement) celles du dépôt.
        List<string> keys = [System.IO.Path.Combine(dataFolder, "epic.json")];
        List<string> libraries = [program];
        if (OS.HasFeature("editor"))
        {
            var root = ProjectSettings.GlobalizePath("res://..");
            keys.Add(System.IO.Path.Combine(root, "config", "epic.json"));
            libraries.Add(System.IO.Path.Combine(root, "lib", "eos", "SDK", "Bin"));
        }
        var online = EosService.Start(name, keys, libraries, out problem);
        if (online is null) return null;
        var friends = new OnlineFriends(online, identity, System.IO.Path.Combine(dataFolder, "friends.json")) { MyName = name };
        return new OnlineNode(online, friends);
    }

    public override void _Process(double delta)
    {
        _online.Tick();
        Friends.Tick(delta);
        if ((_sinceDoor += delta) < 0.5) return;
        Door.Tick(_sinceDoor);
        _sinceDoor = 0;
    }

    public override void _ExitTree() => _online.Dispose();
}
