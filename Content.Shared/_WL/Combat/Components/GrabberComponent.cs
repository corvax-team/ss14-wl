using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Combat.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class GrabberComponent : Component
{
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

    [DataField]
    public ProtoId<AlertPrototype> GrabAlert = "Grab";

    [DataField("grabSuccessSound")]
    public SoundSpecifier GrabSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    [DataField]
    public Dictionary<GrabStage, TimeSpan> UngrabDurations = new();

    [DataField]
    public HashSet<GrabStage> HardGrabStages = new();

    [DataField, AutoNetworkedField]
    public EntProtoId GrabAnimation = "WeaponArcDisarm";

    [DataField]
    public float MaxGrabStaminaDamage = 5f;

    [DataField]
    public DamageSpecifier MaxGrabDamage = new();

    [DataField]
    public float Range = 1.5f;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class GrabbableComponent : Component
{
    [DataField, AutoNetworkedField]
    public float RespiratorRatio = 1f;

    [DataField, AutoNetworkedField]
    public GrabStage GrabbedStage = GrabStage.None;

    [DataField]
    public ProtoId<AlertPrototype> GrabbedAlert = "Grabbed";

    [DataField]
    public SoundSpecifier UngrabStartSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    [DataField]
    public SoundSpecifier UngrabSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");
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
