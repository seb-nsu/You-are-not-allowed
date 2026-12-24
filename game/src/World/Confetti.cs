using Godot;

namespace KommstHierNichtRein.World;

/// <summary>Konfettistoß aus bunten Schnipseln: an der Tür, wenn jemand reinkommt, und bei der Siegerehrung.</summary>
public partial class Confetti : CpuParticles3D
{
    public Confetti(int amount)
    {
        Amount = amount;
        OneShot = true;
        Emitting = false;
        Explosiveness = 0.92f;
        Lifetime = 3.2;
        Mesh = new BoxMesh
        {
            Size = new Vector3(0.09f, 0.06f, 0.012f),
            Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
        };
        EmissionShape = EmissionShapeEnum.Sphere;
        EmissionSphereRadius = 0.25f;
        Direction = Vector3.Up;
        Spread = 32;
        InitialVelocityMin = 3.6f;
        InitialVelocityMax = 6.4f;
        Gravity = new Vector3(0, -4.2f, 0);
        DampingMin = 0.8f;
        DampingMax = 1.6f;
        AngularVelocityMin = -420;
        AngularVelocityMax = 420;
        ParticleFlagRotateY = true;
        AngleMin = 0;
        AngleMax = 360;
        CastShadow = ShadowCastingSetting.Off;
        SetColors(new[] { ClubStreet.Hex("ff2e88"), ClubStreet.Hex("1ee6ff"), ClubStreet.Hex("f6ff3a"), ClubStreet.Hex("3dff8a"), ClubStreet.Hex("f6f2ea") });
    }

    public Confetti() : this(80) { }

    /// <summary>Jeder Schnipsel bekommt eine der Farben, harte Kanten statt Verlauf.</summary>
    private void SetColors(Color[] colors)
    {
        var gradient = new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Constant, Offsets = new float[colors.Length], Colors = colors };
        var offsets = new float[colors.Length];
        for (int i = 0; i < colors.Length; i++) offsets[i] = (float)i / colors.Length;
        gradient.Offsets = offsets;
        gradient.Colors = colors;
        ColorInitialRamp = gradient;
    }

    public void Fire()
    {
        Restart();
        Emitting = true;
    }
}
