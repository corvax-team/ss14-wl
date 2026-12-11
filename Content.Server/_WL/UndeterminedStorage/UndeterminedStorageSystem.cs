using Content.Shared._WL.UndeterminedStorage;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.GameObjects;
using Robust.Server.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._WL.UndeterminedStorage;

public sealed partial class UndeterminedStorageSystem : EntitySystem
{
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<UndeterminedStorageComponent>(UndeterminedStorageUIKey.Key, subs =>
        {
            subs.Event<UndeterminedStorageChangeSetMessage>(OnChangeSet);
            subs.Event<UndeterminedStorageApproveMessage>(OnApprove);
        });
    }

    [SubscribeLocalEvent]
    private void OnInit(Entity<UndeterminedStorageComponent> ent, ref ComponentInit args)
    {
        UpdateUI(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnUIOpened(Entity<UndeterminedStorageComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUI(ent, ent.Comp);
    }

    private void OnApprove(Entity<UndeterminedStorageComponent> ent, ref UndeterminedStorageApproveMessage args)
    {
        Logger.Debug("APPROVE");
        if (ent.Comp.SelectedSets.Count < 1)
            return;

        Logger.Debug("APPROVE1");
        EntityUid? spawnedStorage = null;
        if (ent.Comp.SpawnedStoragePrototype is {} storageProto)
            spawnedStorage = SpawnAttachedTo(ent.Comp.SpawnedStoragePrototype, Transform(ent).Coordinates);

        foreach (var setId in ent.Comp.SelectedSets)
        {
            var set = ProtoMan.Index(setId);

            foreach (var item in set.Content)
            {
                var spawned = SpawnAttachedTo(item, Transform(ent).Coordinates);

                if (TryComp<ItemComponent>(spawned, out var itemComponent))
                {
                    if (spawnedStorage is {} storage)
                        _storage.Insert(storage, ent, out _, playSound: false);
                    else
                        _transform.DropNextTo(spawned, ent.Owner);
                }
            }
        }

        if (spawnedStorage is {} pickupStorage)
            _hands.TryPickupAnyHand(args.Actor, pickupStorage);

        _audio.PlayPvs(ent.Comp.ApproveSound, Transform(ent).Coordinates);
        QueueDel(ent);
    }

    private void OnChangeSet(Entity<UndeterminedStorageComponent> ent, ref UndeterminedStorageChangeSetMessage args)
    {
        if (!ent.Comp.SelectedSets.Remove(args.Selected))
            ent.Comp.SelectedSets.Add(args.Selected);

        var diff = ent.Comp.SelectedSets.Count - ent.Comp.MaxSets - 1;

        if (diff > 0)
            ent.Comp.SelectedSets.RemoveRange(0, diff);

        UpdateUI(ent, ent.Comp);
    }

    private void UpdateUI(EntityUid uid, UndeterminedStorageComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        var data = new Dictionary<ProtoId<UndeterminedSetPrototype>, bool>();

        foreach (var setId in component.Sets)
        {
            var selected = component.SelectedSets.Contains(setId);
            data.Add(setId, selected);
        }

        _ui.SetUiState(uid, UndeterminedStorageUIKey.Key, new UndeterminedStorageBoundUserInterfaceState(data, component.MaxSets, component.StorageName, component.StorageDesc));
    }
}
