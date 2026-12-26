using System.Numerics;
using System.Linq;
using Content.Shared._WL.Research;
using Content.Shared._WL.Research.Prototypes;
using Content.Shared._WL.DataStorages.Components;
using Content.Shared._WL.DataStorages.Prototypes;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Containers;

namespace Content.Shared._WL.DataStorages.Systems;

public sealed class PointsDataStorageSystem : BaseXStorageSystem<PointsDataStorageComponent>
{
    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<PointsDataStorageComponent>(PointsDataReaderUiKey.Key, subs =>
        {
            subs.Event<PointsTransferMessage>(OnPointsTransferMessage);
        });
    }

    private void OnPointsTransferMessage(Entity<PointsDataStorageComponent> ent, ref PointsTransferMessage args)
    {
        if (!TryComp<DataReaderComponent>(ent, out var reader) ||
                !ItemSlots.TryGetSlot(ent.Owner, reader.SlotId, out var itemSlot) ||
                itemSlot.Item is not { } disk)
            return;

        if (args.Direction)
            TryTransferPoints(ent, disk, args.Points, out _, ent.Comp);
        else
            TryTransferPoints(disk, ent, args.Points, out _, null, ent.Comp);

        RefreshStorage(ent, ent.Comp);
    }

    protected override void RefreshLocalSize(Entity<PointsDataStorageComponent> ent) =>
        ent.Comp.ExpiredSize = ent.Comp.Points.GetSize(ProtoMan);

    public bool TryDeletePoints(
            EntityUid uid,
            ref ResearchPointsSpecifier deletePoints,
            out ResearchPointsSpecifier deletedPoints,
            PointsDataStorageComponent? storage = null)
    {
        deletedPoints = new();

        if (!Resolve(uid, ref storage))
            return false;

        if (!deletePoints.AnyPositive())
            return false;

        storage.Points -= deletePoints;

        var negativePoints = ResearchPointsSpecifier.GetNegative(storage.Points);
        storage.Points -= negativePoints;
        deletedPoints = deletePoints + negativePoints;

        deletePoints -= deletedPoints;

        RefreshStorage(uid, storage);

        return true;
    }

    public bool TryWritePoints(
            EntityUid uid,
            ref ResearchPointsSpecifier writePoints,
            out ResearchPointsSpecifier writedPoints,
            PointsDataStorageComponent? storage = null)
    {
        writedPoints = new();

        if (!Resolve(uid, ref storage))
            return false;

        if (!writePoints.AnyPositive())
            return false;

        writedPoints = storage.Points.SizedAdd(ProtoMan, ResearchPointsSpecifier.GetPositive(writePoints), storage.Size - storage.ExpiredSize);
        writePoints -= writedPoints;

        RefreshStorage(uid, storage);

        return true;
    }

    public bool TryTransferPoints(
            EntityUid sourceUid,
            EntityUid recipientUid,
            ResearchPointsSpecifier transferPoints,
            out ResearchPointsSpecifier tranferedPoints,
            PointsDataStorageComponent? sourceStorage = null,
            PointsDataStorageComponent? recipientStorage = null)
    {
        tranferedPoints = new();

        if (!Resolve(sourceUid, ref sourceStorage) || !Resolve(recipientUid, ref recipientStorage))
            return false;

        if (!transferPoints.AnyPositive())
            return false;

        if (!TryDeletePoints(sourceUid, ref transferPoints, out var deletedPoints, sourceStorage))
            return false;

        if (!TryWritePoints(recipientUid, ref deletedPoints, out var writedPoints, recipientStorage))
            return false;

        if (!TryWritePoints(sourceUid, ref deletedPoints, out var returnedPoints, sourceStorage))
            return false;

        transferPoints += returnedPoints;

        return true;
    }

    protected override void UpdateReaderInterface(EntityUid uid, PointsDataStorageComponent? storage = null, DataReaderComponent? reader = null)
    {
        if (!Resolve(uid, ref storage, ref reader, false))
            return;

        if (!ItemSlots.TryGetSlot(uid, reader.SlotId, out var itemSlot))
            return;

        var portState = PortState.Empty;
        var diskPoints = new ResearchPointsSpecifier();

        if (itemSlot.Item is { } disk)
        {
            portState = PortState.WrongFormat;
            if (TryComp<PointsDataStorageComponent>(disk, out var diskStorage))
            {
                diskPoints = diskStorage.Points;

                if (TryComp<DataStorageComponent>(disk, out var dataStorage))
                    portState = dataStorage.WriteAllowed ? PortState.ReadWrite : PortState.ReadOnly;
            }
        }

        var state = new PointsDataReadBoundUserInterfaceState(portState, storage.Points, diskPoints);

        UI.SetUiState(uid, PointsDataReaderUiKey.Key, state);
    }
}
