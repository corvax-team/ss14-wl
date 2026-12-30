using System.Numerics;
using Content.Shared._WL.Particles;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Timing;

namespace Content.Client._WL.Particles;

public sealed partial class GunshotParticleSystem : EntitySystem
{
    [Dependency] private ParticleSystem _particles = default!;
    [Dependency] private IGameTiming _timing = default!;

    [SubscribeNetworkEvent]
    private void OnMuzzleFlash(MuzzleFlashEvent ev)
    {
        var gun = GetEntity(ev.Uid);

        if (TryComp<ParticleOnGunShotProjectileComponent>(gun, out var particle))
            Spawn((gun, particle), ev.Angle.ToVec());
    }

    [SubscribeLocalEvent]
    private void OnGunShot(Entity<ParticleOnGunShotProjectileComponent> ent, ref GunShotEvent args)
    {
        if (!_timing.IsFirstTimePredicted || args.Direction is not { } direction)
            return;

        for (var i = 0; i < args.Ammo.Count; i++)
        {
            Spawn(ent, direction);
        }
    }

    private void Spawn(Entity<ParticleOnGunShotProjectileComponent> ent, Vector2 direction)
    {
        var overrides = new ParticleRuntimeOverrides
        {
            EmitAngle = _particles.GetEmitAngle(direction),
        };

        _particles.CreateParticle(ent.Comp.Effect, ent, ent.Comp.ColorOverride, overrides: overrides);
    }
}
