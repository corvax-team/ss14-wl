using Content.Shared._WL.Particles;
using Content.Shared.Throwing;

namespace Content.Client._WL.Particles;

public sealed partial class ThrownParticleSystem : EntitySystem
{
    [Dependency] private ParticleSystem _particles = default!;

    private readonly Dictionary<EntityUid, ActiveEmitter> _emitters = new();

    [SubscribeLocalEvent]
    private void OnThrown(Entity<ParticleOnThrownComponent> ent, ref ThrownEvent args)
    {
        StopEmitter(ent.Owner);

        var emitter = _particles.CreateParticle(ent.Comp.Effect, ent.Owner, ent.Comp.ColorOverride);
        if (emitter != null)
            _emitters[ent.Owner] = emitter;
    }

    [SubscribeLocalEvent]
    private void OnLanded(Entity<ParticleOnThrownComponent> ent, ref LandEvent args)
    {
        StopEmitter(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<ParticleOnThrownComponent> ent, ref ComponentShutdown args)
    {
        StopEmitter(ent.Owner);
    }

    private void StopEmitter(EntityUid uid)
    {
        if (_emitters.Remove(uid, out var emitter))
            _particles.RemoveParticle(emitter);
    }
}
