using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>L'eau et la lave qui coulent : seul, ou chez l'hôte. Les invités reçoivent le résultat.</summary>
public sealed partial class Game
{
    private readonly HashSet<ChunkPos> _flowedChunks = [];
    private double _sinceFlowMap;
    /// <summary>Le plus long calcul d'écoulement d'une image, en millisecondes (pour les essais).</summary>
    private double _worstFlowMs;

    private void UpdateFluids(double delta)
    {
        RefreshFlowMap(delta);
        if (Session is ClientSession || Paused && Session is null) return;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var host = Session as HostSession;
        foreach (var p in _world.Fluids.Tick(delta))
        {
            _view.Flowed(p);
            host?.ShareFlow(p);
            _flowedChunks.Add(p.Chunk);
        }
        _worstFlowMs = Math.Max(_worstFlowMs, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <summary>La carte suit l'eau, sans être redessinée à chaque goutte.</summary>
    private void RefreshFlowMap(double delta)
    {
        if ((_sinceFlowMap += delta) < 1 || _flowedChunks.Count == 0) return;
        _sinceFlowMap = 0;
        foreach (var chunk in _flowedChunks) UpdateMap(chunk);
        _flowedChunks.Clear();
    }

    private void JoinFluids(Session session)
    {
        if (session is not ClientSession) return;
        _world.Fluids.Enabled = false;
        session.Flowed += p =>
        {
            _view.Flowed(p);
            _flowedChunks.Add(p.Chunk);
        };
    }
}
