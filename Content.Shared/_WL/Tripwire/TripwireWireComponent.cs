using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Tripwire;

[RegisterComponent]
public sealed partial class TripwireTriggerComponent : Component
{
    [DataField]
    public TripwireState State = TripwireState.Idle;

    [DataField]
    public List<EntityUid> Segments = new();

    [DataField]
    public EntProtoId SegmentProto = "TripwireSegment";

    [DataField]
    public int MaxGap = 2;

    [DataField]
    public bool Disposable = true;

    [DataField]
    public bool UnstickOnTrigger = true;

    [DataField]
    public bool ThrowOnTrigger = true;

    [DataField]
    public float TripwireThrowDistance = 2f;

    [DataField]
    public float TripwireThrowSpeed = 6f;

    [DataField]
    public HashSet<EntityUid> Ignored = new();
}

[RegisterComponent]
public sealed partial class TripwireSegmentComponent : Component
{
    [ViewVariables] public EntityUid Item;
}

[RegisterComponent]
public sealed partial class TripwireWireComponent : Component
{
    [DataField]
    public EntityUid? PendingItem;
}

public enum TripwireState
{
    Idle,
    Armed,
    Triggered,
}


[Serializable, NetSerializable]
public sealed partial class TripwireCutEvent : SimpleDoAfterEvent { }
