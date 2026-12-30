using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le banc d'essai des plantes-mâchoires.</summary>
public sealed partial class Game
{
    /// <summary>Test : un sol de mousse dégagé devant le joueur, avec une plante à la distance donnée.</summary>
    public void TestPlant(double distance, int grove)
    {
        int x0 = (int)Math.Floor(_body.X), z0 = (int)Math.Floor(_body.Z), y = (int)Math.Floor(_body.Y) + 12;
        var width = grove > 0 ? 14 : 6;
        var deep = grove > 0 ? 40 : 12;
        for (var dx = -width; dx <= width; dx++)
        for (var dz = -deep; dz <= 5; dz++)
        {
            for (var h = 1; h <= 6; h++) Set(new BlockPos(x0 + dx, y + h, z0 + dz), Block.Air);
            Set(new BlockPos(x0 + dx, y, z0 + dz), Block.Mousse);
        }
        Set(new BlockPos(x0, y + 1, z0 - (int)Math.Round(distance)), Block.PlanteMachoire);
        for (var i = 0; i < grove; i++)
            Set(new BlockPos(x0 - 12 + i % 9 * 3, y + 1, z0 - (int)Math.Round(distance) - 5 - i / 9 * 4), Block.PlanteMachoire);
        (_body.X, _body.Y, _body.Z, _body.VelocityY) = (x0 + 0.5, y + 1, z0 + 0.5, 0);

        void Set(BlockPos p, Block b)
        {
            _world.SetBlock(p, b);
            _view.Refresh(p);
        }
    }
}
