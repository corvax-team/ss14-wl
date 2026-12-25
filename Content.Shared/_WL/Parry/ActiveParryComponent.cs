using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Parry;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Access(typeof(SharedParrySystem))]
public sealed partial class ActiveParryComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid Weapon;

    [DataField, AutoNetworkedField]
    public bool IsParrying = true;

    [DataField, AutoNetworkedField]
    public TimeSpan ParryStartTime;
}

[Serializable, NetSerializable]
public sealed class ParryInputEvent : EntityEventArgs
{
    public bool IsPressed;

    public ParryInputEvent(bool isPressed)
    {
        IsPressed = isPressed;
    }
}
