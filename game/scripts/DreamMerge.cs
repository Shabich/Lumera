using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Quand un chunk est fusionné : une gerbe de lucioles et le carillon, sans rien bloquer.</summary>
public sealed partial class DreamMerge : Node3D
{
    private readonly AudioStreamPlayer _chime = new() { VolumeDb = -8 };
    private double _sinceChime = 10, _sinceBurst = 10;

    public override void _Ready()
    {
        var samples = Sounds.Chime();
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        _chime.Stream = new AudioStreamWav
        {
            Data = bytes,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Sounds.Rate,
        };
        AddChild(_chime);
    }

    public override void _Process(double delta)
    {
        _sinceChime += delta;
        _sinceBurst += delta;
    }

    public void Play(Vector3 at)
    {
        if (_sinceChime > 4)
        {
            _sinceChime = 0;
            _chime.Play();
        }
        // Beaucoup de chunks peuvent arriver d'un coup : quelques gerbes suffisent.
        if (_sinceBurst < 0.15) return;
        _sinceBurst = 0;

        var colors = new Gradient();
        colors.SetColor(0, new Color("38e8d0"));
        colors.SetColor(1, new Color("9b6cff", 0));
        var burst = new CpuParticles3D
        {
            Position = at,
            Amount = 90,
            Lifetime = 2.5,
            OneShot = true,
            Explosiveness = 0.7f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(8, 5, 8),
            Direction = Vector3.Up,
            Spread = 35,
            Gravity = new Vector3(0, 0.6f, 0),
            InitialVelocityMin = 0.5f,
            InitialVelocityMax = 2.5f,
            ColorRamp = colors,
            Mesh = new BoxMesh
            {
                Size = Vector3.One * 0.14f,
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                },
            },
            Emitting = true,
        };
        burst.Finished += burst.QueueFree;
        AddChild(burst);
    }
}
