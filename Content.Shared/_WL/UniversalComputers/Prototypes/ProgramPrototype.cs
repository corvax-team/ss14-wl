using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._WL.UComputers.Prototypes;

[Prototype]
public sealed partial class ProgramPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    private LocId Name { get; set; }

    [ViewVariables(VVAccess.ReadOnly)]
    public string LocalizedName => Loc.GetString(Name);

    [DataField(required: true)]
    public SpriteSpecifier Icon = default!;

    [DataField(required: true)]
    public Enum UIKey;

    [DataField(required: true)]
    public InterfaceData UIData;

    [DataField]
    public ComponentRegistry Components = new();
}
