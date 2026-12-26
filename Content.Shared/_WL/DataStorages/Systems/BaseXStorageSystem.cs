using System.Numerics;
using System.Linq;
using Content.Shared._WL.DataStorages.Components;
using Content.Shared._WL.DataStorages.Prototypes;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Containers;

namespace Content.Shared._WL.DataStorages.Systems;

public abstract partial class BaseXStorageSystem<T> : EntitySystem where T : BaseXStorageComponent
{
    [Dependency] protected ItemSlotsSystem ItemSlots = default!;
    [Dependency] protected SharedDataStoragesSystem DataStorage = default!;
    [Dependency] protected SharedUserInterfaceSystem UI = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<T, CountStoragesEvent>(OnCountStorages);
        SubscribeLocalEvent<T, SetStoragesSizeEvent>(OnSetStoragesSize);
        SubscribeLocalEvent<T, FormatStorageEvent>(OnFormatStorage);
        SubscribeLocalEvent<T, RefreshExpiredSizeEvent>(OnPointsSizeCheck);
        SubscribeLocalEvent<T, DataReaderUpdated>(OnUpdateReader);
    }

    private void OnCountStorages(Entity<T> ent, ref CountStoragesEvent args) =>
        args.Count();

    private void OnSetStoragesSize(Entity<T> ent, ref SetStoragesSizeEvent args)
    {
        ent.Comp.Size = args.Size;

        Dirty(ent, ent.Comp);
    }

    private void OnFormatStorage(Entity<T> ent, ref FormatStorageEvent args) =>
        RemComp<T>(ent);

    private void OnPointsSizeCheck(Entity<T> ent, ref RefreshExpiredSizeEvent args) =>
        args.ExpiredSize += ent.Comp.ExpiredSize;

    private void OnUpdateReader(Entity<T> ent, ref DataReaderUpdated args) =>
        UpdateReaderInterface(ent, ent.Comp);

    protected void RefreshStorage(EntityUid uid, T? storage = null)
    {
        if (!Resolve(uid, ref storage))
            return;

        RefreshLocalSize((uid, storage));

        DataStorage.UpdateStorage(uid);
    }

    protected abstract void RefreshLocalSize(Entity<T> ent);

    protected abstract void UpdateReaderInterface(EntityUid uid, T? storage = null, DataReaderComponent? reader = null);
}
