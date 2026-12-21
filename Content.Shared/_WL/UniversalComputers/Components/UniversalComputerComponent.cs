using Content.Shared._WL.UComputers.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using System.Numerics;

namespace Content.Shared._WL.UComputers.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class UniversalComputerComponent : Component
{
    [DataField]
    public LocId VerbText = "uc-verb-close-program";

    [DataField, AutoNetworkedField]
    public List<ProtoId<ProgramPrototype>> Programs = new();

    [DataField, AutoNetworkedField]
    public ProtoId<ProgramPrototype> CurrentProgram = "MenuProgram";

    [DataField("themes"), AutoNetworkedField]
    public List<ProtoId<UThemePrototype>> AvalibleThemes = new();

    [DataField, AutoNetworkedField]
    public ProtoId<UThemePrototype> CurrentTheme = "Bliss";
}

[RegisterComponent]
public sealed partial class UniversalComputerVisualsComponent : Component;

[Serializable, NetSerializable]
public enum UCMenuUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public enum UniversalComputerVisuals : byte
{
    ProgramPrototype
}

[Serializable, NetSerializable]
public sealed class ProgramOpenMessage(string program) : BoundUserInterfaceMessage
{
    public string Program = program;
}

[Serializable, NetSerializable]
public sealed class ThemeSelectedMessage(string theme) : BoundUserInterfaceMessage
{
    public string Theme = theme;
}

[Serializable, NetSerializable]
public sealed class UniversalComputerBoundInterfaceState(
        List<ProtoId<ProgramPrototype>> programs,
        ProtoId<UThemePrototype> theme,
        List<ProtoId<UThemePrototype>> themes) : BoundUserInterfaceState
{
    public List<ProtoId<ProgramPrototype>> Programs = programs;
    public ProtoId<UThemePrototype> Theme = theme;
    public List<ProtoId<UThemePrototype>> Themes = themes;
}
