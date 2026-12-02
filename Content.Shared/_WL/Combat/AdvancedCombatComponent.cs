using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Combat;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AdvancedCombatComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool InCombat;

    [DataField, AutoNetworkedField]
    public float CombatCollideModifier = 10f;

    [DataField, AutoNetworkedField]
    public bool EnableByIndicator = true;

    [DataField("actions")]
    public Dictionary<CombatAction, float> ActionsChances = new();

    [DataField("baseResist")]
    public Dictionary<CombatResist, float> BaseResistChances = new();

    [DataField("combatResist")]
    public Dictionary<CombatResist, float> CombatResistChances = new();

    #region Disarm

    [DataField, AutoNetworkedField]
    public TimeSpan KnockdownTime = TimeSpan.FromSeconds(1);

    [DataField]
    public float PushSpeed = 10f;

    [DataField]
    public float DisarmStaminaDamage = 5f;

    [DataField("disarmSuccessSound")]
    public SoundSpecifier DisarmSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    #endregion

    #region Grab

    [DataField, AutoNetworkedField]
    public GrabStage GrabStage = GrabStage.None;

    [DataField("grabCooldowns")]
    public Dictionary<GrabStage, TimeSpan> GrabStagesCooldowns = new();

    [DataField("grabRespiration")]
    public Dictionary<GrabStage, float> GrabRespiratonRatios = new();

    [DataField]
    public Dictionary<GrabStage, float> GrabMaxDistances = new();

    [DataField]
    public Dictionary<GrabStage, int> GrabHandsRequired = new();

    [DataField("grabEffects")]
    public Dictionary<GrabStage, EntProtoId> GrabStatusEffects = new();

    [DataField, AutoNetworkedField]
    public TimeSpan LastGrab;

    [DataField, AutoNetworkedField]
    public float RespiratorRatio = 1f;

    [DataField, AutoNetworkedField]
    public GrabStage GrabbedStage = GrabStage.None;

    [DataField("grabSuccessSound")]
    public SoundSpecifier GrabSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    [DataField]
    public ProtoId<AlertPrototype> GrabAlert = "Grab";

    [DataField]
    public ProtoId<AlertPrototype> GrabbedAlert = "Grabbed";

    [DataField]
    public Dictionary<GrabStage, TimeSpan> UngrabDurations = new();

    [DataField]
    public SoundSpecifier UngrabStartSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    [DataField]
    public SoundSpecifier UngrabSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    [DataField]
    public HashSet<GrabStage> HardGrabStages = new();

    [DataField, AutoNetworkedField]
    public EntProtoId GrabAnimation = "WeaponArcDisarm";

    [DataField]
    public float MaxGrabStaminaDamage = 5f;

    [DataField]
    public DamageSpecifier MaxGrabDamage = new();
    #endregion

    #region Thorw
    [DataField("throwedStun")]
    public TimeSpan? ThrowedStunDuration = TimeSpan.FromSeconds(1.5);

    [DataField("collidedStun")]
    public TimeSpan? ThrowedCollidedStunDuration = TimeSpan.FromSeconds(1.5);

    [DataField]
    public float ThrowerStaminaDamage = 5f;

    [DataField]
    public float HitStaminaDamage = 5f;

    [DataField]
    public float ThrowSpeed = 10f;

    [DataField]
    public DamageSpecifier HitDamage = new();

    [DataField, AutoNetworkedField]
    public TimeSpan LastThrowedDamage;

    [DataField]
    public TimeSpan ThrowedDamageCooldown = TimeSpan.FromSeconds(1);

    [DataField]
    public SoundSpecifier HitSound = new SoundPathSpecifier("/Audio/Effects/hit_kick.ogg");
    #endregion

    [DataField]
    public HashSet<CombatIntent> AgressiveIntents = new();
}

[Serializable, NetSerializable]
public enum CombatIntent {
    None = 0,
    Disarm = 1,
    Grab = 2,
    Harm = 3
}

[Serializable, NetSerializable]
public enum CombatAction {
    None = 0,
    Push = 1,
    Disarm = 2,
    Knockdown = 3
}

[Serializable, NetSerializable]
public enum CombatResist {
    None = 0,
    Push = 1,
    Disarm = 2,
    Knockdown = 3
}

[Serializable, NetSerializable]
public enum GrabStage {
    None = 0,
    Passive = 1,
    Active = 2,
    Hard = 3
}

public sealed partial class GrabAlertEvent : BaseAlertEvent;

public sealed partial class GrabbedAlertEvent : BaseAlertEvent;

[Serializable, NetSerializable]
public sealed partial class UngrabDoAfterEvent : SimpleDoAfterEvent;
