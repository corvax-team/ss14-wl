using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Combat.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class CombatThrowerComponent : Component
{
    [DataField]
    public float ThrowSpeed = 10f;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CombatThrowableComponent : Component
{
    [DataField("throwedStun")]
    public TimeSpan? ThrowedStunDuration = TimeSpan.FromSeconds(1.5);

    [DataField("collidedStun")]
    public TimeSpan? ThrowedCollidedStunDuration = TimeSpan.FromSeconds(1.5);

    [DataField]
    public float ThrowerStaminaDamage = 5f;

    [DataField]
    public float HitStaminaDamage = 5f;

    [DataField]
    public DamageSpecifier HitDamage = new();

    [DataField, AutoNetworkedField]
    public TimeSpan LastThrowedDamage;

    [DataField]
    public TimeSpan ThrowedDamageCooldown = TimeSpan.FromSeconds(1);

    [DataField]
    public SoundSpecifier HitSound = new SoundPathSpecifier("/Audio/Effects/hit_kick.ogg");
}
