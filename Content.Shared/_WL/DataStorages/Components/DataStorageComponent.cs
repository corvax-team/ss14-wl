using Content.Shared._WL.DataStorages.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._WL.DataStorages.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class DataStorageComponent : Component
{
    [DataField(required: true)]
    public List<ProtoId<StorageFormatPrototype>> AllowedStorageFormats;

    [DataField(required: true)]
    public ProtoId<StorageFormatPrototype> CurrentStorageFormat;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public FixedPoint4 Size;

    [ViewVariables(VVAccess.ReadOnly)]
    public int StoragesCount;

    [ViewVariables(VVAccess.ReadOnly)]
    public FixedPoint4 ExpiredSize;

    [ViewVariables(VVAccess.ReadOnly)]
    public FixedPoint4 LocalStoragesSize;

    [DataField]
    public bool CanBeFormatted = false;

    [DataField]
    public bool WriteAllowed = true;
}

[ByRefEvent]
public record struct CountStoragesEvent()
{
    public int StoragesCount { get; private set; }

    public void Count() => StoragesCount++;
}

[ByRefEvent]
public record struct SetStoragesSizeEvent(FixedPoint4 Size);

[ByRefEvent]
public record struct RefreshExpiredSizeEvent(FixedPoint4 ExpiredSize);

[ByRefEvent]
public record struct FormatStorageEvent();

[ByRefEvent]
public record struct StorageUpdatedEvent();
