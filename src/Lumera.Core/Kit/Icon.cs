namespace Lumera.Core;

/// <summary>Les icônes des blocs : la forme vue en trois quarts, pour reconnaître chacun d'un coup d'œil.</summary>
public static partial class Kit
{
    public static Image32 Icon(Block item)
    {
        var info = Blocks.Get(item);
        if (info.Shape == Lumera.Core.Shape.Cross || info.Connect == Connect.Pane) return Textures.Draw(info.Side).Color;

        var icon = new Image32();
        var depth = new float[32 * 32];
        Array.Fill(depth, float.MinValue);
        var textures = new Dictionary<Tile, Image32>();
        Image32 Texture(Tile t) => textures.TryGetValue(t, out var found) ? found : textures[t] = Textures.Draw(t).Color;

        // Une clôture ou un muret se montre avec ses bras de part et d'autre.
        IEnumerable<Box> boxes = info.Shapes ?? info.Shape switch
        {
            Lumera.Core.Shape.Boxes => Blocks.BoxesOf(item),
            Lumera.Core.Shape.Door => [new Box(0, 0, 0.42f, 1, 1, 0.58f)],
            _ => CubeShape,
        };
        if (info.Connect != Connect.None)
            boxes = BoxesBetween(info);
        boxes = WholeDoor(item) ?? boxes;
        foreach (var box in boxes)
        {
            Tile TileFor(Tile own) => box.Tile > 0 && info.Extra is { } extra ? extra[box.Tile - 1] : own;
            float dx = box.X1 - box.X0, dy = box.Y1 - box.Y0, dz = box.Z1 - box.Z0;
            // Les trois faces visibles : dessus, avant (sud) et côté (est).
            Face(Texture(TileFor(info.Top)), 1f, (u, v) => (box.X0 + u * dx, box.Y1, box.Z0 + v * dz), (u, v) => (box.X0 + u * dx, box.Z0 + v * dz));
            Face(Texture(info.FrontFace >= 0 ? info.Front : TileFor(info.Side)), 0.82f, (u, v) => (box.X0 + u * dx, box.Y1 - v * dy, box.Z1), (u, v) => (box.X0 + u * dx, 1 - box.Y1 + v * dy));
            Face(Texture(info.Around is { } around ? around[1] : TileFor(info.Side)), 0.64f, (u, v) => (box.X1, box.Y1 - v * dy, box.Z1 - u * dz), (u, v) => (1 - box.Z1 + u * dz, 1 - box.Y1 + v * dy));
        }
        return icon;

        void Face(Image32 texture, float shade, Func<float, float, (float X, float Y, float Z)> point, Func<float, float, (float U, float V)> uv)
        {
            const int Samples = 72;
            for (var j = 0; j <= Samples; j++)
            for (var i = 0; i <= Samples; i++)
            {
                float u = i / (float)Samples * 0.999f, v = j / (float)Samples * 0.999f;
                var (x, y, z) = point(u, v);
                var sx = (int)(16 + (x - z) * 15);
                var sy = (int)(16 + (x + z - 1) * 7.6f - (y - 0.5f) * 15.8f);
                if ((uint)sx >= 32 || (uint)sy >= 32) continue;
                var near = x + y + z;
                if (near <= depth[sy * 32 + sx]) continue;
                var (tu, tv) = uv(u, v);
                var t = (Math.Clamp((int)(tv * 32), 0, 31) * 32 + Math.Clamp((int)(tu * 32), 0, 31)) * 4;
                if (texture.Rgba[t + 3] < 128)
                {
                    // Le verre reste visible dans le sac : un voile léger à la place du vide.
                    if (info.Opaque || info.Shape != Lumera.Core.Shape.Cube) continue;
                    icon.Set(sx, sy, info.Family?.Glass ?? 0xCFF8F0, 90);
                }
                else
                    icon.Set(sx, sy, ((int)(texture.Rgba[t] * shade) << 16) | ((int)(texture.Rgba[t + 1] * shade) << 8) | (int)(texture.Rgba[t + 2] * shade));
                depth[sy * 32 + sx] = near;
            }
        }
    }

    private static IEnumerable<Box> BoxesBetween(BlockInfo info)
    {
        Box[] north = info.Connect == Connect.Fence ? [B(7, 5, 0, 9, 8, 6), B(7, 11, 0, 9, 14, 6)] : [B(5, 0, 0, 11, 13, 4)];
        return [.. info.Shapes!, .. Turn(north, 1), .. Turn(north, 3)];
    }
}
