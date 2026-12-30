using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>
/// Les objets par terre : l'hôte (ou le joueur seul) les fait tomber et décide qui les ramasse ;
/// un invité les voit, demande à les prendre et peut en jeter.
/// </summary>
public sealed partial class Game
{
    private readonly DroppedItems _dropped = new();
    private readonly Dictionary<int, (Node3D Node, Stack Stack)> _dropViews = [];
    private readonly StandardMaterial3D _dropPaint = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
    };
    private double _dropClock, _sinceGrab = 1;
    private int _grabbing = -1;
    private bool _handing;

    /// <summary>Au-delà, on ne les dessine pas.</summary>
    private const float DropSight = 48;

    private void LoadDrops()
    {
        // Chez un ami, ce sont les siens qui comptent.
        if (Arrival is null && _world.Storage is { } storage) _dropped.Load(storage.LoadDrops());
    }

    /// <summary>
    /// Ce qu'on écrit avec la sauvegarde. Quand un invité peut reprendre la partie, les objets sont à lui :
    /// notre copie du monde n'en garde pas, sinon ils existeraient deux fois. Null : ne rien toucher.
    /// </summary>
    private List<DropState>? SaveDrops() => Session switch
    {
        ClientSession => null,
        HostSession { HandsDrops: true } => [],
        _ => _dropped.Save(),
    };

    /// <summary>La partie change de mains : que deviennent les objets au sol ?</summary>
    private void PassDrops(Session next)
    {
        if (next is HostSession host)
        {
            if (Session is not ClientSession old) return;
            _dropped.Clear();
            if (old.HandsDropsTo(host.Key)) _dropped.Adopt(old.Drops);
            return;
        }
        // Nous rejoignons quelqu'un : les nôtres sont partis avec notre au revoir.
        _dropped.Clear();
        _world.Storage?.SaveDrops([]);
    }

    private void UpdateDrops(double delta, bool frozen)
    {
        // Quelqu'un peut désormais reprendre la partie : on le note sur le disque sans attendre.
        var handing = Session is HostSession { HandsDrops: true };
        if (handing && !_handing) _sinceSave = 30;
        _handing = handing;

        var able = !frozen && !Frozen && !_vitals.Dead;
        _sinceGrab += delta;
        if (Session is ClientSession client)
        {
            // Une demande à la fois : la suivante sait ce qu'il reste de place.
            if (able && client.Ended is null && (_grabbing < 0 || _sinceGrab > 0.5))
            {
                var skip = _grabbing;
                _grabbing = -1;
                foreach (var drop in client.Drops)
                {
                    if (drop.Id == skip || drop.Delay > 0 || !DroppedItems.InReach(drop, _body.X, _body.Y, _body.Z) ||
                        _bag.Room(drop.Stack) is not (> 0 and var room)) continue;
                    client.Grab(drop.Id, room);
                    (_grabbing, _sinceGrab) = (drop.Id, 0);
                    break;
                }
            }
            ShowDrops(client.Drops, delta);
            return;
        }
        if (!frozen)
        {
            _dropped.Update(_world.PeekAfloat, delta);
            if (able)
                foreach (var (stack, origin) in _dropped.Collect(_bag, _body.X, _body.Y, _body.Z))
                    PickedUp(stack, origin);
        }
        ShowDrops(_dropped.All, frozen ? 0 : delta);
    }

    /// <summary>L'objet est entré dans le sac.</summary>
    private void PickedUp(Stack stack, ChunkPos? origin)
    {
        // Récolté d'un bloc : à reprendre si la fusion rend ce bloc.
        if (origin is { } chunk) NoteDeed(chunk, stack.Item, stack.Count, stack.Wear, stack.Enchant);
        _sounds.Play(Sound.Ramasse);
        _hud.Refresh();
    }

    private void OnGrabbed(Stack stack, ChunkPos? origin)
    {
        _grabbing = -1;
        var lost = _bag.Add(stack.Item, stack.Count, stack.Wear, stack.Enchant);
        // La place a disparu entre la demande et la réponse : mis de côté, rien ne se perd.
        if (lost > 0) _bag.Keep(stack.Item, lost, stack.Wear, stack.Enchant);
        PickedUp(stack, origin);
    }

    /// <summary>Jette des objets d'une case du sac, devant soi.</summary>
    public void ThrowFromSlot(int slot, int count)
    {
        if (Frozen) return;
        if (Session is ClientSession { CanThrow: false })
        {
            _hud.Announce("La liaison avec l'hôte hésite : attends un instant avant de jeter.");
            return;
        }
        if (_bag.Pull(slot, count) is not { } stack) return;
        var forward = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        var aim = new NVector3(forward.X, forward.Y, forward.Z);
        if (Session is ClientSession client) client.Throw(stack, aim);
        else _dropped.Throw(stack, _body.X, _body.Y, _body.Z, aim);
        _hands.StopEating();
        _sounds.Play(Sound.Lancer);
        _hud.Refresh();
        // Vite sur le disque : après un arrêt brutal, l'objet ne doit pas être à la fois jeté et dans le sac.
        _sinceSave = Math.Max(_sinceSave, 29);
    }

    private void ShowDrops(IReadOnlyList<Drop> drops, double delta)
    {
        _dropClock += delta;
        _dropPaint.AlbedoColor = _handLight;
        var seen = new HashSet<int>();
        var here = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        foreach (var drop in drops)
        {
            var target = new Vector3((float)drop.X, (float)drop.Y, (float)drop.Z);
            if (target.DistanceSquaredTo(here) > DropSight * DropSight) continue;
            seen.Add(drop.Id);
            if (!_dropViews.TryGetValue(drop.Id, out var view) || view.Stack.Item != drop.Stack.Item ||
                view.Stack.Count > 1 != drop.Stack.Count > 1)
            {
                view.Node?.QueueFree();
                var node = HeldModel.Lying(drop.Stack.Item, _materials, _dropPaint, drop.Stack.Count > 1);
                node.Position = target;
                AddChild(node);
                _dropViews[drop.Id] = view = (node, drop.Stack);
            }
            view.Node.Position = view.Node.Position.Lerp(target, (float)Math.Min(1, delta * 15));
            view.Node.Rotation = new Vector3(0, (float)(_dropClock * 1.6 + drop.Id), 0);
            // Le modèle se balance au-dessus de sa place.
            var float_ = (Node3D)view.Node.GetChild(0);
            float_.Position = new Vector3(0, 0.27f + 0.07f * Mathf.Sin((float)_dropClock * 2.5f + drop.Id), 0);
        }
        foreach (var id in _dropViews.Keys.Where(id => !seen.Contains(id)).ToArray())
        {
            _dropViews[id].Node.QueueFree();
            _dropViews.Remove(id);
        }
    }
}
