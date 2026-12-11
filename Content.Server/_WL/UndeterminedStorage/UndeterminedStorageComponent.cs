using Content.Shared._WL.UndeterminedStorage;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._WL.UndeterminedStorage;

[RegisterComponent]
public sealed partial class UndeterminedStorageComponent : Component
{
    [DataField]
    public List<ProtoId<UndeterminedSetPrototype>> Sets = new();

    [DataField]
    public List<ProtoId<UndeterminedSetPrototype>> SelectedSets = new();

    [DataField]
    public SoundCollectionSpecifier ApproveSound = new SoundCollectionSpecifier("storageRustle");

    [DataField]
    public int MaxSets = 1;

    [DataField]
    public LocId StorageName = "undetermined-storage-window-title";

    [DataField]
    public LocId StorageDesc = "undetermined-storage-window-description";

    [DataField]
    public EntProtoId? SpawnedStoragePrototype;
}
