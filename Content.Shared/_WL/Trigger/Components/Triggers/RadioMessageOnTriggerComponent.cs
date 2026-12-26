using Content.Shared.Radio;
using Content.Shared.Trigger.Components.Effects;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._WL.Trigger.Components.Effects;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RadioMessageOnTriggerComponent : BaseXOnTriggerComponent
{
    [DataField]
    public ProtoId<RadioChannelPrototype> RadioChannel = "Security";

    [DataField]
    public LocId Message = "security-tripwire-alarm-message";
}
