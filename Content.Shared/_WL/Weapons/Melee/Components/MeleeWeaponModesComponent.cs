using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Weapons.Melee.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class MeleeWeaponModesComponent : Component
{
    [DataField(required: true)]
    public List<MeleeWeaponMode> Modes = new();

    [DataField, AutoNetworkedField]
    public int CurrentMode;

    [DataField]
    public MeleeWeaponMode DisabledMode;

    [DataField]
    public SoundSpecifier? ModeChangeSound;
}

[DataDefinition]
public sealed partial class MeleeWeaponMode
{
    [DataField]
    public string ID = string.Empty;

    [DataField]
    public string Name = string.Empty;

    [DataField]
    public ComponentRegistry Components = new();

    [DataField]
    public DamageSpecifier? Damage;

    [DataField]
    public float StaminaDamage;

    [DataField]
    public float HitCost;

    [DataField]
    public bool PacifismAllowedMode = false;

    [DataField]
    public float Wattage = 1;

    [DataField]
    public SoundSpecifier? SoundOnHit;

    [DataField]
    public SoundSpecifier? SoundOnHitNoDamage;

    [DataField]
    public SoundSpecifier? SoundOnSwing;
}

[Serializable, NetSerializable]
public enum MeleeWeaponModeVisuals : byte
{
    State
}
