using Content.Shared._WL.Research.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._WL.Research.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ResearchModuleComponent : Component
{
    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? ContainerExamine;

    [DataField("startTime"), AutoNetworkedField]
    public TimeSpan? ColdStartTimeOverride = null;

    [DataField]
    public ModuleStatus Status = ModuleStatus.Passive;

    [DataField]
    public ComponentRegistry Components = new();

    [DataField]
    public bool Extractable = true;
}

public enum ModuleStatus
{
    Passive = 0,
    Disabled = 1,
    Active = 2,
    Invalid = 3
}
