using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._WL.UndeterminedStorage;

[Serializable, NetSerializable]
public sealed class UndeterminedStorageBoundUserInterfaceState : BoundUserInterfaceState
{
    public readonly Dictionary<ProtoId<UndeterminedSetPrototype>, bool> Sets;
    public int MaxSets;
    public LocId ToolName;
    public LocId ToolDesc;

    public UndeterminedStorageBoundUserInterfaceState(Dictionary<ProtoId<UndeterminedSetPrototype>, bool> sets, int max, LocId toolName, LocId toolDesc)
    {
        Sets = sets;
        MaxSets = max;
        ToolName = toolName;
        ToolDesc = toolDesc;
    }
}

[Serializable, NetSerializable]
public sealed class UndeterminedStorageChangeSetMessage : BoundUserInterfaceMessage
{
    public readonly ProtoId<UndeterminedSetPrototype> Selected;

    public UndeterminedStorageChangeSetMessage(ProtoId<UndeterminedSetPrototype> selected)
    {
        Selected = selected;
    }
}

[Serializable, NetSerializable]
public sealed class UndeterminedStorageApproveMessage : BoundUserInterfaceMessage
{
    public UndeterminedStorageApproveMessage() { }
}

[Serializable, NetSerializable]
public enum UndeterminedStorageUIKey : byte
{
    Key
};
