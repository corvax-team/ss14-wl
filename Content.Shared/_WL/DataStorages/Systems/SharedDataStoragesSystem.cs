using System.Numerics;
using System.Linq;
using Content.Shared._WL.DataStorages.Components;
using Content.Shared._WL.DataStorages.Prototypes;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Containers;

namespace Content.Shared._WL.DataStorages.Systems;

public abstract partial class SharedDataStoragesSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnDataStorageInit(Entity<DataStorageComponent> ent, ref MapInitEvent args) =>
        TryFormatStorage(ent, true);

    private bool TryFormatStorage(Entity<DataStorageComponent> ent, bool force = false)
    {
        if (!ent.Comp.CanBeFormatted && !force)
            return false;

        var formatEv = new FormatStorageEvent();
        RaiseLocalEvent(ent, ref formatEv);

        var formatProto = ProtoMan.Index(ent.Comp.CurrentStorageFormat);

        EntityManager.AddComponents(ent, formatProto.Storages);

        var countEv = new CountStoragesEvent();
        RaiseLocalEvent(ent, ref countEv);

        ent.Comp.StoragesCount = countEv.StoragesCount;

        ent.Comp.LocalStoragesSize = ent.Comp.Size / ent.Comp.StoragesCount;

        return true;
    }

    public void UpdateStorage(EntityUid uid, DataStorageComponent? storage = null)
    {
        if (!Resolve(uid, ref storage))
            return;

        RefreshExpiredSize(uid, storage);

        var ev2 = new StorageUpdatedEvent();
        RaiseLocalEvent(uid, ref ev2);
    }

    private void RefreshExpiredSize(EntityUid uid, DataStorageComponent? storage = null)
    {
        if (!Resolve(uid, ref storage))
            return;

        var ev = new RefreshExpiredSizeEvent(FixedPoint4.Zero);
        RaiseLocalEvent(uid, ref ev);

        storage.ExpiredSize = ev.ExpiredSize;
    }

    [SubscribeLocalEvent]
    private void OnDataReaderStartup(Entity<DataReaderComponent> ent, ref ComponentStartup args) =>
        UpdateReader(ent, ent.Comp);

    [SubscribeLocalEvent]
    private void OnDiskInserted(Entity<DataReaderComponent> ent, ref EntInsertedIntoContainerMessage args) =>
        UpdateReader(ent, ent.Comp);

    [SubscribeLocalEvent]
    private void OnReaderInsertAttempt(Entity<DataReaderComponent> ent, ref ItemSlotInsertAttemptEvent args)
    {
        if (args.Slot.ID != ent.Comp.SlotId || args.Cancelled)
            return;

        args.Cancelled = !HasComp<DataStorageComponent>(args.Item);
    }

    [SubscribeLocalEvent]
    private void OnStorageUpdated(Entity<DataReaderComponent> ent, ref StorageUpdatedEvent args) =>
        UpdateReader(ent, ent.Comp);

    private void UpdateReader(EntityUid uid, DataReaderComponent? reader = null)
    {
        if (!Resolve(uid, ref reader))
            return;

        var ev = new DataReaderUpdated();
        RaiseLocalEvent(uid, ref ev);
    }
}
