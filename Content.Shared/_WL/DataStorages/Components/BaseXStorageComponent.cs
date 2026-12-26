using Content.Shared._WL.Research.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._WL.DataStorages.Components;

public abstract partial class BaseXStorageComponent : Component
{
    [DataField, AutoNetworkedField]
    public LocId Name;

    [DataField, AutoNetworkedField]
    public FixedPoint4 Size;

    [DataField, AutoNetworkedField]
    public FixedPoint4 ExpiredSize = 0;
}
