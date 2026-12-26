using Content.Shared._WL.Particles;
using Robust.Shared.Prototypes;

namespace Content.Client._WL.Particles;

public sealed partial class BloodImpactParticleSystem : EntitySystem
{
    [Dependency] private ParticleSystem _particles = default!;

    private static readonly ProtoId<ParticleEffectPrototype> BloodImpactEffect = "BloodImpact";

    [SubscribeNetworkEvent]
    private void OnBloodImpact(BloodImpactParticleEvent ev)
    {
        var overrides = new ParticleRuntimeOverrides
        {
            EmitAngle = _particles.GetEmitAngle(ev.Direction),
        };

        _particles.SpawnEffect(BloodImpactEffect, ev.Coords, colorOverride: ev.BloodColor, overrides: overrides);
    }
}
