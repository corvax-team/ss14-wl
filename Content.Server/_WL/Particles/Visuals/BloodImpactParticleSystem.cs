using System.Numerics;
using Content.Shared._WL.Parry;
using Content.Shared._WL.Particles;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Projectiles;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._WL.Particles;

public sealed partial class BloodImpactParticleSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    [SubscribeLocalEvent]
    private void OnProjectileHit(Entity<ProjectileComponent> projectile, ref ProjectileHitEvent args)
    {
        var coords = _transform.GetMapCoordinates(projectile.Owner);
        var direction = -_physics.GetMapLinearVelocity(projectile.Owner);

        SpawnBloodImpact(args.Target, coords, direction);
    }

    [SubscribeLocalEvent]
    private void OnAttacked(Entity<BloodstreamComponent> target, ref AttackedEvent args)
    {
        var coords = _transform.GetMapCoordinates(target.Owner);
        var direction = _transform.GetWorldPosition(args.User) - coords.Position;

        SpawnBloodImpact(target.Owner, coords, direction);
    }

    private void SpawnBloodImpact(EntityUid target, MapCoordinates coords, Vector2 direction)
    {
        if (!TryComp<BloodstreamComponent>(target, out var bloodstream))
            return;

        if (TryComp<ActiveParryComponent>(target, out var parry) && parry.IsParrying)
            return;

        var color = Color.Red;
        var contents = bloodstream.BloodReferenceSolution.Contents;

        if (contents.Count > 0 && _proto.TryIndex(contents[0].Reagent.Prototype, out ReagentPrototype? reagentProto))
            color = reagentProto.SubstanceColor;

        RaiseNetworkEvent(new BloodImpactParticleEvent(coords, color, direction), Filter.Pvs(target));
    }
}
